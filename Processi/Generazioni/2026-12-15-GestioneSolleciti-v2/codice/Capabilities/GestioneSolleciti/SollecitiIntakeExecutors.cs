using AI.Framework.Agents.Workflows.Interaction;
using AI.Framework.Mcp.Contracts.Workflows;
using Microsoft.Agents.AI.Workflows;
using NetaCreditAgent.Configuration;
using NetaCreditAgent.Services;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>Reads and writes the casefile of the run, in a named scope of the workflow state (never in a field of an executor).</summary>
internal static class CaseFileStore
{
    /// <summary>Scope of the state.</summary>
    public const string ScopeName = "gestione-solleciti";

    /// <summary>Key of the casefile in the scope.</summary>
    public const string Key = "casefile";

    /// <summary>The casefile, or an empty one at the start of the run.</summary>
    /// <param name="context">Workflow context.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    public static async ValueTask<SollecitiCaseFile> ReadAsync(IWorkflowContext context, CancellationToken cancellationToken) =>
        await context.ReadStateAsync<SollecitiCaseFile>(Key, ScopeName, cancellationToken).ConfigureAwait(false) ?? new SollecitiCaseFile();

    /// <summary>Queues the new casefile: the next step reads it.</summary>
    /// <param name="context">Workflow context.</param>
    /// <param name="caseFile">The casefile.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    public static ValueTask WriteAsync(IWorkflowContext context, SollecitiCaseFile caseFile, CancellationToken cancellationToken) =>
        context.QueueStateUpdateAsync(Key, caseFile, ScopeName, cancellationToken);
}

/// <summary>Node I1 «Interpretazione della richiesta» (I): Ready → D1, ChooseRow → H1, NeedsInput, OutOfScope and Unclear end the run.</summary>
/// <remarks>Tipo: interpretazione, agente <c>netacredit-solleciti-intake</c>. Writes <c>channel</c> and <c>choiceRows</c>.</remarks>
internal sealed class IntakeExecutor(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "solleciti-i1-intake";

    /// <summary>Output tokens of a call when the catalog does not say (card, <c>history_limit</c>).</summary>
    public const int DefaultMaxOutputTokens = 300;

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<Candidate>()
            .SendsMessage<UserChoiceRequest>()
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<TurnMessage>(HandleAsync));

    private async ValueTask HandleAsync(TurnMessage message, IWorkflowContext context, CancellationToken cancellationToken)
    {
        int maxTokens = nodes.Catalog.GetMaxOutputTokens(GestioneSollecitiModule.RouteName, DefaultMaxOutputTokens);
        IntakeOutcome outcome = await nodes.Intake.InterpretAsync(message, maxTokens, cancellationToken).ConfigureAwait(false);
        nodes.Spend(SollecitiStepNames.Intake, IntakeInterpreter.AgentId, outcome.Usage);
        IntakeDecision decision = outcome.Decision;
        nodes.Steps.Add(
            StepKind.Interpretation,
            "Interpretazione della richiesta",
            Describe(decision),
            succeeded: decision.Kind is IntakeKind.Ready or IntakeKind.ChooseRow,
            inputTokens: outcome.Usage.InputTokens,
            outputTokens: outcome.Usage.OutputTokens);

        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        switch (decision.Kind)
        {
            case IntakeKind.Ready:
                await CaseFileStore.WriteAsync(context, caseFile with { Channel = decision.Channel }, cancellationToken).ConfigureAwait(false);
                await context.SendMessageAsync(new Candidate(decision.CustomerCode!, decision.Channel), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
            case IntakeKind.ChooseRow:
                IReadOnlyList<ChoiceRow> rows = decision.ChoiceRows ?? [];
                await CaseFileStore.WriteAsync(context, caseFile with { Channel = decision.Channel, ChoiceRows = rows }, cancellationToken).ConfigureAwait(false);
                await context.SendMessageAsync(ChooseRowRequest(rows), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
            case IntakeKind.NeedsInput:
                await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.NeedsInput, SollecitiTexts.NeedsInput(decision.MissingReason)), cancellationToken).ConfigureAwait(false);
                return;
            case IntakeKind.OutOfScope:
                List<CapabilityDescriptor> enabled = [.. nodes.Capabilities.All.Where(c => nodes.Catalog.IsEnabled(c.RouteName))];
                await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.OutOfScope, DispatchTexts.OutOfScope(enabled, analytics: false)), cancellationToken).ConfigureAwait(false);
                return;
            default:
                await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.Unclear, SollecitiTexts.Unclear), cancellationToken).ConfigureAwait(false);
                return;
        }
    }

    /// <summary>The question of H1: one option per row with a valid code (card, H1 <c>option_format</c>).</summary>
    /// <param name="rows">The rows.</param>
    internal static UserChoiceRequest ChooseRowRequest(IReadOnlyList<ChoiceRow> rows) => new()
    {
        Question = SollecitiTexts.ChooseRowQuestion,
        Options = [.. rows.Select(r => new NetaPendingOption { Id = r.Id, Label = r.Code, Description = $"Riga {r.Row}" })],
        AcceptsText = true,
        UseClassifier = false,
    };

    private static string Describe(IntakeDecision decision) => decision.Kind switch
    {
        IntakeKind.Ready when decision.Source == "table" => $"cliente letto dalla riga {decision.Row} della tabella",
        IntakeKind.Ready => "cliente indicato nel messaggio",
        IntakeKind.ChooseRow => $"{decision.ChoiceRows?.Count ?? 0} righe possibili: sceglie l'operatore",
        IntakeKind.NeedsInput => $"manca il codice soggetto ({decision.MissingReason})",
        IntakeKind.OutOfScope => "richiesta che non riguarda un sollecito",
        _ => "richiesta non compresa",
    };
}

