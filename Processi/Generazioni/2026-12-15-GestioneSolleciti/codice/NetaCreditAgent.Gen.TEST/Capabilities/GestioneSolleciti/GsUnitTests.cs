using System.Reflection;
using System.Text.Json.Nodes;
using AI.Framework.Agents.Core;
using AI.Framework.Agents.Workflows.Hitl;
using AI.Framework.Agents.Workflows.Runs;
using AI.Framework.Conversations.Core.Turns;
using AI.Framework.Mcp.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Moq;
using NetaCreditAgent.Capabilities;
using NetaCreditAgent.Capabilities.GestioneSolleciti;
using NetaCreditAgent.Configuration;
using NetaCreditAgent.Contracts;
using NetaCreditAgent.Reasoning;
using NetaCreditAgent.Reasoning.Node;
using NetaCreditAgent.Reasoning.Plan;
using NetaCreditAgent.Services;

namespace NetaCreditAgent.Gen.TEST.Capabilities.GestioneSolleciti;

/// <summary>The verifier of I1 (card: <c>I1.verifier</c> and <c>I1.decision</c>).</summary>
public sealed class GsIntakeVerifierTests
{
    private static readonly HistoryTable Table = HistoryTableReader.ReadLatest([new(Microsoft.Extensions.AI.ChatRole.Assistant, GsFixtures.WithCode)])!;

    [Theory]
    [InlineData("boh", "not-json")]
    [InlineData("""{"intent":"remind","tableColumns":{},"tableRow":null,"customerRefInMessage":null,"channel":null,"x":1}""", "unknown-property")]
    [InlineData("""{"intent":"remind","tableColumns":{},"tableRow":null,"customerRefInMessage":null}""", "missing-property")]
    [InlineData("""{"intent":"buy","tableColumns":{},"tableRow":null,"customerRefInMessage":null,"channel":null}""", "bad-intent")]
    [InlineData("""{"intent":"remind","tableColumns":{},"tableRow":null,"customerRefInMessage":null,"channel":"sms"}""", "bad-channel")]
    [InlineData("""{"intent":"remind","tableColumns":[],"tableRow":null,"customerRefInMessage":null,"channel":null}""", "bad-columns-shape")]
    [InlineData("""{"intent":"remind","tableColumns":null,"tableRow":null,"customerRefInMessage":null,"channel":null}""", "bad-columns-shape")]
    [InlineData("""{"intent":"remind","tableColumns":{"customerCode":5},"tableRow":null,"customerRefInMessage":null,"channel":null}""", "bad-columns-shape")]
    [InlineData("""{"intent":"remind","tableColumns":{"name":"Ragione sociale"},"tableRow":null,"customerRefInMessage":null,"channel":null}""", "unknown-column-key")]
    [InlineData("""{"intent":"remind","tableColumns":{"customerCode":"Codice"},"tableRow":null,"customerRefInMessage":null,"channel":null}""", "header-not-in-table")]
    [InlineData("""{"intent":"remind","tableColumns":{},"tableRow":4,"customerRefInMessage":null,"channel":null}""", "bad-row")]
    [InlineData("""{"intent":"remind","tableColumns":{},"tableRow":"due","customerRefInMessage":null,"channel":null}""", "bad-row")]
    [InlineData("""{"intent":"remind","tableColumns":{},"tableRow":null,"customerRefInMessage":"ABC12","channel":null}""", "ref-not-in-message")]
    [InlineData("""{"intent":"remind","tableColumns":{},"tableRow":null,"customerRefInMessage":"AB","channel":null}""", "ref-not-in-message")]
    public void ARefusedAnswer_GetsItsCode(string raw, string code)
    {
        GsIntakeVerifier.Verify(raw, "Sollecita ABC123", Table, out GsIntakeModelOutput? output).Should().Contain(code);
        output.Should().BeNull();
    }

