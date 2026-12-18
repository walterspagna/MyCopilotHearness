using AI.Framework.Agents.Workflows.Hitl;
using AI.Framework.Agents.Workflows.Runs;
using AI.Framework.Mcp.Contracts.Content;
using AI.Framework.Mcp.Contracts.Workflows;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetaCreditAgent.Configuration;
using NetaCreditAgent.Contracts;
using NetaCreditAgent.Services;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>
/// The capability «Gestione solleciti» as the turn of the agent sees it: starts a run of the workflow, answers the request it waits for, confirms the proposal for the tool of the write,
/// and turns every outcome of the engine into the result of the tool (card §3.5 and §11 <c>engine</c>).
/// </summary>
/// <remarks>
/// Tipo: orchestratore deterministico del workflow. Identity: the owner of the run comes from the validated token. Every text for the operator is composed by the code. Logs carry only run ids
/// and codes. A new run cancels the runs of the same owner and conversation that still wait (at most five), so that a forgotten proposal does not come back.
/// </remarks>
internal sealed partial class SollecitiCapability(
    HitlWorkflowRunner runner,
    IWorkflowRunStore runs,
    IOptionsMonitor<SollecitiWorkflowOptions> options,
    IOptionsMonitor<AgentCatalogOptions> catalog,
    UsageLedger ledger,
    StepLog stepLog,
    IStepsTrail trail,
    ILogger<SollecitiCapability> logger) : INetaCreditCapability
{
    /// <summary>Most characters of the request (card, <c>TurnMessage.text</c>).</summary>
    public const int MaxTextLength = 4000;

    /// <summary>Most messages of the history when the catalog does not say (card, <c>history_limit</c>).</summary>
    public const int DefaultHistoryMessages = 20;

    /// <summary>Most characters of a message of the history.</summary>
    public const int MaxHistoryItemLength = 12000;

    /// <summary>Most pending runs cancelled when a new run starts.</summary>
    public const int MaxCancelledRuns = 5;

    private const string TimeoutCode = "workflow-timeout";
    private const string FailedCode = "workflow-failed";
    private const string NotFoundCode = "not-found";

    /// <inheritdoc />
    public CapabilityDescriptor Descriptor => GestioneSollecitiModule.DescriptorValue;

    /// <inheritdoc />
    public async Task<NetaCreditToolResult> StartAsync(WorkflowRunOwner owner, string conversationKey, string question, IReadOnlyList<ChatMessage> history, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(conversationKey);

        await CancelPendingAsync(owner, conversationKey, cancellationToken).ConfigureAwait(false);
        TurnMessage input = new(Cut((question ?? string.Empty).Trim(), MaxTextLength), HistoryOf(history, MaxHistory()));
        (NetaCreditToolResult result, _) = await TurnAsync(
            null,
            token => runner.StartAsync(owner, conversationKey, GestioneSollecitiModule.WorkflowId, input, token),
            cancellationToken).ConfigureAwait(false);
        return await WithStepsAsync(result, conversationKey, newRun: true, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<NetaCreditToolResult> AnswerAsync(WorkflowRunOwner owner, WorkflowRun run, string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(run);

        string answer = (text ?? string.Empty).Trim();
        Func<CancellationToken, Task<HitlRunResult>>? resume = run.Pending switch
        {
            // Only the tool of the write confirms: «approve» written in the message is not the button.
            { PortId: SollecitiWorkflow.ApprovalPortId, ProposalVersion: { } version } pending when !string.Equals(answer, ApprovalActions.Approve, StringComparison.Ordinal) =>
                token => runner.ResumeAsync(owner, run.RunId, pending.RequestId, version, ApprovalAnswerOf(answer, version), token),
            { PortId: SollecitiWorkflow.RowChoicePortId or SollecitiWorkflow.FallbackChoicePortId } pending when !IsApprovalAction(answer) =>
                token => runner.ResumeChoiceAsync(owner, new NetaPendingResponse { RunId = run.RunId, RequestId = pending.RequestId, Text = answer }, token),
            _ => null,
        };

        if (resume is null)
        {
            return Stale(run.RunId, HitlErrorCodes.NotPending);
        }

        (NetaCreditToolResult result, _) = await TurnAsync(run.RunId, resume, cancellationToken).ConfigureAwait(false);
        return await WithStepsAsync(result, run.ConversationKey, newRun: false, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Confirms the proposal shown, for the tool of the write (H2 Approve). A turn that fails after the effect started is never told as «nothing registered».</summary>
    /// <param name="owner">Owner from the validated token.</param>
    /// <param name="runId">Run of the pending request.</param>
    /// <param name="requestId">Approval request that was confirmed.</param>
    /// <param name="proposalVersion">Version of the proposal the operator saw.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    public async Task<NetaCreditToolResult> ConfirmAsync(WorkflowRunOwner owner, string runId, string requestId, string proposalVersion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(owner);

        WorkflowRun? run = await runs.FindAsync(owner, runId, cancellationToken).ConfigureAwait(false);
        if (run is null)
        {
            return Stale(runId, NotFoundCode);
        }

        // An approval on another port would be a type the port cannot take, and the run would fail: it changes nothing.
        if (!string.Equals(run.WorkflowId, GestioneSollecitiModule.WorkflowId, StringComparison.Ordinal) || run.Pending is { PortId: not SollecitiWorkflow.ApprovalPortId })
        {
            return Stale(runId, HitlErrorCodes.NotPending);
        }

        (NetaCreditToolResult result, bool failed) = await TurnAsync(
            runId,
            token => runner.ResumeAsync(owner, runId, requestId, proposalVersion, new ApprovalAnswer(ApprovalActions.Approve, proposalVersion), token),
            cancellationToken).ConfigureAwait(false);
        if (!failed)
        {
            return result;
        }

        // Card, engine.timeout_after_effect: an effect started without an outcome, or a run that cannot be read, means that the reminder may have been registered.
        bool mayHaveBeenRegistered;
        try
        {
            WorkflowRun? after = await runs.FindAsync(owner, runId, CancellationToken.None).ConfigureAwait(false);
            mayHaveBeenRegistered = after is null || after.Effect is { OutcomeCode: null };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogRunNotReadable(ex.GetType().Name, runId);
            mayHaveBeenRegistered = true;
        }

        if (!mayHaveBeenRegistered)
        {
            return result;
        }

        LogOutcomeUnknown(runId, result.ErrorCode ?? "-");
        return SollecitiResultMapper.FromResult(SollecitiResult.Of(SollecitiFinal.OutcomeUnknown, SollecitiTexts.OutcomeUnknown), runId, ledger.Snapshot());
    }

    /// <summary>The answer to the approval port for what the operator clicked or wrote.</summary>
    /// <param name="text">Id of the action or text.</param>
    /// <param name="version">Version of the pending proposal.</param>
    internal static ApprovalAnswer ApprovalAnswerOf(string text, string version)
    {
        if (string.Equals(text, ApprovalActions.Reject, StringComparison.Ordinal))
        {
            return new ApprovalAnswer(ApprovalActions.Reject, version);
        }

        if (text.StartsWith(NetaCreditActionIds.ChannelPrefix, StringComparison.Ordinal))
        {
            return new ApprovalAnswer(ApprovalActions.ChangeChannel, version, Channel: text[NetaCreditActionIds.ChannelPrefix.Length..]);
        }

        return new ApprovalAnswer(ApprovalActions.Text, version, Text: text);
    }

    /// <summary>Whether a message is the id of a button of the approval (card, <c>engine.stale_click</c>).</summary>
    /// <param name="text">Message of the operator.</param>
    internal static bool IsApprovalAction(string text) =>
        string.Equals(text, ApprovalActions.Approve, StringComparison.Ordinal)
        || string.Equals(text, ApprovalActions.Reject, StringComparison.Ordinal)
        || text.StartsWith(NetaCreditActionIds.ChannelPrefix, StringComparison.Ordinal);

    /// <summary>The history given to the workflow (card, <c>TurnMessage.history</c>): the last non-empty messages of the user or the assistant, each cut without splitting a surrogate pair.</summary>
    /// <param name="history">Messages of the conversation, oldest first.</param>
    /// <param name="max">Most messages.</param>
    internal static IReadOnlyList<HistoryItem> HistoryOf(IReadOnlyList<ChatMessage>? history, int max) =>
        history is null || max <= 0
            ? []
            : [.. history
                .Where(m => (m.Role == ChatRole.User || m.Role == ChatRole.Assistant) && !string.IsNullOrWhiteSpace(m.Text))
                .TakeLast(max)
                .Select(m => new HistoryItem(m.Role == ChatRole.Assistant ? "assistant" : "user", Cut(m.Text, MaxHistoryItemLength)))];

    /// <summary>A text cut to a length, without splitting a surrogate pair.</summary>
    /// <param name="text">Text.</param>
    /// <param name="max">Most characters.</param>
    internal static string Cut(string text, int max)
    {
        if (text.Length <= max)
        {
            return text;
        }

        int length = char.IsHighSurrogate(text[max - 1]) ? max - 1 : max;
        return text[..length];
    }

    private int MaxHistory()
    {
        foreach ((string key, AgentSettings settings) in catalog.CurrentValue.Agents)
        {
            if (string.Equals(settings.EffectiveRouteName(key), GestioneSollecitiModule.RouteName, StringComparison.OrdinalIgnoreCase))
            {
                return settings.MaxHistoryMessagesFromContext;
            }
        }

        return DefaultHistoryMessages;
    }

    private async Task CancelPendingAsync(WorkflowRunOwner owner, string conversationKey, CancellationToken cancellationToken)
    {
        for (int i = 0; i < MaxCancelledRuns; i++)
        {
            WorkflowRun? pending = await runs.FindPendingAsync(owner, conversationKey, cancellationToken).ConfigureAwait(false);
            if (pending is null || !string.Equals(pending.WorkflowId, GestioneSollecitiModule.WorkflowId, StringComparison.Ordinal))
            {
                return;
            }

            HitlRunResult cancelled = await runner.CancelAsync(owner, pending.RunId, cancellationToken).ConfigureAwait(false);
            LogPendingCancelled(pending.RunId, cancelled.Outcome);
            if (cancelled.Outcome != HitlRunOutcome.Cancelled)
            {
                return;
            }
        }
    }

    private async Task<(NetaCreditToolResult Result, bool Failed)> TurnAsync(string? runId, Func<CancellationToken, Task<HitlRunResult>> run, CancellationToken cancellationToken)
    {
        int timeoutSeconds = options.CurrentValue.TurnTimeoutSeconds;
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

        try
        {
            HitlRunResult result = await run(timeout.Token).ConfigureAwait(false);
            if (result.Outcome == HitlRunOutcome.Failed)
            {
                LogRunError(result.Run?.RunId ?? runId ?? "-", result.ErrorCode ?? "-");
            }

            return (SollecitiResultMapper.Map(result, runId, ledger.Snapshot()), result.Outcome == HitlRunOutcome.Failed);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            LogTimeout(runId ?? "-", timeoutSeconds);
            return (SollecitiResultMapper.Failed(runId, TimeoutCode, ledger.Snapshot()), true);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogFailed(ex.GetType().Name, runId ?? "-");
            return (SollecitiResultMapper.Failed(runId, FailedCode, ledger.Snapshot()), true);
        }
    }

    // Card §2 and test-hooks.portal_contract: every answer of a turn of the process carries the report of the steps, with «Attesa dell'operatore» for a run that waits.
    private async Task<NetaCreditToolResult> WithStepsAsync(NetaCreditToolResult result, string conversationKey, bool newRun, CancellationToken cancellationToken)
    {
        if (result.WorkflowState is not ("pending" or "completed" or "cancelled"))
        {
            return result;
        }

        if (result.WorkflowState == "pending")
        {
            stepLog.Add(StepKind.Human, "Attesa dell'operatore", result.Pending?.Kind == NetaPendingRequestKinds.Approval ? "conferma della proposta" : "scelta tra le opzioni");
        }

        string report = await trail.RecordAsync(conversationKey, newRun, stepLog.Snapshot(), cancellationToken).ConfigureAwait(false);
        return result with { Attachments = [ToolAttachment.FromText(StepsReport.AttachmentType, report)] };
    }

    private NetaCreditToolResult Stale(string? runId, string errorCode) => SollecitiResultMapper.Stale(runId, errorCode, ledger.Snapshot());

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "A pending run of the reminders was closed by a new request. RunId {RunId} Outcome {Outcome}")]
    private partial void LogPendingCancelled(string runId, HitlRunOutcome outcome);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "The reminders workflow exceeded {TimeoutSeconds} seconds in a turn. RunId {RunId}")]
    private partial void LogTimeout(string runId, int timeoutSeconds);

    [LoggerMessage(EventId = 3, Level = LogLevel.Error, Message = "The reminders workflow failed with {ExceptionType}. RunId {RunId}")]
    private partial void LogFailed(string exceptionType, string runId);

    [LoggerMessage(EventId = 4, Level = LogLevel.Warning, Message = "The run could not be read after a failed confirmation ({ExceptionType}): the outcome is reported as unknown. RunId {RunId}")]
    private partial void LogRunNotReadable(string exceptionType, string runId);

    [LoggerMessage(EventId = 5, Level = LogLevel.Warning, Message = "The confirmation turn failed after the registration started ({ErrorCode}): the outcome is reported as unknown. RunId {RunId}")]
    private partial void LogOutcomeUnknown(string runId, string errorCode);

    [LoggerMessage(EventId = 6, Level = LogLevel.Warning, Message = "The reminders workflow ended with code {ErrorCode}. RunId {RunId}")]
    private partial void LogRunError(string runId, string errorCode);
}

