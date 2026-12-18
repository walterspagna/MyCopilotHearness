using AI.Framework.Agents.Workflows.Confirmation;
using AI.Framework.Agents.Workflows.Runs;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.Logging;
using NetaCreditAgent.Configuration;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Reasoning;
using NetaCreditAgent.Reasoning.Node;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>Outcomes of node R1 (card, R1 <c>outcomes</c>).</summary>
internal enum ProposalNodeOutcome
{
    /// <summary>Valid output, verified, no limit.</summary>
    Verified,

    /// <summary>Valid output, not verified, no limit.</summary>
    Unverified,

    /// <summary>Valid output, a limit was reached.</summary>
    LimitReached,

    /// <summary>No valid output.</summary>
    NoOutput,
}

/// <summary>
/// Node R1 «Proposta di sollecito» (R): the reasoning node of the platform with the read tools of the credit, the instructions of the domain and the criteria of the verifier.
/// Verified and Unverified → D3; LimitReached and NoOutput → D4. The goal is composed by the code, never from the text of the operator.
/// </summary>
/// <remarks>Tipo: ragionamento (R), agenti <c>netacredit-reasoner</c> e <c>netacredit-reason-verifier</c>. Read tools only; limits from the section <c>Reasoning</c> (narrow: half).</remarks>
internal sealed class ProposalReasoningExecutor(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "solleciti-r1-proposal";

    /// <summary>Key of the plan of the node in the workspace (card, R1 <c>node_id</c>).</summary>
    public const string NodeId = "solleciti-reasoner";

    /// <summary>Instructions of the domain.</summary>
    public const string DomainInstructionsId = "netacredit-solleciti-domain";

    /// <summary>Criteria of the verifier.</summary>
    public const string CriteriaInstructionsId = "netacredit-solleciti-criteria";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<ProposalMessage>()
            .SendsMessage<FallbackRequest>()
            .ConfigureRoutes(routes => routes.AddHandler<ReasonRequest>(HandleAsync));

    private async ValueTask HandleAsync(ReasonRequest request, IWorkflowContext context, CancellationToken cancellationToken)
    {
        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        string customerCode = caseFile.CustomerCode ?? throw new InvalidOperationException("The casefile has no customer.");
        WorkflowRun run = nodes.RequireRun();

        ReasoningNodeSpec<SollecitoProposal> spec = new(
            NodeId,
            NetaCreditAgentIds.Reasoner,
            NetaCreditAgentIds.Verifier,
            DomainInstructionsId,
            ProposalContract.Description,
            nodes.Instructions.Load(CriteriaInstructionsId),
            request.Narrow ? Narrow(nodes.ReasoningLimits) : nodes.ReasoningLimits,
            () => nodes.ReadTools.Functions(),
            json => ProposalContract.Parse(json, customerCode),
            Publishes: [],
            ImportedNotes: []);
        string goal = Goal(customerCode, caseFile.Channel, request.Narrow, request.Findings);

        ReasoningNodeResult<SollecitoProposal> result = await nodes.Reasoning
            .RunAsync(spec, new ReasoningNodeRequest(goal, run.RunId, run.ConversationKey), cancellationToken).ConfigureAwait(false);
        nodes.Spend(SollecitiStepNames.Reasoning, NetaCreditAgentIds.Reasoner, result.ReasonerUsage ?? AI.Framework.Agents.Core.LlmUsage.Zero);
        nodes.Spend(SollecitiStepNames.ReasoningVerifier, NetaCreditAgentIds.Verifier, result.VerifierUsage ?? AI.Framework.Agents.Core.LlmUsage.Zero);

        ProposalNodeOutcome outcome = Classify(result);
        nodes.Steps.Add(new StepEntry(
            StepKind.Reasoning,
            "Proposta di sollecito",
            Describe(outcome, request.Narrow),
            outcome is ProposalNodeOutcome.Verified or ProposalNodeOutcome.Unverified,
            result.ElapsedMs,
            (result.ReasonerUsage?.InputTokens ?? 0) + (result.VerifierUsage?.InputTokens ?? 0),
            (result.ReasonerUsage?.OutputTokens ?? 0) + (result.VerifierUsage?.OutputTokens ?? 0),
            result.Plan is not null && result.Trace is not null ? StepsReport.ReasoningDetails(result.Plan, result.Trace) : null));

        switch (outcome)
        {
            case ProposalNodeOutcome.Verified:
                await context.SendMessageAsync(new ProposalMessage(result.Output!, Partial: false), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
            case ProposalNodeOutcome.Unverified:
                await context.SendMessageAsync(new ProposalMessage(result.Output!, Partial: true), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
            case ProposalNodeOutcome.LimitReached:
                await CaseFileStore.WriteAsync(context, caseFile with { Proposal = result.Output, Partial = true }, cancellationToken).ConfigureAwait(false);
                await context.SendMessageAsync(new FallbackRequest("limit"), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
            default:
                await CaseFileStore.WriteAsync(context, caseFile with { Proposal = null }, cancellationToken).ConfigureAwait(false);
                await context.SendMessageAsync(new FallbackRequest("no-output"), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
        }
    }

    /// <summary>The outcome of the card from the result of the platform (card, R1 <c>outcome_mapping</c>).</summary>
    /// <param name="result">Result of the node.</param>
    internal static ProposalNodeOutcome Classify<T>(ReasoningNodeResult<T> result)
        where T : class
    {
        if (result.Output is null || result.Outcome == NodeOutcome.NoOutput)
        {
            return ProposalNodeOutcome.NoOutput;
        }

        if (result.Stop != StopReason.None)
        {
            return ProposalNodeOutcome.LimitReached;
        }

        return result.Outcome == NodeOutcome.Verified ? ProposalNodeOutcome.Verified : ProposalNodeOutcome.Unverified;
    }

    /// <summary>The goal of the node, composed by the code (card, R1 <c>goal</c>): the parts that apply, in order, joined by a space.</summary>
    /// <param name="customerCode">Customer code of the casefile.</param>
    /// <param name="channel">Channel asked by the operator, or <see langword="null"/>.</param>
    /// <param name="narrow">Whether the node runs narrow.</param>
    /// <param name="findings">Codes of the previous validation.</param>
    internal static string Goal(string customerCode, string? channel, bool narrow, IReadOnlyList<string> findings)
    {
        List<string> parts =
        [
            $"Propose one action for the overdue customer with code {customerCode}: a reminder through one channel, or no action now. The customer is already chosen and has no active installment plan.",
        ];
        if (!string.IsNullOrEmpty(channel))
        {
            parts.Add($"The operator would prefer the channel '{channel}': use it only if the history supports it, otherwise say why not.");
        }

        if (narrow)
        {
            parts.Add("Work with the essentials only: the history of the customer and, if you really need it, the overdue invoices.");
        }

        if (findings is { Count: > 0 })
        {
            parts.Add($"Your previous proposal was refused by the checks ({string.Join(", ", findings)}). Fix exactly that: read the figures again from the tools and answer again.");
        }

        return string.Join(' ', parts);
    }

    /// <summary>The limits of the variant <c>narrow</c>: half the steps and the tokens, no verification round.</summary>
    /// <param name="limits">Limits of the node.</param>
    internal static ReasoningLoopOptions Narrow(ReasoningLoopOptions limits) => new()
    {
        MaxSteps = Math.Max(2, limits.MaxSteps / 2),
        TokenBudget = Math.Max(1000, limits.TokenBudget / 2),
        TimeoutSeconds = limits.TimeoutSeconds,
        MaxVerificationRounds = 0,
        MaxToolResultChars = limits.MaxToolResultChars,
        MaxQuestionChars = limits.MaxQuestionChars,
        MaxOutputTokensPerStep = limits.MaxOutputTokensPerStep,
        MaxNotesInPrompt = limits.MaxNotesInPrompt,
    };

    private static string Describe(ProposalNodeOutcome outcome, bool narrow) => (outcome switch
    {
        ProposalNodeOutcome.Verified => "proposta verificata",
        ProposalNodeOutcome.Unverified => "proposta non del tutto verificata",
        ProposalNodeOutcome.LimitReached => "limite raggiunto",
        _ => "nessuna proposta valida",
    }) + (narrow ? " (con meno lavoro)" : string.Empty);
}

/// <summary>Node D3 «Validazione della proposta» (D): figures recomputed from the source and rules B1 and B4. Valid → H2, Invalid → R1 (one round) or D4, NotFound ends the run.</summary>
/// <remarks>Tipo: deterministico, sola lettura (<c>fact_source.get_figures</c>). Writes <c>proposal</c>, <c>partial</c>, <c>proposalNumber</c> and <c>validationRounds</c>.</remarks>
internal sealed class ProposalValidationExecutor(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "solleciti-d3-validation";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<ApprovalRequest>()
            .SendsMessage<ReasonRequest>()
            .SendsMessage<FallbackRequest>()
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<ProposalMessage>(HandleAsync));

    private async ValueTask HandleAsync(ProposalMessage message, IWorkflowContext context, CancellationToken cancellationToken)
    {
        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        string customerCode = caseFile.CustomerCode ?? throw new InvalidOperationException("The casefile has no customer.");

        SourceFigures? figures = await nodes.Facts.GetFiguresAsync(nodes.TenantId, customerCode, cancellationToken).ConfigureAwait(false);
        if (figures is null)
        {
            nodes.Steps.Add(StepKind.Deterministic, "Validazione della proposta", "cliente non più presente nella fonte", succeeded: false);
            await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.CustomerNotFound, SollecitiTexts.CustomerNotFound(customerCode)), cancellationToken).ConfigureAwait(false);
            return;
        }

        IReadOnlyList<string> findings = ProposalRules.Check(message.Proposal, figures);
        if (findings.Count == 0)
        {
            SollecitiCaseFile valid = caseFile with { Proposal = message.Proposal, Partial = message.Partial, ProposalNumber = caseFile.ProposalNumber + 1 };
            await CaseFileStore.WriteAsync(context, valid, cancellationToken).ConfigureAwait(false);
            nodes.Steps.Add(StepKind.Deterministic, "Validazione della proposta", $"proposta valida ({valid.Version})");
            bool exhausted = valid.CorrectionRounds >= nodes.Options.MaxCorrectionRounds;
            await context.SendMessageAsync(new ApprovalRequest(valid.Version, message.Proposal, message.Partial, exhausted, null), cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        string codes = string.Join(", ", findings);
        if (caseFile.ValidationRounds < nodes.Options.MaxValidationRounds)
        {
            await CaseFileStore.WriteAsync(context, caseFile with { ValidationRounds = caseFile.ValidationRounds + 1 }, cancellationToken).ConfigureAwait(false);
            nodes.Steps.Add(StepKind.Deterministic, "Validazione della proposta", $"proposta rifiutata ({codes}): torna al nodo", succeeded: false);
            await context.SendMessageAsync(new ReasonRequest(findings, Narrow: false), cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        await CaseFileStore.WriteAsync(context, caseFile with { Proposal = null }, cancellationToken).ConfigureAwait(false);
        nodes.Steps.Add(StepKind.Deterministic, "Validazione della proposta", $"proposta rifiutata ({codes}): giri esauriti", succeeded: false);
        await context.SendMessageAsync(new FallbackRequest("validation"), cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Reader of the answer of H2 «Conferma della proposta» (H, approval): Approve → E1 or NoAction, Reject → Cancelled, ChangeChannel → D3, Text → I2, Reopen → H2 with a notice.
/// Only the button confirms: a text never does.
/// </summary>
/// <remarks>Tipo: deterministico. Writes <c>correctionRounds</c>. The checks follow the order of the card (H2 <c>decision_order</c>).</remarks>
internal sealed class ApprovalReader(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id (not the id of the port).</summary>
    public const string ExecutorId = "solleciti-h2-reader";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<EffectRequest>()
            .SendsMessage<ProposalMessage>()
            .SendsMessage<CorrectionRequest>()
            .SendsMessage<ApprovalRequest>()
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<ApprovalAnswer>(HandleAsync));

    private async ValueTask HandleAsync(ApprovalAnswer answer, IWorkflowContext context, CancellationToken cancellationToken)
    {
        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        SollecitoProposal proposal = caseFile.Proposal ?? throw new InvalidOperationException("The casefile has no proposal to approve.");
        bool exhausted = caseFile.CorrectionRounds >= nodes.Options.MaxCorrectionRounds;

        if (!string.Equals(answer.ProposalVersion, caseFile.Version, StringComparison.Ordinal))
        {
            await ReopenAsync(caseFile, SollecitiTexts.Notices.StaleVersion, "versione superata", context, cancellationToken).ConfigureAwait(false);
            return;
        }

        switch (answer.Action)
        {
            case ApprovalActions.Approve when proposal.IsReminder:
                nodes.Steps.Add(StepKind.Human, "Conferma della proposta", $"confermata la proposta {caseFile.Version}");
                await context.SendMessageAsync(new EffectRequest(caseFile.Version), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
            case ApprovalActions.Approve:
                nodes.Steps.Add(StepKind.Human, "Conferma della proposta", "confermata nessuna azione");
                await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.NoAction, SollecitiTexts.NoAction(proposal.CustomerCode, proposal.Reasons)), cancellationToken).ConfigureAwait(false);
                return;
            case ApprovalActions.Reject:
                nodes.Steps.Add(StepKind.Human, "Conferma della proposta", "annullata dall'operatore");
                await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.Cancelled, SollecitiTexts.Cancelled), cancellationToken).ConfigureAwait(false);
                return;
            case ApprovalActions.ChangeChannel or ApprovalActions.Text when exhausted:
                await ReopenAsync(caseFile, SollecitiTexts.Notices.CorrectionsExhausted, "correzioni esaurite", context, cancellationToken).ConfigureAwait(false);
                return;
            case ApprovalActions.ChangeChannel:
                if (!SollecitiChannels.IsKnown(answer.Channel) || !proposal.IsReminder || string.Equals(answer.Channel, proposal.Channel, StringComparison.Ordinal))
                {
                    await ReopenAsync(caseFile, SollecitiTexts.Notices.NothingToChange, "la modifica non cambia la proposta", context, cancellationToken).ConfigureAwait(false);
                    return;
                }

                await CaseFileStore.WriteAsync(context, caseFile with { CorrectionRounds = caseFile.CorrectionRounds + 1 }, cancellationToken).ConfigureAwait(false);
                nodes.Steps.Add(StepKind.Human, "Conferma della proposta", "cambio di canale con il pulsante");
                await context.SendMessageAsync(new ProposalMessage(proposal with { Channel = answer.Channel }, caseFile.Partial), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
            case ApprovalActions.Text when !string.IsNullOrWhiteSpace(answer.Text):
                nodes.Steps.Add(StepKind.Human, "Conferma della proposta", "correzione scritta");
                string text = answer.Text.Trim();
                await context.SendMessageAsync(new CorrectionRequest(text.Length > CorrectionInterpreter.MaxTextLength ? text[..CorrectionInterpreter.MaxTextLength] : text), cancellationToken: cancellationToken).ConfigureAwait(false);
                return;
            default:
                await ReopenAsync(caseFile, SollecitiTexts.Notices.NotUnderstood, "risposta non compresa", context, cancellationToken).ConfigureAwait(false);
                return;
        }
    }

    private async ValueTask ReopenAsync(SollecitiCaseFile caseFile, string notice, string why, IWorkflowContext context, CancellationToken cancellationToken)
    {
        nodes.Steps.Add(StepKind.Human, "Conferma della proposta", $"proposta ripresentata: {why}");
        await context.SendMessageAsync(Reopen(caseFile, notice, nodes.Options.MaxCorrectionRounds), cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The same proposal shown again with a notice (Reopen).</summary>
    /// <param name="caseFile">The casefile.</param>
    /// <param name="notice">Notice of the card.</param>
    /// <param name="maxCorrections">Corrections allowed.</param>
    internal static ApprovalRequest Reopen(SollecitiCaseFile caseFile, string notice, int maxCorrections) =>
        new(caseFile.Version, caseFile.Proposal!, caseFile.Partial, caseFile.CorrectionRounds >= maxCorrections, notice);
}

/// <summary>Node I2 «Interpretazione della correzione» (I): ChangeChannel → D3, Cancel ends the run, Reopen → H2 with a notice.</summary>
/// <remarks>Tipo: interpretazione, agente <c>netacredit-solleciti-correction</c>. Only a new channel on a reminder counts as a correction.</remarks>
internal sealed class CorrectionExecutor(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "solleciti-i2-correction";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .SendsMessage<ProposalMessage>()
            .SendsMessage<ApprovalRequest>()
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<CorrectionRequest>(HandleAsync));

    private async ValueTask HandleAsync(CorrectionRequest request, IWorkflowContext context, CancellationToken cancellationToken)
    {
        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        SollecitoProposal proposal = caseFile.Proposal ?? throw new InvalidOperationException("The casefile has no proposal to correct.");

        CorrectionOutcome outcome = await nodes.Correction.InterpretAsync(request.Text, proposal.Channel, cancellationToken).ConfigureAwait(false);
        nodes.Spend(SollecitiStepNames.Correction, CorrectionInterpreter.AgentId, outcome.Usage);
        nodes.Steps.Add(StepKind.Interpretation, "Interpretazione della correzione", $"classe {outcome.Intent}", inputTokens: outcome.Usage.InputTokens, outputTokens: outcome.Usage.OutputTokens);

        string? notice = outcome.Intent switch
        {
            CorrectionIntents.ChangeChannel when proposal.IsReminder && !string.Equals(outcome.Channel, proposal.Channel, StringComparison.Ordinal) => null,
            CorrectionIntents.ChangeChannel => SollecitiTexts.Notices.NothingToChange,
            CorrectionIntents.UnsupportedChannel => SollecitiTexts.Notices.ChannelNotAvailable,
            CorrectionIntents.Affirm => SollecitiTexts.Notices.TextDoesNotConfirm,
            CorrectionIntents.Cancel => null,
            _ => SollecitiTexts.Notices.NotUnderstood,
        };

        if (outcome.Intent == CorrectionIntents.Cancel)
        {
            await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.Cancelled, SollecitiTexts.Cancelled), cancellationToken).ConfigureAwait(false);
            return;
        }

        if (notice is not null)
        {
            await context.SendMessageAsync(ApprovalReader.Reopen(caseFile, notice, nodes.Options.MaxCorrectionRounds), cancellationToken: cancellationToken).ConfigureAwait(false);
            return;
        }

        await CaseFileStore.WriteAsync(context, caseFile with { CorrectionRounds = caseFile.CorrectionRounds + 1 }, cancellationToken).ConfigureAwait(false);
        await context.SendMessageAsync(new ProposalMessage(proposal with { Channel = outcome.Channel }, caseFile.Partial), cancellationToken: cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>
/// Node E1 «Registrazione del sollecito» (E): registers the approved reminder once, only if the state of the customer is still the one of the proposal (rules B2 and B5).
/// The effect is recorded before the call and its outcome after it, also when the turn was cancelled.
/// </summary>
/// <remarks>Tipo: effetto, scrittura (<c>reminder_store.register</c>). Audit: run, version and outcome code, never data of the customer.</remarks>
internal sealed partial class RegistrationExecutor(SollecitiNodeServices nodes) : Executor(ExecutorId, null, false)
{
    /// <summary>Executor id.</summary>
    public const string ExecutorId = "solleciti-e1-registration";

    protected override ProtocolBuilder ConfigureProtocol(ProtocolBuilder protocolBuilder) =>
        protocolBuilder
            .YieldsOutput<SollecitiResult>()
            .ConfigureRoutes(routes => routes.AddHandler<EffectRequest>(HandleAsync));

    private async ValueTask HandleAsync(EffectRequest request, IWorkflowContext context, CancellationToken cancellationToken)
    {
        SollecitiCaseFile caseFile = await CaseFileStore.ReadAsync(context, cancellationToken).ConfigureAwait(false);
        SollecitoProposal proposal = caseFile.Proposal ?? throw new InvalidOperationException("The casefile has no proposal to register.");
        WorkflowRun run = nodes.RequireRun();
        string key = ConfirmationGate.IdempotencyKey(run.RunId, request.ProposalVersion);

        if (!await nodes.Scope.TryBeginEffectAsync(key, cancellationToken).ConfigureAwait(false))
        {
            LogAudit(nodes.Logger, run.RunId, request.ProposalVersion, "already-attempted");
            nodes.Steps.Add(StepKind.Effect, "Registrazione del sollecito", "registrazione già tentata: non si ripete", succeeded: false);
            await context.YieldOutputAsync(SollecitiResult.Of(SollecitiFinal.AlreadyAttempted, SollecitiTexts.AlreadyAttempted), cancellationToken).ConfigureAwait(false);
            return;
        }

        ReminderWriteOutcome outcome;
        try
        {
            outcome = await nodes.Store.RegisterAsync(
                new ReminderRegistration(nodes.TenantId, nodes.UserId, caseFile.CustomerCode!, proposal.Channel!, key, caseFile.Fingerprint ?? string.Empty),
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

        // The outcome is saved in the run also when the turn was cancelled: the effect is never attempted again.
        await nodes.Scope.CompleteEffectAsync(code, CancellationToken.None).ConfigureAwait(false);
        LogAudit(nodes.Logger, run.RunId, request.ProposalVersion, code);
        nodes.Steps.Add(StepKind.Effect, "Registrazione del sollecito", code switch
        {
            "saved" => "sollecito registrato",
            "conflict" => "stato del cliente cambiato: nulla registrato",
            "rejected" => "rifiutato dalla fonte: nulla registrato",
            _ => "esito non noto",
        }, succeeded: code == "saved");

        SollecitiResult result = outcome.Status switch
        {
            ReminderWriteStatus.Saved => SollecitiResult.Of(SollecitiFinal.Registered, SollecitiTexts.Registered(caseFile.CustomerCode!, proposal.Channel, outcome.ReminderId), outcome.ReminderId),
            ReminderWriteStatus.Conflict => SollecitiResult.Of(SollecitiFinal.Conflict, SollecitiTexts.Conflict),
            ReminderWriteStatus.Rejected => SollecitiResult.Of(SollecitiFinal.Rejected, SollecitiTexts.Rejected(outcome.Code)),
            _ => SollecitiResult.Of(SollecitiFinal.OutcomeUnknown, SollecitiTexts.OutcomeUnknown),
        };
        await context.YieldOutputAsync(result, cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "credit.reminder.registration RunId {RunId} ProposalVersion {ProposalVersion} Outcome {Outcome}")]
    private static partial void LogAudit(ILogger logger, string runId, string proposalVersion, string outcome);
}