    [Fact]
    public void ARowWithoutATable_IsRefused()
    {
        GsIntakeVerifier.Verify("""{"intent":"remind","tableColumns":{},"tableRow":1,"customerRefInMessage":null,"channel":null}""", "il primo", null, out _)
            .Should().Equal("row-without-table");
        GsIntakeVerifier.Verify("""{"intent":"remind","tableColumns":{"customerCode":"Codice soggetto"},"tableRow":null,"customerRefInMessage":null,"channel":null}""", "x", null, out _)
            .Should().Equal("header-not-in-table");
    }

    [Fact]
    public void ACodeInTheMessage_WinsOverTheTable()
    {
        GsIntakeVerifier.Verify("""{"intent":"remind","tableColumns":{"customerCode":"Codice soggetto"},"tableRow":2,"customerRefInMessage":"abc123","channel":"email"}""", "sollecita abc123 per mail", Table, out GsIntakeModelOutput? output)
            .Should().BeEmpty();

        GsIntakeDecision decision = GsIntakeVerifier.Decide(output!, Table);

        decision.Should().Be(new GsIntakeDecision(GsIntakeKind.Ready, "abc123", "email", GsIntakeDecision.FromMessage));
    }

    [Fact]
    public void TheDecision_FollowsTheCard()
    {
        GsIntakeVerifier.Decide(new GsIntakeModelOutput("unclear", null, null, null, null), Table).Kind.Should().Be(GsIntakeKind.Unclear);
        GsIntakeVerifier.Decide(new GsIntakeModelOutput("out_of_scope", null, null, null, null), Table).Kind.Should().Be(GsIntakeKind.OutOfScope);
        GsIntakeVerifier.Decide(new GsIntakeModelOutput("remind", null, null, null, null), null).MissingReason.Should().Be("no-table");
        GsIntakeVerifier.Decide(new GsIntakeModelOutput("remind", null, 1, null, null), Table).MissingReason.Should().Be("no-column");
        GsIntakeVerifier.Decide(new GsIntakeModelOutput("remind", "Ragione sociale", 1, null, null), Table).MissingReason.Should().Be("invalid-values");
        GsIntakeVerifier.Decide(new GsIntakeModelOutput("remind", "Ragione sociale", null, null, null), Table).MissingReason.Should().Be("invalid-values");
        GsIntakeVerifier.Decide(new GsIntakeModelOutput("remind", "Codice soggetto", 2, null, null), Table).Should().Be(new GsIntakeDecision(GsIntakeKind.Ready, "ABC124", null, GsIntakeDecision.FromTable, 2));
    }

    [Fact]
    public void OneValidRow_IsReady_AndMoreThanTen_AreCut()
    {
        HistoryTable one = HistoryTableReader.ReadLatest([new(Microsoft.Extensions.AI.ChatRole.Assistant, "| Codice | Nome |\n|---|---|\n| ABC123 | A |\n| x | B |")])!;
        GsIntakeVerifier.Decide(new GsIntakeModelOutput("remind", "Codice", null, null, null), one).Should().Be(new GsIntakeDecision(GsIntakeKind.Ready, "ABC123", null, GsIntakeDecision.FromTable, 1));

        string many = "| Codice | Nome |\n|---|---|\n" + string.Concat(Enumerable.Range(1, 12).Select(i => $"| COD{i:D3} | N |\n"));
        GsIntakeDecision decision = GsIntakeVerifier.Decide(new GsIntakeModelOutput("remind", "Codice", null, null, null), HistoryTableReader.ReadLatest([new(Microsoft.Extensions.AI.ChatRole.Assistant, many)])!);
        decision.Kind.Should().Be(GsIntakeKind.ChooseRow);
        decision.ChoiceRows.Should().HaveCount(10);
        decision.ChoiceRows![9].Id.Should().Be("r10");
    }

    [Fact]
    public void TheUserMessage_KeepsTheMessageAndTheTableAsData()
    {
        string text = GsIntakeVerifier.BuildUserMessage("<b>sollecita</b> il primo", null);

        text.Should().Contain("&lt;b>sollecita&lt;/b>").And.Contain("Nessuna tabella nella conversazione.").And.Contain("- customerCode: codice soggetto");
    }
}

