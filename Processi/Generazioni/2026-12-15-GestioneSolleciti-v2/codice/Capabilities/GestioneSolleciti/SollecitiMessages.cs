using AI.Framework.Agents.Workflows.Confirmation;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>The channels of a reminder (card, schema <c>Channel</c>).</summary>
internal static class SollecitiChannels
{
    /// <summary>E-mail.</summary>
    public const string Email = "email";

    /// <summary>Phone call.</summary>
    public const string Phone = "phone";

    /// <summary>Letter.</summary>
    public const string Letter = "letter";

    /// <summary>Every channel, in the order the actions are shown.</summary>
    public static readonly IReadOnlyList<string> All = [Email, Phone, Letter];

    /// <summary>Whether the value is one of the channels (exact spelling).</summary>
    /// <param name="value">Value to check.</param>
    public static bool IsKnown(string? value) => value is not null && All.Contains(value, StringComparer.Ordinal);
}

/// <summary>The actions of a proposal (card, schema <c>SollecitoProposal.action</c>).</summary>
internal static class ProposalActions
{
    /// <summary>A reminder through one channel.</summary>
    public const string Reminder = "reminder";

    /// <summary>No action now.</summary>
    public const string None = "none";
}

/// <summary>A message of the conversation given to the workflow (card, schema <c>TurnMessage.history</c>).</summary>
/// <param name="Role"><c>user</c> or <c>assistant</c>.</param>
/// <param name="Text">Text of the message, cut to the limit of the card.</param>
internal sealed record HistoryItem(string Role, string Text);

/// <summary>Input of the workflow (card, schema <c>TurnMessage</c>): the request and the history of the conversation.</summary>
/// <param name="Text">Request of the operator, at most 4000 characters.</param>
/// <param name="History">Last messages of the conversation, oldest first.</param>
internal sealed record TurnMessage(string Text, IReadOnlyList<HistoryItem> History);

/// <summary>Verified outcome of node I1 (card, schema <c>IntakeDecision.kind</c>).</summary>
internal enum IntakeKind
{
    /// <summary>The customer is known.</summary>
    Ready,

    /// <summary>The operator must choose a row of the table.</summary>
    ChooseRow,

    /// <summary>The customer code is missing.</summary>
    NeedsInput,

    /// <summary>The request is not about a reminder.</summary>
    OutOfScope,

    /// <summary>The request was never understood.</summary>
    Unclear,
}

/// <summary>A row of the table the operator can choose in H1 (casefile <c>choiceRows</c>).</summary>
/// <param name="Id">Id of the option: <c>r1</c>, <c>r2</c>…</param>
/// <param name="Code">Customer code read by the code from the cell.</param>
/// <param name="Row">1-based number of the row in the table.</param>
internal sealed record ChoiceRow(string Id, string Code, int Row);

/// <summary>Verified output of node I1 (card, schema <c>IntakeDecision</c>).</summary>
/// <param name="Kind">Outcome.</param>
/// <param name="CustomerCode">Customer code, for <see cref="IntakeKind.Ready"/>.</param>
/// <param name="Channel">Channel asked by the operator, or <see langword="null"/>.</param>
/// <param name="Source"><c>message</c> or <c>table</c>, for <see cref="IntakeKind.Ready"/>.</param>
/// <param name="Row">Row of the table, when the code comes from it.</param>
/// <param name="MissingReason"><c>no-table</c>, <c>no-column</c> or <c>invalid-values</c>, for <see cref="IntakeKind.NeedsInput"/>.</param>
/// <param name="ChoiceRows">Rows to choose from, for <see cref="IntakeKind.ChooseRow"/>.</param>
internal sealed record IntakeDecision(
    IntakeKind Kind,
    string? CustomerCode = null,
    string? Channel = null,
    string? Source = null,
    int? Row = null,
    string? MissingReason = null,
    IReadOnlyList<ChoiceRow>? ChoiceRows = null);

