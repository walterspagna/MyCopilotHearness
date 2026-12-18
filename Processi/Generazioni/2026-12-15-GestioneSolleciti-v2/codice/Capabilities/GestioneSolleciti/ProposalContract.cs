using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using NetaCreditAgent.Domain.Credit;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Reasoning.Node;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>The output contract of R1 (card, schema <c>SollecitoProposal</c>): its description for the model and its parser. What is wrong goes back to the model as a review comment.</summary>
internal static partial class ProposalContract
{
    /// <summary>Description of the final answer for the model (English), appended by the platform to the instructions of the node.</summary>
    public const string Description =
        "Answer with one JSON object and nothing else, with exactly these properties:\n"
        + "- customerCode: the customer code you were given.\n"
        + "- action: \"reminder\" (a reminder through one channel) or \"none\" (no action now).\n"
        + "- channel: \"email\", \"phone\" or \"letter\" when action is \"reminder\"; omit it or use null when action is \"none\".\n"
        + "- reasons: 1 to 5 sentences in Italian, at most 300 characters each, that explain the decision.\n"
        + "- facts: 1 to 12 objects { kind, value, source }: kind in snake_case (overdue_amount, days_past_due, reminders_sent, open_promises, reminders_without_reply, broken_promises, last_reminder_channel or another one), "
        + "value as a JSON string of at most 80 characters (\"3500\", never a number), source the read tool that returned it or note:<name> for a note.";

    private static readonly string[] Properties = ["customerCode", "action", "channel", "reasons", "facts"];
    private static readonly string[] FactProperties = ["kind", "value", "source"];