/// <summary>The verifier of I2 (card: <c>I2.verifier</c>).</summary>
public sealed class GsCorrectionVerifierTests
{
    [Theory]
    [InlineData("boh", "invalid-json")]
    [InlineData("""{"intent":"maybe","channel":null}""", "invalid-intent")]
    [InlineData("""{"intent":"change_channel","channel":"sms"}""", "invalid-channel")]
    [InlineData("""{"intent":"change_channel","channel":null}""", "invalid-channel")]
    [InlineData("""{"intent":"affirm","channel":"email"}""", "unexpected-channel")]
    public void ARefusedAnswer_GetsItsCode(string raw, string code) =>
        GsCorrectionVerifier.Verify(raw, out _, out _).Should().Equal(code);

    [Fact]
    public void AValidAnswer_IsKept()
    {
        GsCorrectionVerifier.Verify("""{"intent":"change_channel","channel":"letter"}""", out string? intent, out string? channel).Should().BeEmpty();
        intent.Should().Be("change_channel");
        channel.Should().Be("letter");
    }

    [Fact]
    public void TheUserMessage_SaysTheChannelShown()
    {
        GsCorrectionVerifier.BuildUserMessage("ok", null).Should().StartWith("Canale della proposta mostrata: nessuno");
    }
}

/// <summary>The output contract of R1 and the rules of D3 (B1, B4).</summary>
public sealed class GsProposalTests
{
    private static OutputCheck<GsProposal> Parse(string json) => GsProposalContract.Parse(JsonNode.Parse(json)!.AsObject(), "ABC123");

    [Fact]
    public void AValidProposal_IsParsed()
    {
        OutputCheck<GsProposal> check = Parse(GsFixtures.Abc123);

        check.IsValid.Should().BeTrue();
        check.Value!.Channel.Should().Be("phone");
        check.Value.Facts.Should().HaveCount(3);
    }

    [Theory]
    [InlineData("""{"customerCode":"ABC123","action":"reminder","channel":"phone","reasons":["x"],"facts":[{"kind":"a","value":"1","source":"t"}],"extra":1}""", "not allowed")]
    [InlineData("""{"customerCode":"XYZ999","action":"reminder","channel":"phone","reasons":["x"],"facts":[{"kind":"a","value":"1","source":"t"}]}""", "customerCode")]
    [InlineData("""{"customerCode":"ABC123","action":"call","channel":"phone","reasons":["x"],"facts":[{"kind":"a","value":"1","source":"t"}]}""", "action")]
    [InlineData("""{"customerCode":"ABC123","action":"reminder","reasons":["x"],"facts":[{"kind":"a","value":"1","source":"t"}]}""", "channel")]
    [InlineData("""{"customerCode":"ABC123","action":"none","channel":"phone","reasons":["x"],"facts":[{"kind":"a","value":"1","source":"t"}]}""", "absent")]
    [InlineData("""{"customerCode":"ABC123","action":"none","reasons":[],"facts":[{"kind":"a","value":"1","source":"t"}]}""", "reasons")]
    [InlineData("""{"customerCode":"ABC123","action":"none","reasons":[""],"facts":[{"kind":"a","value":"1","source":"t"}]}""", "reason")]
    [InlineData("""{"customerCode":"ABC123","action":"none","reasons":["x"],"facts":[]}""", "facts")]
    [InlineData("""{"customerCode":"ABC123","action":"none","reasons":["x"],"facts":[{"kind":"Bad Kind","value":"1","source":"t"}]}""", "fact")]
    [InlineData("""{"customerCode":"ABC123","action":"none","reasons":["x"],"facts":[{"kind":"a","value":1,"source":"t"}]}""", "fact")]
    [InlineData("""{"customerCode":"ABC123","action":"none","reasons":["x"],"facts":[{"kind":"a","value":"1","source":"bad source!"}]}""", "fact")]
    public void AProposalOutOfContract_IsRefused(string json, string error)
    {
        OutputCheck<GsProposal> check = Parse(json);

        check.IsValid.Should().BeFalse();
        check.Errors.Should().Contain(e => e.Contains(error, StringComparison.Ordinal));
    }