/// <summary>Reasons of a missing customer code (card, schema <c>IntakeDecision.missingReason</c>).</summary>
internal static class MissingReasons
{
    /// <summary>No table in the conversation.</summary>
    public const string NoTable = "no-table";

    /// <summary>The table has no column with the code.</summary>
    public const string NoColumn = "no-column";

    /// <summary>The column has no valid value.</summary>
    public const string InvalidValues = "invalid-values";
}

/// <summary>The customer to look up (card, schema <c>Candidate</c>): input of D1.</summary>
/// <param name="CustomerCode">Code as written in the message or read from the cell.</param>
/// <param name="Channel">Channel asked by the operator, or <see langword="null"/>.</param>
internal sealed record Candidate(string CustomerCode, string? Channel);

/// <summary>What D1 read of the customer (card, schema <c>CollectionState</c>): input of D2.</summary>
/// <param name="CustomerCode">Code as the source writes it.</param>
/// <param name="HasActivePlan">Whether an installment plan is active.</param>
/// <param name="Fingerprint">Fingerprint of the collection state, for the write.</param>
/// <param name="Channel">Channel asked by the operator, or <see langword="null"/>.</param>
internal sealed record CustomerFound(string CustomerCode, bool HasActivePlan, string Fingerprint, string? Channel);

/// <summary>Input of R1 (card, schema <c>ReasonRequest</c>).</summary>
/// <param name="Findings">Codes of the previous validation, when the proposal goes back to the node.</param>
/// <param name="Narrow">Whether the node runs in its <c>narrow</c> variant (after «Riprova»).</param>
internal sealed record ReasonRequest(IReadOnlyList<string> Findings, bool Narrow);

/// <summary>A fact the proposal rests on (card, schema <c>SollecitoProposal.facts</c>).</summary>
/// <param name="Kind">Kind of fact, snake_case.</param>
/// <param name="Value">Value as the node wrote it.</param>
/// <param name="Source">Read tool or <c>note:&lt;name&gt;</c> the value comes from.</param>
internal sealed record ProposalFact(string Kind, string Value, string Source);

/// <summary>Output contract of R1 (card, schema <c>SollecitoProposal</c>).</summary>
/// <param name="CustomerCode">Customer code: the one of the casefile.</param>
/// <param name="Action"><c>reminder</c> or <c>none</c>.</param>
/// <param name="Channel">Channel of the reminder; <see langword="null"/> for <c>none</c>.</param>
/// <param name="Reasons">Reasons in Italian, one to five.</param>
/// <param name="Facts">Facts with their sources, one to twelve.</param>
internal sealed record SollecitoProposal(string CustomerCode, string Action, string? Channel, IReadOnlyList<string> Reasons, IReadOnlyList<ProposalFact> Facts)
{
    /// <summary>Whether the proposal is a reminder.</summary>
    public bool IsReminder => string.Equals(Action, ProposalActions.Reminder, StringComparison.Ordinal);
}

/// <summary>A proposal on its way to D3 (card, schema <c>ProposalMessage</c>).</summary>
/// <param name="Proposal">The proposal.</param>
/// <param name="Partial">Whether it did not pass the quality checks entirely.</param>
internal sealed record ProposalMessage(SollecitoProposal Proposal, bool Partial);

/// <summary>Input of D4: the casefile says what is left (the message carries nothing else).</summary>
/// <param name="Cause"><c>limit</c>, <c>no-output</c> or <c>validation</c>: why the fallback is asked, for the report of the steps.</param>
internal sealed record FallbackRequest(string Cause);