/// <summary>Turns the outcomes of the engine and the results of the workflow into the result of the tool (card §3.5, §11 <c>engine</c>, H2 <c>actions</c>).</summary>
internal static class SollecitiResultMapper
{
    /// <summary>The route kind of the results of the workflow.</summary>
    public static string RouteKind => NetaCreditRouteKinds.ForWorkflow(GestioneSollecitiModule.WorkflowId);

    /// <summary>The result of an outcome of the engine.</summary>
    /// <param name="result">Outcome of the engine.</param>
    /// <param name="runId">Run, when the outcome has none.</param>
    /// <param name="usage">Consumption of the turn.</param>
    public static NetaCreditToolResult Map(HitlRunResult result, string? runId, IReadOnlyList<StepUsage> usage)
    {
        ArgumentNullException.ThrowIfNull(result);
        string? id = result.Run?.RunId ?? runId;

        switch (result.Outcome)
        {
            case HitlRunOutcome.Pending when result.Request is { } request && result.Run is { Pending: { } pending } run:
                if (request.TryGetDataAs(out ApprovalRequest? approval) && approval is not null)
                {
                    return Approval(approval, run, pending.RequestId, usage);
                }

                if (result.Pending is { } choice)
                {
                    return Base(id, usage) with
                    {
                        Message = choice.Question ?? string.Empty,
                        WorkflowState = "pending",
                        PendingQuestion = choice.Question,
                        ContentType = NetaToolContentTypes.UserChoice,
                        Pending = choice,
                    };
                }

                return Failed(id, "workflow-failed", usage);

            case HitlRunOutcome.Completed when result.Output is SollecitiResult done:
                return FromResult(done, id, usage);

            case HitlRunOutcome.Completed:
                return Failed(id, "workflow-failed", usage);

            case HitlRunOutcome.Cancelled:
                return Base(id, usage) with { Message = SollecitiTexts.Cancelled, WorkflowState = "cancelled", Outcome = nameof(SollecitiFinal.Cancelled) };

            case HitlRunOutcome.Expired:
                return Base(id, usage) with
                {
                    Message = SollecitiTexts.EngineExpired,
                    WorkflowState = "expired",
                    ErrorCode = result.ErrorCode ?? HitlErrorCodes.Expired,
                    ErrorMessage = "The pending request expired: nothing was registered.",
                };

            case HitlRunOutcome.Failed:
                return Failed(id, result.ErrorCode ?? "workflow-failed", usage);

            default:
                return Stale(id, result.ErrorCode ?? (result.Outcome == HitlRunOutcome.NotFound ? "not-found" : HitlErrorCodes.NotPending), usage);
        }
    }

