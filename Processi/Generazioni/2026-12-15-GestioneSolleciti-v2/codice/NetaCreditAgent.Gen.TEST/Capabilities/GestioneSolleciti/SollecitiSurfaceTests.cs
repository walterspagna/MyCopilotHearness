using System.Text.Json;
using AI.Framework.Agents.Workflows.Hitl;
using AI.Framework.Agents.Workflows.Registry;
using AI.Framework.Conversations.Core.Turns;
using AI.Framework.Conversations.TestSupport;
using AI.Framework.Mcp.Contracts.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using NetaCreditAgent.Capabilities;
using NetaCreditAgent.Capabilities.GestioneSolleciti;
using NetaCreditAgent.Contracts;
using NetaCreditAgent.Reasoning.Node;

namespace NetaCreditAgent.Gen.TEST.Capabilities.GestioneSolleciti;

/// <summary>The texts of the card, composed by the code.</summary>
public sealed class SollecitiTextsTests
{
    private static readonly SollecitoProposal Reminder = new(
        "ABC123",
        "reminder",
        "phone",
        ["Quattro solleciti senza risposta.", "Importo alto."],
        [new("overdue_amount", "3500", "demo_credit_get_overdue_documents"), new("last_reminder_channel", "email", "demo_credit_get_customer_history"), new("custom_kind", "x", "note:a")]);

    [Fact]
    public void TheProposal_FollowsTheFormatOfTheCard()
    {
        string text = SollecitiTexts.Proposal(new ApprovalRequest("v1", Reminder, Partial: true, CorrectionsExhausted: false, SollecitiTexts.Notices.StaleVersion));

        text.Should().Be(
            "La proposta è stata aggiornata: conferma quella che vedi ora.\n\n"
            + "Proposta per il cliente ABC123: sollecito tramite telefono.\n\n"
            + "Motivi:\n- Quattro solleciti senza risposta.\n- Importo alto.\n\n"
            + "Dati su cui si basa (ricalcolati dalla fonte):\n- Importo scaduto: 3500\n- Canale dell'ultimo sollecito: e-mail\n- custom kind: x\n\n"
            + "Attenzione: questa proposta non ha superato del tutto il controllo di qualità. Valutala con cura.\n\n"
            + "Conferma con il pulsante, scegli un altro canale oppure scrivi cosa cambiare.");
    }

    [Fact]
    public void TheFooter_DependsOnTheActionAndTheCorrections()
    {
        SollecitiTexts.Proposal(new ApprovalRequest("v3", Reminder, false, true, null)).Should().EndWith("Hai raggiunto il numero massimo di correzioni: puoi solo confermare o annullare.");
        string none = SollecitiTexts.Proposal(new ApprovalRequest("v1", Reminder with { Action = "none", Channel = null }, false, false, null));
        none.Should().StartWith("Proposta per il cliente ABC123: nessuna azione adesso.").And.EndWith("Conferma con il pulsante oppure annulla.");
    }

    [Theory]
    [InlineData("overdue_amount", "Importo scaduto")]
    [InlineData("days_past_due", "Giorni di ritardo")]
    [InlineData("reminders_sent", "Solleciti già inviati")]
    [InlineData("open_promises", "Promesse di pagamento aperte")]
    [InlineData("open_promise", "Promesse di pagamento aperte")]
    [InlineData("reminders_without_reply", "Solleciti senza risposta")]
    [InlineData("broken_promises", "Promesse non mantenute")]
    [InlineData("last_reminder_channel", "Canale dell'ultimo sollecito")]
    [InlineData("total_paid", "total paid")]
    public void EveryKindOfFact_HasItsLabel(string kind, string label) => SollecitiTexts.FactLabel(kind).Should().Be(label);

