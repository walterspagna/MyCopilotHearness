using System.ComponentModel;
using System.Text.RegularExpressions;
using AI.Framework.Agents.Workflows.Runs;
using AI.Framework.Conversations.Core.Turns;
using AI.Framework.Mcp.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using NetaCreditAgent.Contracts;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>The confirmation of a proposal: the only caller of the approval of H2 (card: tool <c>credit_register_reminder</c>).</summary>
public interface IGsReminderConfirmation
{
    /// <summary>Resumes the run on its approval request with the confirmation of the operator.</summary>
    /// <param name="runId">Run.</param>
    /// <param name="requestId">Approval request that was confirmed.</param>
    /// <param name="proposalVersion">Version of the proposal the operator saw.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    /// <exception cref="McpException">An identifier is not valid, or the caller has no tenant, user or run owner.</exception>
    Task<NetaCreditToolResult> ConfirmAsync(string runId, string requestId, string proposalVersion, CancellationToken cancellationToken = default);
}

/// <summary>
/// Confirmation of the proposal with the structured action of the front-end. The run is read for the owner of the token, so a run of someone else does not exist for the caller; the engine accepts the
/// answer only for the pending request and the proposal version shown, once. The audit records who called, never data of the customer.
/// </summary>
/// <remarks>Tipo: deterministico, scrittura attraverso E1. Identity: tenant and user from <see cref="ICallerContext"/>, the owner of the run from the portal token.</remarks>
internal sealed partial class GsReminderConfirmation(
    GsCapability capability,
    IWorkflowRunStore runs,
    IConversationOwnerProvider owners,
    ICallerContext caller,
    ILogger<GsReminderConfirmation> logger) : IGsReminderConfirmation
{
    private readonly ILogger _logger = logger;

    /// <inheritdoc />
    public async Task<NetaCreditToolResult> ConfirmAsync(string runId, string requestId, string proposalVersion, CancellationToken cancellationToken = default)
    {
        GsConfirmationValidator.EnsureValid(runId, requestId, proposalVersion);

        // SECURITY: nothing is read or written without a tenant and a user from the validated token; a service-to-service call never owns a run.
        Guid tenantId = caller.RequireTenantId();
        Guid userId = caller.RequireUserId();
        ConversationOwner? owner;
        try
        {
            owner = owners.GetOwner();
        }
        catch (ConversationIdentityException)
        {
            throw new McpException("The request has no user that can own a reminder.");
        }

        if (owner is null or { IsSystemOrS2S: true })
        {
            throw new McpException("The request has no user that can own a reminder.");
        }

        WorkflowRunOwner runOwner = new(owner.TenantId, owner.UserId);
        WorkflowRun? run = await runs.FindAsync(runOwner, runId, cancellationToken).ConfigureAwait(false);
        NetaCreditToolResult result = run is null
            ? GsCapability.Stale(runId, "not-found")
            : await capability.ApproveAsync(runOwner, run, requestId, proposalVersion, cancellationToken).ConfigureAwait(false);

        LogAudit(GsNames.RegisterReminderTool, tenantId, userId, runId, result.WorkflowState ?? "none", result.Outcome ?? "none", result.ErrorCode ?? "none");
        return result;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "gestione-solleciti.confirmation Tool {Tool} TenantId {TenantId} UserId {UserId} RunId {RunId} State {State} Outcome {Outcome} ErrorCode {ErrorCode}")]
    private partial void LogAudit(string tool, Guid tenantId, Guid userId, string runId, string state, string outcome, string errorCode);
}

/// <summary>Checks the identifiers of the confirmation before anything is read.</summary>
internal static partial class GsConfirmationValidator
{
    [GeneratedRegex("^[A-Za-z0-9_-]{1,100}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex Identifier();

    [GeneratedRegex("^v[0-9]{1,6}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex Version();

    /// <summary>Throws when an identifier is not valid.</summary>
    /// <param name="runId">Run.</param>
    /// <param name="requestId">Request.</param>
    /// <param name="proposalVersion">Version.</param>
    /// <exception cref="McpException">An identifier is missing or not valid.</exception>
    public static void EnsureValid(string? runId, string? requestId, string? proposalVersion)
    {
        if (runId is null || !Identifier().IsMatch(runId))
        {
            throw new McpException("runId is required and must be the identifier of the pending request.");
        }

        if (requestId is null || !Identifier().IsMatch(requestId))
        {
            throw new McpException("requestId is required and must be the identifier of the pending request.");
        }

        if (proposalVersion is null || !Version().IsMatch(proposalVersion))
        {
            throw new McpException("proposalVersion is required and must be the version of the pending request, such as v1.");
        }
    }
}

/// <summary>Tool that registers the reminder the operator confirmed (card §8, <c>credit_register_reminder</c>).</summary>
/// <remarks>
/// Registered only with the persistent conversations on: the workflow keeps its run in the tenant store. Identity: tenant and user from the validated token; no identity parameter exists. Effects: it writes, so
/// it is destructive; a repeated call with the same identifiers registers nothing more (the request is single use and the write has the idempotency key of the run and the version), so it is idempotent.
/// Called by the portal on the button Conferma of the approval request, never by the model.
/// </remarks>
/// <param name="confirmation">Confirmation of the proposal.</param>
[McpServerToolType]
public sealed class GsReminderMcpTools(IGsReminderConfirmation confirmation)
{
    /// <summary>Description of the tool.</summary>
    internal const string Description =
        "Registers the collection reminder that the operator confirmed on a proposal of the reminders process. "
        + "Use only after the operator pressed the confirm action of the interface on that proposal, passing the identifiers of that pending request: never because of a free text, and never to repeat a reminder already registered. "
        + "Registers at most once per proposal and only if the state of the customer is still the one the proposal rests on. "
        + "Returns the outcome (registered with its reference, no action, conflict, rejected, outcome unknown) and the state of the run.";

    /// <summary>Registers the confirmed reminder.</summary>
    /// <param name="runId">Identifier of the run, from the pending request.</param>
    /// <param name="requestId">Approval request that was confirmed, from the pending request.</param>
    /// <param name="proposalVersion">Version of the proposal the operator saw, from the pending request.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    /// <returns>The outcome, or why nothing was registered.</returns>
    /// <exception cref="McpException">An identifier is not valid, or the tenant, the user or the owner of the run are missing.</exception>
    /// <remarks>Tool MCP: <c>credit_register_reminder</c>. Annotation: not read-only, destructive, idempotent, open world. Agente MAF: none, the node E1 of <c>gestione-solleciti</c>.</remarks>
    [McpServerTool(Name = GsNames.RegisterReminderTool, Title = "Registra sollecito", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true, UseStructuredContent = true, OutputSchemaType = typeof(NetaCreditToolResult))]
    [Description(Description)]
    public Task<NetaCreditToolResult> RegisterReminderAsync(
        [Description("Identifier of the run, from the pending request. Required.")] string runId,
        [Description("Identifier of the approval request that was confirmed, from the pending request. Single use. Required.")] string requestId,
        [Description("Version of the proposal the operator saw, from the pending request (for example v1). Required.")] string proposalVersion,
        CancellationToken cancellationToken = default) =>
        confirmation.ConfirmAsync(runId, requestId, proposalVersion, cancellationToken);
}
