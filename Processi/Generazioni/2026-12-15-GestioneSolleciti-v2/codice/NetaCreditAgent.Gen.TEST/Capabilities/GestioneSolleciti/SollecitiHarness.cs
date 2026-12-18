using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using AI.Framework.Agents.Core;
using AI.Framework.Agents.Core.Clients;
using AI.Framework.Agents.Core.Instructions;
using AI.Framework.Agents.Workflows.Checkpointing;
using AI.Framework.Agents.Workflows.Runs;
using AI.Framework.Conversations.TestSupport;
using AI.Framework.Mcp.Hosting;
using Microsoft.Agents.AI.Workflows.Checkpointing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NetaCreditAgent.Capabilities;
using NetaCreditAgent.Capabilities.GestioneSolleciti;
using NetaCreditAgent.Configuration;
using NetaCreditAgent.Contracts;
using NetaCreditAgent.Domain.Credit;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Infrastructure;
using NetaCreditAgent.Reasoning;
using NetaCreditAgent.Reasoning.Node;
using NetaCreditAgent.Reasoning.Plan;
using NetaCreditAgent.Services;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Gen.TEST.Capabilities.GestioneSolleciti;

/// <summary>Models answered from a queue per agent id, with a fixed usage per call.</summary>
internal sealed class ScriptedModels : IAgentChatClientFactory
{
    private readonly ConcurrentDictionary<string, Queue<string>> _replies = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, int> _calls = new(StringComparer.Ordinal);

    public List<(string AgentId, IReadOnlyList<ChatMessage> Messages)> Requests { get; } = [];

    public void Enqueue(string agentId, params string[] replies)
    {
        Queue<string> queue = _replies.GetOrAdd(agentId, _ => new Queue<string>());
        foreach (string reply in replies)
        {
            queue.Enqueue(reply);
        }
    }

    public int Calls(string agentId) => _calls.GetValueOrDefault(agentId);

    public IChatClient Create(string agentId) => new Client(this, agentId);

    public AgentModelInfo Describe(string agentId) => new(agentId, "mini", "test-deployment");

    private sealed class Client(ScriptedModels owner, string agentId) : IChatClient
    {
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
        {
            owner._calls.AddOrUpdate(agentId, 1, (_, n) => n + 1);
            lock (owner.Requests)
            {
                owner.Requests.Add((agentId, [.. messages]));
            }

            string text = owner._replies.TryGetValue(agentId, out Queue<string>? queue) && queue.Count > 0 ? queue.Dequeue() : "boh";
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, text))
            {
                Usage = new UsageDetails { InputTokenCount = 10, OutputTokenCount = 5, TotalTokenCount = 15 },
            });
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}

/// <summary>Results of the reasoning node prepared by the test, with the goals it received.</summary>
internal sealed class ScriptedReasoningNode : IReasoningNodeRunner
{
    private readonly Queue<(NodeOutcome Outcome, StopReason Stop, JsonObject? Output)> _results = new();

    public List<string> Goals { get; } = [];

    public List<int> MaxSteps { get; } = [];

    public void Enqueue(NodeOutcome outcome, JsonObject? output, StopReason stop = StopReason.None) => _results.Enqueue((outcome, stop, output));

    public Task<ReasoningNodeResult<TOutput>> RunAsync<TOutput>(ReasoningNodeSpec<TOutput> spec, ReasoningNodeRequest request, CancellationToken cancellationToken)
        where TOutput : class
    {
        Goals.Add(request.Goal);
        MaxSteps.Add(spec.Limits.MaxSteps);
        (NodeOutcome outcome, StopReason stop, JsonObject? output) = _results.Count > 0 ? _results.Dequeue() : (NodeOutcome.NoOutput, StopReason.None, null);
        TOutput? value = output is null ? null : spec.Parse((JsonObject)output.DeepClone()).Value;
        return Task.FromResult(new ReasoningNodeResult<TOutput>(
            value is null ? NodeOutcome.NoOutput : outcome,
            value,
            stop,
            outcome == NodeOutcome.Verified,
            0,
            [],
            null,
            1,
            0,
            100,
            5,
            new ReasoningTrace(),
            new ReasoningPlan(),
            new LlmUsage(80, 20, 0, 100),
            LlmUsage.Zero));
    }
}