/// <summary>Reader of the answer of H1 «Scelta della riga» (H): Selected → D1, Invalid ends the run.</summary>
/// <remarks>Tipo: deterministico. Clears <c>choiceRows</c>.</remarks>
internal sealed class RowChoiceReader(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id (not the id of the port).</summary>
    public const string ExecutorId = "solleciti-h1-reader";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<Candidate>()
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<UserChoiceAnswer>(HandleAsync));

    private async ValueTask HandleAsync(UserChoiceAnswer answer, IWorkflowContext context, CancellationToken cancellationToken)
    {
        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        ChoiceRow? row = answer.Resolution is { IsResolved: true, OptionIds.Count: 1 } resolution
            ? caseFile.ChoiceRows.FirstOrDefault(r => string.Equals(r.Id, resolution.OptionIds[0], StringComparison.Ordinal))
            : null;
        await CaseFileStore.WriteAsync(context, caseFile with { ChoiceRows = [] }, cancellationToken).ConfigureAwait(false);

        if (row is null)
        {
            nodes.Steps.Add(StepKind.Human, "Scelta della riga", "risposta che non è una delle opzioni", succeeded: false);
            await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.ChoiceNotValid, SollecitiTexts.ChoiceNotValid), cancellationToken).ConfigureAwait(false);
            return;
        }

        nodes.Steps.Add(StepKind.Human, "Scelta della riga", $"scelta la riga {row.Row}");
        await context.SendMessageAsync(new Candidate(row.Code, caseFile.Channel), cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Node D1 «Ricerca del cliente» (D): Found → D2, NotFound ends the run.</summary>
/// <remarks>Tipo: deterministico, sola lettura (<c>reminder_store.get_state</c>, tenant of the owner of the run).</remarks>
internal sealed class CustomerLookupExecutor(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "solleciti-d1-customer-lookup";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<CustomerFound>()
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<Candidate>(HandleAsync));

    private async ValueTask HandleAsync(Candidate candidate, IWorkflowContext context, CancellationToken cancellationToken)
    {
        Domain.Reminders.CollectionState? state = await nodes.Store.GetStateAsync(nodes.TenantId, candidate.CustomerCode, cancellationToken).ConfigureAwait(false);
        if (state is null)
        {
            nodes.Steps.Add(StepKind.Deterministic, "Ricerca del cliente", "cliente non presente nella fonte", succeeded: false);
            await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.CustomerNotFound, SollecitiTexts.CustomerNotFound(candidate.CustomerCode)), cancellationToken).ConfigureAwait(false);
            return;
        }

        nodes.Steps.Add(StepKind.Deterministic, "Ricerca del cliente", "cliente trovato");
        await context.SendMessageAsync(new CustomerFound(state.CustomerCode, state.HasActivePlan, state.Fingerprint, candidate.Channel), cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Node D2 «Prerequisiti» (D): Ok → R1, ActivePlan ends the run (rule B3).</summary>
/// <remarks>Tipo: deterministico. Writes <c>customerCode</c> (as the source writes it), <c>channel</c> and <c>fingerprint</c>.</remarks>
internal sealed class PrerequisitesExecutor(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "solleciti-d2-prerequisites";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<ReasonRequest>()
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<CustomerFound>(HandleAsync));

    private async ValueTask HandleAsync(CustomerFound customer, IWorkflowContext context, CancellationToken cancellationToken)
    {
        // B3: a customer with an active installment plan is neither reminded nor reasoned about.
        if (customer.HasActivePlan)
        {
            nodes.Steps.Add(StepKind.Deterministic, "Prerequisiti", "piano di rateizzazione attivo", succeeded: false);
            await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.NotRemindable, SollecitiTexts.NotRemindable(customer.CustomerCode)), cancellationToken).ConfigureAwait(false);
            return;
        }

        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        await CaseFileStore.WriteAsync(
            context,
            caseFile with { CustomerCode = customer.CustomerCode, Channel = customer.Channel, Fingerprint = customer.Fingerprint },
            cancellationToken).ConfigureAwait(false);
        nodes.Steps.Add(StepKind.Deterministic, "Prerequisiti", "nessun piano di rateizzazione attivo");
        await context.SendMessageAsync(new ReasonRequest([], Narrow: false), cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Node D4 «Ripiego possibile?» (D): Possible → H3, NotPossible ends the run.</summary>
/// <remarks>Tipo: deterministico. Possible when «Riprova» is left or there is a proposal to use as it is; the options depend on the same two conditions, «Annulla» always.</remarks>
internal sealed class FallbackExecutor(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "solleciti-d4-fallback";

    /// <summary>Option «Riprova con meno lavoro».</summary>
    public const string RetryOption = "retry";

    /// <summary>Option «Usa ciò che ho (non verificato)».</summary>
    public const string ProceedOption = "proceed";

    /// <summary>Option «Annulla».</summary>
    public const string CancelOption = "cancel";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<UserChoiceRequest>()
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<FallbackRequest>(HandleAsync));

    private async ValueTask HandleAsync(FallbackRequest request, IWorkflowContext context, CancellationToken cancellationToken)
    {
        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        bool canRetry = caseFile.RetryRounds < nodes.Options.MaxRetryRounds;
        bool hasProposal = caseFile.Proposal is not null;
        if (!canRetry && !hasProposal)
        {
            nodes.Steps.Add(StepKind.Deterministic, "Ripiego possibile?", "nessun modo per andare avanti", succeeded: false);
            await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.NoProposal, SollecitiTexts.NoProposal), cancellationToken).ConfigureAwait(false);
            return;
        }

        nodes.Steps.Add(StepKind.Deterministic, "Ripiego possibile?", "l'operatore sceglie come andare avanti");
        await context.SendMessageAsync(Request(canRetry, hasProposal), cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The question of H3 with the options that are left (card, H3 <c>options</c>).</summary>
    /// <param name="canRetry">Whether «Riprova» is left.</param>
    /// <param name="hasProposal">Whether there is a proposal to use as it is.</param>
    internal static UserChoiceRequest Request(bool canRetry, bool hasProposal)
    {
        List<NetaPendingOption> options = [];
        if (canRetry)
        {
            options.Add(new NetaPendingOption { Id = RetryOption, Label = SollecitiTexts.RetryLabel });
        }

        if (hasProposal)
        {
            options.Add(new NetaPendingOption { Id = ProceedOption, Label = SollecitiTexts.ProceedLabel });
        }

        options.Add(new NetaPendingOption { Id = CancelOption, Label = SollecitiTexts.CancelLabel });
        return new UserChoiceRequest { Question = SollecitiTexts.FallbackQuestion, Options = options, AcceptsText = true, UseClassifier = false };
    }
}