    [Fact]
    public void FiguresWithinTheTolerance_AreValid_AndShownAsTheSourceSaysThem()
    {
        GsProposal proposal = Parse("""{"customerCode":"ABC123","action":"reminder","channel":"phone","reasons":["x"],"facts":[{"kind":"overdue_amount","value":"3500,005","source":"demo_credit_get_overdue_documents"},{"kind":"open_promise","value":"0","source":"note:storico"},{"kind":"last_reminder_channel","value":"phone","source":"demo_credit_get_customer_history"}]}""").Value!;

        GsValidation validation = GsProposalRules.Validate(proposal, new GsFigures(3500m, 200, 4, 0));

        validation.IsValid.Should().BeTrue();
        validation.Proposal!.Facts[0].Value.Should().Be("3500");
        validation.Proposal.Facts[2].Value.Should().Be("phone");
    }

    [Fact]
    public void AFactOfAnUnknownSource_AndAFigureThatIsNotANumber_AreRefused()
    {
        GsProposal proposal = Parse("""{"customerCode":"ABC123","action":"reminder","channel":"phone","reasons":["x"],"facts":[{"kind":"overdue_amount","value":"tanto","source":"web_search"}]}""").Value!;

        GsValidation validation = GsProposalRules.Validate(proposal, new GsFigures(3500m, 200, 4, 0));

        validation.IsValid.Should().BeFalse();
        validation.Findings.Should().Equal("fact-source-unknown:overdue_amount", "fact-mismatch:overdue_amount");
    }

    [Fact]
    public void AReminderWithAnOpenPromise_IsRefused()
    {
        GsProposal proposal = Parse(GsFixtures.Abc123).Value!;

        GsProposalRules.Validate(proposal, new GsFigures(3500m, 200, 4, 1)).Findings.Should().Equal("open-promise-blocks-reminder");
    }
}

/// <summary>The texts of the card (§11) and of the final states (§3.5).</summary>
public sealed class GsTextsTests
{
    [Theory]
    [InlineData("customer-blocked", "il cliente risulta bloccato")]
    [InlineData("channel-not-accepted", "il canale non è accettato")]
    [InlineData("customer-not-found", "il cliente non esiste")]
    [InlineData(null, "una regola della fonte lo impedisce")]
    public void TheRefusalOfTheSource_HasItsReason(string? code, string reason) =>
        GsTexts.Rejected(code).Should().Be($"Il sollecito è stato rifiutato: {reason}. Non è stato registrato nulla e non riprovo.");

    [Theory]
    [InlineData("no-table", "Scrivilo nella richiesta")]
    [InlineData("no-column", "non ha una colonna")]
    [InlineData("invalid-values", "non ha valori validi")]
    public void NeedsInput_HasThreeVariants(string reason, string text) =>
        GsTexts.NeedsInput(reason).Should().StartWith("Per questa funzionalità serve anche il codice soggetto.").And.Contain(text);

    [Fact]
    public void FactsAndChannels_HaveTheirLabels()
    {
        GsTexts.FactLabel("broken_promises").Should().Be("Promesse non mantenute");
        GsTexts.FactLabel("custom_kind").Should().Be("custom_kind");
        GsTexts.FactValue(new GsFact("last_reminder_channel", "letter", "t")).Should().Be("lettera");
        GsTexts.FactValue(new GsFact("reminders_sent", "4", "t")).Should().Be("4");
        GsTexts.ChannelLabel("pigeon").Should().Be("pigeon");
        GsTexts.Notice("unknown").Should().BeEmpty();
        GsTexts.Notice(GsNotices.StaleVersion).Should().Be("La proposta è stata aggiornata: conferma quella che vedi ora.");
        GsTexts.NotRemindable("ABC125").Should().Be("Il cliente ABC125 ha un piano di rateizzazione attivo: non preparo un sollecito.");
    }

