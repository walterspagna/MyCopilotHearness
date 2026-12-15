using System.Globalization;
using System.Text;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>Every text for the operator, in Italian, as the card writes it (block <c>texts</c> and <c>finals</c>). The model never writes a text for the operator.</summary>
internal static class GsTexts
{
    /// <summary>Question of H1.</summary>
    public const string ChooseRowQuestion = "Per quale cliente vuoi preparare il sollecito?";

    /// <summary>Question of H3.</summary>
    public const string FallbackQuestion = "Non sono riuscito a preparare una proposta affidabile nei limiti previsti. Come vuoi procedere?";

    /// <summary>Label of the option «retry» of H3.</summary>
    public const string RetryLabel = "Riprova con meno lavoro";

    /// <summary>Label of the option «proceed» of H3.</summary>
    public const string ProceedLabel = "Usa ciò che ho (non verificato)";

    /// <summary>Label of the option «cancel» of H3.</summary>
    public const string CancelLabel = "Annulla";

    /// <summary>Label of the button Conferma of H2.</summary>
    public const string ApproveLabel = "Conferma";

    /// <summary>Label of the button Annulla of H2.</summary>
    public const string RejectLabel = "Annulla";

    /// <summary>Title of the approval of a reminder.</summary>
    public const string ApprovalTitleReminder = "Registra sollecito";

    /// <summary>Title of the approval of no action.</summary>
    public const string ApprovalTitleNone = "Chiudi senza azione";

    /// <summary>Final text of Unclear.</summary>
    public const string Unclear = "Non ho capito la richiesta. Scrivi, ad esempio, «Sollecita il cliente ABC123».";

    /// <summary>Final text of Cancelled.</summary>
    public const string Cancelled = "Operazione annullata: nessun sollecito è stato registrato.";

    /// <summary>Final text of ChoiceNotValid.</summary>
    public const string ChoiceNotValid = "La risposta non corrisponde a nessuna delle opzioni proposte. Riscrivi la richiesta.";

    /// <summary>Final text of NoProposal.</summary>
    public const string NoProposal = "Non sono riuscito a preparare una proposta affidabile nei limiti previsti: non ho registrato nulla. Puoi riprovare più tardi.";

    /// <summary>Final text of Conflict.</summary>
    public const string Conflict = "La situazione del cliente è cambiata dopo la proposta: non ho registrato nulla. Riscrivi la richiesta per avere una proposta aggiornata.";

    /// <summary>Final text of OutcomeUnknown.</summary>
    public const string OutcomeUnknown = "La fonte non ha risposto in tempo e non so se il sollecito è stato registrato. Non lo ripeto: verifica sul cliente prima di riprovare.";

    /// <summary>Final text of AlreadyAttempted.</summary>
    public const string AlreadyAttempted = "La registrazione di questa proposta era già stata tentata: non la ripeto. Verifica sul cliente se il sollecito risulta registrato.";

    // Texts the card does not give (gap of the card, report): the engine outcomes that are not states of the graph.

    /// <summary>The answer does not refer to the request the run waits for (engine: stale).</summary>
    public const string StaleAnswer = "Questa risposta non corrisponde alla richiesta in attesa: non ho registrato nulla.";

    /// <summary>The wait expired (engine: expired).</summary>
    public const string Expired = "L'attesa della tua risposta è scaduta: non ho registrato nulla. Riscrivi la richiesta.";

    /// <summary>The run failed or reached a limit of the platform (engine: failed).</summary>
    public const string Failed = "Non sono riuscito a completare l'operazione: non ho registrato nulla. Riscrivi la richiesta.";

    private const string CodeLabel = "codice soggetto";

    private static readonly Dictionary<string, string> ChannelLabels = new(StringComparer.Ordinal)
    {
        [GsChannels.Email] = "e-mail",
        [GsChannels.Phone] = "telefono",
        [GsChannels.Letter] = "lettera",
    };

