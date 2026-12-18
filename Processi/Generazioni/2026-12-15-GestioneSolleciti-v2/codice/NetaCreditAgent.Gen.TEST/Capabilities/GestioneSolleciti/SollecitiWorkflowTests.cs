using AI.Framework.Agents.Workflows.Runs;
using AI.Framework.Mcp.Contracts.Content;
using AI.Framework.Mcp.Contracts.Workflows;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using NetaCreditAgent.Capabilities.GestioneSolleciti;
using NetaCreditAgent.Contracts;
using NetaCreditAgent.Domain.Credit;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Reasoning;
using NetaCreditAgent.Reasoning.Node;
using NetaCreditAgent.Steps;
using NetaCreditAgent.Testing;

namespace NetaCreditAgent.Gen.TEST.Capabilities.GestioneSolleciti;

/// <summary>The graph of the card on the real engine: every outcome of every node, through the capability as the turn of the agent calls it.</summary>
public sealed class SollecitiWorkflowTests : IDisposable
{
    private const string Table = "| Codice soggetto | Ragione sociale | Importo scaduto |\n|---|---|---|\n| ABC123 | Neri Paolo | 3500 |\n| ABC124 | Bianchi Luca | 2250 |\n| LMN555 | Russo Giulia | 640 |";

    private readonly SollecitiHarness _h = new();

    public void Dispose() => _h.Dispose();

