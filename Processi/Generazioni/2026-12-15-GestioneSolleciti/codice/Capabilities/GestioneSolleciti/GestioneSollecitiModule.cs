using AI.Framework.Agents.Workflows.Hitl;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>
/// The registration of the capability «Gestione solleciti» (card <c>GestioneSolleciti.scheda.md</c>, version 0.6): its descriptor, the workflow <c>gestione-solleciti</c> version 1 on the engine of
/// <c>AI.Framework.Agents.Workflows</c>, the source of the figures of D3, and the tool <c>credit_register_reminder</c>.
/// </summary>
public sealed class GestioneSollecitiModule : INetaCreditCapabilityModule
{
    /// <summary>The descriptor of the capability.</summary>
    internal static readonly CapabilityDescriptor DescriptorValue = new(
        RouteName: GsNames.RouteName,
        Label: "Gestione solleciti",
        Alias: "solleciti",
        ScopeDestination: "reminders",
        WorkflowId: GsNames.WorkflowId,
        Offer: "la preparazione di un sollecito per un cliente con scaduto",
        Purpose: "preparare un sollecito per un cliente con scaduto",
        ExampleRequest: "«Sollecita il cliente ABC123»",
        InstructionIds: [GsNames.IntakeAgent, GsNames.CorrectionAgent, GsNames.DomainInstructions, GsNames.CriteriaInstructions]);

    /// <inheritdoc />
    public CapabilityDescriptor Descriptor => DescriptorValue;

    /// <inheritdoc />
    public void AddServices(IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        IConfigurationSection section = configuration.GetSection(GsWorkflowOptions.SectionName);
        services.AddOptions<GsWorkflowOptions>().Bind(section).ValidateDataAnnotations().ValidateOnStart();
        GsWorkflowOptions limits = section.Get<GsWorkflowOptions>() ?? new GsWorkflowOptions();
        services.AddNetaWorkflows(limits.ToRunLimits());
        services.AddNetaWorkflow(GsNames.WorkflowId, GsNames.WorkflowVersion, GsWorkflow.Build);

        services.AddSingleton<IGsFactSource, GsDemoFactSource>();
        services.AddScoped<GsCapability>();
        services.AddScoped<INetaCreditCapability>(sp => sp.GetRequiredService<GsCapability>());
        services.AddScoped<IGsReminderConfirmation, GsReminderConfirmation>();
    }

    /// <inheritdoc />
    public void AddTools(IMcpServerBuilder mcp)
    {
        ArgumentNullException.ThrowIfNull(mcp);
        mcp.WithTools<GsReminderMcpTools>();
    }
}