    /// <summary>The result of a final state of the workflow.</summary>
    /// <param name="done">Final state.</param>
    /// <param name="runId">Run.</param>
    /// <param name="usage">Consumption of the turn.</param>
    public static NetaCreditToolResult FromResult(SollecitiResult done, string? runId, IReadOnlyList<StepUsage> usage) =>
        Base(runId, usage) with
        {
            Message = done.Text,
            WorkflowState = done.State,
            Outcome = done.Outcome,
            ErrorCode = done.ErrorCode,
            ErrorMessage = done.ErrorCode is null ? null : SollecitiTexts.ErrorMessage,
        };

    /// <summary>The result of a failed turn or run (card, <c>engine.failed</c> and <c>engine.timeout</c>).</summary>
    /// <param name="runId">Run.</param>
    /// <param name="errorCode">Error code.</param>
    /// <param name="usage">Consumption of the turn.</param>
    public static NetaCreditToolResult Failed(string? runId, string errorCode, IReadOnlyList<StepUsage> usage) =>
        Base(runId, usage) with
        {
            Message = SollecitiTexts.EngineFailed,
            WorkflowState = "failed",
            ErrorCode = errorCode,
            ErrorMessage = "The process did not complete: nothing was registered.",
        };

    /// <summary>The result of an answer that no longer matches the pending request (card, <c>engine.stale</c>).</summary>
    /// <param name="runId">Run.</param>
    /// <param name="errorCode">Error code of the engine.</param>
    /// <param name="usage">Consumption of the turn.</param>
    public static NetaCreditToolResult Stale(string? runId, string errorCode, IReadOnlyList<StepUsage> usage) =>
        Base(runId, usage) with
        {
            Message = SollecitiTexts.EngineStale,
            WorkflowState = "failed",
            ErrorCode = errorCode,
            ErrorMessage = "The answer does not match the pending request: nothing changed.",
        };

