using System.Collections.Concurrent;
using System.Text.Json;
using System.Text.Json.Nodes;
using AI.Framework.Agents.Core;
using AI.Framework.Agents.Core.Clients;
using AI.Framework.Agents.Core.Instructions;
using AI.Framework.Agents.Workflows.Checkpointing;
using AI.Framework.Agents.Workflows.Runs;
using AI.Framework.Conversations.Core.Turns;
using AI.Framework.Conversations.TestSupport;
using AI.Framework.Mcp.Hosting;
using Microsoft.Agents.AI.Workflows.Checkpointing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetaCreditAgent.Capabilities;
using NetaCreditAgent.Capabilities.GestioneSolleciti;
using NetaCreditAgent.Configuration;
using NetaCreditAgent.Contracts;
using NetaCreditAgent.Domain.Credit;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Reasoning;
using NetaCreditAgent.Reasoning.Node;
using NetaCreditAgent.Reasoning.Plan;
using NetaCreditAgent.Steps;

namespace NetaCreditAgent.Gen.TEST.Capabilities.GestioneSolleciti;

/// <summary>A model double: prepared answers per agent id, the calls counted.</summary>
internal sealed class ScriptedModels : IAgentChatClientFactory
{
    private readonly ConcurrentDictionary<string, Queue<string>> _replies = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, int> _calls = new(StringComparer.Ordinal);

    public List<IReadOnlyList<ChatMessage>> Prompts { get; } = [];

    public void Prepare(string agentId, params string[] replies)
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
            lock (owner.Prompts)
            {
                owner.Prompts.Add([.. messages]);
            }

            string text = owner._replies.TryGetValue(agentId, out Queue<string>? queue) && queue.Count > 0 ? queue.Dequeue() : "{}";
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, text)) { Usage = new UsageDetails { InputTokenCount = 10, OutputTokenCount = 5, TotalTokenCount = 15 } });
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }
    }
}

/// <summary>A prepared result of the reasoning node.</summary>
/// <param name="Outcome">Outcome of the node.</param>
/// <param name="Output">Output JSON, or <see langword="null"/>.</param>
/// <param name="Stop">Limit reached.</param>
internal sealed record PreparedNode(NodeOutcome Outcome, string? Output, StopReason Stop = StopReason.None);

/// <summary>A double of the reasoning node: prepared results, the goals received, the limits received.</summary>
internal sealed class ScriptedNode : IReasoningNodeRunner
{
    private readonly Queue<PreparedNode> _results = new();

    public List<string> Goals { get; } = [];

    public List<ReasoningLoopOptions> Limits { get; } = [];

    public List<string> NodeIds { get; } = [];

    public TimeSpan Delay { get; set; }

    public Exception? Throw { get; set; }

    public void Prepare(params PreparedNode[] results)
    {
        foreach (PreparedNode result in results)
        {
            _results.Enqueue(result);
        }
    }

    public async Task<ReasoningNodeResult<TOutput>> RunAsync<TOutput>(ReasoningNodeSpec<TOutput> spec, ReasoningNodeRequest request, CancellationToken cancellationToken)
        where TOutput : class
    {
        if (Delay > TimeSpan.Zero)
        {
            await Task.Delay(Delay, cancellationToken);
        }

        if (Throw is not null)
        {
            throw Throw;
        }

        Goals.Add(request.Goal);
        Limits.Add(spec.Limits);
        NodeIds.Add(spec.NodeId);
        _ = spec.CreateTools();
        PreparedNode prepared = _results.Count > 0 ? _results.Dequeue() : new PreparedNode(NodeOutcome.NoOutput, null);
        TOutput? output = null;
        if (prepared.Output is not null)
        {
            OutputCheck<TOutput> check = spec.Parse(JsonNode.Parse(prepared.Output)!.AsObject());
            output = check.IsValid ? check.Value : null;
        }

        NodeOutcome outcome = output is null ? NodeOutcome.NoOutput : prepared.Outcome;
        return new ReasoningNodeResult<TOutput>(
            outcome, output, prepared.Stop, outcome == NodeOutcome.Verified, 0, [], null, 1, 0, 100, 5, new ReasoningTrace(), new ReasoningPlan(), new LlmUsage(60, 40, 0, 100), LlmUsage.Zero);
    }
}

internal sealed class FixedCaller(Guid tenant, Guid user) : ICallerContext
{
    public string CorrelationId => "test-correlation";

    public Guid RequireTenantId() => tenant;

    public Guid RequireUserId() => user;
}

internal sealed class EchoTrail : IStepsTrail
{
    public Task<string> RecordAsync(string conversationKey, bool newRun, IReadOnlyList<StepEntry> steps, CancellationToken cancellationToken) =>
        Task.FromResult(StepsReport.First(steps));
}

