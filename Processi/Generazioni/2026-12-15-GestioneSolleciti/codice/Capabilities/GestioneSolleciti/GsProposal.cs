using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using NetaCreditAgent.Domain.Credit;
using NetaCreditAgent.Domain.Reminders;
using NetaCreditAgent.Reasoning.Node;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>
/// The output contract of R1 (card: schema <c>SollecitoProposal</c>, additional properties not allowed) and its parser. The parser checks the shape; the figures and the sources are checked by D3.
/// </summary>
/// <remarks>Tipo: deterministico.</remarks>
internal static partial class GsProposalContract
{
    /// <summary>Description of the final answer for the model (English), appended to the instructions of the node.</summary>
    public const string OutputContract =
        "One JSON object with exactly these properties: "
        + "\"customerCode\" (the customer code you were given, exactly), "
        + "\"action\" (\"reminder\" or \"none\"), "
        + "\"channel\" (\"email\", \"phone\" or \"letter\"; required with \"reminder\", absent with \"none\"), "
        + "\"reasons\" (1 to 5 sentences in Italian, at most 300 characters each), "
        + "\"facts\" (1 to 12 objects {\"kind\": snake_case kind such as overdue_amount, \"value\": the figure as text, at most 80 characters, \"source\": the name of the tool that returned it or note:<name>}). "
        + "No other property.";

    private const int MaxReasons = 5;
    private const int MaxReasonLength = 300;
    private const int MaxFacts = 12;
    private const int MaxValueLength = 80;
    private static readonly string[] Properties = ["customerCode", "action", "channel", "reasons", "facts"];