    [Theory]
    [InlineData("customer-blocked", "il cliente risulta bloccato")]
    [InlineData("channel-not-accepted", "il canale non è accettato")]
    [InlineData("customer-not-found", "il cliente non esiste")]
    [InlineData(null, "una regola della fonte lo impedisce")]
    public void ARefusal_IsToldWithItsLabel(string? code, string label) => SollecitiTexts.Rejected(code).Should().Contain(label);

    [Theory]
    [InlineData(MissingReasons.NoTable, "Scrivilo nella richiesta")]
    [InlineData(MissingReasons.NoColumn, "non ha una colonna che lo contiene")]
    [InlineData(MissingReasons.InvalidValues, "non ha valori validi")]
    public void AMissingCode_HasThreeTexts(string reason, string part) =>
        SollecitiTexts.NeedsInput(reason).Should().StartWith("Per questa funzionalità serve anche il codice soggetto.").And.Contain(part);

    [Fact]
    public void TheFinalTexts_CarryTheirData()
    {
        SollecitiTexts.Registered("ABC123", "letter", "REM-00001").Should().Be("Sollecito registrato per il cliente ABC123 tramite lettera (riferimento REM-00001).");
        SollecitiTexts.NotRemindable("ABC125").Should().Be("Il cliente ABC125 ha un piano di rateizzazione attivo: non preparo un sollecito.");
        SollecitiTexts.ChannelLabel("pigeon").Should().Be("pigeon");
    }

    [Theory]
    [InlineData("Registered", "completed", null, "Registered")]
    [InlineData("Cancelled", "cancelled", null, "Cancelled")]
    [InlineData("ChoiceNotValid", "completed", "choice-not-valid", "Cancelled")]
    [InlineData("NoProposal", "completed", "no-proposal", "NoProposal")]
    [InlineData("AlreadyAttempted", "completed", "effect-already-attempted", "AlreadyAttempted")]
    public void EveryFinalState_HasStateCodeAndOutcomeOfTheCard(string final, string state, string? code, string outcome)
    {
        SollecitiResult result = SollecitiResult.Of(Enum.Parse<SollecitiFinal>(final), "testo");

        result.State.Should().Be(state);
        result.ErrorCode.Should().Be(code);
        result.Outcome.Should().Be(outcome);
    }
}

/// <summary>The mapping of the outcomes of the engine and the helpers of the capability.</summary>
public sealed class SollecitiCapabilityTests
{
    [Theory]
    [InlineData("reject", ApprovalActions.Reject, null, null)]
    [InlineData("channel-letter", ApprovalActions.ChangeChannel, "letter", null)]
    [InlineData("meglio una mail", ApprovalActions.Text, null, "meglio una mail")]
    public void WhatTheOperatorDid_BecomesTheAnswerOfTheApproval(string text, string action, string? channel, string? written)
    {
        ApprovalAnswer answer = SollecitiCapability.ApprovalAnswerOf(text, "v2");

        answer.Should().Be(new ApprovalAnswer(action, "v2", channel, written));
    }

    [Theory]
    [InlineData("approve", true)]
    [InlineData("reject", true)]
    [InlineData("channel-email", true)]
    [InlineData("r2", false)]
    public void TheButtonsOfTheApproval_AreRecognized(string text, bool expected) => SollecitiCapability.IsApprovalAction(text).Should().Be(expected);

    [Fact]
    public void TheHistory_KeepsTheLastMessagesOfUserAndAssistant_Cut()
    {
        List<ChatMessage> history =
        [
            new(ChatRole.System, "sistema"),
            new(ChatRole.User, "uno"),
            new(ChatRole.Assistant, " "),
            new(ChatRole.Assistant, "due"),
            new(ChatRole.User, "tre"),
        ];

        IReadOnlyList<HistoryItem> items = SollecitiCapability.HistoryOf(history, 2);

        items.Should().Equal(new HistoryItem("assistant", "due"), new HistoryItem("user", "tre"));
        SollecitiCapability.HistoryOf(null, 20).Should().BeEmpty();
    }