    private static readonly Dictionary<string, string> FactLabels = new(StringComparer.Ordinal)
    {
        ["overdue_amount"] = "Importo scaduto",
        ["days_past_due"] = "Giorni di ritardo",
        ["reminders_sent"] = "Solleciti già inviati",
        ["open_promises"] = "Promesse di pagamento aperte",
        ["open_promise"] = "Promesse di pagamento aperte",
        ["reminders_without_reply"] = "Solleciti senza risposta",
        ["broken_promises"] = "Promesse non mantenute",
        ["last_reminder_channel"] = "Canale dell'ultimo sollecito",
    };

    private static readonly Dictionary<string, string> Notices = new(StringComparer.Ordinal)
    {
        [GsNotices.NothingToChange] = "La modifica richiesta non cambia la proposta.",
        [GsNotices.NotUnderstood] = "Non ho capito la modifica richiesta.",
        [GsNotices.TextDoesNotConfirm] = "Un messaggio scritto non conferma: per registrare il sollecito usa il pulsante di conferma.",
        [GsNotices.CorrectionsExhausted] = "Hai raggiunto il numero massimo di correzioni.",
        [GsNotices.StaleVersion] = "La proposta è stata aggiornata: conferma quella che vedi ora.",
        [GsNotices.ChannelNotAvailable] = "Il canale richiesto non è disponibile: puoi usare e-mail, telefono o lettera.",
    };

    /// <summary>Label of a channel («e-mail», «telefono», «lettera»); the code itself when unknown.</summary>
    /// <param name="channel">Channel code.</param>
    public static string ChannelLabel(string? channel) => channel is not null && ChannelLabels.TryGetValue(channel, out string? label) ? label : channel ?? string.Empty;

    /// <summary>Text of a notice; empty when unknown.</summary>
    /// <param name="notice">Notice code.</param>
    public static string Notice(string? notice) => notice is not null && Notices.TryGetValue(notice, out string? text) ? text : string.Empty;

    /// <summary>Label of a fact; the raw kind when the card has no label.</summary>
    /// <param name="kind">Kind of the fact.</param>
    public static string FactLabel(string kind) => FactLabels.TryGetValue(kind, out string? label) ? label : kind;

    /// <summary>Value of a fact as shown: a channel of a <c>*_channel</c> fact with its label.</summary>
    /// <param name="fact">The fact.</param>
    public static string FactValue(GsFact fact) =>
        fact.Kind.EndsWith("_channel", StringComparison.Ordinal) && GsChannels.IsValid(fact.Value) ? ChannelLabel(fact.Value) : fact.Value;

    /// <summary>Label of the button of another channel.</summary>
    /// <param name="channel">Channel code.</param>
    public static string UseChannel(string channel) => $"Usa {ChannelLabel(channel)}";

    /// <summary>Text of the approval request of H2: the notice, the proposal, the caveat and the footer.</summary>
    /// <param name="request">The request.</param>
    public static string Approval(GsApprovalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        GsProposal proposal = request.Proposal;
        StringBuilder text = new();
        if (request.Notice is not null && Notice(request.Notice) is { Length: > 0 } notice)
        {
            text.Append(notice).Append("\n\n");
        }

        text.Append(proposal.IsReminder
            ? $"Proposta per il cliente {proposal.CustomerCode}: sollecito tramite {ChannelLabel(proposal.Channel)}."
            : $"Proposta per il cliente {proposal.CustomerCode}: nessuna azione adesso.");
        text.Append("\n\nMotivi:\n");
        foreach (string reason in proposal.Reasons)
        {
            text.Append("- ").Append(OneLine(reason)).Append('\n');
        }

        text.Append("\nDati su cui si basa (ricalcolati dalla fonte):\n");
        foreach (GsFact fact in proposal.Facts)
        {
            text.Append("- ").Append(FactLabel(fact.Kind)).Append(": ").Append(OneLine(FactValue(fact))).Append('\n');
        }

        if (request.Partial)
        {
            text.Append("\nAttenzione: questa proposta non ha superato del tutto il controllo di qualità. Valutala con cura.\n");
        }

        text.Append('\n');
        text.Append(!proposal.IsReminder
            ? "Conferma con il pulsante oppure annulla."
            : request.CorrectionsExhausted
                ? "Hai raggiunto il numero massimo di correzioni: puoi solo confermare o annullare."
                : "Conferma con il pulsante, scegli un altro canale oppure scrivi cosa cambiare.");
        return text.ToString();
    }