    [GeneratedRegex("^[a-z][a-z0-9_]{0,39}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex KindPattern();

    [GeneratedRegex(@"^[A-Za-z0-9_:.\-]{1,60}$", RegexOptions.CultureInvariant, 200)]
    private static partial Regex SourcePattern();

    /// <summary>Checks an answer of the node against the contract.</summary>
    /// <param name="json">The answer.</param>
    /// <param name="customerCode">The customer of the casefile: the proposal must be for it.</param>
    public static OutputCheck<GsProposal> Parse(JsonObject json, string customerCode)
    {
        ArgumentNullException.ThrowIfNull(json);
        List<string> errors = [];

        foreach (string unknown in json.Select(p => p.Key).Where(k => !Properties.Contains(k, StringComparer.Ordinal)))
        {
            errors.Add($"Property '{unknown}' is not allowed.");
        }

        string? code = StringOf(json["customerCode"]);
        if (code is null || !string.Equals(code.Trim(), customerCode, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("customerCode must be the customer code you were given.");
        }

        string? action = StringOf(json["action"]);
        if (action is not (GsProposal.ReminderAction or GsProposal.NoneAction))
        {
            errors.Add("action must be \"reminder\" or \"none\".");
        }

        string? channel = null;
        bool hasChannel = json["channel"] is { } channelNode && channelNode.GetValueKind() != JsonValueKind.Null;
        if (hasChannel)
        {
            channel = StringOf(json["channel"]);
        }

        if (action == GsProposal.ReminderAction && !GsChannels.IsValid(channel))
        {
            errors.Add("channel must be \"email\", \"phone\" or \"letter\" when action is \"reminder\".");
        }
        else if (action == GsProposal.NoneAction && hasChannel)
        {
            errors.Add("channel must be absent when action is \"none\".");
        }

        List<string> reasons = [];
        if (json["reasons"] is not JsonArray reasonArray || reasonArray.Count < 1 || reasonArray.Count > MaxReasons)
        {
            errors.Add($"reasons must be an array of 1 to {MaxReasons} sentences.");
        }
        else
        {
            foreach (JsonNode? item in reasonArray)
            {
                string? reason = StringOf(item);
                if (string.IsNullOrWhiteSpace(reason) || reason.Length > MaxReasonLength)
                {
                    errors.Add($"Every reason must be a sentence of at most {MaxReasonLength} characters.");
                    break;
                }

                reasons.Add(reason.Trim());
            }
        }

        List<GsFact> facts = [];
        if (json["facts"] is not JsonArray factArray || factArray.Count < 1 || factArray.Count > MaxFacts)
        {
            errors.Add($"facts must be an array of 1 to {MaxFacts} objects.");
        }
        else
        {
            foreach (JsonNode? item in factArray)
            {
                if (item is not JsonObject fact
                    || fact.Any(p => p.Key is not ("kind" or "value" or "source"))
                    || StringOf(fact["kind"]) is not { } kind || !KindPattern().IsMatch(kind)
                    || StringOf(fact["value"]) is not { } value || value.Length > MaxValueLength
                    || StringOf(fact["source"]) is not { } source || !SourcePattern().IsMatch(source))
                {
                    errors.Add("Every fact must be {\"kind\": snake_case, \"value\": text of at most 80 characters, \"source\": a tool name or note:<name>} and nothing else.");
                    break;
                }

                facts.Add(new GsFact(kind, value.Trim(), source));
            }
        }

        return errors.Count == 0
            ? OutputCheck<GsProposal>.Ok(new GsProposal(customerCode, action!, action == GsProposal.ReminderAction ? channel : null, reasons, facts))
            : OutputCheck<GsProposal>.Invalid(errors);
    }

    private static string? StringOf(JsonNode? node) => node is JsonValue value && value.TryGetValue(out string? text) ? text : null;
}

/// <summary>The figures D3 recomputes (card: operation <c>fact_source.get_figures</c>).</summary>
/// <param name="OverdueAmount">Total overdue amount.</param>
/// <param name="DaysPastDue">Days past due of the oldest overdue invoice.</param>
/// <param name="RemindersSent">Reminders already sent.</param>
/// <param name="OpenPromises">Payment promises still open.</param>
internal sealed record GsFigures(decimal OverdueAmount, int DaysPastDue, int RemindersSent, int OpenPromises)
{
    /// <summary>The figure of a kind that D3 recomputes, or <see langword="null"/> for a kind it does not.</summary>
    /// <param name="kind">Kind of the fact.</param>
    public decimal? Of(string kind) => kind switch
    {
        "overdue_amount" => OverdueAmount,
        "days_past_due" => DaysPastDue,
        "reminders_sent" => RemindersSent,
        "open_promises" or "open_promise" => OpenPromises,
        _ => null,
    };
}

/// <summary>The source of the figures of D3 (card: operation <c>fact_source.get_figures</c>).</summary>
internal interface IGsFactSource
{
    /// <summary>The figures of a customer, or <see langword="null"/> when the customer is not in the source.</summary>
    /// <param name="tenantId">Tenant of the owner of the run.</param>
    /// <param name="customerCode">Subject code.</param>
    /// <param name="cancellationToken">Cancellation.</param>
    Task<GsFigures?> GetFiguresAsync(Guid tenantId, string customerCode, CancellationToken cancellationToken);
}

/// <summary>
/// The figures on the demonstration source of the platform: the state of the reminder store (overdue amount, reminders, promises) and the days past due of the oldest overdue invoice of the
/// demonstration data. The real one calls the APIs of the product (card §8, <c>realized_by</c>).
/// </summary>
/// <param name="store">The reminder store of the platform.</param>
/// <param name="data">The demonstration data of the platform.</param>
internal sealed class GsDemoFactSource(IReminderStore store, CreditDemoData data) : IGsFactSource
{
    /// <inheritdoc />
    public async Task<GsFigures?> GetFiguresAsync(Guid tenantId, string customerCode, CancellationToken cancellationToken)
    {
        CollectionState? state = await store.GetStateAsync(tenantId, customerCode, cancellationToken).ConfigureAwait(false);
        if (state is null)
        {
            return null;
        }

        int days = data.OverdueDocuments(state.CustomerCode).Select(d => d.DaysPastDue).DefaultIfEmpty(0).Max();
        return new GsFigures(state.OverdueAmount, days, state.RemindersSent, state.OpenPromises);
    }
}

/// <summary>The outcome of D3.</summary>
/// <param name="Findings">Refusal codes; empty when the proposal is valid.</param>
/// <param name="Proposal">The proposal with the recomputed figures, when valid.</param>
internal sealed record GsValidation(IReadOnlyList<string> Findings, GsProposal? Proposal)
{
    /// <summary>Whether the proposal is valid.</summary>
    public bool IsValid => Findings.Count == 0 && Proposal is not null;
}

/// <summary>The rules of D3 (card: rules B1 and B4): every figure from the source, no reminder with an open promise.</summary>
/// <remarks>Tipo: deterministico.</remarks>
internal static class GsProposalRules
{
    /// <summary>Tolerance of a recomputed figure (card: B4).</summary>
    public const decimal Tolerance = 0.01m;

    /// <summary>Refusal of a reminder with an open promise (B1).</summary>
    public const string OpenPromiseBlocksReminder = "open-promise-blocks-reminder";

    /// <summary>Prefix of a figure that does not match the source (B4).</summary>
    public const string FactMismatch = "fact-mismatch:";

    /// <summary>Prefix of a fact whose source is not a read tool nor a note (B4).</summary>
    public const string FactSourceUnknown = "fact-source-unknown:";

    /// <summary>Checks a proposal against the figures of the source.</summary>
    /// <param name="proposal">The proposal.</param>
    /// <param name="figures">The figures of the source.</param>
    public static GsValidation Validate(GsProposal proposal, GsFigures figures)
    {
        ArgumentNullException.ThrowIfNull(proposal);
        ArgumentNullException.ThrowIfNull(figures);

        List<string> findings = [];
        List<GsFact> facts = [];
        foreach (GsFact fact in proposal.Facts)
        {
            if (!CreditReadToolNames.All.Contains(fact.Source, StringComparer.Ordinal) && !fact.Source.StartsWith("note:", StringComparison.Ordinal))
            {
                findings.Add(FactSourceUnknown + fact.Kind);
            }

            if (figures.Of(fact.Kind) is { } expected)
            {
                if (!TryNumber(fact.Value, out decimal declared) || Math.Abs(declared - expected) > Tolerance)
                {
                    findings.Add(FactMismatch + fact.Kind);
                }

                facts.Add(fact with { Value = GsTexts.Number(expected) });
            }
            else
            {
                facts.Add(fact);
            }
        }

        if (proposal.IsReminder && figures.OpenPromises > 0)
        {
            findings.Add(OpenPromiseBlocksReminder);
        }

        List<string> distinct = [.. findings.Distinct(StringComparer.Ordinal)];
        return distinct.Count == 0 ? new GsValidation([], proposal with { Facts = facts }) : new GsValidation(distinct, null);
    }

    // A figure as the tools write it: invariant, a comma as decimal separator is accepted.
    private static bool TryNumber(string value, out decimal number) =>
        decimal.TryParse(value.Trim().Replace(',', '.'), NumberStyles.Number & ~NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out number);
}