    [Fact]
    public async Task AReminder_IsProposed_ConfirmedWithTheButton_AndRegisteredOnce()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());

        NetaCreditToolResult asking = await _h.WriteAsync("Sollecita ABC123");

        asking.WorkflowState.Should().Be("pending");
        asking.RouteKind.Should().Be("workflow:gestione-solleciti");
        asking.SelectedAgent.Should().Be(GestioneSollecitiModule.RouteName);
        asking.ContentType.Should().Be(NetaToolContentTypes.WorkflowPending);
        asking.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval);
        asking.Pending.ProposalVersion.Should().Be("v1");
        asking.Pending.ApprovalTool.Should().Be("credit_register_reminder");
        asking.Pending.ApprovalTitle.Should().Be("Registra sollecito");
        asking.Pending.Actions.Select(a => a.Id).Should().Equal("approve", "reject", "channel-email", "channel-letter");
        asking.Message.Should().StartWith("Proposta per il cliente ABC123: sollecito tramite telefono.").And.Contain("- Importo scaduto: 3500");
        asking.Consumption.Select(c => c.StepName).Should().Contain([SollecitiStepNames.Intake, SollecitiStepNames.Reasoning]);
        asking.Attachments.Should().ContainSingle().Which.Type.Should().Be(StepsReport.AttachmentType);
        asking.Attachments[0].GetText().Should().StartWith(StepsReport.Title).And.Contain("Attesa dell'operatore");
        _h.Registered("ABC123").Should().Be(0);

        NetaCreditToolResult done = await _h.ConfirmAsync(asking);

        done.WorkflowState.Should().Be("completed");
        done.Outcome.Should().Be("Registered");
        done.ErrorCode.Should().BeNull();
        done.Message.Should().StartWith("Sollecito registrato per il cliente ABC123 tramite telefono (riferimento REM-");
        _h.Registered("ABC123").Should().Be(1);

        NetaCreditToolResult again = await _h.ConfirmAsync(asking);
        again.WorkflowState.Should().Be("failed");
        again.ErrorCode.Should().Be("not-pending");
        again.Message.Should().StartWith("Questa risposta non corrisponde più");
        _h.Registered("ABC123").Should().Be(1);
    }

    [Fact]
    public async Task ACustomerWithAnActivePlan_IsNotReasonedAbout()
    {
        _h.IntakeCode("ABC125");

        NetaCreditToolResult result = await _h.WriteAsync("sollecita ABC125");

        result.Outcome.Should().Be("NotRemindable");
        result.ErrorCode.Should().Be("active-plan");
        result.ErrorMessage.Should().Be(SollecitiTexts.ErrorMessage);
        result.Message.Should().Contain("piano di rateizzazione attivo");
        _h.Node.Goals.Should().BeEmpty();
        result.Attachments.Should().ContainSingle();
    }

    [Fact]
    public async Task ACodeThatIsNotInTheSource_EndsAsNotFound_WithTheCodeAsWritten()
    {
        _h.IntakeCode("zzz999");

        NetaCreditToolResult result = await _h.WriteAsync("Sollecita zzz999");

        result.Outcome.Should().Be("CustomerNotFound");
        result.ErrorCode.Should().Be("customer-not-found");
        result.Message.Should().Be("Il cliente zzz999 non risulta nell'estratto conto. Controlla il codice e riprova.");
    }

    [Fact]
    public async Task ACustomerThatVanishesBeforeTheValidation_EndsAsNotFound()
    {
        ((IDemoSourceControl)_h.Source).VanishAfterReads("ABC123", 1);
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());

        NetaCreditToolResult result = await _h.WriteAsync("Sollecita ABC123");

        result.Outcome.Should().Be("CustomerNotFound");
        _h.Node.Goals.Should().HaveCount(1);
    }

    [Fact]
    public async Task ARowOfTheTable_IsChosenByClick_AndAnotherAnswerEndsTheRun()
    {
        _h.History.Add(new ChatMessage(ChatRole.Assistant, Table));
        _h.Intake("{\"intent\":\"remind\",\"tableColumns\":{\"customerCode\":\"Codice soggetto\"},\"tableRow\":null,\"customerRefInMessage\":null,\"channel\":\"email\"}");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.ProposalJson("ABC124", "reminder", "email", ("overdue_amount", "2250", CreditReadToolNames.GetOverdueDocuments)));

        NetaCreditToolResult choice = await _h.WriteAsync("sollecita quel cliente");

        choice.WorkflowState.Should().Be("pending");
        choice.ContentType.Should().Be(NetaToolContentTypes.UserChoice);
        choice.Message.Should().Be(SollecitiTexts.ChooseRowQuestion);
        choice.Pending!.Options.Select(o => (o.Id, o.Label, o.Description)).Should().Equal(("r1", "ABC123", "Riga 1"), ("r2", "ABC124", "Riga 2"), ("r3", "LMN555", "Riga 3"));
        _h.Node.Goals.Should().BeEmpty();

        // A button of the approval is not an answer to a choice: nothing changes.
        NetaCreditToolResult stale = await _h.WriteAsync("channel-email");
        stale.ErrorCode.Should().Be("not-pending");

        NetaCreditToolResult approval = await _h.WriteAsync("r2");

        approval.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval);
        approval.Message.Should().Contain("cliente ABC124");
        _h.Node.Goals[0].Should().Contain("ABC124").And.Contain("'email'").And.NotContain("Bianchi");
    }

    [Fact]
    public async Task AnAnswerThatIsNoneOfTheRows_EndsTheRunAsChoiceNotValid()
    {
        _h.History.Add(new ChatMessage(ChatRole.Assistant, Table));
        _h.Intake("{\"intent\":\"remind\",\"tableColumns\":{\"customerCode\":\"Codice soggetto\"},\"tableRow\":null,\"customerRefInMessage\":null,\"channel\":null}");
        await _h.WriteAsync("sollecita quel cliente");

        NetaCreditToolResult result = await _h.WriteAsync("r9");

        result.WorkflowState.Should().Be("completed");
        result.Outcome.Should().Be("Cancelled");
        result.ErrorCode.Should().Be("choice-not-valid");
    }

    [Theory]
    [InlineData("{\"intent\":\"out_of_scope\",\"tableColumns\":{},\"tableRow\":null,\"customerRefInMessage\":null,\"channel\":null}", "OutOfScope", "out-of-scope")]
    [InlineData("{\"intent\":\"unclear\",\"tableColumns\":{},\"tableRow\":null,\"customerRefInMessage\":null,\"channel\":null}", "Unclear", "request-unclear")]
    [InlineData("{\"intent\":\"remind\",\"tableColumns\":{},\"tableRow\":null,\"customerRefInMessage\":null,\"channel\":null}", "NeedsInput", "needs-input")]
    public async Task ARequestThatCannotStart_EndsWithTheTextOfItsFinalState(string reply, string outcome, string errorCode)
    {
        _h.Intake(reply);

        NetaCreditToolResult result = await _h.WriteAsync("una richiesta");

        result.Outcome.Should().Be(outcome);
        result.ErrorCode.Should().Be(errorCode);
        _h.Node.Goals.Should().BeEmpty();
        if (outcome == "OutOfScope")
        {
            result.Message.Should().Be("Posso aiutarti con la gestione del sollecito di un cliente scaduto. Questa richiesta non rientra tra le mie funzioni.");
        }
    }

    [Fact]
    public async Task TwoRefusedAnswers_EndAsUnclear_WithTwoModelCalls()
    {
        _h.Intake("boh");
        _h.Intake("boh");

        NetaCreditToolResult result = await _h.WriteAsync("mah");

        result.Outcome.Should().Be("Unclear");
        result.Message.Should().Be(SollecitiTexts.Unclear);
        _h.Models.Calls(IntakeInterpreter.AgentId).Should().Be(2);
        _h.Models.Requests[1].Messages.Last().Text.Should().Be("La tua risposta è stata rifiutata (invalid-json). Rispondi di nuovo solo con l'oggetto JSON che rispetta le regole.");
    }

    [Fact]
    public async Task AProposalRefusedByTheRules_GoesBackToTheNodeOnce_WithTheCodes()
    {
        _h.IntakeCode("ABC126");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.ProposalJson("ABC126", "reminder", "email", ("overdue_amount", "4400", CreditReadToolNames.GetOverdueDocuments)));
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.ProposalJson("ABC126", "none", null, ("overdue_amount", "4400", CreditReadToolNames.GetOverdueDocuments), ("open_promises", "1", CreditReadToolNames.GetCustomerHistory)));

        NetaCreditToolResult result = await _h.WriteAsync("sollecita ABC126");

        result.Pending!.Actions.Select(a => a.Id).Should().Equal("approve", "reject");
        result.Pending.ApprovalTitle.Should().Be("Chiudi senza azione");
        result.Message.Should().Contain("nessuna azione adesso").And.EndWith("Conferma con il pulsante oppure annulla.");
        _h.Node.Goals.Should().HaveCount(2);
        _h.Node.Goals[1].Should().Contain("open-promise-blocks-reminder");

        NetaCreditToolResult done = await _h.ConfirmAsync(result);

        done.Outcome.Should().Be("NoAction");
        done.Message.Should().StartWith("Nessuna azione adesso per il cliente ABC126: non ho registrato nulla.\n- Motivo di prova.");
        _h.Registered("ABC126").Should().Be(0);
    }

    [Fact]
    public async Task AProposalRefusedTwice_IsNeverShown_AndTheOperatorCancels()
    {
        JsonNodeProposal wrong = new(SollecitiHarness.ProposalJson("ABC123", "reminder", "phone", ("days_past_due", "1", CreditReadToolNames.GetOverdueDocuments)));
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, wrong.Copy());
        _h.Proposal(NodeOutcome.Verified, wrong.Copy());

        NetaCreditToolResult choice = await _h.WriteAsync("Sollecita ABC123");

        choice.Pending!.Options.Select(o => o.Id).Should().Equal("retry", "cancel");
        choice.Message.Should().Be(SollecitiTexts.FallbackQuestion);
        _h.Node.Goals[1].Should().Contain("fact-mismatch:days_past_due");

        NetaCreditToolResult cancelled = await _h.WriteAsync("cancel");

        cancelled.WorkflowState.Should().Be("cancelled");
        cancelled.Outcome.Should().Be("Cancelled");
        cancelled.ErrorCode.Should().BeNull();
    }

    [Fact]
    public async Task AnOptionThatIsNotOffered_AfterALimit_EndsTheRunAsChoiceNotValid()
    {
        JsonNodeProposal wrong = new(SollecitiHarness.ProposalJson("ABC123", "reminder", "phone", ("days_past_due", "1", CreditReadToolNames.GetOverdueDocuments)));
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, wrong.Copy());
        _h.Proposal(NodeOutcome.Verified, wrong.Copy());
        await _h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult result = await _h.WriteAsync("proceed");

        result.Outcome.Should().Be("Cancelled");
        result.ErrorCode.Should().Be("choice-not-valid");
    }

    [Fact]
    public async Task ALimitOfTheNode_OffersTheProposalAsItIs_WithTheCaveat()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Unverified, SollecitiHarness.Abc123(), StopReason.MaxSteps);

        NetaCreditToolResult choice = await _h.WriteAsync("Sollecita ABC123");

        choice.Pending!.Options.Select(o => o.Id).Should().Equal("retry", "proceed", "cancel");

        NetaCreditToolResult approval = await _h.WriteAsync("proceed");

        approval.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval);
        approval.Message.Should().Contain("non ha superato del tutto il controllo di qualità");
    }

    [Fact]
    public async Task AnUnverifiedProposalWithoutALimit_GoesOnWithTheCaveat()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Unverified, SollecitiHarness.Abc123());

        NetaCreditToolResult approval = await _h.WriteAsync("Sollecita ABC123");

        approval.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval);
        approval.Message.Should().Contain("Attenzione: questa proposta non ha superato del tutto il controllo di qualità.");
    }

    [Fact]
    public async Task TryingAgain_RunsTheNodeNarrower_AndOnlyOnce()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.NoOutput, null);
        _h.Proposal(NodeOutcome.NoOutput, null);

        NetaCreditToolResult choice = await _h.WriteAsync("Sollecita ABC123");
        choice.Pending!.Options.Select(o => o.Id).Should().Equal("retry", "cancel");

        NetaCreditToolResult result = await _h.WriteAsync("retry");

        result.Outcome.Should().Be("NoProposal");
        result.ErrorCode.Should().Be("no-proposal");
        _h.Node.Goals[1].Should().Contain("Work with the essentials only");
        _h.Node.MaxSteps[1].Should().Be(Math.Max(2, _h.Node.MaxSteps[0] / 2));
    }

    [Fact]
    public async Task TryingAgain_CanEndInAnApproval()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.NoOutput, null);
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        await _h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult result = await _h.WriteAsync("retry");

        result.Pending!.Kind.Should().Be(NetaPendingRequestKinds.Approval);
        result.Pending.ProposalVersion.Should().Be("v1");
    }

    [Fact]
    public async Task ChangingTheChannelByButton_MakesANewVersion_AndTheOldConfirmationIsStale()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult first = await _h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult second = await _h.WriteAsync("channel-email");

        second.Pending!.ProposalVersion.Should().Be("v2");
        second.Message.Should().Contain("tramite e-mail");
        second.Consumption.Should().BeEmpty();

        NetaCreditToolResult stale = await _h.ConfirmAsync(first);
        stale.WorkflowState.Should().Be("failed");
        stale.ErrorCode.Should().NotBeNull();

        NetaCreditToolResult done = await _h.ConfirmAsync(second);
        done.Outcome.Should().Be("Registered");
        done.Message.Should().Contain("tramite e-mail");
    }

    [Fact]
    public async Task AfterTheLastCorrection_OnlyConfirmAndCancelAreLeft()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        await _h.WriteAsync("Sollecita ABC123");
        await _h.WriteAsync("channel-email");

        NetaCreditToolResult third = await _h.WriteAsync("channel-letter");

        third.Pending!.ProposalVersion.Should().Be("v3");
        third.Pending.Actions.Select(a => a.Id).Should().Equal("approve", "reject");
        third.Message.Should().EndWith("Hai raggiunto il numero massimo di correzioni: puoi solo confermare o annullare.");

        NetaCreditToolResult again = await _h.WriteAsync("channel-phone");
        again.Pending!.ProposalVersion.Should().Be("v3");
        again.Message.Should().StartWith("Hai raggiunto il numero massimo di correzioni.");

        NetaCreditToolResult written = await _h.WriteAsync("annulla");
        written.Message.Should().StartWith("Hai raggiunto il numero massimo di correzioni.");
        _h.Models.Calls(CorrectionInterpreter.AgentId).Should().Be(0);
    }

    [Theory]
    [InlineData("channel-phone")]
    [InlineData("channel-sms")]
    public async Task AChannelThatChangesNothing_ShowsTheSameProposalAgain(string action)
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult first = await _h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult again = await _h.WriteAsync(action);

        again.Pending!.ProposalVersion.Should().Be("v1");
        again.Pending.RequestId.Should().NotBe(first.Pending!.RequestId);
        again.Message.Should().StartWith(SollecitiTexts.Notices.NothingToChange + "\n\n");
    }

    [Fact]
    public async Task RejectByButton_EndsTheRun_AndTheNextRequestStartsANewOne()
    {
        _h.IntakeCode("ABC123");
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult first = await _h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult cancelled = await _h.WriteAsync("reject");

        cancelled.WorkflowState.Should().Be("cancelled");
        cancelled.Message.Should().Be(SollecitiTexts.Cancelled);

        NetaCreditToolResult next = await _h.WriteAsync("Sollecita ABC123");
        next.RunId.Should().NotBe(first.RunId);
    }

    [Fact]
    public async Task ApproveWrittenInTheMessage_IsNotTheButton()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        await _h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult result = await _h.WriteAsync("approve");

        result.WorkflowState.Should().Be("failed");
        result.ErrorCode.Should().Be("not-pending");
        result.Attachments.Should().BeEmpty();
        _h.Registered("ABC123").Should().Be(0);
    }

    [Theory]
    [InlineData("change_channel", "\"email\"", null, "v2")]
    [InlineData("change_channel", "\"phone\"", SollecitiTexts.Notices.NothingToChange, "v1")]
    [InlineData("unsupported_channel", "null", SollecitiTexts.Notices.ChannelNotAvailable, "v1")]
    [InlineData("affirm", "null", SollecitiTexts.Notices.TextDoesNotConfirm, "v1")]
    [InlineData("other", "null", SollecitiTexts.Notices.NotUnderstood, "v1")]
    public async Task AWrittenCorrection_IsInterpretedByTheModel_AndDecidedByTheCode(string intent, string channel, string? notice, string version)
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        await _h.WriteAsync("Sollecita ABC123");
        _h.Correction(intent, channel);

        NetaCreditToolResult result = await _h.WriteAsync("un messaggio");

        result.Pending!.ProposalVersion.Should().Be(version);
        if (notice is not null)
        {
            result.Message.Should().StartWith(notice);
        }

        _h.Models.Calls(CorrectionInterpreter.AgentId).Should().Be(1);
        result.Consumption.Select(c => c.StepName).Should().Contain(SollecitiStepNames.Correction);
        _h.Registered("ABC123").Should().Be(0);
    }

    [Fact]
    public async Task AWrittenCancel_EndsTheRun()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        await _h.WriteAsync("Sollecita ABC123");
        _h.Correction("cancel");

        NetaCreditToolResult result = await _h.WriteAsync("annulla tutto");

        result.WorkflowState.Should().Be("cancelled");
        result.Outcome.Should().Be("Cancelled");
    }

    [Fact]
    public async Task AnEmptyText_IsNotUnderstood()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        await _h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult result = await _h.WriteAsync("   ");

        result.Message.Should().StartWith(SollecitiTexts.Notices.NotUnderstood);
        _h.Models.Calls(CorrectionInterpreter.AgentId).Should().Be(0);
    }

    [Fact]
    public async Task APromiseBornAfterTheProposal_IsAConflict()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult asking = await _h.WriteAsync("Sollecita ABC123");
        ((IDemoSourceControl)_h.Source).AddOpenPromise("ABC123");

        NetaCreditToolResult result = await _h.ConfirmAsync(asking);

        result.Outcome.Should().Be("Conflict");
        result.ErrorCode.Should().Be("state-changed");
        result.Message.Should().Contain("Riscrivi la richiesta");
        _h.Registered("ABC123").Should().Be(0);
    }

    [Fact]
    public async Task ABlockedCustomer_IsRejectedByTheSource()
    {
        _h.IntakeCode("BLK001");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.ProposalJson("BLK001", "reminder", "email", ("overdue_amount", "700", CreditReadToolNames.GetOverdueDocuments)));
        NetaCreditToolResult asking = await _h.WriteAsync("sollecita BLK001");

        NetaCreditToolResult result = await _h.ConfirmAsync(asking);

        result.Outcome.Should().Be("Rejected");
        result.ErrorCode.Should().Be("registration-rejected");
        result.Message.Should().Be("Il sollecito è stato rifiutato: il cliente risulta bloccato. Non è stato registrato nulla e non riprovo.");
    }

    [Fact]
    public async Task ASourceThatDoesNotAnswer_GivesAnUnknownOutcome_NeverRepeated()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult asking = await _h.WriteAsync("Sollecita ABC123");
        _h.Source.SimulateNext(FakeStoreBehavior.Timeout);

        NetaCreditToolResult result = await _h.ConfirmAsync(asking);

        result.Outcome.Should().Be("OutcomeUnknown");
        result.ErrorCode.Should().Be("registration-outcome-unknown");
        result.Message.Should().Contain("Non lo ripeto");
        (await _h.ConfirmAsync(asking)).WorkflowState.Should().Be("failed");
        _h.Registered("ABC123").Should().Be(0);
    }

    [Fact]
    public async Task AnEffectAlreadyStarted_IsNotAttemptedAgain()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult asking = await _h.WriteAsync("Sollecita ABC123");
        (await _h.Runs.TryBeginEffectAsync(_h.Owner, asking.RunId!, new WorkflowEffect("other-replica", DateTimeOffset.UtcNow, null))).Should().BeTrue();

        NetaCreditToolResult result = await _h.ConfirmAsync(asking);

        result.Outcome.Should().Be("AlreadyAttempted");
        result.ErrorCode.Should().Be("effect-already-attempted");
        _h.Registered("ABC123").Should().Be(0);
    }

    [Fact]
    public async Task AConfirmationAfterTheExpiry_ClosesTheRunAsExpired()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult asking = await _h.WriteAsync("Sollecita ABC123");
        _h.Clock.Advance(TimeSpan.FromMinutes(61));

        NetaCreditToolResult result = await _h.ConfirmAsync(asking);

        result.WorkflowState.Should().Be("expired");
        result.ErrorCode.Should().Be("expired");
        result.Message.Should().Be(SollecitiTexts.EngineExpired);
        _h.Registered("ABC123").Should().Be(0);
    }

    [Fact]
    public async Task AConfirmationOfAnUnknownRun_ChangesNothing()
    {
        using IServiceScope scope = _h.Services.CreateScope();
        SollecitiCapability capability = scope.ServiceProvider.GetRequiredService<SollecitiCapability>();

        NetaCreditToolResult result = await capability.ConfirmAsync(_h.Owner, "unknown", "request", "v1", CancellationToken.None);

        result.WorkflowState.Should().Be("failed");
        result.ErrorCode.Should().Be("not-found");
    }

    [Fact]
    public async Task AConfirmationOnAChoice_ChangesNothing()
    {
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.NoOutput, null);
        NetaCreditToolResult choice = await _h.WriteAsync("Sollecita ABC123");
        using IServiceScope scope = _h.Services.CreateScope();
        SollecitiCapability capability = scope.ServiceProvider.GetRequiredService<SollecitiCapability>();

        NetaCreditToolResult result = await capability.ConfirmAsync(_h.Owner, choice.RunId!, choice.Pending!.RequestId, "v1", CancellationToken.None);

        result.ErrorCode.Should().Be("not-pending");
        (await _h.Runs.FindAsync(_h.Owner, choice.RunId!))!.Status.Should().Be(WorkflowRunStatus.Pending);
    }

    [Fact]
    public async Task ANewRequest_CancelsTheExpiredRunThatStillWaits()
    {
        _h.IntakeCode("ABC123");
        _h.IntakeCode("ABC123");
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        _h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult first = await _h.WriteAsync("Sollecita ABC123");
        _h.Clock.Advance(TimeSpan.FromMinutes(61));

        NetaCreditToolResult second = await _h.WriteAsync("Sollecita ABC123");

        second.RunId.Should().NotBe(first.RunId);
        (await _h.Runs.FindAsync(_h.Owner, first.RunId!))!.Status.Should().Be(WorkflowRunStatus.Cancelled);
    }
}