/// <summary>Request of the approval port of H2 (card, schema <c>ApprovalRequest</c>).</summary>
/// <param name="ProposalVersion">Version shown: <c>v1</c>, <c>v2</c>…</param>
/// <param name="Proposal">The proposal.</param>
/// <param name="Partial">Whether the caveat is shown.</param>
/// <param name="CorrectionsExhausted">Whether only Conferma and Annulla are left.</param>
/// <param name="Notice">Notice before the proposal (card, <c>notices</c>), or <see langword="null"/>.</param>
internal sealed record ApprovalRequest(string ProposalVersion, SollecitoProposal Proposal, bool Partial, bool CorrectionsExhausted, string? Notice) : IProposalBoundRequest;

/// <summary>Actions of an answer of H2 (card, schema <c>ApprovalAnswer.action</c>).</summary>
internal static class ApprovalActions
{
    /// <summary>The operator confirmed with the button.</summary>
    public const string Approve = "approve";

    /// <summary>The operator cancelled with the button.</summary>
    public const string Reject = "reject";

    /// <summary>The operator clicked another channel.</summary>
    public const string ChangeChannel = "change_channel";

    /// <summary>The operator wrote something.</summary>
    public const string Text = "text";
}

/// <summary>Answer of the approval port of H2 (card, schema <c>ApprovalAnswer</c>).</summary>
/// <param name="Action">One of <see cref="ApprovalActions"/>.</param>
/// <param name="ProposalVersion">Version the operator saw.</param>
/// <param name="Channel">Channel clicked, for <see cref="ApprovalActions.ChangeChannel"/>.</param>
/// <param name="Text">What the operator wrote, for <see cref="ApprovalActions.Text"/>.</param>
internal sealed record ApprovalAnswer(string Action, string ProposalVersion, string? Channel = null, string? Text = null);

/// <summary>Input of I2: the text the operator wrote on the proposal, at most 500 characters.</summary>
/// <param name="Text">The text.</param>
internal sealed record CorrectionRequest(string Text);

/// <summary>Input of E1 (card, schema <c>EffectRequest</c>).</summary>
/// <param name="ProposalVersion">Version the operator approved.</param>
internal sealed record EffectRequest(string ProposalVersion);

/// <summary>The final states of the card (§3.5).</summary>
internal enum SollecitiFinal
{
    /// <summary>The reminder was registered.</summary>
    Registered,

    /// <summary>No action now was confirmed.</summary>
    NoAction,

    /// <summary>The operator cancelled.</summary>
    Cancelled,

    /// <summary>The customer code is missing.</summary>
    NeedsInput,

    /// <summary>The request is not about a reminder.</summary>
    OutOfScope,

    /// <summary>The request was never understood.</summary>
    Unclear,

    /// <summary>The customer is not in the source.</summary>
    CustomerNotFound,

    /// <summary>The customer has an active installment plan.</summary>
    NotRemindable,

    /// <summary>The answer is none of the options offered.</summary>
    ChoiceNotValid,

    /// <summary>No reliable proposal within the limits.</summary>
    NoProposal,

    /// <summary>The state of the customer changed after the proposal.</summary>
    Conflict,

    /// <summary>The source refused the reminder.</summary>
    Rejected,

    /// <summary>The source did not answer in time.</summary>
    OutcomeUnknown,

    /// <summary>The registration of this proposal was already attempted.</summary>
    AlreadyAttempted,
}

