using System.ComponentModel.DataAnnotations;
using AI.Framework.Agents.Core.Clients;
using AI.Framework.Agents.Core.Instructions;
using AI.Framework.Agents.Workflows.Hitl;
using AI.Framework.Agents.Workflows.Interaction;
using AI.Framework.Agents.Workflows.Limits;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetaCreditAgent.Configuration;
using NetaCreditAgent.Domain.Credit;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Reasoning.Node;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>Limits of the workflow (section <c>Workflows:gestione-solleciti</c>, card §10 and <c>meta.platform_defaults</c>).</summary>
public sealed class GsWorkflowOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "Workflows:" + GsNames.WorkflowId;

    /// <summary>Timeout of a turn, in seconds (1-900). Default 180.</summary>
    [Range(1, 900)]
    public int TurnTimeoutSeconds { get; init; } = 180;

    /// <summary>How long a run waits for the operator, in minutes (1-1440). Default 60.</summary>
    [Range(1, 1440)]
    public int PendingTimeoutMinutes { get; init; } = 60;

    /// <summary>Longest life of a run, in minutes (1-1440). Default 60.</summary>
    [Range(1, 1440)]
    public int MaxRunDurationMinutes { get; init; } = 60;

    /// <summary>Answers of the operator a run accepts (1-100). Default 20.</summary>
    [Range(1, 100)]
    public int MaxTurns { get; init; } = 20;

    /// <summary>Tokens the models of a run may spend (1000-1000000). Default 150000.</summary>
    [Range(1000, 1_000_000)]
    public int MaxTokens { get; init; } = 150_000;

    /// <summary>Corrections on the proposal (0-5). Default 2.</summary>
    [Range(0, 5)]
    public int MaxCorrectionRounds { get; init; } = 2;

    /// <summary>Times a refused proposal goes back to R1 (0-3). Default 1.</summary>
    [Range(0, 3)]
    public int MaxValidationRounds { get; init; } = 1;

    /// <summary>Times the operator may try again after a limit (0-3). Default 1.</summary>
    [Range(0, 3)]
    public int MaxRetryRounds { get; init; } = 1;

    /// <summary>The limits of the runs of the engine.</summary>
    public WorkflowRunLimits ToRunLimits() => new()
    {
        PendingTimeout = TimeSpan.FromMinutes(PendingTimeoutMinutes),
        MaxRunDuration = TimeSpan.FromMinutes(MaxRunDurationMinutes),
        MaxTurns = MaxTurns,
        MaxTokens = MaxTokens,
    };
}

/// <summary>
/// The graph of the workflow <c>gestione-solleciti</c> version 1 (card §3): one executor per node, the ports of H1, H2 and H3 with fixed ids, an edge per outcome.
/// </summary>
/// <remarks>
/// <code>
/// I1 ─Candidate→ D1 ─State→ D2 ─Reason→ R1 ─Proposal→ D3 ─Approval→ [H2] → H2r ─Effect→ E1
///  └─Choice→ [H1] → H1r ─Candidate→ D1     R1 ─Fallback→ D4 ─Choice→ [H3] → H3r ─Reason→ R1 | ─Proposal→ D3
///                       D3 ─Reason→ R1 | ─Fallback→ D4      H2r ─Proposal→ D3 | ─Correction→ I2 | ─Approval→ [H2]     I2 ─Proposal→ D3 | ─Approval→ [H2]
/// </code>
/// Executor ids, port ids and the types they carry are saved in the checkpoints: a change of them needs a new version.
/// </remarks>
internal static class GsWorkflow
{
    /// <summary>Builds the graph with the services of the request: the factory registered in the engine.</summary>
    /// <param name="services">Services of the request.</param>
    public static Workflow Build(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        IAgentChatClientFactory clients = services.GetRequiredService<IAgentChatClientFactory>();
        IInstructionStore instructions = services.GetRequiredService<IInstructionStore>();
        GsNodeServices shared = new(
            services.GetRequiredService<StepLog>(),
            services.GetRequiredService<UsageLedger>(),
            services.GetRequiredService<HitlRunScope>(),
            services.GetRequiredService<IOptionsMonitor<GsWorkflowOptions>>().CurrentValue);

        return Build(
            new GsIntakeExecutor(shared, new GsIntakeInterpreter(clients, instructions), GestioneSollecitiModule.DescriptorValue),
            new GsRowChoiceExecutor(shared),
            new GsCustomerExecutor(shared, services.GetRequiredService<IReminderStore>()),
            new GsPrerequisitesExecutor(shared),
            new GsReasoningExecutor(
                shared,
                services.GetRequiredService<IReasoningNodeRunner>(),
                instructions,
                services.GetRequiredService<CreditDemoData>(),
                services.GetRequiredService<IOptionsMonitor<ReasoningLoopOptions>>().CurrentValue),
            new GsValidationExecutor(shared, services.GetRequiredService<IGsFactSource>()),
            new GsFallbackExecutor(shared),
            new GsFallbackChoiceExecutor(shared),
            new GsApprovalExecutor(shared),
            new GsCorrectionExecutor(shared, new GsCorrectionInterpreter(clients, instructions)),
            new GsRegistrationExecutor(shared, services.GetRequiredService<IReminderStore>(), services.GetRequiredService<ILogger<GsRegistrationExecutor>>()));
    }