    [GeneratedRegex("^[a-z][a-z0-9_]{0,39}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex KindPattern();

    [GeneratedRegex(@"^[A-Za-z0-9_:.\-]{1,60}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex SourcePattern();

    /// <summary>Checks the final answer of the node and builds the proposal.</summary>
    /// <param name="json">The answer.</param>
    /// <param name="customerCode">Customer code of the casefile: the proposal must be for it.</param>
    public static OutputCheck<SollecitoProposal> Parse(JsonObject json, string? customerCode)
    {
        ArgumentNullException.ThrowIfNull(json);
        List<string> errors = [];

        foreach (string unknown in json.Select(p => p.Key).Where(k => !Properties.Contains(k, StringComparer.Ordinal)))
        {
            errors.Add($"The property '{unknown}' is not part of the final answer format.");
        }

        string? code = StringOf(json["customerCode"]);
        if (code is null || !IntakeInterpreter.CustomerCode.IsValid(code))
        {
            errors.Add("customerCode must be the customer code you were given.");
        }
        else if (customerCode is not null && !string.Equals(code.Trim(), customerCode, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add($"customerCode must be '{customerCode}', the customer you were given.");
        }

        string? action = StringOf(json["action"]);
        if (action is not (ProposalActions.Reminder or ProposalActions.None))
        {
            errors.Add("action must be \"reminder\" or \"none\".");
        }

        JsonNode? channelNode = json["channel"];
        string? channel = StringOf(channelNode);
        if (action == ProposalActions.Reminder && !SollecitiChannels.IsKnown(channel))
        {
            errors.Add("channel must be \"email\", \"phone\" or \"letter\" when action is \"reminder\".");
        }
        else if (action == ProposalActions.None && channelNode is not null)
        {
            errors.Add("channel must be absent or null when action is \"none\".");
        }

        List<string> reasons = [];
        if (json["reasons"] is JsonArray reasonArray && reasonArray.Count is >= 1 and <= 5)
        {
            foreach (JsonNode? item in reasonArray)
            {
                string? reason = StringOf(item);
                if (string.IsNullOrWhiteSpace(reason) || reason.Length > 300)
                {
                    errors.Add("Every reason must be a non-empty string of at most 300 characters.");
                    break;
                }

                reasons.Add(reason.Trim());
            }
        }
        else
        {
            errors.Add("reasons must be an array of 1 to 5 strings.");
        }

        List<ProposalFact> facts = [];
        if (json["facts"] is JsonArray factArray && factArray.Count is >= 1 and <= 12)
        {
            for (int index = 0; index < factArray.Count; index++)
            {
                if (ParseFact(factArray[index], index, errors) is { } fact)
                {
                    facts.Add(fact);
                }
            }
        }
        else
        {
            errors.Add("facts must be an array of 1 to 12 objects.");
        }

        return errors.Count > 0
            ? OutputCheck<SollecitoProposal>.Invalid(errors)
            : OutputCheck<SollecitoProposal>.Ok(new SollecitoProposal(code!.Trim(), action!, action == ProposalActions.Reminder ? channel : null, reasons, facts));
    }

    private static ProposalFact? ParseFact(JsonNode? node, int index, List<string> errors)
    {
        if (node is not JsonObject fact)
        {
            errors.Add($"facts[{index}] must be an object {{ kind, value, source }}.");
            return null;
        }

        int before = errors.Count;
        if (fact.Any(p => !FactProperties.Contains(p.Key, StringComparer.Ordinal)))
        {
            errors.Add($"facts[{index}] has properties that are not kind, value and source.");
        }

        string? kind = StringOf(fact["kind"]);
        if (kind is null || !KindPattern().IsMatch(kind))
        {
            errors.Add($"facts[{index}].kind must be a snake_case name of at most 40 characters.");
        }

        // A JSON number is not a string: the contract refuses it and the error goes back to the model.
        string? value = StringOf(fact["value"]);
        if (value is null || value.Length > 80)
        {
            errors.Add($"facts[{index}].value must be a JSON string of at most 80 characters.");
        }

        string? source = StringOf(fact["source"]);
        if (source is null || !SourcePattern().IsMatch(source))
        {
            errors.Add($"facts[{index}].source must be the read tool that returned the value or note:<name>.");
        }

        return errors.Count == before ? new ProposalFact(kind!, value!, source!) : null;
    }

    private static string? StringOf(JsonNode? node) =>
        node is JsonValue value && value.GetValueKind() == JsonValueKind.String && value.TryGetValue(out string? text) ? text : null;
}

/// <summary>The figures of the source a proposal is checked against (card, operation <c>fact_source.get_figures</c>).</summary>
/// <param name="OverdueAmount">Overdue amount.</param>
/// <param name="DaysPastDue">Days past due of the oldest overdue invoice; 0 when there is none.</param>
/// <param name="RemindersSent">Reminders already sent.</param>
/// <param name="OpenPromises">Payment promises still open.</param>
internal sealed record SourceFigures(decimal OverdueAmount, int DaysPastDue, int RemindersSent, int OpenPromises);

/// <summary>The figures of a customer, on the source of the platform: today the demonstration data, tomorrow the APIs of the product.</summary>
/// <param name="store">State of the collection (overdue amount, reminders, promises).</param>
/// <param name="data">Demonstration data (overdue invoices).</param>
internal sealed class SollecitiFactSource(IReminderStore store, CreditDemoData data)
{
    /// <summary>The figures of the customer, or <see langword="null"/> when the source no longer has it.</summary>
    /// <param name="tenantId">Tenant of the owner of the run.</param>
    /// <param name="customerCode">Customer code.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    public async Task<SourceFigures?> GetFiguresAsync(Guid tenantId, string customerCode, CancellationToken cancellationToken)
    {
        CollectionState? state = await store.GetStateAsync(tenantId, customerCode, cancellationToken).ConfigureAwait(false);
        if (state is null)
        {
            return null;
        }

        IReadOnlyList<DemoDocument> overdue = data.OverdueDocuments(state.CustomerCode);
        return new SourceFigures(state.OverdueAmount, overdue.Count == 0 ? 0 : overdue.Max(d => d.DaysPastDue), state.RemindersSent, state.OpenPromises);
    }
}

/// <summary>The rules of node D3 (card, rules B1 and B4): what is wrong with a proposal, as codes that go back to the node.</summary>
internal static class ProposalRules
{
    /// <summary>B1: a reminder with an open promise.</summary>
    public const string OpenPromiseBlocksReminder = "open-promise-blocks-reminder";

    /// <summary>B4: a figure that differs from the source.</summary>
    public const string FactMismatchPrefix = "fact-mismatch:";

    /// <summary>B4: a fact whose source is not a read tool of the node nor a note.</summary>
    public const string FactSourceUnknownPrefix = "fact-source-unknown:";

    private const decimal Tolerance = 0.01m;

    /// <summary>The findings of a proposal; empty when it is valid.</summary>
    /// <param name="proposal">The proposal.</param>
    /// <param name="figures">The figures of the source.</param>
    public static IReadOnlyList<string> Check(SollecitoProposal proposal, SourceFigures figures)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        ArgumentNullException.ThrowIfNull(figures);

        List<string> findings = [];
        if (proposal.IsReminder && figures.OpenPromises > 0)
        {
            findings.Add(OpenPromiseBlocksReminder);
        }

        foreach (ProposalFact fact in proposal.Facts)
        {
            if (!IsKnownSource(fact.Source))
            {
                findings.Add(FactSourceUnknownPrefix + fact.Kind);
                continue;
            }

            if (FigureOf(fact.Kind, figures) is { } expected && !Matches(fact.Value, expected))
            {
                findings.Add(FactMismatchPrefix + fact.Kind);
            }
        }

        return [.. findings.Distinct(StringComparer.Ordinal)];
    }

    /// <summary>Whether a fact value is the figure of the source: without «€» and spaces, a number (invariant culture) less than 0.01 away.</summary>
    /// <param name="value">Value written by the node.</param>
    /// <param name="expected">Figure of the source.</param>
    internal static bool Matches(string? value, decimal expected)
    {
        string cleaned = new([.. (value ?? string.Empty).Where(c => c != '€' && !char.IsWhiteSpace(c))]);
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal number) && Math.Abs(number - expected) < Tolerance;
    }

    private static bool IsKnownSource(string source) =>
        CreditReadToolNames.All.Contains(source, StringComparer.Ordinal)
        || (source.StartsWith("note:", StringComparison.Ordinal) && source.Length > "note:".Length);

    private static decimal? FigureOf(string kind, SourceFigures figures) => kind switch
    {
        "overdue_amount" => figures.OverdueAmount,
        "days_past_due" => figures.DaysPastDue,
        "reminders_sent" => figures.RemindersSent,
        "open_promises" or "open_promise" => figures.OpenPromises,
        _ => null,
    };
}