/// <summary>Every agent enabled and routable.</summary>
internal sealed class OpenCatalog : IAgentCatalog
{
    public bool IsEnabled(string agentName) => true;

    public bool IsRoutable(string agentName) => true;

    public int GetMaxOutputTokens(string agentName, int fallback) => fallback;
}

/// <summary>The report of the steps of the turn only.</summary>
internal sealed class TurnStepsTrail : IStepsTrail
{
    public Task<string> RecordAsync(string conversationKey, bool newRun, IReadOnlyList<StepEntry> steps, CancellationToken cancellationToken) =>
        Task.FromResult(StepsReport.First(steps));
}

/// <summary>A source that never answers a registration in time (it waits for the cancellation of the turn).</summary>
internal sealed class HangingReminderStore(IReminderStore inner) : IReminderStore
{
    public Task<CollectionState?> GetStateAsync(Guid tenantId, string customerCode, CancellationToken cancellationToken) => inner.GetStateAsync(tenantId, customerCode, cancellationToken);

    public async Task<ReminderWriteOutcome> RegisterAsync(ReminderRegistration registration, CancellationToken cancellationToken)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return new ReminderWriteOutcome(ReminderWriteStatus.Saved, "never", null);
    }
}

/// <summary>The capability on the real engine with in-memory stores, fake models and a fake reasoning node: one scope per turn of the operator, as the server does.</summary>
internal sealed class SollecitiHarness : IDisposable
{
    public static readonly Guid TenantId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public const string ConversationKey = "conv-1";

    private readonly ServiceProvider _provider;

    public SollecitiHarness(Action<IServiceCollection>? configure = null, Dictionary<string, string?>? settings = null)
    {
        Dictionary<string, string?> values = new()
        {
            ["Workflows:gestione-solleciti:TurnTimeoutSeconds"] = "180",
            ["Workflows:gestione-solleciti:PendingTimeoutMinutes"] = "60",
            ["Workflows:gestione-solleciti:MaxRunDurationMinutes"] = "60",
            ["Workflows:gestione-solleciti:MaxTurns"] = "20",
            ["Workflows:gestione-solleciti:MaxTokens"] = "150000",
            ["AgentCatalog:Agents:CreditGestioneSollecitiAgent:RouteName"] = GestioneSollecitiModule.RouteName,
            ["AgentCatalog:Agents:CreditGestioneSollecitiAgent:Mode"] = "workflow",
            ["AgentCatalog:Agents:CreditGestioneSollecitiAgent:Routable"] = "true",
            ["AgentCatalog:Agents:CreditGestioneSollecitiAgent:MaxHistoryMessagesFromContext"] = "20",
        };
        foreach ((string key, string? value) in settings ?? [])
        {
            values[key] = value;
        }

        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddSingleton(configuration);
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton<IWorkflowRunStore>(Runs);
        services.AddSingleton<ICheckpointStore<JsonElement>>(new InMemoryJsonCheckpointStore());
        services.AddSingleton<IAgentChatClientFactory>(Models);
        services.AddSingleton<IInstructionStore>(new EmbeddedInstructionStore(typeof(GestioneSollecitiModule).Assembly));
        services.AddSingleton(CreditDemoData.Instance);
        services.AddSingleton(Source);
        services.AddSingleton<IReminderStore>(Source);
        services.AddScoped<IAgentCatalog, OpenCatalog>();
        services.AddSingleton(new CapabilityDirectory([GestioneSollecitiModule.DescriptorValue]));
        services.AddSingleton<IReasoningNodeRunner>(Node);
        services.AddOptions<ReasoningLoopOptions>();
        services.AddOptions<AgentCatalogOptions>().Bind(configuration.GetSection(AgentCatalogOptions.SectionName));
        services.AddScoped<UsageLedger>();
        services.AddScoped<StepLog>();
        services.AddScoped<IStepsTrail, TurnStepsTrail>();
        services.AddSingleton<ICallerContext>(new DevelopmentCallerContext(TenantId, UserId));
        new GestioneSollecitiModule().AddServices(services, configuration);
        configure?.Invoke(services);
        _provider = services.BuildServiceProvider();
    }