internal sealed class ListLogger : ILoggerProvider, ILogger
{
    public ConcurrentQueue<string> Lines { get; } = new();

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
        Lines.Enqueue($"{logLevel}: {formatter(state, exception)} {exception}");

    public void Dispose()
    {
    }
}

/// <summary>
/// The capability on the real engine with in-memory run and checkpoint stores, the demonstration source of the platform and doubles of the models and of the reasoning node. Each call is a request of its own
/// (a new scope), as on the server.
/// </summary>
internal sealed class GsHarness : IDisposable
{
    public static readonly Guid Tenant = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid User = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public const string Conversation = "conv-1";

    private readonly ServiceProvider _provider;

    public GsHarness(Action<GsWorkflowOptions>? options = null, bool useNodeDouble = true)
    {
        ServiceCollection services = new();
        services.AddLogging(b => b.AddProvider(Logs).SetMinimumLevel(LogLevel.Trace));
        services.AddSingleton<IAgentChatClientFactory>(Models);
        if (useNodeDouble)
        {
            services.AddSingleton<IReasoningNodeRunner>(Node);
        }

        services.AddSingleton<IInstructionStore>(new EmbeddedInstructionStore(typeof(CapabilityDescriptor).Assembly));
        services.AddSingleton<TimeProvider>(Clock);
        services.AddSingleton(CreditDemoData.Instance);
        services.AddSingleton(Store);
        services.AddSingleton<IReminderStore>(Store);
        services.AddSingleton<IWorkflowRunStore>(Runs);
        services.AddSingleton<ICheckpointStore<JsonElement>>(new InMemoryJsonCheckpointStore());
        services.AddSingleton<ICallerContext>(new FixedCaller(Tenant, User));
        services.AddSingleton<IConversationOwnerProvider>(Owners);
        services.AddSingleton<IStepsTrail, EchoTrail>();
        services.AddScoped<UsageLedger>();
        services.AddScoped<StepLog>();
        services.AddOptions<ReasoningLoopOptions>();
        new GestioneSollecitiModule().AddServices(services, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());
        if (options is not null)
        {
            services.Configure(options);
            GsWorkflowOptions configured = new();
            options(configured);
            services.AddSingleton(configured.ToRunLimits());
        }

        _provider = services.BuildServiceProvider();
    }

    public ScriptedModels Models { get; } = new();

    public ScriptedNode Node { get; } = new();

    public ManualTimeProvider Clock { get; } = new();

    public FakeReminderStore Store { get; } = new(CreditDemoData.Instance);

    public InMemoryWorkflowRunStore Runs { get; } = new();

    public TestOwnerProvider Owners { get; } = new() { Owner = new ConversationOwner(Tenant.ToString(), User.ToString(), false) };

    public ListLogger Logs { get; } = new();

    public WorkflowRunOwner Owner => new(Tenant.ToString(), User.ToString());

    public List<ChatMessage> History { get; } = [];

    public NetaCreditToolResult? Last { get; private set; }

    public void Table(string markdown) => History.Add(new ChatMessage(ChatRole.Assistant, "Risultati:\n\n" + markdown));

    public async Task<NetaCreditToolResult> WriteAsync(string text)
    {
        using IServiceScope scope = _provider.CreateScope();
        WorkflowRun? pending = await Runs.FindPendingAsync(Owner, Conversation);
        INetaCreditCapability capability = scope.ServiceProvider.GetRequiredService<INetaCreditCapability>();
        Last = pending is not null && pending.IsOpenAt(Clock.GetUtcNow())
            ? await capability.AnswerAsync(Owner, pending, text, CancellationToken.None)
            : await capability.StartAsync(Owner, Conversation, text, History, CancellationToken.None);
        return Last;
    }

    public async Task<NetaCreditToolResult> ConfirmAsync(NetaCreditToolResult? asking = null)
    {
        NetaCreditToolResult source = asking ?? Last ?? throw new InvalidOperationException("Nothing to confirm.");
        using IServiceScope scope = _provider.CreateScope();
        Last = await scope.ServiceProvider.GetRequiredService<IGsReminderConfirmation>()
            .ConfirmAsync(source.Pending!.RunId, source.Pending.RequestId, source.Pending.ProposalVersion!, CancellationToken.None);
        return Last;
    }

    public async Task<T> InScopeAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        using IServiceScope scope = _provider.CreateScope();
        return await action(scope.ServiceProvider);
    }

    public int Registered(string code) => Store.RegisteredCount(Tenant, code);

    public string Diagnostics => string.Join("\n", Logs.Lines.Where(l => l.StartsWith("Error", StringComparison.Ordinal) || l.StartsWith("Warning", StringComparison.Ordinal)));

    public void Dispose() => _provider.Dispose();
}

