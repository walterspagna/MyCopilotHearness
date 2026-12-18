using System.ComponentModel.DataAnnotations;
using AI.Framework.Agents.Core;
using AI.Framework.Agents.Core.Instructions;
using AI.Framework.Agents.Workflows.Hitl;
using AI.Framework.Agents.Workflows.Limits;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetaCreditAgent.Configuration;
using NetaCreditAgent.Domain.Credit;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Reasoning.Node;
using NetaCreditAgent.Services;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>Limits of the workflow «gestione solleciti» (section <c>Workflows:gestione-solleciti</c>, card §10 and <c>meta.platform_defaults</c>).</summary>
public sealed class SollecitiWorkflowOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Workflows:gestione-solleciti";

    /// <summary>Timeout of a turn, in seconds (1-900).</summary>
    [Range(1, 900)]
    public int TurnTimeoutSeconds { get; init; } = 180;

    /// <summary>How long a run waits for the operator, in minutes (1-1440).</summary>
    [Range(1, 1440)]
    public int PendingTimeoutMinutes { get; init; } = 60;

    /// <summary>Longest life of a run, in minutes (1-1440).</summary>
    [Range(1, 1440)]
    public int MaxRunDurationMinutes { get; init; } = 60;

    /// <summary>Answers of the operator a run accepts (1-100).</summary>
    [Range(1, 100)]
    public int MaxTurns { get; init; } = 20;

    /// <summary>Tokens the models of a run may spend (1000-1000000).</summary>
    [Range(1000, 1_000_000)]
    public int MaxTokens { get; init; } = 150_000;

    /// <summary>Corrections of the operator on the proposal (0-5).</summary>
    [Range(0, 5)]
    public int MaxCorrectionRounds { get; init; } = 2;

    /// <summary>Times a proposal refused by D3 goes back to R1 (0-3).</summary>
    [Range(0, 3)]
    public int MaxValidationRounds { get; init; } = 1;

    /// <summary>Times the operator may choose «Riprova» in H3 (0-3).</summary>
    [Range(0, 3)]
    public int MaxRetryRounds { get; init; } = 1;

    /// <summary>The limits of the engine of the runs.</summary>
    public WorkflowRunLimits ToRunLimits() => new()
    {
        PendingTimeout = TimeSpan.FromMinutes(PendingTimeoutMinutes),
        MaxRunDuration = TimeSpan.FromMinutes(MaxRunDurationMinutes),
        MaxTurns = MaxTurns,
        MaxTokens = MaxTokens,
    };
}

/// <summary>Step names of the consumption of the capability: one item per step that spent tokens.</summary>
internal static class SollecitiStepNames
{
    /// <summary>Node I1.</summary>
    public const string Intake = "SollecitiIntake";

    /// <summary>Node I2.</summary>
    public const string Correction = "SollecitiCorrection";

    /// <summary>Node R1, the agent that drives the loop.</summary>
    public const string Reasoning = "SollecitiReasoning";

    /// <summary>Node R1, the verifier of the draft.</summary>
    public const string ReasoningVerifier = "SollecitiReasoningVerifier";
}

/// <summary>The services the nodes of a run use, for one request (scoped): the workflow is built with them by the engine at every turn.</summary>
internal sealed class SollecitiNodeServices(
    IntakeInterpreter intake,
    CorrectionInterpreter correction,
    IAgentCatalog catalog,
    CapabilityDirectory capabilities,
    IReasoningNodeRunner reasoning,
    IOptionsMonitor<ReasoningLoopOptions> reasoningOptions,
    IInstructionStore instructions,
    CreditReadTools readTools,
    IReminderStore store,
    SollecitiFactSource facts,
    HitlRunScope scope,
    UsageLedger ledger,
    StepLog steps,
    IOptionsMonitor<SollecitiWorkflowOptions> options,
    ILogger<SollecitiNodeServices> logger)
{
    /// <summary>Node I1.</summary>
    public IntakeInterpreter Intake { get; } = intake;

    /// <summary>Node I2.</summary>
    public CorrectionInterpreter Correction { get; } = correction;

    /// <summary>Catalog of the agents of the request.</summary>
    public IAgentCatalog Catalog { get; } = catalog;

    /// <summary>The capabilities of the installation.</summary>
    public CapabilityDirectory Capabilities { get; } = capabilities;

    /// <summary>The reasoning node of the platform.</summary>
    public IReasoningNodeRunner Reasoning { get; } = reasoning;

    /// <summary>Limits of the reasoning node (section <c>Reasoning</c>).</summary>
    public ReasoningLoopOptions ReasoningLimits => reasoningOptions.CurrentValue;

    /// <summary>Instructions of the agents.</summary>
    public IInstructionStore Instructions { get; } = instructions;

    /// <summary>Read tools of R1.</summary>
    public CreditReadTools ReadTools { get; } = readTools;

    /// <summary>Source of the reminders.</summary>
    public IReminderStore Store { get; } = store;

    /// <summary>Figures of the source, for D3.</summary>
    public SollecitiFactSource Facts { get; } = facts;

    /// <summary>The run being executed.</summary>
    public HitlRunScope Scope { get; } = scope;

    /// <summary>Steps of the turn.</summary>
    public StepLog Steps { get; } = steps;

    /// <summary>Limits of the workflow.</summary>
    public SollecitiWorkflowOptions Options => options.CurrentValue;

    /// <summary>Logger of the nodes.</summary>
    public ILogger Logger { get; } = logger;

    /// <summary>Tenant of the owner of the run.</summary>
    public Guid TenantId => Guid.Parse(RequireRun().Owner.TenantId);

    /// <summary>User of the owner of the run.</summary>
    public Guid UserId => Guid.Parse(RequireRun().Owner.UserId);

    /// <summary>Adds the tokens of a model call to the consumption of the turn and to the budget of the run.</summary>
    /// <param name="step">Step name.</param>
    /// <param name="agentId">Agent of the call.</param>
    /// <param name="usage">Tokens spent.</param>
    public void Spend(string step, string agentId, LlmUsage usage)
    {
        ledger.Add(step, agentId, usage);
        Scope.AddTokens(usage.TotalTokens);
    }

    /// <summary>The run being executed.</summary>
    public AI.Framework.Agents.Workflows.Runs.WorkflowRun RequireRun() => Scope.Current ?? throw new InvalidOperationException("No workflow run is being executed.");
}
