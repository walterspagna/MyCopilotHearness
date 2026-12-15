using AI.Framework.Agents.Core;
using AI.Framework.Agents.Workflows.Hitl;
using Microsoft.Agents.AI.Workflows;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>Reads and queues the casefile of the run (card: block <c>casefile</c>): the only state between the nodes and the turns, kept in the checkpoint.</summary>
internal static class GsCasefileStore
{
    /// <summary>The casefile, or an empty one at the first node.</summary>
    /// <param name="context">Workflow context.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    public static async ValueTask<GsCasefile> ReadAsync(IWorkflowContext context, CancellationToken cancellationToken) =>
        await context.ReadStateAsync<GsCasefile>(GsNames.CasefileKey, GsNames.StateScope, cancellationToken).ConfigureAwait(false) ?? new GsCasefile();

    /// <summary>Queues the new casefile: the next node sees it.</summary>
    /// <param name="context">Workflow context.</param>
    /// <param name="casefile">The casefile.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    public static ValueTask WriteAsync(IWorkflowContext context, GsCasefile casefile, CancellationToken cancellationToken) =>
        context.QueueStateUpdateAsync(GsNames.CasefileKey, casefile, GsNames.StateScope, cancellationToken);
}

/// <summary>What the nodes share in a request: the report of the steps, the consumption, the tokens of the run, the limits of the workflow and the clock.</summary>
/// <param name="Steps">Steps of the request.</param>
/// <param name="Ledger">Tokens by step of the request.</param>
/// <param name="Run">The run being executed.</param>
/// <param name="Options">Limits of the workflow.</param>
internal sealed record GsNodeServices(StepLog Steps, UsageLedger Ledger, HitlRunScope Run, GsWorkflowOptions Options)
{
    /// <summary>Records the tokens of a model step in the consumption of the request and in the budget of the run.</summary>
    /// <param name="step">Name of the step of the consumption.</param>
    /// <param name="agentId">Agent of the call.</param>
    /// <param name="usage">Tokens spent.</param>
    public void Spend(string step, string agentId, LlmUsage usage)
    {
        Ledger.Add(step, agentId, usage);
        Run.AddTokens(usage.InputTokens + usage.OutputTokens);
    }

    /// <summary>The tenant of the owner of the run (card: <c>D1.tenant</c>).</summary>
    public Guid TenantId => Guid.Parse(Run.Current!.Owner.TenantId);

    /// <summary>The id of the run.</summary>
    public string RunId => Run.Current!.RunId;

    /// <summary>The conversation of the run.</summary>
    public string ConversationKey => Run.Current!.ConversationKey;
}

/// <summary>Base of the executors of the capability: fixed id and the final states.</summary>
/// <param name="id">Executor id: fixed, a checkpoint is restored only on the same topology.</param>
/// <param name="services">What the nodes share.</param>
internal abstract class GsExecutor(string id, GsNodeServices services) : Executor(id, null, false)
{
    /// <summary>What the nodes share.</summary>
    protected GsNodeServices Services { get; } = services;

    /// <summary>Ends the run with a final state (card: block <c>finals</c>).</summary>
    /// <param name="context">Workflow context.</param>
    /// <param name="result">The result.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    protected static ValueTask FinishAsync(IWorkflowContext context, GsResult result, CancellationToken cancellationToken) =>
        context.YieldOutputAsync(result, cancellationToken);

    /// <summary>A final state from its outcome, with the code of the card.</summary>
    /// <param name="outcome">Outcome.</param>
    /// <param name="text">Text for the operator.</param>
    /// <param name="errorCode">Error code.</param>
    protected static GsResult Final(GsOutcome outcome, string text, string? errorCode = null) => new(outcome, text, errorCode);

    /// <summary>The final state ChoiceNotValid: outcome Cancelled with its code.</summary>
    protected static GsResult ChoiceNotValid() => Final(GsOutcome.Cancelled, GsTexts.ChoiceNotValid, GsErrorCodes.ChoiceNotValid);

    /// <summary>The final state Cancelled.</summary>
    protected static GsResult Cancelled() => Final(GsOutcome.Cancelled, GsTexts.Cancelled);

    /// <summary>Adds a step to the report.</summary>
    /// <param name="kind">Kind.</param>
    /// <param name="title">Title in Italian.</param>
    /// <param name="result">Result in Italian, composed by the code.</param>
    /// <param name="succeeded">Whether it did what it was meant to do.</param>
    protected void Step(StepKind kind, string title, string result, bool succeeded = true) => Services.Steps.Add(kind, title, result, succeeded);
}
