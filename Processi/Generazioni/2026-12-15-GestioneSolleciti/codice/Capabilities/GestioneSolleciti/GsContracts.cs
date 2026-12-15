using System.Text.RegularExpressions;
using AI.Framework.Agents.Workflows.Confirmation;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>Fixed names of the capability, from the block <c>meta</c> and <c>node-details</c> of the card.</summary>
public static class GsNames
{
    /// <summary>Capability and route name (card: <c>meta.capability</c>).</summary>
    public const string RouteName = "CreditGestioneSollecitiAgent";

    /// <summary>Workflow id (card: <c>meta.workflow_id</c>).</summary>
    public const string WorkflowId = "gestione-solleciti";

    /// <summary>Workflow version (card: <c>meta.workflow_version</c>).</summary>
    public const int WorkflowVersion = 1;

    /// <summary>Agent of the interpretation of the request (I1).</summary>
    public const string IntakeAgent = "netacredit-solleciti-intake";

    /// <summary>Agent of the interpretation of a written correction (I2).</summary>
    public const string CorrectionAgent = "netacredit-solleciti-correction";

    /// <summary>Instructions of the domain of the reasoning node (R1).</summary>
    public const string DomainInstructions = "netacredit-solleciti-domain";

    /// <summary>Quality criteria of the reasoning node (R1).</summary>
    public const string CriteriaInstructions = "netacredit-solleciti-criteria";

    /// <summary>Key of the plan of the reasoning node in the workspace (card: <c>R1.node_id</c>).</summary>
    public const string ReasoningNodeId = "solleciti-reasoner";

    /// <summary>Port of H1 (choice of the row).</summary>
    public const string RowChoicePort = "gs-h1-row-choice";

    /// <summary>Port of H3 (how to go on after a limit).</summary>
    public const string FallbackPort = "gs-h3-fallback";

    /// <summary>Port of H2 (approval of the proposal).</summary>
    public const string ApprovalPort = "gs-h2-approval";

    /// <summary>The MCP tool of the approval of H2 and of the write of E1.</summary>
    public const string RegisterReminderTool = "credit_register_reminder";

    /// <summary>Scope of the state of the run in the checkpoints.</summary>
    internal const string StateScope = "gestione-solleciti";

    /// <summary>Key of the casefile in <see cref="StateScope"/>.</summary>
    internal const string CasefileKey = "casefile";
}

/// <summary>The three channels of a reminder (card: schema <c>Channel</c>, rule B10).</summary>
public static class GsChannels
{
    /// <summary>E-mail.</summary>
    public const string Email = "email";

    /// <summary>Phone.</summary>
    public const string Phone = "phone";

    /// <summary>Letter.</summary>
    public const string Letter = "letter";

    /// <summary>All the channels, in the order of the schema.</summary>
    public static readonly IReadOnlyList<string> All = [Email, Phone, Letter];

    /// <summary>Whether a value is one of the channels (exact spelling).</summary>
    /// <param name="value">Value to check.</param>
    public static bool IsValid(string? value) => value is not null && All.Contains(value, StringComparer.Ordinal);
}