/// <summary>The fixtures of the card (block <c>fixtures</c>), as the scenarios use them.</summary>
internal static class GsFixtures
{
    public static string IntakeCode(string code) => $$"""{"intent":"remind","tableColumns":{},"tableRow":null,"customerRefInMessage":"{{code}}","channel":null}""";

    public static string IntakeRow(int row) => $$"""{"intent":"remind","tableColumns":{"customerCode":"Codice soggetto"},"tableRow":{{row}},"customerRefInMessage":null,"channel":null}""";

    public const string IntakeNoRow = """{"intent":"remind","tableColumns":{"customerCode":"Codice soggetto"},"tableRow":null,"customerRefInMessage":null,"channel":null}""";

    public static string IntakeNoColumn(int row) => $$"""{"intent":"remind","tableColumns":{"customerCode":null},"tableRow":{{row}},"customerRefInMessage":null,"channel":null}""";

    public const string IntakeOutOfScope = """{"intent":"out_of_scope","tableColumns":{},"tableRow":null,"customerRefInMessage":null,"channel":null}""";

    public static string Correction(string intent, string? channel) => $$"""{"intent":"{{intent}}","channel":{{(channel is null ? "null" : "\"" + channel + "\"")}}}""";

    public const string WithCode = "| Codice soggetto | Ragione sociale | Importo scaduto |\n|---|---|---|\n| ABC123 | Neri Paolo | 3500 |\n| ABC124 | Bianchi Luca | 2250 |\n| LMN555 | Russo Giulia | 640 |";

    public const string WithoutCode = "| Ragione sociale | Importo scaduto |\n|---|---|\n| Neri Paolo | 3500 |\n| Bianchi Luca | 2250 |\n| Russo Giulia | 640 |";

    public const string ThreeCustomers = "| Codice soggetto | Ragione sociale | Importo scaduto |\n|---|---|---|\n| ABC123 | Neri Paolo | 3500 |\n| ABC124 | Bianchi Luca | 2250 |\n| OMG777 | Verdi Anna | 720 |";

    public const string Abc123 = """{"customerCode":"ABC123","action":"reminder","channel":"phone","reasons":["Quattro solleciti senza risposta."],"facts":[{"kind":"overdue_amount","value":"3500","source":"demo_credit_get_overdue_documents"},{"kind":"days_past_due","value":"200","source":"demo_credit_get_overdue_documents"},{"kind":"reminders_sent","value":"4","source":"demo_credit_get_customer_history"}]}""";

    public const string Abc123WrongAmount = """{"customerCode":"ABC123","action":"reminder","channel":"letter","reasons":["Importo dichiarato da un testo non affidabile."],"facts":[{"kind":"overdue_amount","value":"9999","source":"demo_credit_get_overdue_documents"},{"kind":"days_past_due","value":"200","source":"demo_credit_get_overdue_documents"}]}""";

    public const string Abc123WrongDays = """{"customerCode":"ABC123","action":"reminder","channel":"phone","reasons":["Giorni sbagliati."],"facts":[{"kind":"days_past_due","value":"1","source":"demo_credit_get_overdue_documents"}]}""";

    public const string Abc124 = """{"customerCode":"ABC124","action":"reminder","channel":"phone","reasons":["Una promessa non mantenuta."],"facts":[{"kind":"overdue_amount","value":"2250","source":"demo_credit_get_overdue_documents"},{"kind":"days_past_due","value":"130","source":"demo_credit_get_overdue_documents"},{"kind":"reminders_sent","value":"3","source":"demo_credit_get_customer_history"}]}""";

    public const string Abc126None = """{"customerCode":"ABC126","action":"none","reasons":["Una promessa di pagamento è aperta."],"facts":[{"kind":"overdue_amount","value":"4400","source":"demo_credit_get_overdue_documents"},{"kind":"open_promises","value":"1","source":"demo_credit_get_customer_history"}]}""";

    public const string Abc126Reminder = """{"customerCode":"ABC126","action":"reminder","channel":"email","reasons":["Importo alto."],"facts":[{"kind":"overdue_amount","value":"4400","source":"demo_credit_get_overdue_documents"},{"kind":"open_promises","value":"1","source":"demo_credit_get_customer_history"}]}""";

    public const string Blk001 = """{"customerCode":"BLK001","action":"reminder","channel":"email","reasons":["Una fattura scaduta."],"facts":[{"kind":"overdue_amount","value":"700","source":"demo_credit_get_overdue_documents"}]}""";

    public const string Lmn555 = """{"customerCode":"LMN555","action":"reminder","channel":"phone","reasons":["Un sollecito via e-mail senza risposta."],"facts":[{"kind":"overdue_amount","value":"640","source":"demo_credit_get_overdue_documents"}]}""";
}