    [Fact]
    public void ACut_NeverSplitsASurrogatePair()
    {
        string text = "ab" + "\U0001F600" + "cd";

        SollecitiCapability.Cut(text, 3).Should().Be("ab");
        SollecitiCapability.Cut(text, 4).Should().Be("ab\U0001F600");
        SollecitiCapability.Cut("abc", 10).Should().Be("abc");
    }

    [Theory]
    [InlineData(HitlRunOutcome.Failed, "failed", "workflow-error")]
    [InlineData(HitlRunOutcome.Expired, "expired", "expired")]
    [InlineData(HitlRunOutcome.Stale, "failed", "not-pending")]
    [InlineData(HitlRunOutcome.NotFound, "failed", "not-found")]
    public void TheOutcomesOfTheEngine_HaveTheirStateAndCode(HitlRunOutcome outcome, string state, string code)
    {
        HitlRunResult result = new(outcome, null, null, null, outcome == HitlRunOutcome.Failed ? "workflow-error" : null);

        NetaCreditToolResult mapped = SollecitiResultMapper.Map(result, "run-1", []);

        mapped.WorkflowState.Should().Be(state);
        mapped.ErrorCode.Should().Be(code);
        mapped.RunId.Should().Be("run-1");
        mapped.RouteKind.Should().Be("workflow:gestione-solleciti");
    }

    [Fact]
    public void ACancelledRunOrAnUnknownOutput_HaveTheirResult()
    {
        SollecitiResultMapper.Map(new HitlRunResult(HitlRunOutcome.Cancelled, null, null, null, null), "r", []).WorkflowState.Should().Be("cancelled");
        SollecitiResultMapper.Map(new HitlRunResult(HitlRunOutcome.Completed, null, null, "something else", null), "r", []).ErrorCode.Should().Be("workflow-failed");
    }

    [Fact]
    public void TheActions_OfferTheOtherChannels_OnlyForAReminderWithCorrectionsLeft()
    {
        SollecitoProposal proposal = new("ABC123", "reminder", "email", ["x"], [new("overdue_amount", "1", "note:a")]);

        SollecitiResultMapper.Actions(new ApprovalRequest("v1", proposal, false, false, null)).Select(a => (a.Id, a.Label))
            .Should().Equal(("approve", "Conferma"), ("reject", "Annulla"), ("channel-phone", "Usa telefono"), ("channel-letter", "Usa lettera"));
        SollecitiResultMapper.Actions(new ApprovalRequest("v1", proposal, false, true, null)).Should().HaveCount(2);
    }
}

/// <summary>The registration of the capability and its tool of the write.</summary>
public sealed class GestioneSollecitiModuleTests
{
    [Fact]
    public void TheDescriptor_IsTheOneOfTheCard()
    {
        CapabilityDescriptor descriptor = new GestioneSollecitiModule().Descriptor;

        descriptor.Should().BeEquivalentTo(new CapabilityDescriptor(
            "CreditGestioneSollecitiAgent",
            "Gestione solleciti",
            "solleciti",
            "reminders",
            "gestione-solleciti",
            "la gestione del sollecito di un cliente scaduto",
            "gestire il sollecito di un cliente",
            "di quale cliente scaduto vuoi gestire il sollecito",
            ["netacredit-solleciti-intake", "netacredit-solleciti-correction", "netacredit-solleciti-domain", "netacredit-solleciti-criteria"]));
    }

