using System.Text;

namespace NetaCreditAgent.Capabilities.GestioneSolleciti;

/// <summary>The texts for the operator (card §11 and §3.5), in Italian, composed by the code. The model never writes one: the reasons of a proposal are data shown as a list.</summary>
internal static class SollecitiTexts
{
    /// <summary>Question of H1.</summary>
    public const string ChooseRowQuestion = "Per quale cliente vuoi preparare il sollecito?";

    /// <summary>Question of H3.</summary>
    public const string FallbackQuestion = "Non sono riuscito a preparare una proposta affidabile nei limiti previsti. Come vuoi procedere?";

    /// <summary>Label of the option «retry» of H3.</summary>
    public const string RetryLabel = "Riprova con meno lavoro";

    /// <summary>Label of the option «proceed» of H3.</summary>
    public const string ProceedLabel = "Usa ciò che ho (non verificato)";

    /// <summary>Label of the option «cancel» of H3 and of the action «reject» of H2.</summary>
    public const string CancelLabel = "Annulla";

    /// <summary>Label of the action «approve» of H2.</summary>
    public const string ConfirmLabel = "Conferma";

    /// <summary>Title of the approval of a reminder.</summary>
    public const string ApprovalTitleReminder = "Registra sollecito";

    /// <summary>Title of the approval of no action.</summary>
    public const string ApprovalTitleNone = "Chiudi senza azione";

    /// <summary>Technical message of a final state with an error code (card §3.5).</summary>
    public const string ErrorMessage = "The process ended without registering a reminder.";

    /// <summary>Label of the trigger data <c>customerCode</c>.</summary>
    public const string CustomerCodeLabel = "codice soggetto";

    /// <summary>Text of the final state Cancelled.</summary>
    public const string Cancelled = "Operazione annullata: nessun sollecito è stato registrato.";

    /// <summary>Text of the final state Unclear.</summary>
    public const string Unclear = "Non ho capito la richiesta. Scrivi, ad esempio, «Sollecita il cliente ABC123».";

    /// <summary>Text of the final state ChoiceNotValid.</summary>
    public const string ChoiceNotValid = "La risposta non corrisponde a nessuna delle opzioni proposte. Riscrivi la richiesta.";

    /// <summary>Text of the final state NoProposal.</summary>
    public const string NoProposal = "Non sono riuscito a preparare una proposta affidabile nei limiti previsti: non ho registrato nulla. Puoi riprovare più tardi.";

    /// <summary>Text of the final state Conflict.</summary>
    public const string Conflict = "La situazione del cliente è cambiata dopo la proposta: non ho registrato nulla. Riscrivi la richiesta per avere una proposta aggiornata.";

    /// <summary>Text of the final state OutcomeUnknown.</summary>
    public const string OutcomeUnknown = "La fonte non ha risposto in tempo e non so se il sollecito è stato registrato. Non lo ripeto: verifica sul cliente prima di riprovare.";

    /// <summary>Text of the final state AlreadyAttempted.</summary>
    public const string AlreadyAttempted = "La registrazione di questa proposta era già stata tentata: non la ripeto. Verifica sul cliente se il sollecito risulta registrato.";

    /// <summary>Text of an answer that no longer matches the pending request (card, <c>engine.stale</c>).</summary>
    public const string EngineStale = "Questa risposta non corrisponde più alla richiesta in attesa: non è cambiato nulla. Usa la richiesta più recente.";

    /// <summary>Text of an expired run (card, <c>engine.expired</c>).</summary>
    public const string EngineExpired = "La richiesta è scaduta: non ho registrato nulla. Scrivi di nuovo la richiesta per ripartire.";

    /// <summary>Text of a failed run or turn (card, <c>engine.failed</c> and <c>engine.timeout</c>).</summary>
    public const string EngineFailed = "Non sono riuscito a completare la richiesta e non ho registrato nulla. Riprova tra poco.";

    /// <summary>The notices of H2 (card, <c>notices</c>).</summary>
    public static class Notices
    {
        /// <summary>The change does not change the proposal.</summary>
        public const string NothingToChange = "La modifica richiesta non cambia la proposta.";

        /// <summary>The written change was not understood.</summary>
        public const string NotUnderstood = "Non ho capito la modifica richiesta.";

        /// <summary>A written yes does not confirm.</summary>
        public const string TextDoesNotConfirm = "Un messaggio scritto non conferma: per registrare il sollecito usa il pulsante di conferma.";

        /// <summary>No correction is left.</summary>
        public const string CorrectionsExhausted = "Hai raggiunto il numero massimo di correzioni.";

        /// <summary>The answer refers to an older version.</summary>
        public const string StaleVersion = "La proposta è stata aggiornata: conferma quella che vedi ora.";

        /// <summary>The channel asked is not one of the three.</summary>
        public const string ChannelNotAvailable = "Il canale richiesto non è disponibile: puoi usare e-mail, telefono o lettera.";
    }

    /// <summary>Label of a channel for the operator.</summary>
    /// <param name="channel">Channel code.</param>
    public static string ChannelLabel(string? channel) => channel switch
    {
        SollecitiChannels.Email => "e-mail",
        SollecitiChannels.Phone => "telefono",
        SollecitiChannels.Letter => "lettera",
        _ => channel ?? string.Empty,
    };

