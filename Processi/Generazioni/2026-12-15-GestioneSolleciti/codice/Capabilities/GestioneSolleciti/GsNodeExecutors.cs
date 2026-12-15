using System.Text;
using AI.Framework.Agents.Core.Instructions;
using AI.Framework.Agents.Workflows.Confirmation;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Logging;
using NetaCreditAgent.Configuration;
using NetaCreditAgent.Domain.Credit;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Reasoning;
using NetaCreditAgent.Reasoning.Node;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>R1 · Proposta di sollecito (card §3.2, §7). Outcomes: Verified / Unverified → D3, LimitReached / NoOutput → D4.</summary>
/// <remarks>
/// Tipo: ragionamento limitato (R) con i tre strumenti di lettura della fonte, il piano e gli appunti della piattaforma, e il verificatore. L'obiettivo lo compone il codice (codice cliente, canale
/// preferito, rilievi della validazione precedente), mai dal testo dell'operatore. Variante <c>narrow</c> dopo «Riprova»: metà dei passi e dei token, nessun giro di verifica.
/// </remarks>
internal sealed class GsReasoningExecutor(
    GsNodeServices services,
    IReasoningNodeRunner runner,
    IInstructionStore instructions,
    CreditDemoData data,
    ReasoningLoopOptions limits) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-r1-reasoning";

    /// <summary>Step name of the consumption of the reasoning agent.</summary>
    public const string ConsumptionStep = "GestioneSolleciti.R1";

    /// <summary>Step name of the consumption of the verifier agent.</summary>
    public const string VerifierConsumptionStep = "GestioneSolleciti.R1.Verifier";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<GsProposalMessage>()
            .SendsMessage<GsFallbackMessage>()
            .ConfigureRoutes(routes => routes.AddHandler<GsReasonRequest>(RunAsync));

    private async ValueTask RunAsync(GsReasonRequest request, IWorkflowContext context, CancellationToken cancellationToken)
    {
        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        string code = casefile.CustomerCode ?? throw new InvalidOperationException("The reasoning node runs only after D2 wrote the customer.");
        bool narrow = request.Narrow || casefile.Narrow;

        ReasoningNodeSpec<GsProposal> spec = new(
            GsNames.ReasoningNodeId,
            NetaCreditAgentIds.Reasoner,
            NetaCreditAgentIds.Verifier,
            GsNames.DomainInstructions,
            GsProposalContract.OutputContract,
            instructions.Load(GsNames.CriteriaInstructions),
            narrow ? Narrow(limits) : limits,
            () => new CreditReadTools(data).Functions(),
            json => GsProposalContract.Parse(json, code));
        ReasoningNodeResult<GsProposal> result = await runner.RunAsync(spec, new ReasoningNodeRequest(Goal(code, casefile.Channel, narrow, request.Findings), Services.RunId, Services.ConversationKey), cancellationToken).ConfigureAwait(false);

        Services.Ledger.Add(ConsumptionStep, NetaCreditAgentIds.Reasoner, result.ReasonerUsage);
        Services.Ledger.Add(VerifierConsumptionStep, NetaCreditAgentIds.Verifier, result.VerifierUsage);
        Services.Run.AddTokens(result.TokensUsed);

        GsNodeOutcome outcome = OutcomeOf(result);
        Services.Steps.Add(new StepEntry(
            StepKind.Reasoning,
            "Proposta di sollecito",
            Describe(outcome),
            outcome is GsNodeOutcome.Verified or GsNodeOutcome.Unverified,
            result.ElapsedMs,
            result.ReasonerUsage.InputTokens + result.VerifierUsage.InputTokens,
            result.ReasonerUsage.OutputTokens + result.VerifierUsage.OutputTokens,
            StepsReport.ReasoningDetails(result.Plan, result.Trace)));

        switch (outcome)
        {
            case GsNodeOutcome.Verified or GsNodeOutcome.Unverified:
                await context.SendMessageAsync(new GsProposalMessage(result.Output!, Partial: outcome == GsNodeOutcome.Unverified), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;

            case GsNodeOutcome.LimitReached:
                await GsCasefileStore.WriteAsync(context, casefile with { Proposal = result.Output, Partial = true }, cancellationToken).ConfigureAwait(false);
                await context.SendMessageAsync(new GsFallbackMessage("limit"), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;

            default:
                await GsCasefileStore.WriteAsync(context, casefile with { Proposal = null }, cancellationToken).ConfigureAwait(false);
                await context.SendMessageAsync(new GsFallbackMessage("no-output"), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
        }
    }

    /// <summary>The outcome of the node for the graph (card: <c>R1.outcome_mapping</c>).</summary>
    /// <param name="result">Result of the node.</param>
    internal static GsNodeOutcome OutcomeOf(ReasoningNodeResult<GsProposal> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Output is null || result.Outcome == NodeOutcome.NoOutput)
        {
            return GsNodeOutcome.NoOutput;
        }

        if (result.Stop != StopReason.None)
        {
            return GsNodeOutcome.LimitReached;
        }

        return result.Outcome == NodeOutcome.Verified ? GsNodeOutcome.Verified : GsNodeOutcome.Unverified;
    }

    /// <summary>The goal of the node, composed by the code (card: <c>R1.goal</c>): never the text of the operator.</summary>
    /// <param name="customerCode">Subject code.</param>
    /// <param name="channel">Preferred channel, or <see langword="null"/>.</param>
    /// <param name="narrow">Whether the variant <c>narrow</c> runs.</param>
    /// <param name="findings">Refusal codes of the previous validation.</param>
    internal static string Goal(string customerCode, string? channel, bool narrow, IReadOnlyList<string> findings)
    {
        StringBuilder goal = new($"Propose one action for the overdue customer with code {customerCode}: a reminder through one channel, or no action now. The customer is already chosen and has no active installment plan.");
        if (GsChannels.IsValid(channel))
        {
            goal.Append(System.Globalization.CultureInfo.InvariantCulture, $"\nThe operator would prefer the channel '{channel}': use it only if the history supports it, otherwise say why not.");
        }

        if (narrow)
        {
            goal.Append("\nWork with the essentials only: the history of the customer and, if you really need it, the overdue invoices.");
        }

        if (findings.Count > 0)
        {
            goal.Append(System.Globalization.CultureInfo.InvariantCulture, $"\nYour previous proposal was refused by the checks ({string.Join(", ", findings)}). Fix exactly that: read the figures again from the tools and answer again.");
        }

        return goal.ToString();
    }

    /// <summary>The limits of the variant <c>narrow</c> (card: <c>R1.variants.narrow</c>).</summary>
    /// <param name="limits">Limits of the node.</param>
    internal static ReasoningLoopOptions Narrow(ReasoningLoopOptions limits) => new()
    {
        MaxSteps = Math.Max(2, limits.MaxSteps / 2),
        TokenBudget = Math.Max(1000, limits.TokenBudget / 2),
        MaxVerificationRounds = 0,
        TimeoutSeconds = limits.TimeoutSeconds,
        MaxToolResultChars = limits.MaxToolResultChars,
        MaxQuestionChars = limits.MaxQuestionChars,
        MaxOutputTokensPerStep = limits.MaxOutputTokensPerStep,
        MaxNotesInPrompt = limits.MaxNotesInPrompt,
    };

    private static string Describe(GsNodeOutcome outcome) => outcome switch
    {
        GsNodeOutcome.Verified => "proposta verificata",
        GsNodeOutcome.Unverified => "proposta non del tutto verificata",
        GsNodeOutcome.LimitReached => "limite raggiunto",
        _ => "nessuna proposta valida",
    };
}

/// <summary>Outcomes of R1 (card: <c>R1.outcomes</c>).</summary>
internal enum GsNodeOutcome
{
    /// <summary>Valid, verified, no limit.</summary>
    Verified,

    /// <summary>Valid, not verified, no limit.</summary>
    Unverified,

    /// <summary>Valid, a limit was reached.</summary>
    LimitReached,

    /// <summary>No valid output.</summary>
    NoOutput,
}

/// <summary>
/// H2 · Conferma della proposta, lettore deterministico della risposta (card §3.2, §7, rule B11). Outcomes: Approve → E1 or NoAction, Reject → Cancelled, ChangeChannel → D3, Text → I2,
/// Reopen → H2 with a notice.
/// </summary>
/// <remarks>Tipo: operatore (H), lettore deterministico; solo il pulsante Conferma (il tool di approvazione) conferma; scrive <c>casefile.correctionRounds</c>.</remarks>
internal sealed class GsApprovalExecutor(GsNodeServices services) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-h2-approval-reader";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<GsEffectRequest>()
            .SendsMessage<GsProposalMessage>()
            .SendsMessage<GsCorrectionRequest>()
            .SendsMessage<GsApprovalRequest>()
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<GsApprovalAnswer>(RunAsync));

    private async ValueTask RunAsync(GsApprovalAnswer answer, IWorkflowContext context, CancellationToken cancellationToken)
    {
        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        GsProposal proposal = casefile.Proposal ?? throw new InvalidOperationException("H2 waits only on a proposal.");
        bool exhausted = casefile.CorrectionRounds >= Services.Options.MaxCorrectionRounds;

        switch (answer.Action)
        {
            case GsApprovalActions.Approve when !string.Equals(answer.ProposalVersion, casefile.Version, StringComparison.Ordinal):
                await ReopenAsync(context, casefile, GsNotices.StaleVersion, cancellationToken).ConfigureAwait(false);
                return;

            case GsApprovalActions.Approve when proposal.IsReminder:
                Step(StepKind.Human, "Conferma della proposta", $"confermata ({casefile.Version})");
                await context.SendMessageAsync(new GsEffectRequest(casefile.Version), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;

            case GsApprovalActions.Approve:
                Step(StepKind.Human, "Conferma della proposta", "confermata: nessuna azione");
                await FinishAsync(context, Final(GsOutcome.NoAction, GsTexts.NoAction(proposal.CustomerCode, proposal.Reasons)), cancellationToken).ConfigureAwait(false);
                return;

            case GsApprovalActions.Reject:
                Step(StepKind.Human, "Conferma della proposta", "annullata dall'operatore");
                await FinishAsync(context, Cancelled(), cancellationToken).ConfigureAwait(false);
                return;

            case GsApprovalActions.ChangeChannel when !proposal.IsReminder || !GsChannels.IsValid(answer.Channel) || string.Equals(answer.Channel, proposal.Channel, StringComparison.Ordinal):
                await ReopenAsync(context, casefile, GsNotices.NothingToChange, cancellationToken).ConfigureAwait(false);
                return;

            case GsApprovalActions.ChangeChannel when exhausted:
                await ReopenAsync(context, casefile, GsNotices.CorrectionsExhausted, cancellationToken).ConfigureAwait(false);
                return;

            case GsApprovalActions.ChangeChannel:
                await GsCasefileStore.WriteAsync(context, casefile with { CorrectionRounds = casefile.CorrectionRounds + 1 }, cancellationToken).ConfigureAwait(false);
                Step(StepKind.Human, "Conferma della proposta", "cambio di canale");
                await context.SendMessageAsync(new GsProposalMessage(proposal with { Channel = answer.Channel }, casefile.Partial), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;

            case GsApprovalActions.Text when exhausted:
                await ReopenAsync(context, casefile, GsNotices.CorrectionsExhausted, cancellationToken).ConfigureAwait(false);
                return;

            default:
                Step(StepKind.Human, "Conferma della proposta", "correzione scritta");
                await context.SendMessageAsync(new GsCorrectionRequest(Cut(answer.Text ?? string.Empty)), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
        }
    }

    /// <summary>Shows the same proposal again, same version, with a notice (card: H2 → H2 Reopen and I2 → H2).</summary>
    /// <param name="context">Workflow context.</param>
    /// <param name="casefile">The casefile.</param>
    /// <param name="notice">The notice.</param>
    /// <param name="steps">Steps of the request.</param>
    /// <param name="options">Limits of the workflow.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    internal static ValueTask ReopenAsync(IWorkflowContext context, GsCasefile casefile, string notice, StepLog steps, GsWorkflowOptions options, CancellationToken cancellationToken)
    {
        steps.Add(StepKind.Human, "Conferma della proposta", "proposta ripresentata: " + notice);
        return context.SendMessageAsync(
            new GsApprovalRequest(casefile.Version, casefile.Proposal!, casefile.Partial, casefile.CorrectionRounds >= options.MaxCorrectionRounds, notice),
            cancellationToken: cancellationToken);
    }

    private ValueTask ReopenAsync(IWorkflowContext context, GsCasefile casefile, string notice, CancellationToken cancellationToken) =>
        ReopenAsync(context, casefile, notice, Services.Steps, Services.Options, cancellationToken);

    private static string Cut(string text) => text.Length <= GsApprovalAnswer.MaxTextLength ? text : text[..GsApprovalAnswer.MaxTextLength];
}

/// <summary>I2 · Interpretazione della correzione (card §3.2, §7, rules B10 and B11). Outcomes: ChangeChannel → D3, Cancel → Cancelled, Reopen → H2 with a notice.</summary>
/// <remarks>Tipo: interpretazione (I); un canale nuovo scritto consuma una correzione, gli avvisi no.</remarks>
internal sealed class GsCorrectionExecutor(GsNodeServices services, GsCorrectionInterpreter interpreter) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-i2-correction";

    /// <summary>Step name of the consumption.</summary>
    public const string ConsumptionStep = "GestioneSolleciti.I2";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<GsProposalMessage>()
            .SendsMessage<GsApprovalRequest>()
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<GsCorrectionRequest>(RunAsync));

    private async ValueTask RunAsync(GsCorrectionRequest request, IWorkflowContext context, CancellationToken cancellationToken)
    {
        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        GsProposal proposal = casefile.Proposal ?? throw new InvalidOperationException("I2 runs only on a proposal.");
        GsCorrectionResult result = await interpreter.InterpretAsync(request.Text, proposal.Channel, cancellationToken).ConfigureAwait(false);
        Services.Spend(ConsumptionStep, GsNames.CorrectionAgent, result.Usage);
        Services.Steps.Add(new StepEntry(StepKind.Interpretation, "Interpretazione della correzione", result.Intent, InputTokens: result.Usage.InputTokens, OutputTokens: result.Usage.OutputTokens));

        switch (result.Intent)
        {
            case GsCorrectionIntents.ChangeChannel when proposal.IsReminder && !string.Equals(result.Channel, proposal.Channel, StringComparison.Ordinal):
                await GsCasefileStore.WriteAsync(context, casefile with { CorrectionRounds = casefile.CorrectionRounds + 1 }, cancellationToken).ConfigureAwait(false);
                await context.SendMessageAsync(new GsProposalMessage(proposal with { Channel = result.Channel }, casefile.Partial), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;

            case GsCorrectionIntents.ChangeChannel:
                await GsApprovalExecutor.ReopenAsync(context, casefile, GsNotices.NothingToChange, Services.Steps, Services.Options, cancellationToken).ConfigureAwait(false);
                return;

            case GsCorrectionIntents.UnsupportedChannel:
                await GsApprovalExecutor.ReopenAsync(context, casefile, GsNotices.ChannelNotAvailable, Services.Steps, Services.Options, cancellationToken).ConfigureAwait(false);
                return;

            case GsCorrectionIntents.Cancel:
                await FinishAsync(context, Cancelled(), cancellationToken).ConfigureAwait(false);
                return;

            case GsCorrectionIntents.Affirm:
                await GsApprovalExecutor.ReopenAsync(context, casefile, GsNotices.TextDoesNotConfirm, Services.Steps, Services.Options, cancellationToken).ConfigureAwait(false);
                return;

            default:
                await GsApprovalExecutor.ReopenAsync(context, casefile, GsNotices.NotUnderstood, Services.Steps, Services.Options, cancellationToken).ConfigureAwait(false);
                return;
        }
    }
}

/// <summary>
/// E1 · Registrazione del sollecito (card §3.2, §7, rules B2 and B5): the only write. Key of idempotency run + version, effect started on the run before the call, fingerprint checked again by
/// the source, outcome saved on the run also when the turn is cancelled. Outcomes: Saved, Conflict, Rejected, Unknown, AlreadyAttempted.
/// </summary>
/// <remarks>Tipo: effetto (E). Audit: run, versione, codice dell'esito; mai dati del cliente.</remarks>
internal sealed partial class GsRegistrationExecutor(GsNodeServices services, IReminderStore store, ILogger<GsRegistrationExecutor> logger) : GsExecutor(ExecutorId, services)
{
    private readonly ILogger _logger = logger;

    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-e1-registration";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<GsEffectRequest>(RunAsync));

    private async ValueTask RunAsync(GsEffectRequest request, IWorkflowContext context, CancellationToken cancellationToken)
    {
        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        GsProposal proposal = casefile.Proposal ?? throw new InvalidOperationException("E1 runs only on an approved proposal.");
        string key = ConfirmationGate.IdempotencyKey(Services.RunId, request.ProposalVersion);

        if (!await Services.Run.TryBeginEffectAsync(key, cancellationToken).ConfigureAwait(false))
        {
            LogAudit(Services.RunId, request.ProposalVersion, "already-attempted");
            Step(StepKind.Effect, "Registrazione del sollecito", "registrazione già tentata", succeeded: false);
            await FinishAsync(context, Final(GsOutcome.AlreadyAttempted, GsTexts.AlreadyAttempted, GsErrorCodes.EffectAlreadyAttempted), cancellationToken).ConfigureAwait(false);
            return;
        }

        ReminderWriteOutcome outcome;
        try
        {
            outcome = await store.RegisterAsync(
                new ReminderRegistration(Services.TenantId, Guid.Parse(Services.Run.Current!.Owner.UserId), proposal.CustomerCode, proposal.Channel!, key, casefile.Fingerprint ?? string.Empty),
                cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            outcome = new ReminderWriteOutcome(ReminderWriteStatus.Unknown, null, ReminderRefusals.Timeout);
        }

        string code = outcome.Status switch
        {
            ReminderWriteStatus.Saved => "saved",
            ReminderWriteStatus.Conflict => "conflict",
            ReminderWriteStatus.Rejected => "rejected",
            _ => "unknown",
        };

        // The outcome is saved on the run even when the turn is cancelled: the effect is never repeated.
        await Services.Run.CompleteEffectAsync(code, CancellationToken.None).ConfigureAwait(false);
        LogAudit(Services.RunId, request.ProposalVersion, code);

        GsResult result = outcome.Status switch
        {
            ReminderWriteStatus.Saved => new GsResult(GsOutcome.Registered, GsTexts.Registered(proposal.CustomerCode, proposal.Channel, outcome.ReminderId), null, outcome.ReminderId),
            ReminderWriteStatus.Conflict => Final(GsOutcome.Conflict, GsTexts.Conflict, GsErrorCodes.StateChanged),
            ReminderWriteStatus.Rejected => Final(GsOutcome.Rejected, GsTexts.Rejected(outcome.Code), GsErrorCodes.RegistrationRejected),
            _ => Final(GsOutcome.OutcomeUnknown, GsTexts.OutcomeUnknown, GsErrorCodes.RegistrationOutcomeUnknown),
        };
        Step(StepKind.Effect, "Registrazione del sollecito", code, outcome.Status == ReminderWriteStatus.Saved);
        await FinishAsync(context, result, cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "gestione-solleciti.registration RunId {RunId} ProposalVersion {ProposalVersion} Outcome {Outcome}")]
    private partial void LogAudit(string runId, string proposalVersion, string outcome);
}