    /// <summary>The actions of the approval (card, H2 <c>actions</c>): Conferma, Annulla and one per other channel while corrections are left.</summary>
    /// <param name="request">Request of the approval port.</param>
    public static IReadOnlyList<NetaPendingAction> Actions(ApprovalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        List<NetaPendingAction> actions =
        [
            new() { Id = NetaPendingActionIds.Approve, Label = SollecitiTexts.ConfirmLabel },
            new() { Id = NetaPendingActionIds.Reject, Label = SollecitiTexts.CancelLabel },
        ];
        if (request.Proposal.IsReminder && !request.CorrectionsExhausted)
        {
            actions.AddRange(SollecitiChannels.All
                .Where(c => !string.Equals(c, request.Proposal.Channel, StringComparison.Ordinal))
                .Select(c => new NetaPendingAction { Id = NetaCreditActionIds.ChannelPrefix + c, Label = "Usa " + SollecitiTexts.ChannelLabel(c) }));
        }

        return actions;
    }

    private static NetaCreditToolResult Approval(ApprovalRequest approval, WorkflowRun run, string requestId, IReadOnlyList<StepUsage> usage)
    {
        string text = SollecitiTexts.Proposal(approval);
        NetaPendingRequest pending = new()
        {
            RunId = run.RunId,
            RequestId = requestId,
            Kind = NetaPendingRequestKinds.Approval,
            ProposalVersion = approval.ProposalVersion,
            ExpiresAt = run.ExpiresAt,
            AcceptsText = true,
            Actions = Actions(approval),
            ApprovalTool = GestioneSollecitiModule.RegisterReminderTool,
            ApprovalTitle = approval.Proposal.IsReminder ? SollecitiTexts.ApprovalTitleReminder : SollecitiTexts.ApprovalTitleNone,
            Question = text,
        };

        return Base(run.RunId, usage) with
        {
            Message = text,
            WorkflowState = "pending",
            PendingQuestion = text,
            ContentType = NetaToolContentTypes.WorkflowPending,
            Pending = pending,
        };
    }

    private static NetaCreditToolResult Base(string? runId, IReadOnlyList<StepUsage> usage) => new()
    {
        Message = string.Empty,
        SelectedAgent = GestioneSollecitiModule.RouteName,
        RouteKind = RouteKind,
        RunId = runId,
        Consumption = NetaCreditResults.ConsumptionOf(usage),
    };
}
