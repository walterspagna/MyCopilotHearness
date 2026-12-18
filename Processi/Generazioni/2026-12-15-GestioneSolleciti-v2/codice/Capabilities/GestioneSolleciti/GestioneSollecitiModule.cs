using System.ComponentModel;
using System.Text.RegularExpressions;
using AI.Framework.Agents.Workflows.Hitl;
using AI.Framework.Agents.Workflows.Runs;
using AI.Framework.Conversations.Core.Turns;
using AI.Framework.Mcp.Hosting;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using NetaCreditAgent.Contracts;
using NetaCreditAgent.Conversations;
using NetaCreditAgent.Domain.Credit;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>
/// The registration of the capability «Gestione solleciti» (card, block <c>descriptor</c>): the engine of the runs with the limits of the card, the workflow with id and version of <c>meta</c>,
/// the nodes, the capability and the tool of the write.
/// </summary>
public sealed class GestioneSollecitiModule : INetaCreditCapabilityModule
{
    /// <summary>Route of the capability (card, <c>meta.capability</c>).</summary>
    public const string RouteName = "CreditGestioneSollecitiAgent";

    /// <summary>Workflow id (card, <c>meta.workflow_id</c>).</summary>
    public const string WorkflowId = "gestione-solleciti";

    /// <summary>Workflow version (card, <c>meta.workflow_version</c>).</summary>
    public const int WorkflowVersion = 2;

    /// <summary>Tool of the write, called by the portal on the button Conferma of H2.</summary>
    public const string RegisterReminderTool = "credit_register_reminder";

    /// <summary>The descriptor of the card.</summary>
    internal static readonly CapabilityDescriptor DescriptorValue = new(
        RouteName,
        "Gestione solleciti",
        "solleciti",
        "reminders",
        WorkflowId,
        "la gestione del sollecito di un cliente scaduto",
        "gestire il sollecito di un cliente",
        "di quale cliente scaduto vuoi gestire il sollecito",
        [IntakeInterpreter.AgentId, CorrectionInterpreter.AgentId, ProposalReasoningExecutor.DomainInstructionsId, ProposalReasoningExecutor.CriteriaInstructionsId]);

    /// <inheritdoc />
    public CapabilityDescriptor Descriptor => DescriptorValue;

