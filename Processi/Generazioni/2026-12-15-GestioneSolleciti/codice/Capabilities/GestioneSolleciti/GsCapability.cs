using AI.Framework.Agents.Workflows.Hitl;
using AI.Framework.Agents.Workflows.Runs;
using AI.Framework.Mcp.Contracts.Content;
using AI.Framework.Mcp.Contracts.Workflows;
using AI.Framework.Mcp.Hosting;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using NetaCreditAgent.Contracts;
using NetaCreditAgent.Services;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>
/// The capability «Gestione solleciti» as the turn of the agent sees it: starts a run of <c>gestione-solleciti</c>, answers the request it waits for, approves the proposal for the tool
/// <c>credit_register_reminder</c>, and turns every outcome of the engine into the result of the tool with the consumption and the report of the steps.
/// </summary>
/// <remarks>
/// Tipo: orchestratore deterministico del workflow. Identity: the owner of the run comes from the validated token, never from the text. The ids <c>reject</c> and <c>channel-*</c> of the
/// approval are read by the code; a text never approves. Logs carry only technical identifiers and codes.
/// </remarks>
internal sealed partial class GsCapability(
    HitlWorkflowRunner runner,
    IWorkflowRunStore runs,
    UsageLedger ledger,
    StepLog stepLog,
    IStepsTrail trail,
    IOptionsMonitor<GsWorkflowOptions> options,
    ICallerContext caller,
    ILogger<GsCapability> logger) : INetaCreditCapability
{
    /// <summary>Attachment type of the report of the steps.</summary>
    internal const string StepsReportAttachment = "stepsReport";

    private const string TimeoutCode = "workflow-timeout";
    private const string FailedCode = "workflow-failed";

    private readonly ILogger _logger = logger;

    /// <inheritdoc />
    public CapabilityDescriptor Descriptor => GestioneSollecitiModule.DescriptorValue;

    /// <inheritdoc />
    public Task<NetaCreditToolResult> StartAsync(WorkflowRunOwner owner, string conversationKey, string question, IReadOnlyList<ChatMessage> history, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentException.ThrowIfNullOrWhiteSpace(conversationKey);
        GsTurnMessage input = ToInput(question ?? string.Empty, history ?? []);
        return TurnAsync(conversationKey, newRun: true, null, ct => runner.StartAsync(owner, conversationKey, GsNames.WorkflowId, input, ct), cancellationToken);
    }

    /// <inheritdoc />
    public Task<NetaCreditToolResult> AnswerAsync(WorkflowRunOwner owner, WorkflowRun run, string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(run);
        string answer = (text ?? string.Empty).Trim();

        // The port tells which answer the run can take: an answer of another type would fail the run, so an unknown port changes nothing.
        return run.Pending switch
        {
            { PortId: GsNames.RowChoicePort or GsNames.FallbackPort } pending => TurnAsync(
                run.ConversationKey,
                newRun: false,
                run.RunId,
                ct => runner.ResumeChoiceAsync(owner, new NetaPendingResponse { RunId = run.RunId, RequestId = pending.RequestId, Text = answer }, ct),
                cancellationToken),
            { PortId: GsNames.ApprovalPort, ProposalVersion: { } version } pending => TurnAsync(
                run.ConversationKey,
                newRun: false,
                run.RunId,
                ct => runner.ResumeAsync(owner, run.RunId, pending.RequestId, version, ToApprovalAnswer(answer, version), ct),
                cancellationToken),
            _ => Task.FromResult(Stale(run.RunId, HitlErrorCodes.NotPending)),
        };
    }

    /// <summary>Approves the proposal shown (the button Conferma, through the tool <c>credit_register_reminder</c>): the only way to reach E1.</summary>
    /// <param name="owner">Owner from the validated token.</param>
    /// <param name="run">The run of the owner.</param>
    /// <param name="requestId">Approval request that was confirmed.</param>
    /// <param name="proposalVersion">Version of the proposal the operator saw.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    public async Task<NetaCreditToolResult> ApproveAsync(WorkflowRunOwner owner, WorkflowRun run, string requestId, string proposalVersion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(run);

        // SECURITY: the approval counts only on the approval request; on another port it would be an answer the port cannot take.
        if (run.Pending is not { PortId: GsNames.ApprovalPort })
        {
            return Stale(run.RunId, HitlErrorCodes.NotPending);
        }

        NetaCreditToolResult result = await TurnAsync(
            run.ConversationKey,
            newRun: false,
            run.RunId,
            ct => runner.ResumeAsync(owner, run.RunId, requestId, proposalVersion, new GsApprovalAnswer(GsApprovalActions.Approve, proposalVersion), ct),
            cancellationToken).ConfigureAwait(false);
        if (result.WorkflowState != "failed" || result.ErrorCode == HitlErrorCodes.NotPending || result.Outcome is not null)
        {
            return result;
        }

        // Once E1 started the effect, a failed turn does not mean that nothing was written: the operator is told that the outcome is not known.
        bool mayHaveWritten;
        try
        {
            WorkflowRun? after = await runs.FindAsync(owner, run.RunId, cancellationToken).ConfigureAwait(false);
            mayHaveWritten = after?.Effect is { } effect && effect != run.Effect && effect.OutcomeCode is null or "unknown";
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogRunNotReadable(ex.GetType().Name, run.RunId);
            mayHaveWritten = true;
        }

        return mayHaveWritten
            ? result with { Message = GsTexts.OutcomeUnknown, Outcome = nameof(GsOutcome.OutcomeUnknown), ErrorCode = GsErrorCodes.RegistrationOutcomeUnknown, WorkflowState = "completed" }
            : result;
    }

    /// <summary>The input of the workflow: the text and the last messages of the conversation, cut to the limits of the card.</summary>
    /// <param name="question">Message of the operator.</param>
    /// <param name="history">Messages of the conversation, oldest first.</param>
    internal static GsTurnMessage ToInput(string question, IReadOnlyList<ChatMessage> history) => new(
        Cut(question, GsTurnMessage.MaxTextLength),
        [.. history.Where(m => !string.IsNullOrWhiteSpace(m.Text)).TakeLast(GsTurnMessage.MaxHistory).Select(m => new GsHistoryLine(m.Role.Value, Cut(m.Text, GsTurnMessage.MaxHistoryItemLength)))]);

    /// <summary>What a message of the operator on the approval request is: the ids <c>reject</c> and <c>channel-*</c> of the buttons, otherwise a written text (never an approval).</summary>
    /// <param name="text">Message or id.</param>
    /// <param name="version">Version of the proposal shown.</param>
    internal static GsApprovalAnswer ToApprovalAnswer(string text, string version)
    {
        if (string.Equals(text, NetaPendingActionIds.Reject, StringComparison.Ordinal))
        {
            return new GsApprovalAnswer(GsApprovalActions.Reject, version);
        }

        if (text.StartsWith(NetaCreditActionIds.ChannelPrefix, StringComparison.Ordinal) && GsChannels.IsValid(text[NetaCreditActionIds.ChannelPrefix.Length..]))
        {
            return new GsApprovalAnswer(GsApprovalActions.ChangeChannel, version, text[NetaCreditActionIds.ChannelPrefix.Length..]);
        }

        return new GsApprovalAnswer(GsApprovalActions.Text, version, Text: Cut(text, GsApprovalAnswer.MaxTextLength));
    }

    /// <summary>The approval request for the front-end (card: <c>H2.actions</c>, <c>approval_title</c>, <c>approval_tool</c>).</summary>
    /// <param name="request">The request of the port.</param>
    /// <param name="runId">Run.</param>
    /// <param name="requestId">Request.</param>
    /// <param name="expiresAt">When the run stops waiting.</param>
    internal static NetaPendingRequest ToPending(GsApprovalRequest request, string runId, string requestId, DateTimeOffset? expiresAt)
    {
        List<NetaPendingAction> actions =
        [
            new() { Id = NetaPendingActionIds.Approve, Label = GsTexts.ApproveLabel },
            new() { Id = NetaPendingActionIds.Reject, Label = GsTexts.RejectLabel },
        ];
        if (request.Proposal.IsReminder && !request.CorrectionsExhausted)
        {
            actions.AddRange(GsChannels.All
                .Where(c => !string.Equals(c, request.Proposal.Channel, StringComparison.Ordinal))
                .Select(c => new NetaPendingAction { Id = NetaCreditActionIds.ChannelPrefix + c, Label = GsTexts.UseChannel(c) }));
        }

        return new NetaPendingRequest
        {
            RunId = runId,
            RequestId = requestId,
            Kind = NetaPendingRequestKinds.Approval,
            ProposalVersion = request.ProposalVersion,
            ExpiresAt = expiresAt,
            AcceptsText = true,
            Actions = actions,
            ApprovalTool = GsNames.RegisterReminderTool,
            ApprovalTitle = request.Proposal.IsReminder ? GsTexts.ApprovalTitleReminder : GsTexts.ApprovalTitleNone,
        };
    }

    /// <summary>The result of the tool for an outcome of the engine.</summary>
    /// <param name="runId">Run, when known.</param>
    /// <param name="result">Outcome of the engine.</param>
    internal static NetaCreditToolResult Map(string? runId, HitlRunResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        string? id = result.Run?.RunId ?? runId;
        switch (result.Outcome)
        {
            case HitlRunOutcome.Pending when result.Pending is { } choice:
                return Base(id, choice.Question ?? string.Empty, "pending") with { PendingQuestion = choice.Question, ContentType = NetaToolContentTypes.UserChoice, Pending = choice };

            case HitlRunOutcome.Pending when result.Request is { } request && result.Run is { Pending: { } pending }
                && request.TryGetDataAs(out GsApprovalRequest? approval) && approval is not null:
                string text = GsTexts.Approval(approval);
                return Base(id, text, "pending") with
                {
                    PendingQuestion = text,
                    ContentType = NetaToolContentTypes.WorkflowPending,
                    Pending = ToPending(approval, id!, pending.RequestId, result.Run.ExpiresAt),
                };

            case HitlRunOutcome.Completed when result.Output is GsResult done:
                bool cancelled = done.Outcome == GsOutcome.Cancelled && done.ErrorCode is null;
                return Base(id, done.Text, cancelled ? "cancelled" : "completed") with
                {
                    Outcome = done.Outcome.ToString(),
                    ErrorCode = done.ErrorCode,
                    ErrorMessage = done.ErrorCode is null ? null : $"The process ended with {done.ErrorCode}.",
                };

            case HitlRunOutcome.Cancelled:
                return Base(id, GsTexts.Cancelled, "cancelled") with { Outcome = nameof(GsOutcome.Cancelled) };

            case HitlRunOutcome.Expired:
                return Base(id, GsTexts.Expired, "expired") with { ErrorCode = result.ErrorCode ?? HitlErrorCodes.Expired, ErrorMessage = "The run is no longer waiting." };

            case HitlRunOutcome.Failed or HitlRunOutcome.Pending or HitlRunOutcome.Completed:
                return Failed(id, result.ErrorCode ?? FailedCode);

            default:
                return Stale(id, result.ErrorCode ?? (result.Outcome == HitlRunOutcome.NotFound ? "not-found" : HitlErrorCodes.NotPending));
        }
    }

    /// <summary>The result of an answer that does not refer to what the run waits for: nothing changed.</summary>
    /// <param name="runId">Run.</param>
    /// <param name="errorCode">Code of the engine.</param>
    internal static NetaCreditToolResult Stale(string? runId, string errorCode) =>
        Base(runId, GsTexts.StaleAnswer, "failed") with { ErrorCode = errorCode, ErrorMessage = "The answer does not refer to the pending request of the run." };

    private static NetaCreditToolResult Failed(string? runId, string errorCode) =>
        Base(runId, GsTexts.Failed, "failed") with { ErrorCode = errorCode, ErrorMessage = "The process could not complete the turn." };

    private static NetaCreditToolResult Base(string? runId, string message, string state) => new()
    {
        Message = message,
        SelectedAgent = GsNames.RouteName,
        RouteKind = NetaCreditRouteKinds.ForWorkflow(GsNames.WorkflowId),
        RunId = runId,
        WorkflowState = state,
    };

    private async Task<NetaCreditToolResult> TurnAsync(string conversationKey, bool newRun, string? runId, Func<CancellationToken, Task<HitlRunResult>> turn, CancellationToken cancellationToken)
    {
        int timeoutSeconds = options.CurrentValue.TurnTimeoutSeconds;
        NetaCreditToolResult result;
        using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeout.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));
            try
            {
                result = Map(runId, await turn(timeout.Token).ConfigureAwait(false));
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                LogTimeout(runId ?? "-", timeoutSeconds);
                result = Failed(runId, TimeoutCode);
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not McpException)
            {
                LogFailed(ex.GetType().Name, runId ?? "-", caller.CorrelationId);
                result = Failed(runId, FailedCode);
            }
        }

        string report = await trail.RecordAsync(conversationKey, newRun, stepLog.Snapshot(), cancellationToken).ConfigureAwait(false);
        return result with
        {
            Consumption = NetaCreditResults.ConsumptionOf(ledger.Snapshot()),
            Attachments = [ToolAttachment.FromText(StepsReportAttachment, report)],
        };
    }

    private static string Cut(string? text, int max)
    {
        string value = text ?? string.Empty;
        return value.Length <= max ? value : value[..max];
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "The workflow gestione-solleciti failed with {ExceptionType}. RunId {RunId} CorrelationId {CorrelationId}")]
    private partial void LogFailed(string exceptionType, string runId, string correlationId);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "The workflow gestione-solleciti exceeded {TimeoutSeconds} seconds in a turn. RunId {RunId}")]
    private partial void LogTimeout(string runId, int timeoutSeconds);

    [LoggerMessage(EventId = 3, Level = LogLevel.Warning, Message = "The run could not be read after a failed approval ({ExceptionType}): the outcome is reported as unknown. RunId {RunId}")]
    private partial void LogRunNotReadable(string exceptionType, string runId);
}