    [Fact]
    public void TheModule_IsFoundByThePlatform_AndItsInstructionsAreEmbedded()
    {
        NetaCreditCapabilityModules.All.Should().ContainSingle(m => m is GestioneSollecitiModule);
        AI.Framework.Agents.Core.Instructions.EmbeddedInstructionStore store = new(typeof(GestioneSollecitiModule).Assembly);
        foreach (string id in GestioneSollecitiModule.DescriptorValue.InstructionIds)
        {
            store.Load(id).Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void TheWorkflow_IsRegisteredWithIdAndVersionOfTheCard_AndBuildsItsGraph()
    {
        using SollecitiHarness h = new();

        WorkflowRegistry registry = h.Services.GetRequiredService<WorkflowRegistry>();

        registry.CanResume("gestione-solleciti", 2).Should().BeTrue();
        h.Services.GetRequiredService<AI.Framework.Agents.Workflows.Limits.WorkflowRunLimits>().PendingTimeout.Should().Be(TimeSpan.FromMinutes(60));
        using IServiceScope scope = h.Services.CreateScope();
        registry.TryGet("gestione-solleciti", out WorkflowDefinition definition).Should().BeTrue();
        definition.Factory(scope.ServiceProvider).Should().NotBeNull();
        scope.ServiceProvider.GetServices<INetaCreditCapability>().Should().ContainSingle();
    }

    [Fact]
    public void WrongLimits_StopTheHost()
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Workflows:gestione-solleciti:MaxCorrectionRounds"] = "9" }).Build();
        ServiceCollection services = new();
        new GestioneSollecitiModule().AddServices(services, configuration);
        using ServiceProvider provider = services.BuildServiceProvider();

        Action read = () => _ = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<SollecitiWorkflowOptions>>().Value;

        read.Should().Throw<Microsoft.Extensions.Options.OptionsValidationException>();
    }

    [Theory]
    [InlineData("", "req", "v1")]
    [InlineData("run", "req id", "v1")]
    [InlineData("run", "req", "1")]
    public async Task TheConfirmation_RefusesIdentifiersThatAreNotOfAPendingRequest(string runId, string requestId, string version)
    {
        using SollecitiHarness h = new(services => services.AddSingleton<IConversationOwnerProvider>(new TestOwnerProvider()));
        using IServiceScope scope = h.Services.CreateScope();
        ReminderConfirmation confirmation = scope.ServiceProvider.GetRequiredService<ReminderConfirmation>();

        Func<Task> confirm = () => confirmation.ConfirmAsync(runId, requestId, version, CancellationToken.None);

        await confirm.Should().ThrowAsync<McpException>();
    }

    [Fact]
    public async Task TheConfirmation_NeedsAUser()
    {
        using SollecitiHarness h = new(services => services.AddSingleton<IConversationOwnerProvider>(new TestOwnerProvider { Owner = new ConversationOwner("t", "u", IsSystemOrS2S: true) }));
        using IServiceScope scope = h.Services.CreateScope();
        ReminderConfirmation confirmation = scope.ServiceProvider.GetRequiredService<ReminderConfirmation>();

        Func<Task> confirm = () => confirmation.ConfirmAsync("run", "req", "v1", CancellationToken.None);

        await confirm.Should().ThrowAsync<McpException>();
    }

    [Fact]
    public async Task TheToolOfTheWrite_RegistersTheConfirmedReminder_AndAnswersWithTheStandardResult()
    {
        using SollecitiHarness h = new(services => services.AddSingleton<IConversationOwnerProvider>(new TestOwnerProvider { Owner = new ConversationOwner(SollecitiHarness.TenantId.ToString(), SollecitiHarness.UserId.ToString(), false) }));
        h.IntakeCode("ABC123");
        h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult asking = await h.WriteAsync("Sollecita ABC123");
        using IServiceScope scope = h.Services.CreateScope();
        GestioneSollecitiMcpTools tools = new(scope.ServiceProvider.GetRequiredService<ReminderConfirmation>());

        CallToolResult result = await tools.RegisterReminderAsync(asking.RunId!, asking.Pending!.RequestId, asking.Pending.ProposalVersion!, CancellationToken.None);

        result.IsError.Should().BeFalse();
        JsonElement content = result.StructuredContent!.Value;
        content.GetProperty("outcome").GetString().Should().Be("Registered");
        content.GetProperty("workflowState").GetString().Should().Be("completed");
        content.GetProperty("attachments").GetArrayLength().Should().Be(0);
        h.Registered("ABC123").Should().Be(1);
    }
}