    /// <summary>Label of a kind of fact: from the card, or the code with the <c>_</c> replaced by spaces.</summary>
    /// <param name="kind">Kind of fact.</param>
    public static string FactLabel(string kind) => kind switch
    {
        "overdue_amount" => "Importo scaduto",
        "days_past_due" => "Giorni di ritardo",
        "reminders_sent" => "Solleciti già inviati",
        "open_promises" => "Promesse di pagamento aperte",
        "open_promise" => "Promesse di pagamento aperte",
        "reminders_without_reply" => "Solleciti senza risposta",
        "broken_promises" => "Promesse non mantenute",
        "last_reminder_channel" => "Canale dell'ultimo sollecito",
        _ => kind.Replace('_', ' '),
    };

    /// <summary>Value of a fact as the node wrote it; a channel of a fact <c>*_channel</c> with its label.</summary>
    /// <param name="fact">The fact.</param>
    public static string FactValue(ProposalFact fact) =>
        fact.Kind.EndsWith("_channel", StringComparison.Ordinal) && SollecitiChannels.IsKnown(fact.Value) ? ChannelLabel(fact.Value) : fact.Value;

    /// <summary>Label of a refusal of the source (card, <c>labels.refusal</c>).</summary>
    /// <param name="code">Refusal code.</param>
    public static string RefusalLabel(string? code) => code switch
    {
        "customer-blocked" => "il cliente risulta bloccato",
        "channel-not-accepted" => "il canale non è accettato",
        "customer-not-found" => "il cliente non esiste",
        _ => "una regola della fonte lo impedisce",
    };

    /// <summary>The proposal shown in H2 (card, <c>format.proposal</c>).</summary>
    /// <param name="request">The request of the approval port.</param>
    public static string Proposal(ApprovalRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        SollecitoProposal proposal = request.Proposal;

        StringBuilder text = new();
        if (!string.IsNullOrEmpty(request.Notice))
        {
            text.Append(request.Notice).Append("\n\n");
        }

        text.Append(proposal.IsReminder
            ? $"Proposta per il cliente {proposal.CustomerCode}: sollecito tramite {ChannelLabel(proposal.Channel)}."
            : $"Proposta per il cliente {proposal.CustomerCode}: nessuna azione adesso.");
        text.Append("\n\nMotivi:");
        foreach (string reason in proposal.Reasons)
        {
            text.Append("\n- ").Append(reason);
        }

        text.Append("\n\nDati su cui si basa (ricalcolati dalla fonte):");
        foreach (ProposalFact fact in proposal.Facts)
        {
            text.Append("\n- ").Append(FactLabel(fact.Kind)).Append(": ").Append(FactValue(fact));
        }

        if (request.Partial)
        {
            text.Append("\n\nAttenzione: questa proposta non ha superato del tutto il controllo di qualità. Valutala con cura.");
        }

        text.Append("\n\n").Append(!proposal.IsReminder
            ? "Conferma con il pulsante oppure annulla."
            : request.CorrectionsExhausted
                ? "Hai raggiunto il numero massimo di correzioni: puoi solo confermare o annullare."
                : "Conferma con il pulsante, scegli un altro canale oppure scrivi cosa cambiare.");
        return text.ToString();
    }

    /// <summary>Text of the final state Registered.</summary>
    /// <param name="code">Customer code.</param>
    /// <param name="channel">Channel.</param>
    /// <param name="reminderId">Reference of the reminder.</param>
    public static string Registered(string code, string? channel, string? reminderId) =>
        $"Sollecito registrato per il cliente {code} tramite {ChannelLabel(channel)} (riferimento {reminderId}).";

    /// <summary>Text of the final state NoAction (card, <c>format.no_action</c>).</summary>
    /// <param name="code">Customer code.</param>
    /// <param name="reasons">Reasons of the proposal.</param>
    public static string NoAction(string code, IReadOnlyList<string> reasons)
    {
        StringBuilder text = new($"Nessuna azione adesso per il cliente {code}: non ho registrato nulla.");
        foreach (string reason in reasons)
        {
            text.Append("\n- ").Append(reason);
        }

        return text.ToString();
    }

    /// <summary>Text of the final state CustomerNotFound.</summary>
    /// <param name="code">Customer code.</param>
    public static string CustomerNotFound(string code) => $"Il cliente {code} non risulta nell'estratto conto. Controlla il codice e riprova.";

    /// <summary>Text of the final state NotRemindable.</summary>
    /// <param name="code">Customer code.</param>
    public static string NotRemindable(string code) => $"Il cliente {code} ha un piano di rateizzazione attivo: non preparo un sollecito.";

    /// <summary>Text of the final state Rejected.</summary>
    /// <param name="refusalCode">Refusal code of the source.</param>
    public static string Rejected(string? refusalCode) => $"Il sollecito è stato rifiutato: {RefusalLabel(refusalCode)}. Non è stato registrato nulla e non riprovo.";

    /// <summary>Text of the final state NeedsInput (card, <c>needs_input</c>).</summary>
    /// <param name="reason">Reason: <see cref="MissingReasons"/>.</param>
    public static string NeedsInput(string? reason) => reason switch
    {
        MissingReasons.NoColumn => $"Per questa funzionalità serve anche il {CustomerCodeLabel}. La tabella dei risultati non ha una colonna che lo contiene: rifai la query di analisi dati includendo il {CustomerCodeLabel} e riprova.",
        MissingReasons.InvalidValues => $"Per questa funzionalità serve anche il {CustomerCodeLabel}. La colonna che sembra contenerlo non ha valori validi: controlla la query di analisi dati e riprova.",
        _ => $"Per questa funzionalità serve anche il {CustomerCodeLabel}. Scrivilo nella richiesta, oppure estrai prima con l'analisi dati l'elenco dei clienti includendo il {CustomerCodeLabel}, poi chiedimi il sollecito.",
    };
}