    public ManualTimeProvider Clock { get; } = new();

    public InMemoryWorkflowRunStore Runs { get; } = new();

    public ScriptedModels Models { get; } = new();

    public ScriptedReasoningNode Node { get; } = new();

    public FakeReminderStore Source { get; } = new(CreditDemoData.Instance);

    public WorkflowRunOwner Owner { get; } = new(TenantId.ToString(), UserId.ToString());

    public List<ChatMessage> History { get; } = [];

    public IServiceProvider Services => _provider;

    /// <summary>A turn of the operator: a pending run takes the message, otherwise a new run starts (as the turn handler does).</summary>
    public async Task<NetaCreditToolResult> WriteAsync(string text)
    {
        using IServiceScope scope = _provider.CreateScope();
        SollecitiCapability capability = scope.ServiceProvider.GetRequiredService<SollecitiCapability>();
        WorkflowRun? pending = await Runs.FindPendingAsync(Owner, ConversationKey);
        return pending is not null && pending.IsOpenAt(Clock.GetUtcNow())
            ? await capability.AnswerAsync(Owner, pending, text, CancellationToken.None)
            : await capability.StartAsync(Owner, ConversationKey, text, History, CancellationToken.None);
    }

    /// <summary>The button Conferma on a pending approval.</summary>
    public async Task<NetaCreditToolResult> ConfirmAsync(NetaCreditToolResult asking, string? version = null)
    {
        using IServiceScope scope = _provider.CreateScope();
        SollecitiCapability capability = scope.ServiceProvider.GetRequiredService<SollecitiCapability>();
        return await capability.ConfirmAsync(Owner, asking.RunId!, asking.Pending!.RequestId, version ?? asking.Pending.ProposalVersion!, CancellationToken.None);
    }

    public void Intake(string json) => Models.Enqueue(IntakeInterpreter.AgentId, json);

    public void IntakeCode(string code, string channel = "null") =>
        Intake($"{{\"intent\":\"remind\",\"tableColumns\":{{}},\"tableRow\":null,\"customerRefInMessage\":\"{code}\",\"channel\":{channel}}}");

    public void Correction(string intent, string channel = "null") =>
        Models.Enqueue(CorrectionInterpreter.AgentId, $"{{\"intent\":\"{intent}\",\"channel\":{channel}}}");

    public void Proposal(NodeOutcome outcome, JsonObject? output, StopReason stop = StopReason.None) => Node.Enqueue(outcome, output, stop);

    public int Registered(string customer) => Source.RegisteredCount(TenantId, customer);

    public void Dispose() => _provider.Dispose();

    /// <summary>A proposal of the node as JSON.</summary>
    public static JsonObject ProposalJson(string code, string action, string? channel, params (string Kind, string Value, string Source)[] facts)
    {
        JsonObject json = new()
        {
            ["customerCode"] = code,
            ["action"] = action,
            ["reasons"] = new JsonArray("Motivo di prova."),
            ["facts"] = new JsonArray([.. facts.Select(f => (JsonNode)new JsonObject { ["kind"] = f.Kind, ["value"] = f.Value, ["source"] = f.Source })]),
        };
        if (channel is not null)
        {
            json["channel"] = channel;
        }

        return json;
    }

    /// <summary>The right proposal for ABC123 (overdue 3500, 200 days, 4 reminders).</summary>
    public static JsonObject Abc123(string channel = "phone") => ProposalJson(
        "ABC123",
        "reminder",
        channel,
        ("overdue_amount", "3500", CreditReadToolNames.GetOverdueDocuments),
        ("days_past_due", "200", CreditReadToolNames.GetOverdueDocuments),
        ("reminders_sent", "4", CreditReadToolNames.GetCustomerHistory));
}