    [Fact]
    public void AStaleVersion_IsShownBeforeTheProposal()
    {
        GsProposal proposal = new("ABC123", "reminder", "email", ["Motivo\nsu due righe"], [new GsFact("overdue_amount", "3500", "t")]);

        string text = GsTexts.Approval(new GsApprovalRequest("v2", proposal, false, false, GsNotices.StaleVersion));

        text.Should().StartWith("La proposta è stata aggiornata: conferma quella che vedi ora.\n\nProposta per il cliente ABC123: sollecito tramite e-mail.")
            .And.Contain("- Motivo su due righe")
            .And.EndWith("Conferma con il pulsante, scegli un altro canale oppure scrivi cosa cambiare.");
    }
}

/// <summary>The node R1 (card: <c>R1.outcome_mapping</c>, <c>R1.goal</c>, <c>R1.variants</c>).</summary>
public sealed class GsReasoningTests
{
    private static ReasoningNodeResult<GsProposal> Result(NodeOutcome outcome, GsProposal? output, StopReason stop) =>
        new(outcome, output, stop, outcome == NodeOutcome.Verified, 0, [], null, 0, 0, 0, 0, new ReasoningTrace(), new ReasoningPlan(), LlmUsage.Zero, LlmUsage.Zero);

    [Fact]
    public void TheOutcomes_FollowTheMappingOfTheCard()
    {
        GsProposal proposal = new("ABC123", "none", null, ["x"], [new GsFact("a", "1", "t")]);

        GsReasoningExecutor.OutcomeOf(Result(NodeOutcome.Verified, proposal, StopReason.None)).Should().Be(GsNodeOutcome.Verified);
        GsReasoningExecutor.OutcomeOf(Result(NodeOutcome.Unverified, proposal, StopReason.None)).Should().Be(GsNodeOutcome.Unverified);
        GsReasoningExecutor.OutcomeOf(Result(NodeOutcome.Unverified, proposal, StopReason.TokenBudget)).Should().Be(GsNodeOutcome.LimitReached);
        GsReasoningExecutor.OutcomeOf(Result(NodeOutcome.NoOutput, null, StopReason.Timeout)).Should().Be(GsNodeOutcome.NoOutput);
    }

    [Fact]
    public void TheGoal_IsComposedByTheCode()
    {
        string goal = GsReasoningExecutor.Goal("ABC123", "email", narrow: true, ["fact-mismatch:overdue_amount"]);

        goal.Should().StartWith("Propose one action for the overdue customer with code ABC123")
            .And.Contain("The operator would prefer the channel 'email'")
            .And.Contain("Work with the essentials only")
            .And.Contain("refused by the checks (fact-mismatch:overdue_amount)");
        GsReasoningExecutor.Goal("ABC123", null, narrow: false, []).Should().NotContain("\n");
    }

    [Fact]
    public void TheNarrowVariant_HalvesStepsAndTokens_WithoutVerification()
    {
        ReasoningLoopOptions narrow = GsReasoningExecutor.Narrow(new ReasoningLoopOptions { MaxSteps = 3, TokenBudget = 1500, MaxVerificationRounds = 2 });

        narrow.MaxSteps.Should().Be(2);
        narrow.TokenBudget.Should().Be(1000);
        narrow.MaxVerificationRounds.Should().Be(0);
    }
}

/// <summary>The mapping of the outcomes of the engine and the answers of the operator on the approval.</summary>
public sealed class GsCapabilityTests
{
    [Theory]
    [InlineData("reject", "reject", null)]
    [InlineData("channel-letter", "change_channel", "letter")]
    [InlineData("channel-sms", "text", null)]
    [InlineData("approve", "text", null)]
    [InlineData("sì, registralo", "text", null)]
    public void AnAnswerOnTheApproval_IsAButtonOrAText_NeverAnApproval(string text, string action, string? channel)
    {
        GsApprovalAnswer answer = GsCapability.ToApprovalAnswer(text, "v1");

        answer.Action.Should().Be(action);
        answer.Channel.Should().Be(channel);
    }

    [Fact]
    public void AWrittenCorrection_IsCut()
    {
        GsCapability.ToApprovalAnswer(new string('a', 600), "v1").Text.Should().HaveLength(GsApprovalAnswer.MaxTextLength);
        GsCapability.ToInput(new string('b', 5000), [new(Microsoft.Extensions.AI.ChatRole.User, "")]).Should().BeEquivalentTo(new GsTurnMessage(new string('b', 4000), []));
    }

