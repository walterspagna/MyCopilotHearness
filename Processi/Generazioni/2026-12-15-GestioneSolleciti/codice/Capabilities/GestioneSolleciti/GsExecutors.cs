using AI.Framework.Agents.Core.Interaction;
using AI.Framework.Agents.Workflows.Interaction;
using AI.Framework.Mcp.Contracts.Workflows;
using Microsoft.Agents.AI.Workflows;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Services;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>I1 · Interpretazione della richiesta (card §3.2, §7). Outcomes: Ready → D1, ChooseRow → H1, NeedsInput, OutOfScope, Unclear → end.</summary>
/// <remarks>Tipo: interpretazione (I), un giro di modello verificato dal codice; scrive <c>casefile.channel</c> e <c>casefile.choiceRows</c>.</remarks>
internal sealed class GsIntakeExecutor(GsNodeServices services, GsIntakeInterpreter interpreter, CapabilityDescriptor descriptor) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-i1-intake";

    /// <summary>Step name of the consumption.</summary>
    public const string ConsumptionStep = "GestioneSolleciti.I1";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<GsCandidate>()
            .SendsMessage<UserChoiceRequest>()
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<GsTurnMessage>(RunAsync));

    private async ValueTask RunAsync(GsTurnMessage message, IWorkflowContext context, CancellationToken cancellationToken)
    {
        HistoryTable? table = HistoryTableReader.ReadLatest([.. message.History.Select(h => new Microsoft.Extensions.AI.ChatMessage(new Microsoft.Extensions.AI.ChatRole(h.Role), h.Text))]);
        GsIntakeResult result = await interpreter.InterpretAsync(message.Text, table, cancellationToken).ConfigureAwait(false);
        Services.Spend(ConsumptionStep, GsNames.IntakeAgent, result.Usage);
        GsIntakeDecision decision = result.Decision;
        Services.Steps.Add(new StepEntry(StepKind.Interpretation, "Interpretazione della richiesta", Describe(decision), decision.Kind is GsIntakeKind.Ready or GsIntakeKind.ChooseRow, InputTokens: result.Usage.InputTokens, OutputTokens: result.Usage.OutputTokens));

        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        switch (decision.Kind)
        {
            case GsIntakeKind.Ready:
                await GsCasefileStore.WriteAsync(context, casefile with { Channel = decision.Channel }, cancellationToken).ConfigureAwait(false);
                await context.SendMessageAsync(new GsCandidate(decision.CustomerCode!, decision.Channel), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;

            case GsIntakeKind.ChooseRow:
                IReadOnlyList<GsChoiceRow> rows = decision.ChoiceRows ?? [];
                await GsCasefileStore.WriteAsync(context, casefile with { Channel = decision.Channel, ChoiceRows = rows }, cancellationToken).ConfigureAwait(false);
                await context.SendMessageAsync(RowQuestion(rows), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;

            case GsIntakeKind.NeedsInput:
                await FinishAsync(context, Final(GsOutcome.NeedsInput, GsTexts.NeedsInput(decision.MissingReason ?? GsIntakeDecision.NoTable), GsErrorCodes.NeedsInput), cancellationToken).ConfigureAwait(false);
                return;

            case GsIntakeKind.OutOfScope:
                await FinishAsync(context, Final(GsOutcome.OutOfScope, DispatchTexts.OutOfScope([descriptor], analytics: false), GsErrorCodes.OutOfScope), cancellationToken).ConfigureAwait(false);
                return;

            default:
                await FinishAsync(context, Final(GsOutcome.Unclear, GsTexts.Unclear, GsErrorCodes.RequestUnclear), cancellationToken).ConfigureAwait(false);
                return;
        }
    }

    /// <summary>The question of H1: the rows with a valid code, label the code, description the row (card: <c>H1.shows</c>).</summary>
    /// <param name="rows">Rows offered.</param>
    internal static UserChoiceRequest RowQuestion(IReadOnlyList<GsChoiceRow> rows) => new()
    {
        Question = GsTexts.ChooseRowQuestion,
        Options = [.. rows.Select(r => new NetaPendingOption { Id = r.Id, Label = r.Code, Description = $"Riga {r.Row}" })],
        AcceptsText = true,
        UseClassifier = false,
    };

    private static string Describe(GsIntakeDecision decision) => decision.Kind switch
    {
        GsIntakeKind.Ready => decision.Source == GsIntakeDecision.FromTable ? "cliente letto dalla tabella" : "cliente indicato nel messaggio",
        GsIntakeKind.ChooseRow => "più clienti nella tabella: serve una scelta",
        GsIntakeKind.NeedsInput => "manca il codice soggetto",
        GsIntakeKind.OutOfScope => "la richiesta non è un sollecito",
        _ => "richiesta non compresa",
    };
}

/// <summary>H1 · Scelta della riga, lettore deterministico della risposta (card §3.2, §7). Outcomes: Selected → D1, Invalid → ChoiceNotValid.</summary>
/// <remarks>Tipo: operatore (H), lettore deterministico; svuota <c>casefile.choiceRows</c>.</remarks>
internal sealed class GsRowChoiceExecutor(GsNodeServices services) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-h1-row-choice-reader";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<GsCandidate>()
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<UserChoiceAnswer>(RunAsync));

    private async ValueTask RunAsync(UserChoiceAnswer answer, IWorkflowContext context, CancellationToken cancellationToken)
    {
        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        GsChoiceRow? row = answer.Resolution is { Outcome: UserChoiceOutcome.Selected, OptionIds.Count: 1 }
            ? casefile.ChoiceRows.FirstOrDefault(r => string.Equals(r.Id, answer.Resolution.OptionIds[0], StringComparison.Ordinal))
            : null;
        await GsCasefileStore.WriteAsync(context, casefile with { ChoiceRows = [] }, cancellationToken).ConfigureAwait(false);
        if (row is null)
        {
            Step(StepKind.Human, "Scelta della riga", "risposta non tra le opzioni", succeeded: false);
            await FinishAsync(context, ChoiceNotValid(), cancellationToken).ConfigureAwait(false);
            return;
        }

        Step(StepKind.Human, "Scelta della riga", "riga scelta dall'operatore");
        await context.SendMessageAsync(new GsCandidate(row.Code, casefile.Channel), cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>D1 · Ricerca del cliente (card §3.2, §7). Outcomes: Found → D2, NotFound → CustomerNotFound.</summary>
/// <remarks>Tipo: deterministico; legge <c>reminder_store.get_state</c> con il tenant del proprietario del run.</remarks>
internal sealed class GsCustomerExecutor(GsNodeServices services, IReminderStore store) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-d1-customer";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<GsCollectionState>()
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<GsCandidate>(RunAsync));

    private async ValueTask RunAsync(GsCandidate candidate, IWorkflowContext context, CancellationToken cancellationToken)
    {
        CollectionState? state = await store.GetStateAsync(Services.TenantId, candidate.CustomerCode, cancellationToken).ConfigureAwait(false);
        if (state is null)
        {
            Step(StepKind.Deterministic, "Ricerca del cliente", "cliente non trovato nella fonte", succeeded: false);
            await FinishAsync(context, Final(GsOutcome.CustomerNotFound, GsTexts.CustomerNotFound(candidate.CustomerCode), GsErrorCodes.CustomerNotFound), cancellationToken).ConfigureAwait(false);
            return;
        }

        Step(StepKind.Deterministic, "Ricerca del cliente", "cliente trovato");
        await context.SendMessageAsync(
            new GsCollectionState(state.CustomerCode, state.HasActivePlan, state.OpenPromises, state.Blocked, state.RemindersSent, state.OverdueAmount, state.Fingerprint, candidate.Channel),
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>D2 · Prerequisiti (card §3.2, §7, rule B3). Outcomes: Ok → R1, ActivePlan → NotRemindable.</summary>
/// <remarks>Tipo: deterministico; scrive <c>casefile.customerCode</c>, <c>casefile.channel</c> e <c>casefile.fingerprint</c>.</remarks>
internal sealed class GsPrerequisitesExecutor(GsNodeServices services) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-d2-prerequisites";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<GsReasonRequest>()
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<GsCollectionState>(RunAsync));

    private async ValueTask RunAsync(GsCollectionState state, IWorkflowContext context, CancellationToken cancellationToken)
    {
        // B3: a customer with an active installment plan is not solicited and the node does not reason.
        if (state.HasActivePlan)
        {
            Step(StepKind.Deterministic, "Prerequisiti", "piano di rateizzazione attivo", succeeded: false);
            await FinishAsync(context, Final(GsOutcome.NotRemindable, GsTexts.NotRemindable(state.CustomerCode), GsErrorCodes.ActivePlan), cancellationToken).ConfigureAwait(false);
            return;
        }

        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        await GsCasefileStore.WriteAsync(context, casefile with { CustomerCode = state.CustomerCode, Channel = state.Channel, Fingerprint = state.Fingerprint }, cancellationToken).ConfigureAwait(false);
        Step(StepKind.Deterministic, "Prerequisiti", "nessun piano attivo");
        await context.SendMessageAsync(new GsReasonRequest([], Narrow: false), cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>D3 · Validazione della proposta (card §3.2, §7, rules B1 and B4). Outcomes: Valid → H2, Invalid → R1 (one round) or D4, NotFound → CustomerNotFound.</summary>
/// <remarks>Tipo: deterministico; ricalcola le cifre da <c>fact_source.get_figures</c>; scrive proposta, versione, <c>partial</c> e <c>validationRounds</c>.</remarks>
internal sealed class GsValidationExecutor(GsNodeServices services, IGsFactSource figures) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-d3-validation";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<GsApprovalRequest>()
            .SendsMessage<GsReasonRequest>()
            .SendsMessage<GsFallbackMessage>()
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<GsProposalMessage>(RunAsync));

    private async ValueTask RunAsync(GsProposalMessage message, IWorkflowContext context, CancellationToken cancellationToken)
    {
        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        string code = casefile.CustomerCode ?? message.Proposal.CustomerCode;
        GsFigures? source = await figures.GetFiguresAsync(Services.TenantId, code, cancellationToken).ConfigureAwait(false);
        if (source is null)
        {
            Step(StepKind.Deterministic, "Validazione della proposta", "cliente non più presente nella fonte", succeeded: false);
            await FinishAsync(context, Final(GsOutcome.CustomerNotFound, GsTexts.CustomerNotFound(code), GsErrorCodes.CustomerNotFound), cancellationToken).ConfigureAwait(false);
            return;
        }

        GsValidation validation = GsProposalRules.Validate(message.Proposal, source);
        if (validation.IsValid)
        {
            GsCasefile shown = casefile with { Proposal = validation.Proposal, Partial = message.Partial, ProposalNumber = casefile.ProposalNumber + 1 };
            await GsCasefileStore.WriteAsync(context, shown, cancellationToken).ConfigureAwait(false);
            Step(StepKind.Deterministic, "Validazione della proposta", $"proposta valida ({shown.Version})");
            await context.SendMessageAsync(
                new GsApprovalRequest(shown.Version, validation.Proposal!, message.Partial, shown.CorrectionRounds >= Services.Options.MaxCorrectionRounds, null),
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        Step(StepKind.Deterministic, "Validazione della proposta", "proposta rifiutata: " + string.Join(", ", validation.Findings), succeeded: false);
        if (casefile.ValidationRounds < Services.Options.MaxValidationRounds)
        {
            await GsCasefileStore.WriteAsync(context, casefile with { ValidationRounds = casefile.ValidationRounds + 1 }, cancellationToken).ConfigureAwait(false);
            await context.SendMessageAsync(new GsReasonRequest(validation.Findings, casefile.Narrow), cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        // A proposal refused by the validation is never offered as «Usa ciò che ho».
        await GsCasefileStore.WriteAsync(context, casefile with { Proposal = null }, cancellationToken).ConfigureAwait(false);
        await context.SendMessageAsync(new GsFallbackMessage("validation"), cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>D4 · Ripiego possibile? (card §3.2, §7). Outcomes: Possible → H3, NotPossible → NoProposal.</summary>
/// <remarks>Tipo: deterministico; legge <c>casefile.proposal</c> e <c>casefile.retryRounds</c>.</remarks>
internal sealed class GsFallbackExecutor(GsNodeServices services) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-d4-fallback";

    /// <summary>Option «Riprova con meno lavoro».</summary>
    public const string Retry = "retry";

    /// <summary>Option «Usa ciò che ho (non verificato)».</summary>
    public const string Proceed = "proceed";

    /// <summary>Option «Annulla».</summary>
    public const string Cancel = "cancel";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<UserChoiceRequest>()
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<GsFallbackMessage>(RunAsync));

    private async ValueTask RunAsync(GsFallbackMessage message, IWorkflowContext context, CancellationToken cancellationToken)
    {
        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        bool canRetry = casefile.RetryRounds < Services.Options.MaxRetryRounds;
        bool canProceed = casefile.Proposal is not null;
        if (!canRetry && !canProceed)
        {
            Step(StepKind.Deterministic, "Ripiego possibile?", "nessun modo per andare avanti", succeeded: false);
            await FinishAsync(context, Final(GsOutcome.NoProposal, GsTexts.NoProposal, GsErrorCodes.NoProposal), cancellationToken).ConfigureAwait(false);
            return;
        }

        Step(StepKind.Deterministic, "Ripiego possibile?", "l'operatore sceglie come andare avanti");
        await context.SendMessageAsync(Question(canRetry, canProceed), cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The question of H3 with the options its conditions admit (card: <c>H3.options</c>).</summary>
    /// <param name="canRetry">Whether «Riprova» is offered.</param>
    /// <param name="canProceed">Whether «Usa ciò che ho» is offered.</param>
    internal static UserChoiceRequest Question(bool canRetry, bool canProceed)
    {
        List<NetaPendingOption> options = [];
        if (canRetry)
        {
            options.Add(new NetaPendingOption { Id = Retry, Label = GsTexts.RetryLabel });
        }

        if (canProceed)
        {
            options.Add(new NetaPendingOption { Id = Proceed, Label = GsTexts.ProceedLabel });
        }

        options.Add(new NetaPendingOption { Id = Cancel, Label = GsTexts.CancelLabel });
        return new UserChoiceRequest { Question = GsTexts.FallbackQuestion, Options = options, AcceptsText = true, UseClassifier = false };
    }
}

/// <summary>H3 · Come andare avanti, lettore deterministico della risposta (card §3.2, §7). Outcomes: Retry → R1 narrow, Proceed → D3, Cancel → Cancelled, Invalid → ChoiceNotValid.</summary>
/// <remarks>Tipo: operatore (H), lettore deterministico; scrive <c>casefile.retryRounds</c>.</remarks>
internal sealed class GsFallbackChoiceExecutor(GsNodeServices services) : GsExecutor(ExecutorId, services)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "gs-h3-fallback-reader";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<GsReasonRequest>()
            .SendsMessage<GsProposalMessage>()
            .YieldsOutput<GsResult>()
            .ConfigureRoutes(routes => routes.AddHandler<UserChoiceAnswer>(RunAsync));

    private async ValueTask RunAsync(UserChoiceAnswer answer, IWorkflowContext context, CancellationToken cancellationToken)
    {
        GsCasefile casefile = await GsCasefileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        string? chosen = answer.Resolution is { Outcome: UserChoiceOutcome.Selected, OptionIds.Count: 1 } ? answer.Resolution.OptionIds[0] : null;

        if (chosen == GsFallbackExecutor.Retry && casefile.RetryRounds < Services.Options.MaxRetryRounds)
        {
            await GsCasefileStore.WriteAsync(context, casefile with { RetryRounds = casefile.RetryRounds + 1, Narrow = true }, cancellationToken).ConfigureAwait(false);
            Step(StepKind.Human, "Come andare avanti", "riprova con meno lavoro");
            await context.SendMessageAsync(new GsReasonRequest([], Narrow: true), cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        if (chosen == GsFallbackExecutor.Proceed && casefile.Proposal is { } proposal)
        {
            await GsCasefileStore.WriteAsync(context, casefile with { Partial = true }, cancellationToken).ConfigureAwait(false);
            Step(StepKind.Human, "Come andare avanti", "usa la proposta non verificata");
            await context.SendMessageAsync(new GsProposalMessage(proposal, Partial: true), cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        if (chosen == GsFallbackExecutor.Cancel)
        {
            Step(StepKind.Human, "Come andare avanti", "annullato dall'operatore");
            await FinishAsync(context, Cancelled(), cancellationToken).ConfigureAwait(false);
            return;
        }

        Step(StepKind.Human, "Come andare avanti", "risposta non tra le opzioni", succeeded: false);
        await FinishAsync(context, ChoiceNotValid(), cancellationToken).ConfigureAwait(false);
    }
}