    /// <summary>Builds the graph from its executors.</summary>
    internal static Workflow Build(
        GsIntakeExecutor i1,
        GsRowChoiceExecutor h1,
        GsCustomerExecutor d1,
        GsPrerequisitesExecutor d2,
        GsReasoningExecutor r1,
        GsValidationExecutor d3,
        GsFallbackExecutor d4,
        GsFallbackChoiceExecutor h3,
        GsApprovalExecutor h2,
        GsCorrectionExecutor i2,
        GsRegistrationExecutor e1)
    {
        RequestPort rowPort = UserChoicePort.Create(GsNames.RowChoicePort);
        RequestPort fallbackPort = UserChoicePort.Create(GsNames.FallbackPort);
        RequestPort approvalPort = RequestPort.Create<GsApprovalRequest, GsApprovalAnswer>(GsNames.ApprovalPort);

        return new WorkflowBuilder(i1)
            .WithName("GestioneSollecitiWorkflow")
            .AddEdge<GsCandidate>(i1, d1, condition: _ => true)
            .AddEdge<UserChoiceRequest>(i1, rowPort, condition: _ => true)
            .AddEdge<UserChoiceAnswer>(rowPort, h1, condition: _ => true)
            .AddEdge<GsCandidate>(h1, d1, condition: _ => true)
            .AddEdge<GsCollectionState>(d1, d2, condition: _ => true)
            .AddEdge<GsReasonRequest>(d2, r1, condition: _ => true)
            .AddEdge<GsProposalMessage>(r1, d3, condition: _ => true)
            .AddEdge<GsFallbackMessage>(r1, d4, condition: _ => true)
            .AddEdge<GsApprovalRequest>(d3, approvalPort, condition: _ => true)
            .AddEdge<GsReasonRequest>(d3, r1, condition: _ => true)
            .AddEdge<GsFallbackMessage>(d3, d4, condition: _ => true)
            .AddEdge<UserChoiceRequest>(d4, fallbackPort, condition: _ => true)
            .AddEdge<UserChoiceAnswer>(fallbackPort, h3, condition: _ => true)
            .AddEdge<GsReasonRequest>(h3, r1, condition: _ => true)
            .AddEdge<GsProposalMessage>(h3, d3, condition: _ => true)
            .AddEdge<GsApprovalAnswer>(approvalPort, h2, condition: _ => true)
            .AddEdge<GsEffectRequest>(h2, e1, condition: _ => true)
            .AddEdge<GsProposalMessage>(h2, d3, condition: _ => true)
            .AddEdge<GsCorrectionRequest>(h2, i2, condition: _ => true)
            .AddEdge<GsApprovalRequest>(h2, approvalPort, condition: _ => true)
            .AddEdge<GsProposalMessage>(i2, d3, condition: _ => true)
            .AddEdge<GsApprovalRequest>(i2, approvalPort, condition: _ => true)
            .WithOutputFrom(i1, h1, d1, d2, d3, d4, h3, h2, i2, e1)
            .Build();
    }
}
