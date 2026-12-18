using AI.Framework.Agents.Workflows.Interaction;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.DependencyInjection;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>Builds the graph of the card (§3): one executor per node, a port per H with a reader of its answer, the edges with the outcomes of the nodes.</summary>
/// <remarks>
/// <code>
/// I1 ─Ready→ D1 ─Found→ D2 ─Ok→ R1 ─Verified/Unverified→ D3 ─Valid→ [H2] → reader H2 ─Approve→ E1
///  └ChooseRow→ [H1] → reader H1 ─Selected→ D1      R1 ─LimitReached/NoOutput→ D4 ─Possible→ [H3] → reader H3 ─Retry→ R1 | ─Proceed→ D3
///                                                   D3 ─Invalid→ R1 (one round) | D4        reader H2 ─ChangeChannel→ D3 | ─Text→ I2 ─ChangeChannel→ D3 | Reopen → [H2]
/// </code>
/// Executor ids, port ids and the types they carry are saved in the checkpoints: <see cref="GestioneSollecitiModule.WorkflowVersion"/> changes with every change of them.
/// </remarks>
internal static class SollecitiWorkflow
{
    /// <summary>Port of H1 «Scelta della riga».</summary>
    public const string RowChoicePortId = "solleciti-h1-row-choice";

    /// <summary>Port of H3 «Come andare avanti».</summary>
    public const string FallbackChoicePortId = "solleciti-h3-fallback-choice";

    /// <summary>Port of H2 «Conferma della proposta».</summary>
    public const string ApprovalPortId = "solleciti-h2-approval";

    /// <summary>The factory registered in the engine: the graph with the services of the request.</summary>
    /// <param name="services">Services of the request.</param>
    public static Workflow Build(IServiceProvider services) => Build(services.GetRequiredService<SollecitiNodeServices>());

    /// <summary>Builds the graph.</summary>
    /// <param name="nodes">Services of the nodes.</param>
    public static Workflow Build(SollecitiNodeServices nodes)
    {
        ArgumentNullException.ThrowIfNull(nodes);

        IntakeExecutor i1 = new(nodes);
        RowChoiceReader h1 = new(nodes);
        CustomerLookupExecutor d1 = new(nodes);
        PrerequisitesExecutor d2 = new(nodes);
        ProposalReasoningExecutor r1 = new(nodes);
        ProposalValidationExecutor d3 = new(nodes);
        FallbackExecutor d4 = new(nodes);
        FallbackChoiceReader h3 = new(nodes);
        ApprovalReader h2 = new(nodes);
        CorrectionExecutor i2 = new(nodes);
        RegistrationExecutor e1 = new(nodes);
        RequestPort rowPort = UserChoicePort.Create(RowChoicePortId);
        RequestPort fallbackPort = UserChoicePort.Create(FallbackChoicePortId);
        RequestPort approvalPort = RequestPort.Create<ApprovalRequest, ApprovalAnswer>(ApprovalPortId);

        return new WorkflowBuilder(i1)
            .WithName("GestioneSollecitiWorkflow")
            .AddEdge<Candidate>(i1, d1, condition: m => m is not null)
            .AddEdge<UserChoiceRequest>(i1, rowPort, condition: m => m is not null)
            .AddEdge<UserChoiceAnswer>(rowPort, h1, condition: m => m is not null)
            .AddEdge<Candidate>(h1, d1, condition: m => m is not null)
            .AddEdge<CustomerFound>(d1, d2, condition: m => m is not null)
            .AddEdge<ReasonRequest>(d2, r1, condition: m => m is not null)
            .AddEdge<ProposalMessage>(r1, d3, condition: m => m is not null)
            .AddEdge<FallbackRequest>(r1, d4, condition: m => m is not null)
            .AddEdge<ApprovalRequest>(d3, approvalPort, condition: m => m is not null)
            .AddEdge<ReasonRequest>(d3, r1, condition: m => m is not null)
            .AddEdge<FallbackRequest>(d3, d4, condition: m => m is not null)
            .AddEdge<UserChoiceRequest>(d4, fallbackPort, condition: m => m is not null)
            .AddEdge<UserChoiceAnswer>(fallbackPort, h3, condition: m => m is not null)
            .AddEdge<ReasonRequest>(h3, r1, condition: m => m is not null)
            .AddEdge<ProposalMessage>(h3, d3, condition: m => m is not null)
            .AddEdge<ApprovalAnswer>(approvalPort, h2, condition: m => m is not null)
            .AddEdge<EffectRequest>(h2, e1, condition: m => m is not null)
            .AddEdge<ProposalMessage>(h2, d3, condition: m => m is not null)
            .AddEdge<CorrectionRequest>(h2, i2, condition: m => m is not null)
            .AddEdge<ApprovalRequest>(h2, approvalPort, condition: m => m is not null)
            .AddEdge<ProposalMessage>(i2, d3, condition: m => m is not null)
            .AddEdge<ApprovalRequest>(i2, approvalPort, condition: m => m is not null)
            .WithOutputFrom(i1, h1, d1, d2, d3, d4, h3, h2, i2, e1)
            .Build();
    }
}
