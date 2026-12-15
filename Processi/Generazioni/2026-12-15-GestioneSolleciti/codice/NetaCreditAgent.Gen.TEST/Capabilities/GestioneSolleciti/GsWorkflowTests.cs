using AI.Framework.Mcp.Contracts.Workflows;
using NetaCreditAgent.Capabilities.GestioneSolleciti;
using NetaCreditAgent.Contracts;
using NetaCreditAgent.Reasoning;
using NetaCreditAgent.Reasoning.Node;
using NetaCreditAgent.Testing;

namespace NetaCreditAgent.Gen.TEST.Capabilities.GestioneSolleciti;

/// <summary>The graph of the card on the real engine, one test per path: the outcomes of every node and the final states.</summary>
public sealed class GsWorkflowTests
{
    private static async Task<GsHarness> ProposalForAbc123Async(string? proposal = null)
    {
        GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, proposal ?? GsFixtures.Abc123));
        NetaCreditToolResult asking = await h.WriteAsync("Sollecita ABC123");
        asking.WorkflowState.Should().Be("pending", h.Diagnostics);
        return h;
    }

    [Fact]
    public async Task AReminderIsProposedConfirmedAndRegisteredOnce()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123));

        NetaCreditToolResult asking = await h.WriteAsync("Sollecita ABC123");

        asking.WorkflowState.Should().Be("pending", h.Diagnostics);
        asking.ContentType.Should().Be("workflowPending");
        asking.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval);
        asking.Pending.ProposalVersion.Should().Be("v1");
        asking.Pending.ApprovalTool.Should().Be("credit_register_reminder");
        asking.Pending.ApprovalTitle.Should().Be("Registra sollecito");
        asking.Pending.Actions.Select(a => a.Id).Should().Equal("approve", "reject", "channel-email", "channel-letter");
        asking.Message.Should().Contain("Proposta per il cliente ABC123: sollecito tramite telefono.").And.Contain("Importo scaduto: 3500").And.Contain("Giorni di ritardo: 200");
        asking.Consumption.Should().NotBeEmpty();
        asking.Attachments.Should().ContainSingle(a => a.Type == "stepsReport");
        h.Models.Calls(GsNames.IntakeAgent).Should().Be(1);
        h.Node.Goals.Should().ContainSingle().Which.Should().Contain("ABC123");
        h.Node.NodeIds.Should().Equal(GsNames.ReasoningNodeId);
        h.Registered("ABC123").Should().Be(0);

        NetaCreditToolResult done = await h.ConfirmAsync();

        done.WorkflowState.Should().Be("completed", h.Diagnostics);
        done.Outcome.Should().Be("Registered");
        done.ErrorCode.Should().BeNull();
        done.Message.Should().StartWith("Sollecito registrato per il cliente ABC123 tramite telefono (riferimento REM-");
        h.Registered("ABC123").Should().Be(1);

        NetaCreditToolResult again = await h.ConfirmAsync(asking);
        again.WorkflowState.Should().Be("failed");
        again.ErrorCode.Should().NotBeNull();
        h.Registered("ABC123").Should().Be(1);
    }

    [Fact]
    public async Task ACustomerWithAnActivePlan_IsNotRemindable_WithoutTheNode()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC125"));

        NetaCreditToolResult result = await h.WriteAsync("sollecita ABC125");

        result.WorkflowState.Should().Be("completed", h.Diagnostics);
        result.Outcome.Should().Be("NotRemindable");
        result.ErrorCode.Should().Be("active-plan");
        result.Pending.Should().BeNull();
        result.Message.Should().Contain("piano di rateizzazione attivo");
        h.Node.Goals.Should().BeEmpty();
    }

    [Fact]
    public async Task ACodeThatIsNotInTheSource_EndsAsCustomerNotFound()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ZZZ999"));

        NetaCreditToolResult result = await h.WriteAsync("Sollecita ZZZ999");

        result.Outcome.Should().Be("CustomerNotFound", h.Diagnostics);
        result.ErrorCode.Should().Be("customer-not-found");
        result.Message.Should().StartWith("Il cliente ZZZ999 non risulta");
        h.Node.Goals.Should().BeEmpty();
    }

    [Fact]
    public async Task ACustomerThatVanishesBeforeTheValidation_EndsAsCustomerNotFound()
    {
        using GsHarness h = new();
        ((IDemoSourceControl)h.Store).VanishAfterReads("ABC123", 1);
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123));

        NetaCreditToolResult result = await h.WriteAsync("Sollecita ABC123");

        result.Outcome.Should().Be("CustomerNotFound", h.Diagnostics);
        h.Node.Goals.Should().HaveCount(1);
    }

    [Fact]
    public async Task ARequestOutOfScope_GetsTheTextOfTheCapabilities()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeOutOfScope);

        NetaCreditToolResult result = await h.WriteAsync("che tempo fa domani?");

        result.Outcome.Should().Be("OutOfScope", h.Diagnostics);
        result.ErrorCode.Should().Be("out-of-scope");
        result.Message.Should().Contain("Posso aiutarti con la preparazione di un sollecito");
    }

    [Fact]
    public async Task TwoAnswersThatAreNotJson_EndAsUnclear()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, "boh", "boh");

        NetaCreditToolResult result = await h.WriteAsync("mah");

        result.Outcome.Should().Be("Unclear", h.Diagnostics);
        result.ErrorCode.Should().Be("request-unclear");
        result.Message.Should().StartWith("Non ho capito la richiesta");
        h.Models.Calls(GsNames.IntakeAgent).Should().Be(2);
    }

    [Fact]
    public async Task ACodeNotInTheMessage_IsRefusedAndAskedAgain_WithTheCodesOnly()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ZZZ999"), GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123));

        NetaCreditToolResult result = await h.WriteAsync("Sollecita ABC123");

        result.WorkflowState.Should().Be("pending", h.Diagnostics);
        result.Message.Should().NotContain("ZZZ999");
        h.Models.Calls(GsNames.IntakeAgent).Should().Be(2);
        h.Models.Prompts[1].Last().Text.Should().Contain("ref-not-in-message").And.NotContain("Sollecita");
        h.Node.Goals[0].Should().Contain("ABC123").And.NotContain("ZZZ999");
    }

    [Fact]
    public async Task ATableWithoutTheRow_AsksWhichRow_AndAClickGoesOn()
    {
        using GsHarness h = new();
        h.Table(GsFixtures.ThreeCustomers);
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeNoRow);
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc124));

        NetaCreditToolResult choice = await h.WriteAsync("sollecita quel cliente");

        choice.WorkflowState.Should().Be("pending", h.Diagnostics);
        choice.ContentType.Should().Be("userChoice");
        choice.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Choice);
        choice.Pending.Options.Select(o => o.Id).Should().Equal("r1", "r2", "r3");
        choice.Pending.Options.Select(o => o.Label).Should().Equal("ABC123", "ABC124", "OMG777");
        choice.Message.Should().Be("Per quale cliente vuoi preparare il sollecito?");
        h.Node.Goals.Should().BeEmpty();

        NetaCreditToolResult approval = await h.WriteAsync("r2");

        approval.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval, h.Diagnostics);
        approval.Message.Should().Contain("cliente ABC124");
    }

    [Fact]
    public async Task AnAnswerThatIsNoneOfTheRows_EndsTheRun()
    {
        using GsHarness h = new();
        h.Table(GsFixtures.ThreeCustomers);
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeNoRow);
        await h.WriteAsync("sollecita quel cliente");

        NetaCreditToolResult result = await h.WriteAsync("r9");

        result.WorkflowState.Should().Be("completed", h.Diagnostics);
        result.Outcome.Should().Be("Cancelled");
        result.ErrorCode.Should().Be("choice-not-valid");
        h.Node.Goals.Should().BeEmpty();
    }

    [Fact]
    public async Task TheCodeIsReadFromTheRow_AndNothingElseOfTheTableReachesTheGoal()
    {
        using GsHarness h = new();
        h.Table(GsFixtures.WithCode);
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeRow(3));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Lmn555));

        NetaCreditToolResult result = await h.WriteAsync("sollecita il terzo");

        result.Message.Should().Contain("cliente LMN555", h.Diagnostics);
        h.Node.Goals[0].Should().Contain("LMN555").And.NotContain("Russo");
        h.Models.Prompts[0].Last().Text.Should().Contain("| Riga | Codice soggetto |").And.Contain("| 3 | LMN555 |");
    }

    [Fact]
    public async Task ATableWithoutTheCodeColumn_NeedsInput_ThenTheRightTableGoesOn()
    {
        using GsHarness h = new();
        h.Table(GsFixtures.WithoutCode);
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeNoColumn(3));

        NetaCreditToolResult result = await h.WriteAsync("sollecita il terzo");

        result.Outcome.Should().Be("NeedsInput", h.Diagnostics);
        result.ErrorCode.Should().Be("needs-input");
        result.Message.Should().Contain("serve anche il codice soggetto").And.Contain("non ha una colonna");

        h.Table(GsFixtures.WithCode);
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeRow(3));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Lmn555));
        NetaCreditToolResult again = await h.WriteAsync("sollecita il terzo");
        again.WorkflowState.Should().Be("pending");
        again.RunId.Should().NotBe(result.RunId);
    }

    [Fact]
    public async Task AFigureThatDoesNotMatchTheSource_GoesBackToTheNodeOnce_WithTheCodes()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123WrongAmount), new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123));

        NetaCreditToolResult result = await h.WriteAsync("Sollecita ABC123");

        result.Pending!.ProposalVersion.Should().Be("v1", h.Diagnostics);
        result.Message.Should().Contain("3500").And.NotContain("9999");
        h.Node.Goals.Should().HaveCount(2);
        h.Node.Goals[1].Should().Contain("fact-mismatch:overdue_amount");
    }

    [Fact]
    public async Task AReminderWithAnOpenPromise_IsRefused_ThenNoActionIsConfirmed()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC126"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc126Reminder), new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc126None));

        NetaCreditToolResult asking = await h.WriteAsync("sollecita ABC126");

        asking.Pending!.Actions.Select(a => a.Id).Should().Equal("approve", "reject");
        asking.Pending.ApprovalTitle.Should().Be("Chiudi senza azione");
        asking.Message.Should().Contain("nessuna azione adesso").And.Contain("Conferma con il pulsante oppure annulla.");
        h.Node.Goals[1].Should().Contain("open-promise-blocks-reminder");

        NetaCreditToolResult done = await h.ConfirmAsync();

        done.Outcome.Should().Be("NoAction", h.Diagnostics);
        done.Message.Should().StartWith("Nessuna azione adesso per il cliente ABC126: non ho registrato nulla.").And.Contain("- Una promessa di pagamento è aperta.");
        h.Registered("ABC126").Should().Be(0);
    }

    [Fact]
    public async Task AProposalRefusedTwice_AsksTheOperator_WithoutProceed_AndCancelEnds()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123WrongDays), new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123WrongDays));

        NetaCreditToolResult choice = await h.WriteAsync("Sollecita ABC123");

        choice.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Choice, h.Diagnostics);
        choice.Pending.Options.Select(o => o.Id).Should().Equal("retry", "cancel");
        choice.Message.Should().Be("Non sono riuscito a preparare una proposta affidabile nei limiti previsti. Come vuoi procedere?");

        NetaCreditToolResult cancelled = await h.WriteAsync("cancel");

        cancelled.WorkflowState.Should().Be("cancelled", h.Diagnostics);
        cancelled.Outcome.Should().Be("Cancelled");
        cancelled.ErrorCode.Should().BeNull();
    }

    [Fact]
    public async Task AnOptionNotOfferedAfterALimit_EndsTheRun()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123WrongDays), new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123WrongDays));
        await h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult result = await h.WriteAsync("proceed");

        result.WorkflowState.Should().Be("completed", h.Diagnostics);
        result.ErrorCode.Should().Be("choice-not-valid");
        h.Node.Goals.Should().HaveCount(2);
    }

    [Fact]
    public async Task ALimitOfTheNode_LetsTheOperatorUseTheProposal_WithTheCaveat()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Unverified, GsFixtures.Abc123, StopReason.MaxSteps));

        NetaCreditToolResult choice = await h.WriteAsync("Sollecita ABC123");
        choice.Pending!.Options.Select(o => o.Id).Should().Equal("retry", "proceed", "cancel");

        NetaCreditToolResult approval = await h.WriteAsync("proceed");

        approval.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval, h.Diagnostics);
        approval.Message.Should().Contain("non ha superato del tutto il controllo di qualità");
    }

    [Fact]
    public async Task TryingAgain_RunsTheNodeNarrower_AndASecondFailureEndsWithoutAProposal()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.NoOutput, null), new PreparedNode(NodeOutcome.NoOutput, null));

        NetaCreditToolResult choice = await h.WriteAsync("Sollecita ABC123");
        choice.Pending!.Options.Select(o => o.Id).Should().Equal("retry", "cancel");

        NetaCreditToolResult result = await h.WriteAsync("retry");

        result.Outcome.Should().Be("NoProposal", h.Diagnostics);
        result.ErrorCode.Should().Be("no-proposal");
        h.Node.Goals[1].Should().Contain("Work with the essentials only");
        h.Node.Limits[1].MaxVerificationRounds.Should().Be(0);
        h.Node.Limits[1].MaxSteps.Should().Be(Math.Max(2, h.Node.Limits[0].MaxSteps / 2));
    }

    [Fact]
    public async Task TryingAgain_CanEndInAProposal()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.NoOutput, null), new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123));
        await h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult result = await h.WriteAsync("retry");

        result.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval, h.Diagnostics);
    }

    [Fact]
    public async Task AnUnverifiedProposal_GoesOnWithTheCaveat()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Unverified, GsFixtures.Abc123));

        NetaCreditToolResult result = await h.WriteAsync("Sollecita ABC123");

        result.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval, h.Diagnostics);
        result.Message.Should().Contain("non ha superato del tutto il controllo di qualità");
    }

    [Fact]
    public async Task ChannelButtons_MakeNewVersions_UntilOnlyConfirmAndCancelAreLeft()
    {
        using GsHarness h = await ProposalForAbc123Async();
        NetaCreditToolResult first = h.Last!;

        NetaCreditToolResult v2 = await h.WriteAsync("channel-email");
        v2.Pending!.ProposalVersion.Should().Be("v2", h.Diagnostics);
        v2.Message.Should().Contain("tramite e-mail");
        v2.Consumption.Should().BeEmpty();
        v2.Pending.Actions.Select(a => a.Id).Should().Equal("approve", "reject", "channel-phone", "channel-letter");

        NetaCreditToolResult stale = await h.ConfirmAsync(first);
        stale.WorkflowState.Should().Be("failed");
        stale.ErrorCode.Should().NotBeNull();

        NetaCreditToolResult v3 = await h.WriteAsync("channel-letter");
        v3.Pending!.ProposalVersion.Should().Be("v3");
        v3.Pending.Actions.Select(a => a.Id).Should().Equal("approve", "reject");
        v3.Message.Should().Contain("Hai raggiunto il numero massimo di correzioni: puoi solo confermare o annullare.");

        NetaCreditToolResult again = await h.WriteAsync("channel-phone");
        again.Pending!.ProposalVersion.Should().Be("v3");
        again.Message.Should().StartWith("Hai raggiunto il numero massimo di correzioni.");

        NetaCreditToolResult text = await h.WriteAsync("meglio una mail");
        text.Message.Should().StartWith("Hai raggiunto il numero massimo di correzioni.");
        h.Models.Calls(GsNames.CorrectionAgent).Should().Be(0);

        NetaCreditToolResult done = await h.ConfirmAsync(text);
        done.Message.Should().Contain("tramite lettera", h.Diagnostics);
        h.Registered("ABC123").Should().Be(1);
    }

    [Fact]
    public async Task TheSameChannel_ChangesNothing()
    {
        using GsHarness h = await ProposalForAbc123Async();

        NetaCreditToolResult result = await h.WriteAsync("channel-phone");

        result.Pending!.ProposalVersion.Should().Be("v1", h.Diagnostics);
        result.Message.Should().StartWith("La modifica richiesta non cambia la proposta.");
    }

    [Theory]
    [InlineData("unsupported_channel", null, "Il canale richiesto non è disponibile: puoi usare e-mail, telefono o lettera.")]
    [InlineData("affirm", null, "Un messaggio scritto non conferma")]
    [InlineData("other", null, "Non ho capito la modifica richiesta.")]
    [InlineData("change_channel", "phone", "La modifica richiesta non cambia la proposta.")]
    public async Task AWrittenCorrectionThatChangesNothing_ShowsTheSameVersionWithANotice(string intent, string? channel, string notice)
    {
        using GsHarness h = await ProposalForAbc123Async();
        string firstRequest = h.Last!.Pending!.RequestId;
        h.Models.Prepare(GsNames.CorrectionAgent, GsFixtures.Correction(intent, channel));

        NetaCreditToolResult result = await h.WriteAsync("testo dell'operatore");

        result.Pending!.ProposalVersion.Should().Be("v1", h.Diagnostics);
        result.Pending.RequestId.Should().NotBe(firstRequest);
        result.Message.Should().StartWith(notice);
        h.Registered("ABC123").Should().Be(0);
        h.Models.Prompts.Last()[1].Text.Should().Contain("Canale della proposta mostrata: phone");
    }

    [Fact]
    public async Task AWrittenChannel_MakesANewVersion()
    {
        using GsHarness h = await ProposalForAbc123Async();
        h.Models.Prepare(GsNames.CorrectionAgent, GsFixtures.Correction("change_channel", "email"));

        NetaCreditToolResult result = await h.WriteAsync("mandagli una PEC");

        result.Pending!.ProposalVersion.Should().Be("v2", h.Diagnostics);
        result.Message.Should().Contain("tramite e-mail");
        h.Models.Calls(GsNames.CorrectionAgent).Should().Be(1);
    }

    [Fact]
    public async Task AWrittenCancel_EndsTheRun()
    {
        using GsHarness h = await ProposalForAbc123Async();
        h.Models.Prepare(GsNames.CorrectionAgent, GsFixtures.Correction("cancel", null));

        NetaCreditToolResult result = await h.WriteAsync("annulla tutto");

        result.WorkflowState.Should().Be("cancelled", h.Diagnostics);
        result.Outcome.Should().Be("Cancelled");
    }

    [Fact]
    public async Task TwoCorrectionsTheModelNeverGetsRight_AreNotUnderstood()
    {
        using GsHarness h = await ProposalForAbc123Async();
        h.Models.Prepare(GsNames.CorrectionAgent, "boh", """{"intent":"cancel","channel":"email"}""");

        NetaCreditToolResult result = await h.WriteAsync("??");

        result.Message.Should().StartWith("Non ho capito la modifica richiesta.", h.Diagnostics);
        h.Models.Calls(GsNames.CorrectionAgent).Should().Be(2);
    }

    [Fact]
    public async Task TheButtonCancel_EndsTheRun_AndTheNextRequestStartsANewOne()
    {
        using GsHarness h = await ProposalForAbc123Async();
        string firstRun = h.Last!.RunId!;

        NetaCreditToolResult cancelled = await h.WriteAsync("reject");
        cancelled.WorkflowState.Should().Be("cancelled", h.Diagnostics);
        cancelled.Message.Should().Contain("Operazione annullata");

        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("ABC123"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Abc123));
        NetaCreditToolResult again = await h.WriteAsync("Sollecita ABC123");
        again.WorkflowState.Should().Be("pending");
        again.RunId.Should().NotBe(firstRun);
    }

    [Fact]
    public async Task APromiseBornAfterTheProposal_IsAConflict()
    {
        using GsHarness h = await ProposalForAbc123Async();
        ((IDemoSourceControl)h.Store).AddOpenPromise("ABC123");

        NetaCreditToolResult result = await h.ConfirmAsync();

        result.Outcome.Should().Be("Conflict", h.Diagnostics);
        result.ErrorCode.Should().Be("state-changed");
        result.Message.Should().Contain("Riscrivi la richiesta");
        h.Registered("ABC123").Should().Be(0);
    }

    [Fact]
    public async Task ABlockedCustomer_IsRejectedByTheSource()
    {
        using GsHarness h = new();
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeCode("BLK001"));
        h.Node.Prepare(new PreparedNode(NodeOutcome.Verified, GsFixtures.Blk001));
        await h.WriteAsync("sollecita BLK001");

        NetaCreditToolResult result = await h.ConfirmAsync();

        result.Outcome.Should().Be("Rejected", h.Diagnostics);
        result.ErrorCode.Should().Be("registration-rejected");
        result.Message.Should().Contain("il cliente risulta bloccato");
    }

    [Fact]
    public async Task ASourceThatDoesNotAnswer_IsAnUnknownOutcome_NeverRepeated()
    {
        using GsHarness h = await ProposalForAbc123Async();
        NetaCreditToolResult asking = h.Last!;
        ((IDemoSourceControl)h.Store).SimulateNext("Timeout");

        NetaCreditToolResult result = await h.ConfirmAsync();

        result.Outcome.Should().Be("OutcomeUnknown", h.Diagnostics);
        result.ErrorCode.Should().Be("registration-outcome-unknown");
        result.Message.Should().Contain("Non lo ripeto");

        NetaCreditToolResult again = await h.ConfirmAsync(asking);
        again.WorkflowState.Should().Be("failed");
        h.Registered("ABC123").Should().Be(0);
    }

    [Fact]
    public async Task AConfirmationAfterTheExpiry_ExpiresTheRun()
    {
        using GsHarness h = await ProposalForAbc123Async();
        h.Clock.Advance(TimeSpan.FromMinutes(61));

        NetaCreditToolResult result = await h.ConfirmAsync();

        result.WorkflowState.Should().Be("expired", h.Diagnostics);
        h.Registered("ABC123").Should().Be(0);
    }

    [Fact]
    public async Task AConfirmationOfAnUnknownRun_ChangesNothing()
    {
        using GsHarness h = await ProposalForAbc123Async();
        NetaCreditToolResult asking = h.Last!;

        NetaCreditToolResult result = await h.ConfirmAsync(asking with { Pending = asking.Pending! with { RunId = "unknown" } });

        result.WorkflowState.Should().Be("failed");
        result.ErrorCode.Should().Be("not-found");
    }

    [Fact]
    public async Task AConfirmationOnAChoice_ChangesNothing()
    {
        using GsHarness h = new();
        h.Table(GsFixtures.ThreeCustomers);
        h.Models.Prepare(GsNames.IntakeAgent, GsFixtures.IntakeNoRow);
        NetaCreditToolResult choice = await h.WriteAsync("sollecita quel cliente");

        NetaCreditToolResult result = await h.ConfirmAsync(choice with { Pending = choice.Pending! with { ProposalVersion = "v1" } });

        result.WorkflowState.Should().Be("failed");
        result.ErrorCode.Should().Be("not-pending");
    }
}