/// <summary>Reader of the answer of H3 «Come andare avanti» (H): Retry → R1 narrow, Proceed → D3, Cancel and Invalid end the run.</summary>
/// <remarks>Tipo: deterministico. Writes <c>retryRounds</c>; Retry clears the proposal and the validation rounds.</remarks>
internal sealed class FallbackChoiceReader(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id (not the id of the port).</summary>
    public const string ExecutorId = "solleciti-h3-reader";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<ReasonRequest>()
            .SendsMessage<ProposalMessage>()
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<UserChoiceAnswer>(HandleAsync));

    private async ValueTask HandleAsync(UserChoiceAnswer answer, IWorkflowContext context, CancellationToken cancellationToken)
    {
        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        string? chosen = answer.Resolution is { IsResolved: true, OptionIds.Count: 1 } resolution ? resolution.OptionIds[0] : null;

        if (chosen == FallbackExecutor.RetryOption && caseFile.RetryRounds < nodes.Options.MaxRetryRounds)
        {
            await CaseFileStore.WriteAsync(
                context,
                caseFile with { RetryRounds = caseFile.RetryRounds + 1, ValidationRounds = 0, Proposal = null, Partial = false },
                cancellationToken).ConfigureAwait(false);
            nodes.Steps.Add(StepKind.Human, "Come andare avanti", "riprova con meno lavoro");
            await context.SendMessageAsync(new ReasonRequest([], Narrow: true), cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        if (chosen == FallbackExecutor.ProceedOption && caseFile.Proposal is { } proposal)
        {
            await CaseFileStore.WriteAsync(context, caseFile with { Partial = true }, cancellationToken).ConfigureAwait(false);
            nodes.Steps.Add(StepKind.Human, "Come andare avanti", "usa la proposta non verificata");
            await context.SendMessageAsync(new ProposalMessage(proposal, Partial: true), cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        if (chosen == FallbackExecutor.CancelOption)
        {
            nodes.Steps.Add(StepKind.Human, "Come andare avanti", "annullato dall'operatore");
            await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.Cancelled, SollecitiTexts.Cancelled), cancellationToken).ConfigureAwait(false);
            return;
        }

        nodes.Steps.Add(StepKind.Human, "Come andare avanti", "risposta che non è una delle opzioni", succeeded: false);
        await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.ChoiceNotValid, SollecitiTexts.ChoiceNotValid), cancellationToken).ConfigureAwait(false);
    }
}