    [Theory]
    [InlineData(HitlRunOutcome.Failed, "failed", "workflow-error")]
    [InlineData(HitlRunOutcome.Stale, "failed", "request-mismatch")]
    [InlineData(HitlRunOutcome.Expired, "expired", "expired")]
    [InlineData(HitlRunOutcome.Cancelled, "cancelled", null)]
    [InlineData(HitlRunOutcome.Completed, "failed", "workflow-failed")]
    public void TheOutcomesOfTheEngine_AreStatesOfTheResult(HitlRunOutcome outcome, string state, string? errorCode)
    {
        NetaCreditToolResult result = GsCapability.Map("run-1", new HitlRunResult(outcome, null, null, null, outcome is HitlRunOutcome.Cancelled or HitlRunOutcome.Completed ? null : errorCode));

        result.WorkflowState.Should().Be(state);
        result.ErrorCode.Should().Be(errorCode);
        result.RunId.Should().Be("run-1");
        result.SelectedAgent.Should().Be(GsNames.RouteName);
        result.RouteKind.Should().Be("workflow:gestione-solleciti");
    }

    [Fact]
    public void AnUnknownRun_IsNotFound() =>
        GsCapability.Map(null, new HitlRunResult(HitlRunOutcome.NotFound, null, null, null, null)).ErrorCode.Should().Be("not-found");

    [Fact]
    public async Task AnAnswerOnAnUnknownPort_ChangesNothing()
    {
        using GsHarness h = new();
        WorkflowRun run = new()
        {
            RunId = "r",
            Owner = h.Owner,
            ConversationKey = GsHarness.Conversation,
            WorkflowId = GsNames.WorkflowId,
            WorkflowVersion = 1,
            Status = WorkflowRunStatus.Pending,
            CreatedAt = DateTimeOffset.UnixEpoch,
            UpdatedAt = DateTimeOffset.UnixEpoch,
            ExpiresAt = DateTimeOffset.MaxValue,
            Pending = new WorkflowPendingState("q", "other-port", null),
        };

        NetaCreditToolResult result = await h.InScopeAsync(sp => sp.GetRequiredService<INetaCreditCapability>().AnswerAsync(h.Owner, run, "x", CancellationToken.None));

        result.WorkflowState.Should().Be("failed");
        result.ErrorCode.Should().Be("not-pending");
    }

    [Fact]
    public async Task ATurnThatExceedsItsTimeout_FailsWithItsCode()
    {
        using GsHarness h = new(o => o.GetType().GetProperty(nameof(GsWorkflowOptions.TurnTimeoutSeconds))!.SetValue(o, 1));
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Delay = TimeSpan.FromSeconds(3);
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123));

        NetaCreditToolResult result = await h.WriteAsync("Sollecita ABC123");

        result.WorkflowState.Should().Be("failed");
        result.ErrorCode.Should().Be("workflow-timeout");
    }

    [Fact]
    public async Task AFailureOfTheEngine_FailsTheTurn_WithoutDetails()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Throw = new InvalidOperationException("boom with data");

        NetaCreditToolResult result = await h.WriteAsync("Sollecita ABC123");

        result.WorkflowState.Should().Be("failed");
        result.Message.Should().NotContain("boom");
    }
}

/// <summary>The confirmation and the tool <c>credit_register_reminder</c> (card §8).</summary>
public sealed class GsConfirmationTests
{
    [Theory]
    [InlineData(null, "q", "v1")]
    [InlineData("r 1", "q", "v1")]
    [InlineData("r", "", "v1")]
    [InlineData("r", "q", "1")]
    [InlineData("r", "q", null)]
    public void InvalidIdentifiers_AreRefused(string? runId, string? requestId, string? version)
    {
        Action act = () => GsConfirmationValidator.EnsureValid(runId, requestId, version);

        act.Should().Throw<McpException>();
    }