/// <summary>Output of every final state (card, schema <c>Result</c>), with the state of the tool result (card, <c>finals</c>).</summary>
/// <param name="Final">Final state of the card.</param>
/// <param name="Outcome">Value of <c>Result.outcome</c>.</param>
/// <param name="State"><c>completed</c> or <c>cancelled</c>.</param>
/// <param name="Text">Text for the operator, composed by the code.</param>
/// <param name="ErrorCode">Error code, or <see langword="null"/>.</param>
/// <param name="ReminderId">Reference of the registered reminder, for <see cref="SollecitiFinal.Registered"/>.</param>
internal sealed record SollecitiResult(SollecitiFinal Final, string Outcome, string State, string Text, string? ErrorCode, string? ReminderId = null)
{
    /// <summary>The result of a final state, with state, error code and outcome from the card (§3.5).</summary>
    /// <param name="final">Final state.</param>
    /// <param name="text">Text for the operator.</param>
    /// <param name="reminderId">Reference of the registered reminder.</param>
    public static SollecitiResult Of(SollecitiFinal final, string text, string? reminderId = null)
    {
        (string state, string? errorCode, string outcome) = final switch
        {
            SollecitiFinal.Registered => ("completed", (string?)null, nameof(SollecitiFinal.Registered)),
            SollecitiFinal.NoAction => ("completed", null, nameof(SollecitiFinal.NoAction)),
            SollecitiFinal.Cancelled => ("cancelled", null, nameof(SollecitiFinal.Cancelled)),
            SollecitiFinal.NeedsInput => ("completed", "needs-input", nameof(SollecitiFinal.NeedsInput)),
            SollecitiFinal.OutOfScope => ("completed", "out-of-scope", nameof(SollecitiFinal.OutOfScope)),
            SollecitiFinal.Unclear => ("completed", "request-unclear", nameof(SollecitiFinal.Unclear)),
            SollecitiFinal.CustomerNotFound => ("completed", "customer-not-found", nameof(SollecitiFinal.CustomerNotFound)),
            SollecitiFinal.NotRemindable => ("completed", "active-plan", nameof(SollecitiFinal.NotRemindable)),
            SollecitiFinal.ChoiceNotValid => ("completed", "choice-not-valid", nameof(SollecitiFinal.Cancelled)),
            SollecitiFinal.NoProposal => ("completed", "no-proposal", nameof(SollecitiFinal.NoProposal)),
            SollecitiFinal.Conflict => ("completed", "state-changed", nameof(SollecitiFinal.Conflict)),
            SollecitiFinal.Rejected => ("completed", "registration-rejected", nameof(SollecitiFinal.Rejected)),
            SollecitiFinal.OutcomeUnknown => ("completed", "registration-outcome-unknown", nameof(SollecitiFinal.OutcomeUnknown)),
            _ => ("completed", "effect-already-attempted", nameof(SollecitiFinal.AlreadyAttempted)),
        };

        return new SollecitiResult(final, outcome, state, text, errorCode, reminderId);
    }
}

/// <summary>
/// The casefile of the run (card §9): what passes from a node to the other, kept with <c>QueueStateUpdateAsync</c> in the checkpoint (tenant database, in clear, never to the model or the logs).
/// </summary>
internal sealed record SollecitiCaseFile
{
    /// <summary>Customer code as the source writes it (D2).</summary>
    public string? CustomerCode { get; init; }

    /// <summary>Channel asked by the operator (I1, D2).</summary>
    public string? Channel { get; init; }

    /// <summary>Fingerprint of the collection state the proposal rests on (D2).</summary>
    public string? Fingerprint { get; init; }

    /// <summary>Rows of the table to choose from (I1); emptied after the choice.</summary>
    public IReadOnlyList<ChoiceRow> ChoiceRows { get; init; } = [];

    /// <summary>Times D3 sent the proposal back to R1.</summary>
    public int ValidationRounds { get; init; }

    /// <summary>Times the operator chose «Riprova» in H3.</summary>
    public int RetryRounds { get; init; }

    /// <summary>Corrections of the operator on the proposal (H2, I2).</summary>
    public int CorrectionRounds { get; init; }

    /// <summary>Number of the last valid proposal: the version is <c>v{number}</c>.</summary>
    public int ProposalNumber { get; init; }

    /// <summary>The proposal: the one shown, or the one to use as it is after a limit.</summary>
    public SollecitoProposal? Proposal { get; init; }

    /// <summary>Whether the proposal did not pass the quality checks entirely.</summary>
    public bool Partial { get; init; }

    /// <summary>The version of the proposal shown.</summary>
    public string Version => "v" + ProposalNumber.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