    /// <summary>Final text of Registered.</summary>
    /// <param name="code">Subject code.</param>
    /// <param name="channel">Channel code.</param>
    /// <param name="reminderId">Identifier of the reminder.</param>
    public static string Registered(string code, string? channel, string? reminderId) =>
        $"Sollecito registrato per il cliente {code} tramite {ChannelLabel(channel)} (riferimento {reminderId}).";

    /// <summary>Final text of NoAction, with the reasons one per line.</summary>
    /// <param name="code">Subject code.</param>
    /// <param name="reasons">Reasons of the proposal.</param>
    public static string NoAction(string code, IReadOnlyList<string> reasons)
    {
        StringBuilder text = new($"Nessuna azione adesso per il cliente {code}: non ho registrato nulla.");
        foreach (string reason in reasons)
        {
            text.Append("\n- ").Append(OneLine(reason));
        }

        return text.ToString();
    }

    /// <summary>Final text of CustomerNotFound.</summary>
    /// <param name="code">Subject code.</param>
    public static string CustomerNotFound(string code) => $"Il cliente {code} non risulta nell'estratto conto. Controlla il codice e riprova.";

    /// <summary>Final text of NotRemindable.</summary>
    /// <param name="code">Subject code.</param>
    public static string NotRemindable(string code) => $"Il cliente {code} ha un piano di rateizzazione attivo: non preparo un sollecito.";

    /// <summary>Final text of Rejected, with the reason of the source.</summary>
    /// <param name="refusalCode">Refusal code of the source.</param>
    public static string Rejected(string? refusalCode) => $"Il sollecito è stato rifiutato: {Refusal(refusalCode)}. Non è stato registrato nulla e non riprovo.";

    /// <summary>The reason of a refusal of the source.</summary>
    /// <param name="refusalCode">Refusal code.</param>
    public static string Refusal(string? refusalCode) => refusalCode switch
    {
        "customer-blocked" => "il cliente risulta bloccato",
        "channel-not-accepted" => "il canale non è accettato",
        "customer-not-found" => "il cliente non esiste",
        _ => "una regola della fonte lo impedisce",
    };

    /// <summary>Final text of NeedsInput (card: <c>needs_input</c>).</summary>
    /// <param name="missingReason"><c>no-table</c>, <c>no-column</c> or <c>invalid-values</c>.</param>
    public static string NeedsInput(string missingReason) => missingReason switch
    {
        GsIntakeDecision.NoColumn => $"Per questa funzionalità serve anche il {CodeLabel}. La tabella dei risultati non ha una colonna che lo contiene: rifai la query di analisi dati includendo il {CodeLabel} e riprova.",
        GsIntakeDecision.InvalidValues => $"Per questa funzionalità serve anche il {CodeLabel}. La colonna che sembra contenerlo non ha valori validi: controlla la query di analisi dati e riprova.",
        _ => $"Per questa funzionalità serve anche il {CodeLabel}. Scrivilo nella richiesta, oppure estrai prima con l'analisi dati l'elenco dei clienti includendo il {CodeLabel}, poi chiedimi il sollecito.",
    };

    /// <summary>A decimal as shown and as compared: invariant, without useless decimals.</summary>
    /// <param name="value">Value.</param>
    public static string Number(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    // One line per item keeps the layout whatever the model wrote.
    private static string OneLine(string value) => value.ReplaceLineEndings(" ").Trim();
}