    [Fact]
    public async Task ACallerThatCannotOwnARun_IsRefused()
    {
        using GsHarness h = new();
        h.Owners.Owner = new ConversationOwner(GsHarness.Tenant.ToString(), GsHarness.User.ToString(), true);

        Func<Task> act = () => h.InScopeAsync(sp => sp.GetRequiredService<IGsReminderConfirmation>().ConfirmAsync("r", "q", "v1"));

        await act.Should().ThrowAsync<McpException>();

        h.Owners.Owner = null;
        await act.Should().ThrowAsync<McpException>();
    }

    [Fact]
    public async Task AnOwnerThatCannotBeRead_IsRefused()
    {
        using GsHarness h = new();
        Mock<IConversationOwnerProvider> owners = new();
        owners.Setup(o => o.GetOwner()).Throws(new ConversationIdentityException());
        GsReminderConfirmation confirmation = new(null!, h.Runs, owners.Object, new FixedCaller(GsHarness.Tenant, GsHarness.User), NullLogger<GsReminderConfirmation>.Instance);

        Func<Task> act = () => confirmation.ConfirmAsync("r", "q", "v1");

        await act.Should().ThrowAsync<McpException>();
    }

    [Fact]
    public async Task TheTool_PassesTheIdentifiers_AndIsDeclaredDestructiveAndIdempotent()
    {
        Mock<IGsReminderConfirmation> confirmation = new();
        NetaCreditToolResult expected = new() { Message = "ok", SelectedAgent = GsNames.RouteName, RouteKind = "workflow:gestione-solleciti" };
        confirmation.Setup(c => c.ConfirmAsync("r", "q", "v1", It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        NetaCreditToolResult result = await new GsReminderMcpTools(confirmation.Object).RegisterReminderAsync("r", "q", "v1");

        result.Should().BeSameAs(expected);
        McpServerToolAttribute tool = typeof(GsReminderMcpTools).GetMethod(nameof(GsReminderMcpTools.RegisterReminderAsync))!.GetCustomAttribute<McpServerToolAttribute>()!;
        tool.Name.Should().Be("credit_register_reminder");
        tool.Destructive.Should().BeTrue();
        tool.Idempotent.Should().BeTrue();
        tool.ReadOnly.Should().BeFalse();
        GsReminderMcpTools.Description.Should().Contain("never because of a free text");
    }
}

/// <summary>The module of the capability (descriptor and registration).</summary>
public sealed class GsModuleTests
{
    [Fact]
    public void TheModule_IsFoundByThePlatform_WithItsDescriptor()
    {
        INetaCreditCapabilityModule module = NetaCreditCapabilityModules.All.Should().ContainSingle(m => m is GestioneSollecitiModule).Subject;

        module.Descriptor.RouteName.Should().Be("CreditGestioneSollecitiAgent");
        module.Descriptor.WorkflowId.Should().Be("gestione-solleciti");
        module.Descriptor.ScopeDestination.Should().Be("reminders");
        module.Descriptor.InstructionIds.Should().HaveCount(4);
    }

    [Fact]
    public void EveryInstructionOfTheCapability_IsEmbedded()
    {
        AI.Framework.Agents.Core.Instructions.EmbeddedInstructionStore store = new(typeof(CapabilityDescriptor).Assembly);

        foreach (string id in GestioneSollecitiModule.DescriptorValue.InstructionIds)
        {
            store.Load(id).Should().NotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void TheTools_AreRegistered()
    {
        ServiceCollection services = new();
        IMcpServerBuilder builder = services.AddMcpServer();

        new GestioneSollecitiModule().AddTools(builder);

        services.Should().Contain(d => d.ServiceType == typeof(McpServerTool));
    }

    [Fact]
    public void TheOptions_GiveTheLimitsOfTheRuns()
    {
        GsWorkflowOptions options = new();

        options.ToRunLimits().PendingTimeout.Should().Be(TimeSpan.FromMinutes(60));
        options.ToRunLimits().MaxTokens.Should().Be(150_000);
        options.MaxCorrectionRounds.Should().Be(2);
        options.MaxValidationRounds.Should().Be(1);
        options.MaxRetryRounds.Should().Be(1);
    }
}