/// <summary>The subject code (card: schema <c>CustomerCode</c>, rule B9).</summary>
public static partial class GsCustomerCode
{
    [GeneratedRegex("^[A-Za-z0-9-]{3,20}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex Pattern();

    /// <summary>Whether a value is a subject code.</summary>
    /// <param name="value">Value to check (trimmed).</param>
    public static bool IsValid(string? value) => !string.IsNullOrWhiteSpace(value) && Pattern().IsMatch(value.Trim());
}

/// <summary>One message of the conversation given to the workflow (card: schema <c>TurnMessage.history</c>).</summary>
/// <param name="Role"><c>user</c>, <c>assistant</c>, <c>system</c> or <c>tool</c>.</param>
/// <param name="Text">Text of the message.</param>
public sealed record GsHistoryLine(string Role, string Text);

/// <summary>Input of the workflow (card: schema <c>TurnMessage</c>).</summary>
/// <param name="Text">Message of the operator, at most 4000 characters.</param>
/// <param name="History">Messages of the conversation, oldest first, at most 20.</param>
public sealed record GsTurnMessage(string Text, IReadOnlyList<GsHistoryLine> History)
{
    /// <summary>Most characters of the text.</summary>
    public const int MaxTextLength = 4000;

    /// <summary>Most messages of the history.</summary>
    public const int MaxHistory = 20;

    /// <summary>Most characters of a message of the history.</summary>
    public const int MaxHistoryItemLength = 12000;
}

/// <summary>A row of the table the operator can choose (card: <c>IntakeDecision.choiceRows</c>, casefile <c>choiceRows</c>).</summary>
/// <param name="Id">Option id, <c>r</c> and the row number.</param>
/// <param name="Code">Subject code read from the cell.</param>
/// <param name="Row">1-based row of the table.</param>
public sealed record GsChoiceRow(string Id, string Code, int Row);

/// <summary>The customer chosen for D1 (card: schema <c>Candidate</c>).</summary>
/// <param name="CustomerCode">Subject code.</param>
/// <param name="Channel">Preferred channel, or <see langword="null"/>.</param>
public sealed record GsCandidate(string CustomerCode, string? Channel);

/// <summary>The collection state read by D1 (card: schema <c>CollectionState</c>).</summary>
/// <param name="CustomerCode">Subject code as the source writes it.</param>
/// <param name="HasActivePlan">Whether an installment plan is active.</param>
/// <param name="OpenPromises">Payment promises still open.</param>
/// <param name="Blocked">Whether the source refuses reminders.</param>
/// <param name="RemindersSent">Reminders already sent.</param>
/// <param name="OverdueAmount">Overdue amount.</param>
/// <param name="Fingerprint">Fingerprint of the state, checked again by the write.</param>
/// <param name="Channel">Preferred channel of the candidate.</param>
public sealed record GsCollectionState(string CustomerCode, bool HasActivePlan, int OpenPromises, bool Blocked, int RemindersSent, decimal OverdueAmount, string Fingerprint, string? Channel);

/// <summary>What R1 is asked (card: schema <c>ReasonRequest</c>).</summary>
/// <param name="Findings">Codes of the refusals of the previous validation.</param>
/// <param name="Narrow">Whether the node runs with the variant <c>narrow</c>.</param>
public sealed record GsReasonRequest(IReadOnlyList<string> Findings, bool Narrow);

/// <summary>A fact the proposal rests on (card: <c>SollecitoProposal.facts</c>).</summary>
/// <param name="Kind">Kind, snake_case.</param>
/// <param name="Value">Value as text.</param>
/// <param name="Source">Tool or note that returned it.</param>
public sealed record GsFact(string Kind, string Value, string Source);

/// <summary>The proposal of R1 (card: schema <c>SollecitoProposal</c>).</summary>
/// <param name="CustomerCode">Subject code.</param>
/// <param name="Action"><c>reminder</c> or <c>none</c>.</param>
/// <param name="Channel">Channel of the reminder; <see langword="null"/> for <c>none</c>.</param>
/// <param name="Reasons">Reasons, in Italian.</param>
/// <param name="Facts">Facts with their source.</param>
public sealed record GsProposal(string CustomerCode, string Action, string? Channel, IReadOnlyList<string> Reasons, IReadOnlyList<GsFact> Facts)
{
    /// <summary>Action of a reminder.</summary>
    public const string ReminderAction = "reminder";

    /// <summary>Action of no action now.</summary>
    public const string NoneAction = "none";

    /// <summary>Whether the proposal is a reminder.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsReminder => string.Equals(Action, ReminderAction, StringComparison.Ordinal);
}

/// <summary>A proposal on its way to D3 (card: schema <c>ProposalMessage</c>).</summary>
/// <param name="Proposal">The proposal.</param>
/// <param name="Partial">Whether it is shown with the caveat «non del tutto verificata».</param>
public sealed record GsProposalMessage(GsProposal Proposal, bool Partial);

/// <summary>D4 is asked whether the operator can go on (no data: D4 reads the casefile).</summary>
/// <param name="Reason">Why: <c>limit</c>, <c>no-output</c> or <c>validation</c> (technical, for the report).</param>
public sealed record GsFallbackMessage(string Reason);

/// <summary>Notice shown before the proposal when H2 shows it again (card: <c>ApprovalRequest.notice</c>).</summary>
public static class GsNotices
{
    /// <summary>The confirmation refers to an older version.</summary>
    public const string StaleVersion = "stale-version";

    /// <summary>The change does not change the proposal.</summary>
    public const string NothingToChange = "nothing-to-change";

    /// <summary>No correction is left.</summary>
    public const string CorrectionsExhausted = "corrections-exhausted";

    /// <summary>The message was not understood.</summary>
    public const string NotUnderstood = "not-understood";

    /// <summary>A written yes does not confirm.</summary>
    public const string TextDoesNotConfirm = "text-does-not-confirm";

    /// <summary>The channel asked for is not one of the three.</summary>
    public const string ChannelNotAvailable = "channel-not-available";
}

/// <summary>The request of the port of H2 (card: schema <c>ApprovalRequest</c>).</summary>
/// <param name="ProposalVersion">Version shown, <c>v</c> and the number.</param>
/// <param name="Proposal">The proposal with the figures recomputed by D3.</param>
/// <param name="Partial">Whether the caveat is shown.</param>
/// <param name="CorrectionsExhausted">Whether only Confirm and Cancel are left.</param>
/// <param name="Notice">Notice shown before the proposal (<see cref="GsNotices"/>), or <see langword="null"/>.</param>
public sealed record GsApprovalRequest(string ProposalVersion, GsProposal Proposal, bool Partial, bool CorrectionsExhausted, string? Notice) : IProposalBoundRequest;

/// <summary>What the operator did on H2 (card: schema <c>ApprovalAnswer</c>).</summary>
public static class GsApprovalActions
{
    /// <summary>The button Conferma, only through the approval tool.</summary>
    public const string Approve = "approve";

    /// <summary>The button Annulla.</summary>
    public const string Reject = "reject";

    /// <summary>A button of another channel.</summary>
    public const string ChangeChannel = "change_channel";

    /// <summary>A written message.</summary>
    public const string Text = "text";
}

/// <summary>The answer of the port of H2 (card: schema <c>ApprovalAnswer</c>).</summary>
/// <param name="Action">One of <see cref="GsApprovalActions"/>.</param>
/// <param name="ProposalVersion">Version the operator saw.</param>
/// <param name="Channel">Channel asked for, with <see cref="GsApprovalActions.ChangeChannel"/>.</param>
/// <param name="Text">Message of the operator, at most 500 characters, with <see cref="GsApprovalActions.Text"/>.</param>
public sealed record GsApprovalAnswer(string Action, string ProposalVersion, string? Channel = null, string? Text = null)
{
    /// <summary>Most characters of a written correction.</summary>
    public const int MaxTextLength = 500;
}

/// <summary>A written correction for I2 (card: <c>CorrectionRequest</c>).</summary>
/// <param name="Text">Message of the operator, at most 500 characters.</param>
public sealed record GsCorrectionRequest(string Text);

/// <summary>The approval of a reminder for E1 (card: schema <c>EffectRequest</c>).</summary>
/// <param name="ProposalVersion">Version approved.</param>
public sealed record GsEffectRequest(string ProposalVersion);

/// <summary>Outcomes of the result (card: schema <c>Result.outcome</c>).</summary>
public enum GsOutcome
{
    /// <summary>The reminder was registered.</summary>
    Registered,

    /// <summary>No action now was confirmed.</summary>
    NoAction,

    /// <summary>The customer has an active installment plan.</summary>
    NotRemindable,

    /// <summary>The customer is not in the source.</summary>
    CustomerNotFound,

    /// <summary>The subject code is missing.</summary>
    NeedsInput,

    /// <summary>The request is not a reminder.</summary>
    OutOfScope,

    /// <summary>The request was never understood.</summary>
    Unclear,

    /// <summary>The operator cancelled, or answered none of the options.</summary>
    Cancelled,

    /// <summary>The state of the customer changed after the proposal.</summary>
    Conflict,

    /// <summary>The source refused the reminder.</summary>
    Rejected,

    /// <summary>The source did not answer in time.</summary>
    OutcomeUnknown,

    /// <summary>The write of this proposal was already attempted.</summary>
    AlreadyAttempted,

    /// <summary>No reliable proposal within the limits.</summary>
    NoProposal,
}

/// <summary>Error codes of the result (card: schema <c>Result.errorCode</c>).</summary>
public static class GsErrorCodes
{
    /// <summary>NeedsInput.</summary>
    public const string NeedsInput = "needs-input";

    /// <summary>OutOfScope.</summary>
    public const string OutOfScope = "out-of-scope";

    /// <summary>Unclear.</summary>
    public const string RequestUnclear = "request-unclear";

    /// <summary>CustomerNotFound.</summary>
    public const string CustomerNotFound = "customer-not-found";

    /// <summary>NotRemindable.</summary>
    public const string ActivePlan = "active-plan";

    /// <summary>Conflict.</summary>
    public const string StateChanged = "state-changed";

    /// <summary>Rejected.</summary>
    public const string RegistrationRejected = "registration-rejected";

    /// <summary>OutcomeUnknown.</summary>
    public const string RegistrationOutcomeUnknown = "registration-outcome-unknown";

    /// <summary>AlreadyAttempted.</summary>
    public const string EffectAlreadyAttempted = "effect-already-attempted";

    /// <summary>ChoiceNotValid (outcome Cancelled).</summary>
    public const string ChoiceNotValid = "choice-not-valid";

    /// <summary>NoProposal.</summary>
    public const string NoProposal = "no-proposal";
}

/// <summary>The output of every final state (card: schema <c>Result</c>).</summary>
/// <param name="Outcome">How the run ended.</param>
/// <param name="Text">Text for the operator, composed by the code.</param>
/// <param name="ErrorCode">Error code, or <see langword="null"/>.</param>
/// <param name="ReminderId">Identifier of the reminder, for <see cref="GsOutcome.Registered"/>.</param>
public sealed record GsResult(GsOutcome Outcome, string Text, string? ErrorCode, string? ReminderId = null);

/// <summary>The casefile of the run (card: block <c>casefile</c>): kept in the checkpoint, never given to the model nor logged.</summary>
public sealed record GsCasefile
{
    /// <summary>Subject code, written by D2.</summary>
    public string? CustomerCode { get; init; }

    /// <summary>Preferred channel, written by I1 and D2.</summary>
    public string? Channel { get; init; }

    /// <summary>Fingerprint of the state the proposal rests on, written by D2.</summary>
    public string? Fingerprint { get; init; }

    /// <summary>Rows offered by H1, written by I1, cleared after the choice.</summary>
    public IReadOnlyList<GsChoiceRow> ChoiceRows { get; init; } = [];

    /// <summary>Times a proposal refused by D3 went back to R1.</summary>
    public int ValidationRounds { get; init; }

    /// <summary>Times the operator asked to try again in H3.</summary>
    public int RetryRounds { get; init; }

    /// <summary>Corrections of the operator in H2 and I2.</summary>
    public int CorrectionRounds { get; init; }

    /// <summary>Number of the last valid proposal (version <c>v{n}</c>).</summary>
    public int ProposalNumber { get; init; }

    /// <summary>The proposal: the last one shown, or the output of R1 kept for the fallback.</summary>
    public GsProposal? Proposal { get; init; }

    /// <summary>Whether the proposal carries the caveat.</summary>
    public bool Partial { get; init; }

    /// <summary>Whether R1 runs with the variant <c>narrow</c> (after «Riprova»).</summary>
    public bool Narrow { get; init; }

    /// <summary>The version shown, <c>v{n}</c>.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Version => $"v{ProposalNumber}";
}