    /// <inheritdoc />
    /// <remarks>The engine of the runs takes the limits of the first capability that registers it: a known limit of the platform (card §2).</remarks>
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<SollecitiWorkflowOptions>().Bind(configuration.GetSection(SollecitiWorkflowOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        SollecitiWorkflowOptions limits = configuration.GetSection(SollecitiWorkflowOptions.SectionName).Get<SollecitiWorkflowOptions>() ?? new SollecitiWorkflowOptions();
        services.AddNetaWorkflows(limits.ToRunLimits());
        services.AddNetaWorkflow(WorkflowId, WorkflowVersion, SollecitiWorkflow.Build);

        services.TryAddSingleton<CreditReadTools>();
        services.TryAddSingleton<SollecitiFactSource>();
        services.TryAddSingleton<IntakeInterpreter>();
        services.TryAddSingleton<CorrectionInterpreter>();
        services.AddScoped<SollecitiNodeServices>();
        services.AddScoped<SollecitiCapability>();
        services.AddScoped<INetaCreditCapability>(sp => sp.GetRequiredService<SollecitiCapability>());
        services.AddScoped<ReminderConfirmation>();
    }

    /// <inheritdoc />
    public void AddTools(IMcpServerBuilder mcp) => mcp.WithTools<GestioneSollecitiMcpTools>();
}

/// <summary>
/// Confirmation of the proposal with the structured action of the portal: the only caller of the approval of H2. The run is read for the owner of the token; the engine accepts the answer only for the
/// pending request and the version shown, once. The audit records run, outcome and code, never data of the customer.
/// </summary>
/// <remarks>Tipo: deterministico, nessun LLM, scrittura (through E1). Identity: tenant and user from <see cref="ICallerContext"/>; the owner of the run from the portal token.</remarks>
internal sealed partial class ReminderConfirmation(SollecitiCapability capability, IConversationOwnerProvider owners, ICallerContext caller, ILogger<ReminderConfirmation> logger)
{
    [GeneratedRegex("^[A-Za-z0-9-]{1,64}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex RunIdPattern();

    [GeneratedRegex(@"^[A-Za-z0-9_.:\-]{1,128}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex RequestIdPattern();

    [GeneratedRegex("^v[0-9]{1,6}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex VersionPattern();

    /// <summary>Confirms the proposal.</summary>
    /// <param name="runId">Run of the pending request.</param>
    /// <param name="requestId">Approval request that was confirmed.</param>
    /// <param name="proposalVersion">Version the operator saw.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    /// <exception cref="McpException">An identifier is not valid, or the caller has no tenant, user or owner.</exception>
    public async Task<NetaCreditToolResult> ConfirmAsync(string runId, string requestId, string proposalVersion, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(runId) || !RunIdPattern().IsMatch(runId)
            || string.IsNullOrEmpty(requestId) || !RequestIdPattern().IsMatch(requestId)
            || string.IsNullOrEmpty(proposalVersion) || !VersionPattern().IsMatch(proposalVersion))
        {
            throw new McpException("runId, requestId and proposalVersion must be the identifiers of the pending request.");
        }

        // SECURITY: nothing is read or written without a tenant and a user from the validated token; a service call never owns a run.
        Guid tenantId = caller.RequireTenantId();
        Guid userId = caller.RequireUserId();
        ConversationOwner? owner;
        try
        {
            owner = owners.GetOwner();
        }
        catch (ConversationIdentityException)
        {
            owner = null;
        }

        if (owner is null or { IsSystemOrS2S: true })
        {
            throw new McpException("The request has no user that can confirm a reminder.");
        }

        NetaCreditToolResult result = await capability.ConfirmAsync(new WorkflowRunOwner(owner.TenantId, owner.UserId), runId, requestId, proposalVersion, cancellationToken).ConfigureAwait(false);
        LogAudit(tenantId, userId, runId, result.WorkflowState ?? "-", result.Outcome ?? "none", result.ErrorCode ?? "none");
        return result;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "credit.reminder.confirmation TenantId {TenantId} UserId {UserId} RunId {RunId} State {State} Outcome {Outcome} ErrorCode {ErrorCode}")]
    private partial void LogAudit(Guid tenantId, Guid userId, string runId, string state, string outcome, string errorCode);
}

/// <summary>MCP surface of the capability: the tool of the write, called by the portal when the operator clicks Conferma on the proposal.</summary>
/// <remarks>
/// Tool MCP: <c>credit_register_reminder</c>. API a valle: <c>reminder_store.register</c> (demonstration source; tomorrow the registration API of the product). Identity: tenant and user from the
/// validated token; no identity parameter. Annotation: destructive, idempotent (one registration per proposal version), open world. Never called by a model.
/// </remarks>
/// <param name="confirmation">Confirmation of the proposal.</param>
[McpServerToolType]
internal sealed class GestioneSollecitiMcpTools(ReminderConfirmation confirmation)
{
    /// <summary>Registers the reminder the operator confirmed.</summary>
    /// <param name="runId">Identifier of the run, from the pending request.</param>
    /// <param name="requestId">Approval request that was confirmed, from the pending request.</param>
    /// <param name="proposalVersion">Version of the proposal the operator saw, from the pending request.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    [McpServerTool(Name = GestioneSollecitiModule.RegisterReminderTool, Title = "Registra sollecito", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = true, UseStructuredContent = true, OutputSchemaType = typeof(NetaCreditToolResult))]
    [Description(
        "Registers the collection reminder that the operator confirmed on a proposal of netacredit_get_answer. "
        + "Use only when the operator clicks Conferma on a pending approval (contentType workflowPending, approvalTool credit_register_reminder), with runId, requestId and proposalVersion copied from that pending request; "
        + "never because of a written yes and never on the initiative of a model. "
        + "The reminder is registered once per proposal version and only if the state of the customer did not change: a repeated call does not register again. "
        + "Returns the outcome (Registered, NoAction, Conflict, Rejected, OutcomeUnknown, AlreadyAttempted), the state of the process and the text for the operator.")]
    public async Task<CallToolResult> RegisterReminderAsync(
        [Description("Identifier of the run, from the pending request.")] string runId,
        [Description("Approval request that was confirmed, from the pending request.")] string requestId,
        [Description("Version of the proposal the operator saw, from the pending request, for example 'v1'.")] string proposalVersion,
        CancellationToken cancellationToken = default) =>
        DelegatedNetaCreditRunner.AsToolResult(await confirmation.ConfirmAsync(runId, requestId, proposalVersion, cancellationToken).ConfigureAwait(false));
}