/// <summary>A JSON proposal that each call copies, since a node consumes it.</summary>
internal sealed class JsonNodeProposal(System.Text.Json.Nodes.JsonObject json)
{
    public System.Text.Json.Nodes.JsonObject Copy() => (System.Text.Json.Nodes.JsonObject)json.DeepClone();
}

/// <summary>A turn that fails after the registration started is never told as «nothing registered».</summary>
public sealed class SollecitiConfirmationTimeoutTests
{
    [Fact]
    public async Task ATurnThatTimesOutAfterTheEffectStarted_IsAnUnknownOutcome()
    {
        using SollecitiHarness h = new(
            services => services.AddSingleton<IReminderStore>(sp => new HangingReminderStore(sp.GetRequiredService<FakeReminderStore>())),
            new Dictionary<string, string?> { ["Workflows:gestione-solleciti:TurnTimeoutSeconds"] = "1" });
        h.IntakeCode("ABC123");
        h.Proposal(NodeOutcome.Verified, SollecitiHarness.Abc123());
        NetaCreditToolResult asking = await h.WriteAsync("Sollecita ABC123");

        NetaCreditToolResult result = await h.ConfirmAsync(asking);

        result.Outcome.Should().Be("OutcomeUnknown");
        result.ErrorCode.Should().Be("registration-outcome-unknown");
        result.WorkflowState.Should().Be("completed");
    }
}
