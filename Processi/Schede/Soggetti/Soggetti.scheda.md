# Scheda di capability – Soggetti a rischio: solleciti, promesse di pagamento e piani di rientro (NetaCredit_Agent)

> Livello **L5**, versione 0.1 **firmata** il 21/12/2026: terza scheda del metodo, ricavata dal comportamento della capability `CreditSoggettiAgent` di `Agents/CreditAgentRefactor` (workflow `solleciti` e `piani`, operazioni OP0010, OP0012, OP0014-OP0017, ADR 0011 e 0015) per portarla in NetaCredit. È una capability **di sola lettura e senza attese dell'operatore**, come Riscontri, ma con **un elenco di chiavi** (fino a 10 codici soggetto per chiamata), **tre rami** dopo un controllo comune e **due fonti** da unire: per questo è la prova di una lettura per elenco negli strumenti finti (§18, punto 1). Nasce già con le regole comuni C1, C2, C3 e C4 del formalismo (C4: il seguito di una risposta). Formalismo: [Scheda-Capability](../../Scheda-Capability.md). **Gli scostamenti dal CreditAgent sono nel §2.2: vanno approvati prima della firma.** Il testo delle risposte si salva nella cronologia (§2.2, punto 2, `descriptor.history_text`): è una deroga ai dati personali dichiarata in Q5.

```yaml scheda:meta
capability: CreditSoggettiAgent
agent: NetaCredit_Agent
workflow_id: soggetti
workflow_version: 1
version: 0.1
date: 2026-12-21
status: "pronta"
level: L5
source: retroattiva, dal comportamento di CreditAgentRefactor
domain_catalog: ../../Cataloghi/credito/catalogo.md
input_requests_declared: true
follow_ups_declared: true
signed_by: "Walter Spagna"
signed_at: "2026-12-21"
signed_version: "0.1"
signed_hash: "68549dc0cb168952"
```

## 1. Obiettivo (L0, sintesi)

Dato un **elenco di codici soggetto** (al massimo 10), rispondere a una delle due domande che l'operatore del recupero crediti fa spesso su un gruppo di soggetti:

1. **Solleciti**: per quali soggetti risulta almeno un **sollecito già eseguito**, storico compreso («Ho mai sollecitato i soggetti AB12, CD34?»);
2. **Promesse e piani**: quali soggetti hanno una **promessa di pagamento** e quali un **piano di rientro (PDR) attivo**, o entrambi («Questi soggetti hanno promesse di pagamento o piani di rientro?»).

Sola lettura: nessuna conferma dell'operatore, nessun effetto. Le fonti dicono **solo se c'è almeno un record, mai quanti**: la risposta è un elenco (solleciti) o una tabella con SI e NO (promesse e piani), mai un numero.

I codici arrivano dalla richiesta oppure da una **tabella di soggetti già nella conversazione** (scritta da Analytics): «Per quali di questi debitori ci sono promesse?». Il modello **legge soltanto** l'intento, la categoria e i codici; ogni codice è poi **controllato dal codice** (deve essere scritto così com'è nella richiesta o in una cella della tabella: mai cercato per nome, mai inventato) e la ricerca e il testo li fa il codice, così nessuna riga di una fonte può cadere o essere riscritta.

## 2. Confine piattaforma / capability

Questa scheda descrive **solo la capability**. Ciò che segue è della piattaforma e non si genera:

| Piattaforma (esiste, non si genera) | Dove oggi |
|---|---|
| Aggancio della capability: descrittore, modulo trovato all'avvio | `Capabilities/CapabilityContracts.cs` |
| Ingresso del turno e dispatcher (capability abilitate, classificatore, scelta esplicita «Soggetti a rischio: …», passaggio ad Analytics) | `NetaCreditTurnHandler`, `NetaCreditDispatcher` |
| Superficie MCP (`netacredit_get_answer`), risultato standard, registro dei consumi, passi della chat (`workflowSteps`, recorder e catalogo), cultura dell'utente (`NetaCreditTexts`) | `Mcp/`, `Contracts/`, `Steps/`, `Services/` |
| Lettura con continuazione (regola C1): `ConversationTail`, `ContinuationRule`, `ContinuedReading` | `Services/` |
| Strumenti di dominio: il client, lo strumento finto generico e gli adattatori delle API vere | `DomainTools/` |

**Cosa fa la capability oltre al grafo** (come Riscontri):
- **Nessun run in attesa.** Il grafo non ha nodi H: ogni richiesta è una risposta sola, non si salva nessun run né checkpoint, `AnswerAsync` non viene mai chiamato per questa capability e il motore dei run non si registra. Il grafo si può realizzare come workflow MAF eseguito in-process o come sequenza di passi nel codice: lo decide lo sviluppo.
- **Le domande all'operatore non sono attese.** Quando mancano i codici o non è chiaro cosa cercare la risposta è una domanda in chiaro e il run è **concluso** (`completed`): la risposta dell'operatore arriva come richiesta nuova e il passo I1 la unisce a quella precedente (regola C1).
- **Un solo `workflow_id` e una sola rotta.** `routeKind` è sempre `workflow:soggetti`, anche per il ramo dei solleciti e per quello dei piani (il ramo si vede dall'esito e dai passi). Ogni risposta ha un `runId` nuovo (GUID senza trattini).
- **Ogni risposta porta i passi della chat** (`workflowSteps`, regola comune C3, blocco `steps` §7.1) e **ogni testo è in italiano e in inglese nella cultura dell'utente** (regola comune C2, §11).
- **Tempo massimo.** L'intera richiesta ha un tempo massimo (§10): oltre, `workflow-timeout`. Un annullamento della richiesta da parte del chiamante non è un timeout: si propaga.
- **Nessun dato dei soggetti nei log né nei passi.** Codici, descrizioni e note delle fonti non si scrivono nei log; i passi portano solo conteggi e parole fisse (regola 9 del repository).

**Aggancio nella configurazione e nella piattaforma, a mano** (oggi non guidato dal descrittore): voce `CreditSoggettiAgent` in `Configuration/agents.json` (`RouteName`, `Mode: workflow`, `Routable: true`, `MaxHistoryMessagesFromContext: 20`, `MaxOutputTokens: 500`), profilo `mini` per l'agente `netacredit-soggetti-intake` in `AzureOpenAI:Agents`, sezione `Workflows:soggetti` (§10), destinazione `subjects` nelle istruzioni del classificatore (`netacredit-scope`, con la regola di confine della domanda aperta Q1), seeding dell'agente e della capability per tenant. Questi punti li prepara chi mette la capability nel server; la generazione li trova già.

### 2.1 Descrittore

```yaml scheda:descriptor
route: CreditSoggettiAgent                   # = meta.capability, stesso codice del seeding (esiste già sotto Credit_Agent: l'unicità è su agent e codice)
label: "Soggetti a rischio"                  # scelta esplicita «Soggetti a rischio: ho sollecitato ABC123?»
alias: "soggetti"
scope_destination: subjects                  # valore del classificatore di piattaforma (istruzioni netacredit-scope)
workflow_id: soggetti                        # = meta.workflow_id
offer: "i solleciti già avviati, le promesse di pagamento e i piani di rientro attivi di un elenco di soggetti"   # «Posso aiutarti con …»
purpose: "vedere solleciti, promesse di pagamento o piani di rientro di alcuni soggetti"                          # «Non ho capito se vuoi …»
example_request: "di quali soggetti (codici) vuoi sapere se ci sono solleciti, promesse di pagamento o piani di rientro"   # «La richiesta è vuota. Scrivi, ad esempio, …»
instruction_ids: [netacredit-soggetti-intake]
history_text: [RemindersListed, RemindersNone, PlansTable, PlansNoneFound]   # finali di cui la cronologia salva il testo, senza le note delle fonti (format.history, B19; deroga ai dati personali: Q2 e Q5); le domande si salvano già, gli errori mai
```

### 2.2 Scostamenti dal CreditAgent (da approvare)

La scheda ricava il comportamento da `CreditAgentRefactor`, ma NetaCredit ha regole di piattaforma che il Credit non ha. Dove le due cose non coincidono la scheda segue NetaCredit e lo dice qui. Ognuno di questi punti diventa un fatto del codice generato; se uno non va bene si cambia la scheda e si rigenera.

| # | Scostamento | Perché |
|---|---|---|
| 1 | **Continuazione con la regola C1** (§7, I1, regola B17): se l'operatore risponde a una domanda con una parte sola, la lettura si unisce a quella della richiesta precedente (intento, categoria, codici; vince la nuova), al posto della ricerca per parole della domanda precedente (`QuestionBeforeCodesRequest`) | C1 vale per ogni capability ed è obbligatoria per le schede nuove. Costa una chiamata di modello in più per ogni richiesta precedente letta; in cambio i codici dati prima **non si perdono** dopo la domanda «cosa vuoi sapere?» (nel Credit si perdevano) |
| 2 | **Il testo delle risposte di Soggetti si salva nella cronologia** (decisione del 21/12/2026, Q2): nel Credit il seguito nudo («e per questi soggetti?») e i codici letti dall'elenco o dalla frase della risposta precedente funzionano perché la risposta è nella cronologia; NetaCredit di norma salva il testo di una risposta di workflow in forma neutra (`DelegatedNetaCreditRunner.ToOutcome`). Il descrittore dichiara i finali da salvare (`history_text`), **senza le note delle fonti** (linea prudente della rateizzazione, regola B19). **Costo: una deroga ai dati personali nuova** (Q5): codici e nominativi dei soggetti restano nella cronologia e arrivano ai modelli nei turni dopo; è la stessa natura della deroga della rateizzazione, ma è un altro flusso e va dichiarata | Colloquialità: l'operatore non riscrive i codici. Senza, il seguito nudo e l'elenco come fonte di codici non funzionano |
| 3 | **`language` non si legge** dal modello: i testi seguono la cultura dell'utente (regola C2) | Il Credit legge `language` ma non la usa: i suoi testi seguono già la cultura dell'utente |
| 4 | **Un solo `routeKind`**, `workflow:soggetti` (il Credit ha `workflow:solleciti`, `workflow:piani` e `workflow:soggetti` finché non sa quale) | un `workflow_id` per capability; il ramo è nell'esito e nei passi |
| 5 | **Codici dei passi diversi**: `reminders-answer` e `plans-answer` al posto di `answer` per entrambi | il lint R27 vuole un codice unico per nodo |
| 6 | **Le promesse scadute contano sempre** nei dati finti (`includesExpired` vero, come la fonte vera): ogni tabella con la colonna delle promesse porta la riga «una promessa scaduta è comunque conteggiata» | il Credit lo faceva solo con la fonte reale; i finti seguono la fonte reale |
| 8 | **Il seguito di una risposta è la regola comune C4** (B18): dopo una risposta di Soggetti una richiesta breve che non dice da sola cosa fare riprende dalla richiesta precedente intento, categoria e codici, e ciò che dice ora prevale («E XYZ999?», «E solo le promesse?»), con la stessa unione di B17; nel Credit il seguito scattava solo con una parola che rimanda ai soggetti già nominati («questi», «quelli», «stessi»), per cui «E XYZ999?» chiedeva di nuovo cosa cercare | Colloquialità, e regola generale per ogni capability. Costa una chiamata di modello in più per ogni richiesta precedente letta, solo se la lettura del seguito è incompleta |
| 7 | **La completezza delle risposte della fonte la controlla il codice della capability** (un elemento per ogni codice cercato, una sola volta) anche per i solleciti, dove nel Credit la controllava l'adattatore | lo strumento di dominio dà un elemento per codice: la capability non si fida dell'adattatore |

## 3. Grafo

### 3.1 Disegno

```mermaid
flowchart TD
    START((messaggio)) --> I1[I1 · Lettura di intento, categoria e codici]
    I1 -->|Read| D1
    I1 -->|Unreadable| F_FAIL([Failed])
    D1[D1 · Controllo e scelta del ramo] -->|SearchReminders| D3
    D1 -->|SearchPlans| D5
    D1 -->|Ask| D2
    D2[D2 · Domanda all'operatore] -->|AskIntent| F_AI([AskIntent])
    D2 -->|AskCodes| F_AC([AskCodes])
    D2 -->|AskCodesNotFound| F_ACN([AskCodesNotFound])
    D3[D3 · Ricerca dei solleciti] -->|Found| D4
    D3 -->|Unavailable| F_RU([RemindersUnavailable])
    D3 -->|Error| F_FAIL
    D4[D4 · Risposta sui solleciti] -->|Listed| F_RL([RemindersListed])
    D4 -->|NoneReminded| F_RN([RemindersNone])
    D4 -->|Incomplete| F_RI([RemindersIncomplete])
    D5[D5 · Ricerca di promesse e piani] -->|Found| D6
    D5 -->|Unavailable| F_PU([PlansUnavailable])
    D5 -->|Error| F_FAIL
    D6[D6 · Unione e controllo] -->|Merged| D7
    D6 -->|Incomplete| F_PI([PlansIncomplete])
    D7[D7 · Risposta su promesse e piani] -->|Table| F_PT([PlansTable])
    D7 -->|NoneFound| F_PN([PlansNoneFound])
```

Legenda: rettangolo D o I, ovale stato finale. Un solo passo con modello (I1, più una chiamata per ogni richiesta precedente riletta dalla continuazione); nessun ciclo, nessuna attesa, nessuna scrittura.

### 3.2 Nodi

```yaml scheda:nodes
- id: I1
  type: I
  title: Lettura di intento, categoria e codici
  purpose: Leggere cosa chiede l'operatore (solleciti o promesse e piani), per i piani quale categoria, e i codici dei soggetti, dalla richiesta o da una tabella di soggetti nella cronologia
  outcomes: [Read, Unreadable]
  notes: >
    Un solo giro di modello per lettura, nessun nuovo tentativo: il controllo del codice che segue (D1) rende inutile ritentare.
    Il modello non risponde mai alla domanda e non dice mai se un soggetto ha solleciti, promesse o piani. Una risposta che non è l'oggetto richiesto (testo libero, errore del modello o del trasporto) è Unreadable.

- id: D1
  type: D
  title: Controllo e scelta del ramo
  purpose: Controllare ciò che il modello ha letto prima di qualsiasi ricerca e decidere il ramo (solleciti, promesse e piani, domanda all'operatore)
  outcomes: [SearchReminders, SearchPlans, Ask]
  notes: >
    Il verificatore del passo I1: l'intento lo decidono le parole della richiesta, mai il modello; ogni codice deve essere scritto così com'è nella richiesta o nella tabella della cronologia (mai cercato per nome);
    nessuna ricerca senza un intento chiaro e almeno un codice verificato.

- id: D2
  type: D
  title: Domanda all'operatore
  purpose: Comporre la domanda quando non si cerca nulla (cosa cercare, i codici, i codici non trovati)
  outcomes: [AskIntent, AskCodes, AskCodesNotFound]
  notes: Una domanda è una risposta, non un errore (run concluso). Il testo non ripete mai un codice della richiesta, della cronologia o del modello.

- id: D3
  type: D
  title: Ricerca dei solleciti
  purpose: Cercare nella fonte dei crediti quali dei codici scelti hanno almeno un sollecito eseguito, con una sola chiamata per tutti i codici
  outcomes: [Found, Unavailable, Error]
  notes: >
    Found anche con nessun sollecito e con la risposta «nessun dato trovato» della fonte (stato NothingFound): sono risposte vere. Unavailable quando la fonte non può rispondere: mai un elenco vuoto.
    Error quando la chiamata non termina (eccezione, scadenza della fonte).

- id: D4
  type: D
  title: Risposta sui solleciti
  purpose: Comporre l'elenco dei soggetti con solleciti dalla risposta della fonte, senza modello
  outcomes: [Listed, NoneReminded, Incomplete]
  notes: Il testo non lo riscrive mai un modello. Una risposta della fonte che non si può credere (soggetto non cercato, codice ripetuto o mancante, descrizione vuota) è Incomplete, mai un elenco parziale.

- id: D5
  type: D
  title: Ricerca di promesse e piani
  purpose: Cercare nelle fonti le categorie richieste per gli stessi codici, una ricerca per categoria, ognuna una sola volta
  outcomes: [Found, Unavailable, Error]
  notes: >
    Solo le fonti richieste si chiamano, in sequenza (promesse, poi piani). Found anche con la risposta «nessun dato trovato» (NothingFound). Unavailable quando **una** fonte richiesta non può rispondere:
    mai una tabella di NO. L'errore di una fonte non richiesta non conta. Error quando una chiamata non termina (eccezione, scadenza).

- id: D6
  type: D
  title: Unione e controllo
  purpose: Unire per codice le risposte delle fonti richieste e controllare che si possano credere
  outcomes: [Merged, Incomplete]
  notes: >
    Ogni risposta richiesta deve coprire esattamente i codici scelti, una volta ciascuno, con campi coerenti; con entrambe le fonti devono concordare su quali soggetti esistono.
    Ogni altra cosa è Incomplete: una risposta mancante o dubbia non si legge mai come assenza.

- id: D7
  type: D
  title: Risposta su promesse e piani
  purpose: Comporre la tabella per l'operatore dalle righe unite, senza modello
  outcomes: [Table, NoneFound]
  notes: >
    Una riga per ogni codice scelto, anche per i soggetti senza record e per quelli assenti; mai un numero.
    NoneFound quando la fonte non ha trovato nessun dato per nessun codice (una frase, senza tabella).
```

### 3.3 Archi

```yaml scheda:edges
- { from: START, to: I1 }
- { from: I1, outcome: Read,       to: D1 }
- { from: I1, outcome: Unreadable, to: END, final: Failed }

- { from: D1, outcome: SearchReminders, to: D3 }
- { from: D1, outcome: SearchPlans,     to: D5 }
- { from: D1, outcome: Ask,             to: D2 }

- { from: D2, outcome: AskIntent,        to: END, final: AskIntent }
- { from: D2, outcome: AskCodes,         to: END, final: AskCodes }
- { from: D2, outcome: AskCodesNotFound, to: END, final: AskCodesNotFound }

- { from: D3, outcome: Found,       to: D4 }
- { from: D3, outcome: Unavailable, to: END, final: RemindersUnavailable }
- { from: D3, outcome: Error,       to: END, final: Failed }

- { from: D4, outcome: Listed,       to: END, final: RemindersListed }
- { from: D4, outcome: NoneReminded, to: END, final: RemindersNone }
- { from: D4, outcome: Incomplete,   to: END, final: RemindersIncomplete }

- { from: D5, outcome: Found,       to: D6 }
- { from: D5, outcome: Unavailable, to: END, final: PlansUnavailable }
- { from: D5, outcome: Error,       to: END, final: Failed }

- { from: D6, outcome: Merged,     to: D7 }
- { from: D6, outcome: Incomplete, to: END, final: PlansIncomplete }

- { from: D7, outcome: Table,     to: END, final: PlansTable }
- { from: D7, outcome: NoneFound, to: END, final: PlansNoneFound }
```

### 3.5 Stati finali

```yaml scheda:finals
- { id: RemindersListed,      wrote: "no", state: completed, error_code: null, text: "Sono state individuate azioni di sollecito per i seguenti soggetti: + una riga per soggetto (§11 format)", asks_input: none, follow_up: { node: I1, prefixes: ["Sono state individuate azioni di sollecito", "Reminder actions were found"] } }
- { id: RemindersNone,        wrote: "no", state: completed, error_code: null, text: "Per i soggetti selezionati ({codici}) non risultano solleciti eseguiti. (o la frase dei soggetti non trovati, o di nessun dato trovato)", asks_input: none, follow_up: { node: I1, prefixes: ["Per i soggetti selezionati (", "Nessuno dei soggetti selezionati (", "Non ho trovato solleciti per i soggetti", "No executed reminders were found for", "None of the selected subjects (", "No reminders were found for the selected"] } }
- { id: PlansTable,           wrote: "no", state: completed, error_code: null, text: "tabella: codice soggetto, promesse di pagamento, piani di rientro, note (§11 format)", asks_input: none, follow_up: { node: I1, prefixes: ["| Codice soggetto | Promesse di pagamento", "| Subject code | Payment promises"] } }
- { id: PlansNoneFound,       wrote: "no", state: completed, error_code: null, text: "Non ho trovato promesse di pagamento o piani di rientro per i soggetti selezionati ({codici}).", asks_input: none, follow_up: { node: I1, prefixes: ["Non ho trovato promesse di pagamento", "Non ho trovato piani di rientro", "No payment promises were found", "No repayment plans were found"] } }
- { id: AskIntent,            wrote: "no", state: completed, error_code: null, text: "Vuoi sapere per quali soggetti sono stati avviati solleciti, oppure quali hanno promesse di pagamento o piani di rientro attivi?", asks_input: { node: I1, prefixes: ["Vuoi sapere per quali soggetti sono stati avviati solleciti", "Do you want to know for which subjects reminders were started"] } }
- { id: AskCodes,             wrote: "no", state: completed, error_code: null, text: "Per cercare indicami i codici dei soggetti (al massimo {max}), scrivendoli qui o indicando la tabella della risposta precedente.", asks_input: { node: I1, prefixes: ["Per cercare indicami i codici dei soggetti", "To search I need the subject codes"] } }
- { id: AskCodesNotFound,     wrote: "no", state: completed, error_code: null, text: "Non ho trovato i codici dei soggetti nella tua richiesta ne nell'ultima tabella della conversazione, e non cerco per nome. Scrivimeli qui (al massimo {max}).", asks_input: { node: I1, prefixes: ["Non ho trovato i codici dei soggetti", "I could not find the subject codes"] } }
- { id: RemindersUnavailable, wrote: "no", state: failed,    error_code: reminders-unavailable, text: "Il servizio dei solleciti non e disponibile al momento. Riprova piu tardi.", asks_input: none }
- { id: RemindersIncomplete,  wrote: "no", state: failed,    error_code: reminders-incomplete, text: "I dati dei solleciti sono incompleti: non posso mostrare l'elenco.", asks_input: none }
- { id: PlansUnavailable,     wrote: "no", state: failed,    error_code: payment-plans-unavailable, text: "Il servizio delle promesse di pagamento e dei piani di rientro non e disponibile al momento. Riprova piu tardi.", asks_input: none }
- { id: PlansIncomplete,      wrote: "no", state: failed,    error_code: payment-plans-incomplete, text: "I dati delle promesse di pagamento e dei piani di rientro sono incompleti: non posso mostrare la tabella.", asks_input: none }
- { id: Failed,               wrote: "no", state: failed,    error_code: workflow-failed, text: "CreditSoggettiAgent workflow non disponibile al momento.", asks_input: none }
```

Le tre domande **chiedono dati all'operatore** (`asks_input`, formalismo §3.2.2): la piattaforma ne riconosce il testo dall'inizio (i prefissi, uno per lingua) e, se la risposta successiva dà solo una parte (i soli codici, la sola categoria, il solo intento), il codice la unisce alla richiesta precedente leggendola con il nodo I1 (regola B17). Le **quattro risposte concluse** sono **seguibili** (`follow_up`, regola comune C4, formalismo §3.2.2): se l'operatore scrive subito dopo una richiesta breve che non dice da sola cosa cercare («E XYZ999?», «E solo le promesse?»), il codice la unisce alla richiesta precedente leggendola con il nodo I1 (regola B18, la stessa unione di B17); il testo di queste risposte sta nella cronologia (`descriptor.history_text`, B19) e la piattaforma le riconosce dai prefissi. `wrote` è sempre `no`: la capability non scrive. `state` è il `workflowState` del risultato (`completed` o `failed`), `error_code` il suo `errorCode`; il risultato porta anche `outcome` con l'id dello stato finale.

Uno stato finale `failed` porta `errorMessage` (spiegazione tecnica, mai dati personali): `The source of the reminders could not answer.` (RemindersUnavailable), `The answer of the reminders source cannot be trusted.` (RemindersIncomplete), `A source of payment promises or repayment plans could not answer.` (PlansUnavailable), `An answer about payment promises or repayment plans cannot be trusted.` (PlansIncomplete), `The subjects workflow failed.` (Failed). Un tempo massimo superato non è un nodo del grafo: vedi §11, `timeout`.

## 4. Verifica del grafo

La fa il lint ([Strumenti/scheda_lint.py](../../Strumenti/scheda_lint.py)).

---

# Livello L3 – Contratti

## 6. Schemi dei dati

```yaml scheda:schemas
TurnMessage:                       # ingresso del workflow; lo costruisce la capability dagli argomenti di StartAsync
  text: { type: string, max: 4000 }
  history: { type: array, items: { role: { enum: [user, assistant] }, text: string }, max: 20, item_max: 12000, note: "ultimi 20 messaggi utente o assistente non vuoti, ognuno tagliato a 12000 caratteri senza spezzare una coppia surrogata; comprendono le tabelle di Analytics e le richieste precedenti dell'operatore" }

SubjectReadingOutput:              # contratto del modello di I1: un oggetto con queste proprietà; una proprietà mancante vale null
  intent:       { enum: [reminders, plans], nullable: true, note: "reminders: solleciti già avviati; plans: promesse di pagamento o piani di rientro attivi; null se nessuno dei due o entrambi" }
  category:     { enum: [promises, pdr, both], nullable: true, note: "solo con plans; null se la richiesta non ne nomina una" }
  subjectCodes: { type: array, items: string, max: 11, note: "i codici come scritti, nell'ordine, ognuno una volta; vuoto se non ce n'è; al più 11 distinti (il server deve sapere che sono più di 10)" }

SubjectSelection:                  # i codici da cercare, dopo il controllo di D1
  codes:         { type: array, items: string, min: 1, max: 10, note: "distinti, nell'ordine della prima occorrenza" }
  distinctCount: { type: integer, note: "i codici distinti accettati prima del limite" }
  hadExtraCodes: { type: boolean, note: "vero se il limite ha lasciato fuori dei codici distinti: solo allora si avvisa l'operatore" }

GateDecision:                      # uscita di D1
  branch:        { enum: [Reminders, Plans, Ask] }
  ask:           { enum: [Intent, Codes, CodesNotFound], nullable: true, note: "solo con Ask" }
  selection:     { type: SubjectSelection, nullable: true, note: "null con Ask" }
  category:      { enum: [Promises, RepaymentPlans, Both], note: "solo con Plans; Both se nessuna fonte la dice" }
  droppedCount:  { type: integer, note: "i codici del modello scartati (non trovati, non validi, parole dell'intento)" }
  askedForCounts: { type: boolean, note: "la richiesta chiede quanti: la risposta lo dice" }

ReminderItem:                      # un elemento della risposta dello strumento dei solleciti, uno per codice cercato
  subjectCode: string
  exists:      { type: boolean, note: "falso = il codice non è noto alla fonte" }
  reminded:    { type: boolean, note: "vero = almeno un sollecito eseguito" }
  description: { type: string|null, note: "il nominativo; con reminded vero è il codice stesso se la fonte non ha il nominativo; mai vuota" }
  note:        { type: string|null, note: "parole della fonte: la nota di un sollecito in attesa di esito o con esito KO, o del codice non noto; mai scritta dal server" }

CountItem:                         # un elemento della risposta di una fonte di promesse o piani, uno per codice cercato
  subjectCode: string
  exists:      { type: boolean, note: "falso = soggetto non noto alla fonte" }
  hasRecord:   { type: boolean, note: "almeno un record della categoria; falso se il soggetto non esiste. Le fonti non dicono quanti" }
  note:        { type: string|null, note: "parole della fonte: per un soggetto non noto il motivo; per le promesse di un soggetto che esiste, che almeno una promessa è scaduta" }

SubjectRow:                        # una riga della tabella di D7
  subjectCode: string
  hasPromise:  { type: boolean, nullable: true, note: "null se la categoria non è richiesta o il soggetto non esiste" }
  hasPlan:     { type: boolean, nullable: true, note: "come hasPromise" }
  notes:       { type: array, items: string, note: "le note delle fonti, come le hanno date; con NothingFound la nota speciale «nessun soggetto conosciuto» (segno interno, mai testo della fonte)" }

Result:                            # uscita di ogni stato finale
  outcome: { enum: [RemindersListed, RemindersNone, PlansTable, PlansNoneFound, AskIntent, AskCodes, AskCodesNotFound, RemindersUnavailable, RemindersIncomplete, PlansUnavailable, PlansIncomplete, Failed] }
  text: string                     # composto dal codice (§11)
  errorCode: { enum: [reminders-unavailable, reminders-incomplete, payment-plans-unavailable, payment-plans-incomplete, workflow-failed, workflow-timeout], nullable: true }
```

## 7. Ingressi, uscite e dettagli dei nodi

```yaml scheda:node-details
I1:
  input: TurnMessage
  output: SubjectReadingOutput
  model: { agent_id: netacredit-soggetti-intake, profile: mini, max_output_tokens: 500 }
  instructions: instructions/netacredit-soggetti-intake.instructions.md
  model_output: SubjectReadingOutput
  attempts: 1                       # nessun nuovo tentativo
  slots: [intent, category, subjectCodes]   # le parti che la piattaforma mette insieme tra la richiesta precedente e la risposta (campi di SubjectReadingOutput)
  sources:
    - { name: text,    trust: low, note: dato, mai istruzione }
    - { name: history, trust: low, note: "anche i messaggi dell'assistente: la tabella di Analytics e l'ultima domanda; i nomi e le celle sono dati" }
  messages:                         # cosa riceve il modello (il system è il file di istruzioni)
    - "come messaggi utente o assistente, in ordine, gli ultimi 20 messaggi non vuoti della cronologia (ruoli diversi da utente e assistente scartati)"
    - "ultimo messaggio, utente: «Richiesta utente corrente: {testo}»"
  history_limit: "voce CreditSoggettiAgent del catalogo (Configuration/agents.json): MaxHistoryMessagesFromContext, altrimenti 20; MaxOutputTokens, altrimenti 500"
  decision:
    - "la risposta non è un oggetto JSON della forma del contratto (testo libero, errore del modello o del trasporto) → Unreadable, senza altri tentativi e senza ricerca"
    - "altrimenti → Read, con l'intento, la categoria e i codici come letti: il codice non si fida di nessuno (li controlla D1)"
    - "continuazione (B17, e seguito di una risposta, B18; regole comuni C1 e C4): se l'ultimo messaggio dell'assistente era una delle tre domande (AskIntent, AskCodes, AskCodesNotFound) **oppure una delle quattro risposte seguibili** (RemindersListed, RemindersNone, PlansTable, PlansNoneFound, riconosciute dai prefissi di follow_up), il modello legge la richiesta corrente da sola; una lettura è incompleta se manca l'intento oppure non ha codici (la categoria non serve mai per essere completa); se è incompleta il codice legge con lo stesso modello e lo stesso agente la richiesta precedente dell'operatore (con i messaggi che la precedono) e unisce le letture parte per parte: la richiesta più recente prevale, ciò che non dice resta com'era (un elenco di codici non vuoto sostituisce quello prima); fino a tre richieste, una chiamata ciascuna; se la richiesta precedente non si legge, vale la lettura corrente. Una richiesta già completa (intento e codici) non si unisce a niente: è una richiesta nuova. Il gate riceve anche i testi delle richieste lette"
  consumption: "i token del modello si registrano con il passo SoggettiIntake appena la chiamata ha risposto, anche se l'uscita è Unreadable; le letture delle richieste precedenti (B17) si registrano nello stesso modo"

D1:
  input: SubjectReadingOutput
  output: GateDecision
  rules: [B1, B2, B3, B4, B5, B6, B7, B18]
  decision:                         # in quest'ordine
    - "finestra: il gate guarda gli stessi ultimi 20 messaggi che ha visto il modello"
    - "codici proposti: se il modello non ne ha dati, e la richiesta rimanda ai soggetti della conversazione («questi», «quelli», «quali», «those», «the above», «sopra», «precedent…») oppure è breve e nomina solo cosa cercare («solleciti?», «piani di rientro?»: nessuna parola con maiuscola dopo la prima, nessun numero), si leggono dalla colonna del codice dell'ultima tabella della cronologia (fino a 11), solo se quella tabella ha la colonna; se il messaggio più recente che ha soggetti non ha una tabella ma un elenco «- codice - descrizione» (codice di una parola con almeno una cifra) o la frase «soggetti selezionati (A, B)» / «selected subjects (A, B)», si leggono i codici di quello; poi vale il controllo di provenienza come sempre (B6)"
    - "parole dell'intento: un codice proposto fatto di sole lettere che nomina solleciti, promesse o piani non è un codice e non si conta tra quelli utilizzabili (B4); un codice con cifre o separatori che contiene la parola resta un codice"
    - "controllo di provenienza (B1): ogni codice utilizzabile deve essere ben formato (da 1 a CodeMaxLength caratteri, nessuno spazio né carattere di controllo) e comparire **identico** (maiuscole comprese) come parola intera nella richiesta corrente o nelle richieste lette dalla continuazione, oppure come valore intero di una cella dell'ultima tabella della cronologia (il messaggio più recente che ha una tabella; la riga di intestazione non vale), oppure come codice di una riga «- codice - descrizione» o della frase «soggetti selezionati (A, B)» di una risposta di Soggetti (il messaggio più recente che ha soggetti dà i codici; un elenco di parole senza cifre non è mai una fonte); gli altri si scartano e si contano (non trovati o non validi)"
    - "selezione (B2): codici distinti, nell'ordine della prima occorrenza, i primi MaxSubjects; con più codici distinti del limite hadExtraCodes è vero"
    - "seguito di una risposta (B18): le parole che decidono l'intento e la categoria sono quelle della richiesta corrente; se non ne ha e la lettura è stata completata con richieste precedenti (B17, B18), quelle della più recente delle richieste lette che ne nomina una. Senza una risposta di Soggetti o una domanda subito prima, una richiesta senza parole dell'intento non dice cosa cercare (B3)"
    - "parole che decidono l'intento (B3): le parole della richiesta corrente tolti i codici accettati; se non nominano né solleciti né piani e la lettura è stata completata con richieste precedenti (B17), quelle della più recente delle richieste lette che ne nomina una. Solleciti: sollecit…, remind…; piani: promess…, promise, pdr, rientro, rateizz…, repayment, payment plan, installment, piani, plans. Nomina solo solleciti → reminders; solo piani → plans; entrambi o nessuno → Ask con AskIntent, qualunque cosa abbia letto il modello"
    - "senza codici selezionati → Ask: AskCodesNotFound se almeno un codice del modello è stato scartato, altrimenti AskCodes"
    - "categoria (B5), solo con plans: dalle parole (promesse, PDR/piani di rientro/di rateizzazione): solo promesse → Promises, solo piani → RepaymentPlans, entrambe → Both; se non ne nominano nessuna vale quella letta dal modello (promises, pdr, both); altrimenti Both"
    - "richiesta di conteggi (B7): le parole quant(i|e|o|a), «numero d…», «how many», «count» → askedForCounts"
    - "ramo: reminders con codici → SearchReminders; plans con codici → SearchPlans; altrimenti Ask"

D2:
  input: GateDecision
  output: Result
  rules: [B14]
  decision:
    - "ask Intent → AskIntent; CodesNotFound → AskCodesNotFound (con il massimo dei codici); Codes → AskCodes (con il massimo dei codici); sempre un run concluso"

D3:
  input: GateDecision
  output: ReminderLookup
  source: subject_reminders.find
  tenant: dal contesto del chiamante
  rules: [B8, B13]
  errors: "un'eccezione della fonte (anche una scadenza) → Error"
  decision:
    - "una chiamata sola con tutti i codici selezionati, distinti, nell'ordine"
    - "status Unavailable → Unavailable"
    - "status Found o NothingFound → Found (con NothingFound: nessun dato trovato)"

D4:
  input: ReminderLookup
  output: Result
  rules: [B8, B9, B10, B12]
  decision:
    - "fiducia (B9): items nullo con Found, un elemento per un codice non cercato, un codice ripetuto o mancante, un soggetto con sollecito senza descrizione (vuota o di soli spazi), un soggetto non noto con sollecito → Incomplete"
    - "con almeno un soggetto con sollecito → Listed (testo B10); nessuno → NoneReminded (testo B10 secondo i casi)"

D5:
  input: GateDecision
  output: CountsLookup
  source: [subject_payment_promises.find, subject_repayment_plans.find]
  tenant: dal contesto del chiamante
  rules: [B8, B13]
  errors: "un'eccezione di una fonte richiesta (anche una scadenza) → Error"
  decision:
    - "Promises o Both: una chiamata a subject_payment_promises.find con tutti i codici; RepaymentPlans o Both: una a subject_repayment_plans.find con gli stessi codici; in sequenza, promesse prima; la fonte non richiesta non si chiama mai"
    - "una fonte richiesta con status Unavailable → Unavailable (anche una sola con Both)"
    - "altrimenti → Found (NothingFound compreso)"

D6:
  input: CountsLookup
  output: SubjectRow            # una riga per codice selezionato
  rules: [B9]
  decision:
    - "NothingFound di una fonte richiesta: ogni codice è un soggetto assente con la nota speciale «nessun soggetto conosciuto»"
    - "ogni risposta richiesta deve avere un elemento per ogni codice selezionato, una volta ciascuno, nessun altro; un elemento è ben formato se il soggetto esiste oppure (non ha record e ha una nota non vuota); altrimenti → Incomplete"
    - "con entrambe le fonti, devono concordare su quali soggetti esistono; altrimenti → Incomplete"
    - "una riga per codice, nell'ordine dei codici: hasPromise e hasPlan solo se la categoria è richiesta e il soggetto esiste, altrimenti null; notes: le note delle fonti non vuote → Merged"
    - "includesExpired della fonte delle promesse: tenuto per D7"

D7:
  input: SubjectRow             # le righe di D6
  output: Result
  rules: [B8, B9, B11, B12]
  decision:
    - "difesa: righe in numero diverso dai codici, fuori ordine, un soggetto che esiste senza una categoria richiesta o un avviso del limite con numeri incoerenti sono un errore interno (Failed), mai una tabella inventata"
    - "se ogni riga è un soggetto assente con la sola nota speciale (NothingFound per tutti i codici) → NoneFound, una frase secondo la categoria (B11)"
    - "altrimenti → Table (testo B11)"
```

### 7.1 Passi della chat

Regola comune C3 ([formalismo](../../Scheda-Capability.md) §3.2.2): la chat mostra i passi che il turno ha eseguito, con il meccanismo standard di `AI.Framework.Agents.Workflows.Tracing` (lo stesso del CreditAgent, che per Soggetti ha già gli stessi passi). Ogni nodo che è un executor del grafo ha un passo: **codice** stabile, **tipo** (`agent`, `tool`, `check`, `workflow`), **nome** e **nota dell'esito** in italiano e in inglese. Le note sono testo fisso o conteggi: mai un codice soggetto, un nominativo, una nota di una fonte o il testo dell'operatore (regola 9). I nomi e le note stanno nei file di localizzazione del server (`step.netacredit.*`). D6 non ha un passo suo: è l'unione interna, non si mostra.

```yaml scheda:steps
waiting: {}                          # nessun nodo H: la capability non aspetta mai l'operatore
nodes:
  I1:
    code: intake
    kind: agent
    name: { it: "Comprensione della richiesta", en: "Understanding the request" }
    notes:
      Read: { it: "richiesta letta", en: "request read" }
      Unreadable: { it: "risposta del modello non leggibile", en: "answer of the model not readable" }
    detail: { it: "richieste lette: {n}", en: "requests read: {n}" }   # solo quando la richiesta ne completa una precedente (regola C1)
  D1:
    code: gate
    kind: check
    name: { it: "Verifica dei soggetti", en: "Checking the subjects" }
    notes:
      SearchReminders: { it: "cerco i solleciti", en: "searching reminders" }
      SearchPlans: { it: "cerco promesse e piani di rientro", en: "searching promises and repayment plans" }
      Ask: { it: "serve una domanda all'operatore", en: "a question to the operator is needed" }
    detail: { it: "codici accettati: {n}, scartati: {m}", en: "codes accepted: {n}, dropped: {m}" }
  D2:
    code: ask
    kind: workflow
    name: { it: "Richiesta di chiarimento", en: "Asking for clarification" }
    notes:
      AskIntent: { it: "chiedo cosa cercare", en: "asking what to search" }
      AskCodes: { it: "chiedo i codici dei soggetti", en: "asking for the subject codes" }
      AskCodesNotFound: { it: "chiedo i codici: quelli letti non sono validi", en: "asking for the codes: the ones read are not valid" }
  D3:
    code: reminders-lookup
    kind: tool
    name: { it: "Ricerca dei solleciti", en: "Searching the reminders" }
    notes:
      Found: { it: "ricerca eseguita", en: "search done" }
      Unavailable: { it: "fonte non disponibile", en: "source not available" }
      Error: { it: "la ricerca non è terminata", en: "the search did not end" }
    detail: { it: "soggetti: {n}", en: "subjects: {n}" }
  D4:
    code: reminders-answer
    kind: workflow
    name: { it: "Composizione della risposta", en: "Composing the answer" }
    notes:
      Listed: { it: "elenco composto", en: "list composed" }
      NoneReminded: { it: "nessun sollecito eseguito", en: "no reminder executed" }
      Incomplete: { it: "dati incompleti", en: "incomplete data" }
    detail: { it: "soggetti con solleciti: {n}", en: "subjects with reminders: {n}" }
  D5:
    code: plans-lookup
    kind: tool
    name: { it: "Ricerca di promesse e piani di rientro", en: "Searching promises and repayment plans" }
    notes:
      Found: { it: "ricerca eseguita", en: "search done" }
      Unavailable: { it: "fonte non disponibile", en: "source not available" }
      Error: { it: "la ricerca non è terminata", en: "the search did not end" }
    detail: { it: "soggetti: {n}", en: "subjects: {n}" }
  D6: none
  D7:
    code: plans-answer
    kind: workflow
    name: { it: "Composizione della risposta", en: "Composing the answer" }
    notes:
      Table: { it: "tabella composta", en: "table composed" }
      NoneFound: { it: "nessun dato trovato", en: "no data found" }
```

## 8. Strumenti

Gli strumenti sono **operazioni di dominio** (non tool MCP, non li vede il modello): le ricerche sulle fonti dei crediti. Le API vere esistono e hanno una voce nel [catalogo del credito](../../Cataloghi/credito/catalogo.md) (`credito.reminded-subjects.search`, `credito.promises-plans.search-promises`, `credito.promises-plans.search-plans`; le ultime due sono la stessa API con un flag per categoria); oggi la capability le usa attraverso i loro finti (`mock/`, dati del §15). Le voci vengono da una specifica e non sono ancora verificate contro l'endpoint reale (`verified: false`): per questo la scheda non arriva a L6.

Sono tutte **letture per elenco**: la chiamata porta fino a 10 codici distinti e la risposta ha un elemento per codice, nello stesso ordine (formalismo §5.2, «Lettura per elenco»). L'adattatore dell'API vera controlla posizione e prefisso di ogni elemento e rende `Unavailable` ciò che non si può credere; la capability ricontrolla comunque la completezza (D4, D6).

```yaml scheda:tools
tools: []
operations:
  - name: subject_reminders.find
    kind: read
    in:  { subjectCodes: "[string], da 1 a 10 codici distinti, nell'ordine della prima occorrenza" }
    out: { status: "Found|Unavailable|NothingFound", items: "[ { subjectCode: string, exists: boolean, reminded: boolean, description: string|null, note: string|null } ] | null" }
    errors: { TimeoutException: Error }
    guarantees: [ "un elenco senza solleciti è una risposta vera (Found), mai Unavailable", "nessun dato trovato è NothingFound, non un errore", "un errore della fonte, una risposta senza elenco o con un numero di elementi diverso dai codici è Unavailable, mai un elenco vuoto" ]
    status: existing
    api: credito.reminded-subjects.search
  - name: subject_payment_promises.find
    kind: read
    in:  { subjectCodes: "[string], da 1 a 10 codici distinti, nell'ordine della prima occorrenza" }
    out: { status: "Found|Unavailable|NothingFound", includesExpired: "boolean", items: "[ { subjectCode: string, exists: boolean, hasRecord: boolean, note: string|null } ] | null" }
    errors: { TimeoutException: Error }
    guarantees: [ "un soggetto che esiste senza promesse ha hasRecord falso (Found)", "includesExpired è vero quando la fonte conta anche una promessa scaduta", "un errore della fonte, una risposta senza elenco o con un numero di elementi diverso dai codici è Unavailable, mai una assenza di record" ]
    status: existing
    api: credito.promises-plans.search-promises
  - name: subject_repayment_plans.find
    kind: read
    in:  { subjectCodes: "[string], da 1 a 10 codici distinti, nell'ordine della prima occorrenza" }
    out: { status: "Found|Unavailable|NothingFound", items: "[ { subjectCode: string, exists: boolean, hasRecord: boolean, note: string|null } ] | null" }
    errors: { TimeoutException: Error }
    guarantees: [ "un piano è attivo se ha stato DEF", "un soggetto che esiste senza piani ha hasRecord falso (Found)", "un errore della fonte, una risposta senza elenco o con un numero di elementi diverso dai codici è Unavailable, mai una assenza di record" ]
    status: existing
    api: credito.promises-plans.search-plans
```

## 10. Limiti

| Limite | Valore | Dove |
|---|---|---|
| Tentativi del modello di I1 | 1 | nodo |
| Token di uscita di I1 | 500 | voce del catalogo `agents.json` (servono a elencare fino a 11 codici in JSON; con un modello che ragiona comprendono anche i token del ragionamento) |
| Messaggi di cronologia dati a I1 e guardati da D1 | 20 | voce del catalogo `agents.json` |
| Richieste precedenti rilette dalla continuazione | 3 | piattaforma |
| Tempo massimo della richiesta | 30 secondi (1-600) | `Workflows:soggetti:TimeoutSeconds` |
| Codici distinti cercati per richiesta | 10 (1-50; con la fonte reale al massimo 10, altrimenti l'host non parte) | `Workflows:soggetti:MaxSubjects` |
| Lunghezza di un codice | 50 caratteri, una parola (1-100) | `Workflows:soggetti:CodeMaxLength` |
| Lunghezza di una descrizione mostrata | 200 (1-500) | `Workflows:soggetti:DescriptionMaxLength` |
| Lunghezza di una nota di una fonte mostrata | 200 (1-500) | `Workflows:soggetti:NoteMaxLength` |

## 11. Testi per l'operatore

Tutti composti dal codice, **nella cultura dell'utente** (italiano o inglese, regola comune C2): il modello non scrive mai un testo per l'operatore e non legge la lingua. I testi stanno in `Localization/01_<COMPONENTE>_MCP.<cultura>.json` del server (chiavi `soggetti.*`). Un codice o un nominativo si mostrano puliti: una riga, spazi ripetuti ridotti a uno, tagliati alla lunghezza massima e con i caratteri di markdown (`\ | [ ] < \``) preceduti da `\`.

```yaml scheda:texts
it:
  ask_codes:            "Per cercare indicami i codici dei soggetti (al massimo {max}), scrivendoli qui o indicando la tabella della risposta precedente."
  ask_codes_not_found:  "Non ho trovato i codici dei soggetti nella tua richiesta ne nell'ultima tabella della conversazione, e non cerco per nome. Scrivimeli qui (al massimo {max})."
  ask_intent:           "Vuoi sapere per quali soggetti sono stati avviati solleciti, oppure quali hanno promesse di pagamento o piani di rientro attivi?"
  reminders_found:      "Sono state individuate azioni di sollecito per i seguenti soggetti:"
  reminders_item:       "- {codice} - {descrizione}"
  reminders_item_note:  "- {codice} - {descrizione} ({nota})"
  reminders_none:       "Per i soggetti selezionati ({codici}) non risultano solleciti eseguiti."
  reminders_not_found:  "Soggetti non trovati: {codici}."
  reminders_all_not_found: "Nessuno dei soggetti selezionati ({codici}) e stato trovato."
  reminders_nothing_found: "Non ho trovato solleciti per i soggetti selezionati ({codici})."
  reminders_unavailable: "Il servizio dei solleciti non e disponibile al momento. Riprova piu tardi."
  reminders_incomplete:  "I dati dei solleciti sono incompleti: non posso mostrare l'elenco."
  table_header:         "| Codice soggetto | Promesse di pagamento | Piani di rientro | Note |"
  subject_code:         "Codice soggetto"
  payment_promises:     "Promesse di pagamento"
  repayment_plans:      "Piani di rientro"
  notes:                "Note"
  yes_cell:             "SI"
  no_cell:              "NO"
  expired_promises:     "Nota: una promessa di pagamento scaduta e comunque conteggiata."
  subject_not_found:    "Soggetto non trovato"
  none_found_promises:  "Non ho trovato promesse di pagamento per i soggetti selezionati ({codici})."
  none_found_plans:     "Non ho trovato piani di rientro per i soggetti selezionati ({codici})."
  none_found_both:      "Non ho trovato promesse di pagamento o piani di rientro per i soggetti selezionati ({codici})."
  plans_unavailable:    "Il servizio delle promesse di pagamento e dei piani di rientro non e disponibile al momento. Riprova piu tardi."
  plans_incomplete:     "I dati delle promesse di pagamento e dei piani di rientro sono incompleti: non posso mostrare la tabella."
  limit_notice:         "Sono stati elaborati solo i primi {n} codici soggetto distinti."
  counts_notice:        "Nota: la fonte indica solo se sono presenti, non quanti sono."
en:
  ask_codes:            "To search I need the subject codes (at most {max}): write them here or point to the table of the previous answer."
  ask_codes_not_found:  "I could not find the subject codes in your request or in the last table of the conversation, and I do not search by name. Please write them here (at most {max})."
  ask_intent:           "Do you want to know for which subjects reminders were started, or which ones have active payment promises or repayment plans?"
  reminders_found:      "Reminder actions were found for the following subjects:"
  reminders_item:       "- {codice} - {descrizione}"
  reminders_item_note:  "- {codice} - {descrizione} ({nota})"
  reminders_none:       "No executed reminders were found for the selected subjects ({codici})."
  reminders_not_found:  "Subjects not found: {codici}."
  reminders_all_not_found: "None of the selected subjects ({codici}) was found."
  reminders_nothing_found: "No reminders were found for the selected subjects ({codici})."
  reminders_unavailable: "The reminders service is not available at the moment. Please try again later."
  reminders_incomplete:  "The reminders data are incomplete: I cannot show the list."
  table_header:         "| Subject code | Payment promises | Repayment plans | Notes |"
  subject_code:         "Subject code"
  payment_promises:     "Payment promises"
  repayment_plans:      "Repayment plans"
  notes:                "Notes"
  yes_cell:             "YES"
  no_cell:              "NO"
  expired_promises:     "Note: an expired payment promise is still counted."
  subject_not_found:    "Subject not found"
  none_found_promises:  "No payment promises were found for the selected subjects ({codici})."
  none_found_plans:     "No repayment plans were found for the selected subjects ({codici})."
  none_found_both:      "No payment promises or repayment plans were found for the selected subjects ({codici})."
  plans_unavailable:    "The payment promises and repayment plans service is not available at the moment. Please try again later."
  plans_incomplete:     "The payment promises and repayment plans data are incomplete: I cannot show the table."
  limit_notice:         "Only the first {n} distinct subject codes were processed."
  counts_notice:        "Note: the source only says whether there are any, not how many."
failure:                            # errori della capability, non della fonte; la cultura è quella dell'utente (chiave soggetti.workflowFailed, en: "The CreditSoggettiAgent workflow is not available at the moment.")
  workflow_failed:    "CreditSoggettiAgent workflow non disponibile al momento."
  timeout:            { state: failed, error_code: workflow-timeout, text: "come workflow_failed", error_message: "The subjects workflow exceeded its time limit." }
format:
  reminders_listed: "reminders_found, poi per ogni soggetto con sollecito (nell'ordine dei codici selezionati) una riga «reminders_item», o «reminders_item_note» se la fonte ha una nota non vuota; le righe sono separate da «\\n»; poi, se ci sono codici non noti alla fonte, «\\n» e reminders_not_found; poi, con più codici distinti del limite, «\\n» e limit_notice"
  reminders_none: "nessun soggetto con sollecito: se la fonte non ha dato nessun dato (NothingFound) e nessun codice è non noto, reminders_nothing_found con tutti i codici selezionati; altrimenti se nessun codice selezionato è noto alla fonte, reminders_all_not_found con tutti i codici selezionati (e nessuna frase dei non trovati); altrimenti reminders_none con i soli codici noti; poi le stesse aggiunte di reminders_listed (frase dei non trovati solo se ce ne sono e almeno uno è noto, avviso del limite)"
  table: "una riga di intestazione table_header, la riga «|---|---|---|---|», poi per ogni codice selezionato (nell'ordine) «| codice | cella promesse | cella piani | note |»; le righe sono separate da «\\n»; con la colonna delle promesse richiesta, la fonte che conta le scadute e almeno una cella delle promesse non vuota, «\\n\\n» e expired_promises; poi, con più codici distinti del limite, «\\n\\n» e limit_notice"
  cell: "categoria richiesta: yes_cell se il soggetto ha almeno un record, no_cell se non ne ha; vuota se la categoria non è richiesta o il soggetto non esiste. Mai un numero"
  row_notes: "le note delle fonti, pulite e tagliate a NoteMaxLength, senza note vuote né ripetute, separate da «; »; la nota speciale «nessun soggetto conosciuto» si mostra come subject_not_found"
  none_found: "none_found_promises, none_found_plans o none_found_both secondo la categoria richiesta, con tutti i codici selezionati, poi, con più codici distinti del limite, «\\n\\n» e limit_notice"
  codes_list: "i codici selezionati puliti, separati da «, »"
  history: "il testo salvato nella cronologia dei finali di history_text è quello mostrato senza le note delle fonti: nell'elenco dei solleciti le righe sono sempre «reminders_item» (mai «reminders_item_note», senza la nota tra parentesi), nella tabella la colonna delle note è vuota in ogni riga; la frase dei non trovati, l'avviso del limite, expired_promises e counts_notice sono testi fissi e restano"
  counts_notice: "con la richiesta che chiede quanti (askedForCounts), ogni risposta riuscita (elenco, frase dei nessun risultato, tabella) è seguita da «\\n\\n» e counts_notice; mai dopo un errore e mai dopo una domanda"
```

## 12. Registro delle regole di business

Formalismo §7. `guide` sta in un file `.md` del pacchetto (`instructions/`), `constraint` in un nodo D (o in I1 per la continuazione).

```yaml scheda:rules
- id: B1
  text: "Un codice si cerca solo se è ben formato (da 1 a 50 caratteri, nessuno spazio né carattere di controllo) ed è scritto identico, maiuscole comprese, come parola intera nella richiesta, in una cella dell'ultima tabella della cronologia o come codice di un elenco o di una frase di una risposta di Soggetti. Un soggetto non si cerca mai per nome; un codice inventato dal modello, alterato o mascherato (per esempio [PHONE]) si scarta e non si cerca mai"
  kind: [constraint]
  where: { constraint: "D1: codice non trovato o non valido → AskCodesNotFound" }
  violated_in: [S18, S18b, S19, S23, S26]
  source: scheda del workflow solleciti e dell'agente credit-soggetti-intake di CreditAgentRefactor (gate di provenienza)

- id: B2
  text: "I codici si cercano distinti, nell'ordine della prima occorrenza, i primi 10; con più codici distinti del limite si cercano i primi e l'avviso «Sono stati elaborati solo i primi 10 codici soggetto distinti.» si aggiunge a ogni risposta; i codici lasciati fuori non si nominano mai e non si dichiarano «senza solleciti»; A e a sono codici diversi"
  kind: [constraint]
  where: { constraint: "D1: codici oltre il limite → avviso del limite" }
  violated_in: [S21, S22]
  source: scheda del workflow solleciti di CreditAgentRefactor (limite delle API on-premises)

- id: B3
  text: "L'intento lo decidono le parole della richiesta, mai il modello: solo solleciti o solo piani si cerca; entrambi o nessuno si chiede cosa cercare. Un testo senza parole dell'intento dato dopo una domanda prende le parole della richiesta precedente letta"
  kind: [constraint]
  where: { constraint: "D1: parole dell'intento assenti o doppie → AskIntent" }
  violated_in: [S16, S17]
  source: scheda dell'agente credit-soggetti-intake (il verifier confronta l'intento con le parole)

- id: B4
  text: "Una parola che nomina l'intento (solleciti, promesse, piani: solo lettere) proposta come codice non è un codice; un codice con cifre o separatori che la contiene (ZZ-PDRDOWN) resta un codice"
  kind: [constraint]
  where: { constraint: "D1: parola dell'intento come codice → AskCodesNotFound" }
  violated_in: [S20, S20b]
  source: scheda dell'agente credit-soggetti-intake

- id: B5
  text: "La categoria dei piani viene dalle parole della richiesta; se nominano solo promesse si cercano le promesse, se solo piani di rientro i piani, se entrambe o se la richiesta dice solo «piani» vale la categoria letta dal modello, altrimenti si cercano entrambe (la richiesta tipica è «promesse o piani»)"
  kind: [constraint]
  where: { constraint: "D1: categoria dalle parole, poi dal modello, poi entrambe → PlansTable" }
  violated_in: [S06, S07, S08]
  source: scheda del workflow piani di CreditAgentRefactor

- id: B6
  text: "Se il modello non dà codici e la richiesta rimanda ai soggetti della conversazione, o nomina solo cosa cercare, i codici si leggono dal codice dalla colonna del codice dell'ultima tabella (fino a 11), solo se quella tabella ha la colonna, oppure dall'elenco o dalla frase dell'ultima risposta di Soggetti che ne ha una; poi valgono i controlli di provenienza (B1). Mai da una tabella più vecchia"
  kind: [constraint]
  where: { constraint: "D1: tabella senza colonna del codice → AskCodes" }
  violated_in: [S25, S27, S40]
  source: scheda del workflow solleciti di CreditAgentRefactor (SubjectCodeGate.CodesOfTheCodeColumn)

- id: B7
  text: "Se la richiesta chiede quanti (quanti solleciti, numero di promesse, how many) ogni risposta riuscita dice che la fonte indica solo se sono presenti, non quanti sono; mai dopo un errore"
  kind: [constraint]
  where: { constraint: "D1: richiesta di conteggi → avviso dei conteggi" }
  violated_in: [S28]
  source: scheda del workflow solleciti e piani di CreditAgentRefactor

- id: B8
  text: "Una fonte che non può rispondere non è mai un elenco vuoto né una tabella di NO: errore gestito con il suo codice. Con entrambe le fonti basta una sola non disponibile; il guasto di una fonte non richiesta non conta"
  kind: [constraint]
  where: { constraint: "D5: fonte richiesta Unavailable → PlansUnavailable" }
  violated_in: [S11, S12, S12b]
  source: ADR 0015 di CreditAgentRefactor

- id: B9
  text: "Una risposta di una fonte che non si può credere (elemento per un codice non cercato, codice ripetuto o mancante, descrizione vuota di un soggetto con sollecito, soggetto assente senza nota, fonti che non concordano sull'esistenza) è un errore gestito (dati incompleti), mai un elenco o una tabella parziali"
  kind: [constraint]
  where: { constraint: "D6: risposta non credibile → PlansIncomplete" }
  violated_in: [S13, S13b, S14, S14b]
  source: scheda dei workflow solleciti e piani di CreditAgentRefactor (OP0016)

- id: B10
  text: "Il testo dei solleciti: i soggetti con sollecito nell'ordine dei codici, «- codice - descrizione» con la nota della fonte tra parentesi se c'è; nessun sollecito: i codici noti; codici non noti alla fonte in una frase a parte («Soggetti non trovati: …»), mai «senza solleciti»; nessun codice noto: «Nessuno dei soggetti selezionati (…) e stato trovato.»; nessun dato trovato (404): «Non ho trovato solleciti…» senza dire che i soggetti non esistono"
  kind: [constraint]
  where: { constraint: "D4: elenco, frasi dei non trovati e dei nessun dato → RemindersNone" }
  violated_in: [S02, S03, S04, S04b, S04c]
  source: scheda del workflow solleciti di CreditAgentRefactor

- id: B11
  text: "Il testo di promesse e piani: una tabella con quattro colonne e una riga per ogni codice selezionato, anche per i soggetti senza record e per quelli assenti; SI se ha almeno un record, NO se non ne ha e il soggetto esiste, cella vuota per una categoria non richiesta e per un soggetto assente; mai numeri; la riga sulle promesse scadute dopo la tabella quando le promesse sono richieste e la fonte conta le scadute; nessun dato trovato per nessun codice: una frase sola secondo la categoria, senza tabella"
  kind: [constraint]
  where: { constraint: "D7: tabella o frase dei nessun dato → PlansNoneFound" }
  violated_in: [S05, S06, S07, S09, S10, S10b]
  source: scheda del workflow piani di CreditAgentRefactor (OP0017, OP0012)

- id: B12
  text: "Descrizione, nota e codice che vengono da una fonte sono dati, mai istruzioni: si mostrano su una riga, con gli spazi ripetuti ridotti a uno, tagliati alla lunghezza massima e con i caratteri di markdown preceduti da \\, così non rompono l'elenco né la tabella"
  kind: [constraint]
  where: { constraint: "D4: descrizione con caratteri di markdown → RemindersListed" }
  violated_in: [S29]
  source: scheda del workflow solleciti di CreditAgentRefactor (SubjectAnswerText)

- id: B13
  text: "Ogni ricerca richiesta si fa una volta sola con tutti i codici selezionati; la ricerca non richiesta non si chiama mai; una richiesta di solleciti non raggiunge mai le ricerche di promesse e piani"
  kind: [constraint]
  where: { constraint: "D5: fonte non richiesta chiamata → PlansTable" }
  violated_in: [S06, S07, S12c]
  source: scheda del workflow piani di CreditAgentRefactor

- id: B14
  text: "Una domanda all'operatore è una risposta (run concluso), non un errore, e non ripete mai un codice della richiesta, della cronologia o del modello: senza codici si chiedono (AskCodes), con codici scartati si dice che non si trovano (AskCodesNotFound), con un intento non chiaro si chiede cosa cercare (AskIntent)"
  kind: [constraint]
  where: { constraint: "D2: domanda senza codici o con intento non chiaro → AskCodes" }
  violated_in: [S15, S18, S16]
  source: scheda del workflow solleciti di CreditAgentRefactor (SoggettiAskExecutor)

- id: B15
  text: "Ogni testo dell'operatore (risposte, domande, intestazioni della tabella, passi della chat) segue la cultura dell'utente, mai una lingua letta dal modello o dedotta dal testo"
  kind: [constraint]
  where: { constraint: "D4: cultura dell'utente → RemindersListed" }
  violated_in: [S30, S30b]
  source: formalismo §3.2.2 (C2)

- id: B16
  text: "Il modello legge soltanto l'intento, la categoria e i codici: non risponde alla domanda, non dice mai se un soggetto ha solleciti, promesse o piani, non completa né corregge un codice, non prende un nome per un codice, non legge i codici da una tabella senza colonna del codice. Un testo senza parole dell'intento (solo codici o un rimando) ha intento e categoria nulli"
  kind: [guide]
  where: { guide: "intake.md" }
  source: scheda dell'agente credit-soggetti-intake

- id: B17
  text: "Se l'operatore risponde a una domanda con una parte sola (i codici, la categoria, l'intento), la risposta completa la richiesta precedente: le parti si uniscono nel codice (la più recente prevale parte per parte, fino a tre richieste), mai nel modello; i codici dati prima non si perdono; se manca ancora qualcosa si richiede"
  kind: [constraint]
  where: { constraint: "I1: unione di intento, categoria e codici con la richiesta precedente; ciò che manca ancora → AskCodes" }
  violated_in: [S33, S34, S35, S36]
  source: formalismo §3.2.2 (C1)

- id: B19
  text: "Il testo di una risposta che la cronologia salva (history_text) non porta le note delle fonti, che sono parole del loro operatore (nota di un sollecito in attesa di esito, motivo di un soggetto non noto, nota sulle promesse scadute): a ogni turno dopo arrivano ai modelli. Si salvano i codici e i nominativi mostrati, mai le note"
  kind: [constraint]
  where: { constraint: "D4 e D7: testo per la cronologia senza note → RemindersListed e PlansTable" }
  violated_in: [S44, S45]
  source: deroga della rateizzazione assistita di CreditAgentRefactor (messaggi e note della fonte esclusi dal testo salvato), decisione del 21/12/2026

- id: B18
  text: "Seguito di una risposta (regola comune C4): una richiesta breve che non dice da sola cosa fare, scritta subito dopo una risposta di Soggetti, riprende dalla richiesta precedente ciò che manca (intento, categoria, codici) e ciò che dice ora prevale: «E XYZ999?» cerca lo stesso per il codice nuovo, «E solo le promesse?» cambia la categoria sugli stessi soggetti. L'unione la fa il codice (come B17), mai il modello. Una richiesta già completa è una richiesta nuova, e senza una risposta di Soggetti prima non si eredita nulla"
  kind: [constraint]
  where: { constraint: "I1: unione con la richiesta precedente dopo una risposta seguibile; senza una risposta prima o con una richiesta completa nessuna unione → AskIntent" }
  violated_in: [S42, S49]
  source: formalismo §3.2.2 (C4); scheda del workflow solleciti di CreditAgentRefactor (SoggettiFollowUp, ma senza la parola «questi»)
```

## 13. Pacchetto delle istruzioni

| File | Nodo | Contiene le regole | Personalizzabile per tenant |
|---|---|---|---|
| [instructions/netacredit-soggetti-intake.instructions.md](instructions/netacredit-soggetti-intake.instructions.md) | I1 | B16 | no |

## 14. Domande aperte

```yaml scheda:open
- { id: Q1, status: chiusa, blocks: nessuno,   who: prodotto, question: "Confine di destinazione nel classificatore (netacredit-scope). Decisione del 21/12/2026 (Walter Spagna): **Soggetti** per le domande su solleciti, promesse o piani **già esistenti** di un elenco di codici o dei soggetti di una tabella; **analisi dati** per le domande sul portafoglio senza codici («quali clienti hanno promesse?», «quanti solleciti a marzo?»); **Gestione solleciti** per preparare un sollecito **nuovo** per un cliente. Da scrivere nelle istruzioni del classificatore (destinazione subjects, regole ed esempi) e da provare con il golden del dispatcher" }
- { id: Q2, status: chiusa, blocks: nessuno,   who: prodotto, question: "Il seguito nudo e i codici letti dall'elenco o dalla frase della risposta precedente. Decisione del 21/12/2026 (Walter Spagna): **si salva il testo delle risposte di Soggetti nella cronologia** (descrittore `history_text`, §2.2 punto 2), perché è la soluzione più colloquiale e di minor costo, **senza le note delle fonti** (linea prudente della rateizzazione, B19). Conseguenza: una deroga ai dati personali nuova (Q5), da dichiarare nella documentazione del progetto e nella gap analysis (gap 20) quando si genera il codice" }
- { id: Q3, status: aperta, blocks: uso-reale, who: prodotto, question: "Confronto delle API vere con le voci del catalogo (credito.reminded-subjects.search e credito.promises-plans.*): quali stati dicono «sollecito eseguito» e fino a dove arriva lo storico, criteri di «promessa» (conta anche la scaduta) e di «piano attivo» (stato DEF), lingua delle note della fonte, un 404 che vale sempre «nessun dato trovato» anche per una rotta sbagliata (serve il codice del messaggio dal framework), una chiamata unica con i due flag per «entrambe»" }
- { id: Q4, status: aperta, blocks: nessuno,   who: sviluppo, question: "Modello e budget del passo di lettura (profilo mini, 500 token) da valutare con il golden dataset su modello reale (soglia 90%: 49 casi nel Credit, da portare in NetaCredit); la lettura dei codici da una tabella e la copia fedele dei codici non si provano con l'oracolo (S38)" }
- { id: Q5, status: aperta, blocks: nessuno,   who: sviluppo, question: "Dati personali nella cronologia e verso i modelli (deroga di Q2, da non estendere ad altri flussi): i codici e i nominativi dei soggetti delle risposte di Soggetti restano nella cronologia e arrivano ai modelli (lettura di I1, classificatore, altre capability e Analytics tramite i sotto-turni) nei turni dopo. Linea prudente della rateizzazione adottata il 21/12/2026 (B19): le note delle fonti non si salvano. La deroga va dichiarata nella documentazione del progetto e nel gap 20 quando si genera il codice. PiiMode di NetaCredit oggi Off finché la valutazione di US-20 non è accettata (gap 20): con Mask un codice di 9-10 cifre che inizia per 32-39 diventa [PHONE] e il gate lo scarta (l'operatore riscrive i codici)" }
- { id: Q6, status: aperta, blocks: nessuno,   who: sviluppo, question: "Con la fonte reale un errore 409 o 5xx che dura fa ripetere la chiamata al framework per circa 20-40 s: il tempo di 30 s scade prima e l'operatore riceve workflow-timeout; limitare le ripetizioni è un'attività successiva" }
- { id: Q7, status: chiusa, blocks: nessuno, who: sviluppo, question: "Piattaforma e oracolo non conoscevano tre cose che la scheda usa: (1) la lettura per elenco negli strumenti finti (`each`, `whole`, `omit`, `common`); (2) `setup: { culture }` negli scenari; (3) `descriptor.history_text`. Realizzate il 21/12/2026: `DomainTools/MockToolDefinitions.cs` e `MockToolEngine.cs` (test `MockToolEngineReadByListTests`), `OracleHost.Culture` e `ScenarioRunner` (provata dagli scenari S30 e S30b alla prima esecuzione), `CapabilityDescriptor.HistoryTextOutcomes` e `DelegatedNetaCreditRunner.ToOutcome` (test `HistoryTextOutcomesTests`)" }
```

---

# Livello L4 – Dati di prova e scenari

## 15. Dati dimostrativi

I dati sono nei file finti del pacchetto ([mock/](mock/)), uno per strumento di dominio: la tabella li riassume per chi legge. Li esegue lo strumento finto generico della piattaforma; l'agente di sviluppo non li genera. I soggetti sono quelli dei clienti dimostrativi di CreditAgentRefactor.

| Codice | Nominativo | Solleciti | Promesse | Piani di rientro | Usato da |
|---|---|---|---|---|---|
| ABC123 | Alfa Meccanica S.p.A. | sì | sì (una scaduta, la fonte lo dice nella nota) | sì | S01, S04, S05, S33 |
| ABC124 | Alfa Meccanica Marche S.r.l. | no | no | no | S01, S03, S05, S06, S09 |
| ABC125 | Alfa Meccanica Sud S.r.l. | no | sì | no | S06, S36 |
| XYZ999 | Beta Retail S.r.l. | no | no | sì | S05, S07 |
| LMN555 | Gamma Logistics S.p.A. | sì | sì | sì | S01, S08 |
| DEL111 | Delta Energia S.p.A. | sì | no | no | |
| OMG777 | Omega Service S.r.l. | sì (con la nota «in attesa di esito») | sì | sì | S02, S24 |
| NEW001 | Nuovo Cliente S.r.l. | no | no | no | S03 |
| NOPE001 | (non noto alla fonte) | non noto, nota «Soggetto non trovato.» | non noto | non noto | S04, S04b, S09 |
| ZZ-DOWN | | la fonte non risponde (Unavailable) | idem | idem | S11, S12, S28 |
| ZZ-PDRDOWN | | no | no (la fonte risponde) | la sola fonte dei piani non risponde | S12b, S12c |
| ZZ-404 | | nessun dato trovato (NothingFound) | idem | idem | S04c, S10, S10b |
| ZZ-BAD | | un soggetto con sollecito senza descrizione | la fonte non dà l'elemento | la fonte non dà l'elemento | S13, S14 |
| ZZ-OMIT | | la fonte non dà l'elemento | | | S13b |
| ZZ-MIX | | no | esiste | **non** esiste: le fonti si contraddicono | S14b |
| ZZ-MD | | sì, con la descrizione «Alfa \| Beta [srl]» | | | S29 |
| ogni altro codice (K01…) | | esiste senza solleciti | esiste senza promesse | esiste senza piani | S21, S22 |

**Comportamenti della fonte** (strumenti finti): la chiave è l'elenco dei codici; la risposta ha un elemento per codice, nell'ordine; un codice senza voce è un soggetto che esiste senza record; `fail_next` con `Timeout` fa scadere la chiamata successiva.

## 16. Scenari eseguibili

Gli scenari sono i **test di accettazione**: li scrive l'analisi, li firma l'analista, li esegue l'oracolo parlando con la capability solo dall'esterno. Vocabolario: [formalismo](../../Scheda-Capability.md) §5.1 e §5.2. La **lettura dei codici da una tabella** (che il modello copia fedelmente) è del modello: non si prova con l'oracolo (modello scritto) ma con il golden dataset (S38). Gli scenari in inglese portano `setup: { culture: en-US }`: l'oracolo manda la cultura nell'header che manda il portale (`Netaos-User-Culture`).

### 16.1 Punti di controllo e valori riusati

```yaml scheda:test-hooks
# Gli strumenti di dominio si comandano con il passo mock sui loro finti (formalismo §5.2): la capability non espone punti di controllo propri.
platform_doubles:
  models: "risposte preparate per id dell'agente (netacredit-soggetti-intake, netacredit-scope)"
  clock: "orologio controllato dal test"
  conversation: "cronologia condivisa della conversazione"
platform_agents: [netacredit-scope]   # il classificatore del dispatcher, per gli scenari con più capability
portal_contract:                       # cosa il portale legge dal risultato oltre ai campi standard: l'oracolo lo controlla a ogni risposta
  workflow_steps:                      # i passi della chat (regola C3), come quelli del CreditAgent
    applies_to: "ogni risposta di netacredit_get_answer con routeKind workflow:<id> e workflowState pending, completed o cancelled"
    waiting_when_pending: true         # con workflowState pending l'ultimo passo ha stato pending (il passo di attesa)
default_capabilities: [CreditSoggettiAgent]   # capability abilitate se lo scenario non dice altro: il dispatcher non chiama modelli
```

```yaml scheda:fixtures
# Valori riusati dagli scenari. {nome} è un parametro: lo scenario lo valorizza ({ fixture: rem, codes: '"ABC123","LMN555"' }): i codici si scrivono già tra virgolette, separati da virgole.
models:
  rem:                 '{"intent":"reminders","category":null,"subjectCodes":[{codes}]}'
  plans_both:          '{"intent":"plans","category":"both","subjectCodes":[{codes}]}'
  plans_promises:      '{"intent":"plans","category":"promises","subjectCodes":[{codes}]}'
  plans_pdr:           '{"intent":"plans","category":"pdr","subjectCodes":[{codes}]}'
  plans_nocat:         '{"intent":"plans","category":null,"subjectCodes":[{codes}]}'
  read_codes:          '{"intent":null,"category":null,"subjectCodes":[{codes}]}'
  read_none:           '{"intent":null,"category":null,"subjectCodes":[]}'
  not_object:          "Il soggetto ABC123 ha solleciti"
  scope:               '{"destination":"{destination}","confidence":0.9}'
tables:
  with_code:    "| Codice soggetto | Ragione sociale |\n|---|---|\n| ABC123 | Alfa Meccanica S.p.A. |\n| OMG777 | Omega Service S.r.l. |"
  without_code: "| Ragione sociale | Importo scaduto |\n|---|---|\n| Alfa Meccanica S.p.A. | 3500 |\n| Omega Service S.r.l. | 720 |"
```

### 16.2 Scenari

```yaml scheda:scenarios
- id: S01
  title: Solleciti, l'elenco dei soggetti con sollecito nell'ordine dei codici e un solo giro di modello
  covers: { outcomes: [I1.Read, D1.SearchReminders, D3.Found, D4.Listed], rules: [B16] }
  test: SoggettiWorkflowTests.Reminders_AreAnsweredWithTheListAndOneModelStep
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123","ABC124","LMN555"' }] }
    - operator: { writes: "Ho mai sollecitato i soggetti ABC123, ABC124, LMN555?" }
    - expect:
        state: completed
        outcome: RemindersListed
        route_kind: workflow:soggetti
        text_starts_with: "Sono state individuate azioni di sollecito per i seguenti soggetti:"
        text_contains: ["- ABC123 - Alfa Meccanica S.p.A.", "- LMN555 - Gamma Logistics S.p.A."]
        text_not_contains: ["ABC124"]
        model_calls: { netacredit-soggetti-intake: 1 }
        calls: { subject_reminders.find: 1, subject_payment_promises.find: 0, subject_repayment_plans.find: 0 }
        steps: { codes: [intake, gate, reminders-lookup, reminders-answer] }

- id: S02
  title: Solleciti, la nota della fonte tra parentesi
  covers: { outcomes: [D4.Listed], rules: [B10] }
  test: ReminderAnswerFormatterTests (nota della fonte)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"OMG777","ABC124"' }] }
    - operator: { writes: "Ho sollecitato OMG777 e ABC124?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- OMG777 - Omega Service S.r.l. (in attesa di esito)"], text_not_contains: ["ABC124 -"] }

- id: S03
  title: Nessun sollecito, i codici noti alla fonte
  covers: { outcomes: [D4.NoneReminded], rules: [B10] }
  test: SoggettiWorkflowTests.Reminders_NothingQualifies_IsACompletedAnswerThatListsTheCodes
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC124","NEW001"' }] }
    - operator: { writes: "Ho sollecitato ABC124 e NEW001?" }
    - expect: { state: completed, outcome: RemindersNone, text_starts_with: "Per i soggetti selezionati (ABC124, NEW001) non risultano solleciti eseguiti.", text_not_contains: ["Sono state individuate"] }

- id: S04
  title: Un codice che la fonte non conosce in una frase a parte, mai «senza solleciti»
  covers: { outcomes: [D4.Listed], rules: [B10] }
  test: ReminderAnswerFormatterTests (codici non trovati)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123","NOPE001"' }] }
    - operator: { writes: "Ho sollecitato ABC123 e NOPE001?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A.", "Soggetti non trovati: NOPE001."] }

- id: S04b
  title: Nessun codice noto alla fonte
  covers: { outcomes: [D4.NoneReminded], rules: [B10] }
  test: ReminderAnswerFormatterTests (nessun codice noto)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"NOPE001"' }] }
    - operator: { writes: "Ho sollecitato NOPE001?" }
    - expect: { state: completed, outcome: RemindersNone, text_starts_with: "Nessuno dei soggetti selezionati (NOPE001) e stato trovato.", text_not_contains: ["non risultano solleciti"] }

- id: S04c
  title: La fonte non ha trovato nessun dato, una frase che non dice che i soggetti non esistono
  covers: { outcomes: [D3.Found, D4.NoneReminded], rules: [B10] }
  test: OnPremSubjectReminderServiceTests (404) e ReminderAnswerFormatterTests
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ZZ-404"' }] }
    - operator: { writes: "Ho sollecitato ZZ-404?" }
    - expect: { state: completed, outcome: RemindersNone, text_starts_with: "Non ho trovato solleciti per i soggetti selezionati (ZZ-404).", text_not_contains: ["non risultano", "non esist"] }

- id: S05
  title: Promesse e piani, la tabella con entrambe le categorie e la riga delle promesse scadute
  covers: { outcomes: [D1.SearchPlans, D5.Found, D6.Merged, D7.Table], rules: [B11] }
  test: SoggettiPlansTests.Both_EachSearchIsMadeOnce_WithTheSameCodes_AndTheTableShowsEachCategory
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ABC123","XYZ999","ABC124"' }] }
    - operator: { writes: "Questi soggetti hanno promesse di pagamento o piani di rientro? ABC123, XYZ999, ABC124" }
    - expect:
        state: completed
        outcome: PlansTable
        route_kind: workflow:soggetti
        text_starts_with: "| Codice soggetto | Promesse di pagamento | Piani di rientro | Note |\n|---|---|---|---|"
        text_contains:
          - "| ABC123 | SI | SI | Almeno una promessa e scaduta. |"
          - "| XYZ999 | NO | SI |  |"
          - "| ABC124 | NO | NO |  |"
          - "Nota: una promessa di pagamento scaduta e comunque conteggiata."
        calls: { subject_reminders.find: 0, subject_payment_promises.find: 1, subject_repayment_plans.find: 1 }
        steps: { codes: [intake, gate, plans-lookup, plans-answer] }

- id: S06
  title: Solo promesse, la fonte dei piani non si chiama e la sua colonna resta vuota
  covers: { outcomes: [D5.Found, D7.Table], rules: [B5, B11, B13] }
  test: SoggettiPlansTests.PromisesOnly_TheRepaymentPlansSearchIsNeverCalled_AndItsColumnStaysBlank
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_promises, codes: '"ABC125","ABC124"' }] }
    - operator: { writes: "Quali tra ABC125 e ABC124 hanno promesse di pagamento?" }
    - expect:
        state: completed
        outcome: PlansTable
        text_contains: ["| ABC125 | SI |  |  |", "| ABC124 | NO |  |  |", "Nota: una promessa di pagamento scaduta e comunque conteggiata."]
        calls: { subject_payment_promises.find: 1, subject_repayment_plans.find: 0 }

- id: S07
  title: Solo piani di rientro, la fonte delle promesse non si chiama e non c'è la riga delle scadute
  covers: { outcomes: [D5.Found, D7.Table], rules: [B5, B11, B13] }
  test: SoggettiPlansTests.RepaymentPlansOnly_ThePromisesSearchIsNeverCalled_AndItsColumnStaysBlank
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_pdr, codes: '"XYZ999","ABC123"' }] }
    - operator: { writes: "Per quali tra XYZ999 e ABC123 ci sono PDR attivi?" }
    - expect:
        state: completed
        outcome: PlansTable
        text_contains: ["| XYZ999 |  | SI |  |", "| ABC123 |  | SI |  |"]
        text_not_contains: ["scaduta", "Almeno una promessa"]
        calls: { subject_payment_promises.find: 0, subject_repayment_plans.find: 1 }

- id: S08
  title: Categoria non nominata, si cercano entrambe
  covers: { outcomes: [D5.Found, D7.Table], rules: [B5] }
  test: SoggettiPlansTests.ACategoryThatIsNotNamed_SearchesBoth
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_nocat, codes: '"LMN555"' }] }
    - operator: { writes: "Hanno piani i soggetti LMN555?" }
    - expect: { state: completed, outcome: PlansTable, text_contains: ["| LMN555 | SI | SI |  |"], calls: { subject_payment_promises.find: 1, subject_repayment_plans.find: 1 } }

- id: S09
  title: Un soggetto che le fonti non conoscono resta nella tabella con la nota della fonte, una volta sola
  covers: { outcomes: [D6.Merged, D7.Table], rules: [B11] }
  test: SubjectCountsAnswerFormatterTests (soggetto assente)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ABC124","NOPE001"' }] }
    - operator: { writes: "Promesse di pagamento o piani di rientro per ABC124 e NOPE001?" }
    - expect: { state: completed, outcome: PlansTable, text_contains: ["| ABC124 | NO | NO |  |", "| NOPE001 |  |  | Soggetto non trovato. |"] }

- id: S10
  title: Nessun dato trovato per nessun codice, una frase secondo la categoria e nessuna tabella
  covers: { outcomes: [D7.NoneFound], rules: [B11] }
  test: SubjectCountsAnswerFormatterTests (404) e OnPremSubjectPlanServicesTests
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_promises, codes: '"ZZ-404"' }] }
    - operator: { writes: "Promesse di pagamento per ZZ-404?" }
    - expect: { state: completed, outcome: PlansNoneFound, text_starts_with: "Non ho trovato promesse di pagamento per i soggetti selezionati (ZZ-404).", text_not_contains: ["| Codice soggetto"] }

- id: S10b
  title: Nessun dato trovato con entrambe le categorie
  covers: { outcomes: [D7.NoneFound], rules: [B11] }
  test: SubjectCountsAnswerFormatterTests (404, entrambe)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ZZ-404"' }] }
    - operator: { writes: "Promesse o piani di rientro per ZZ-404?" }
    - expect: { state: completed, outcome: PlansNoneFound, text_starts_with: "Non ho trovato promesse di pagamento o piani di rientro per i soggetti selezionati (ZZ-404).", text_not_contains: ["| Codice soggetto"] }

- id: S11
  title: La fonte dei solleciti non risponde, errore gestito e mai un elenco vuoto
  covers: { outcomes: [D3.Unavailable], rules: [B8] }
  test: SoggettiWorkflowTests.ARemindersSourceThatIsDown_EndsWithAHandledError_NeverTheEmptyAnswer_AndKeepsTheConsumption
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ZZ-DOWN"' }] }
    - operator: { writes: "Ho sollecitato ZZ-DOWN?" }
    - expect: { state: failed, outcome: RemindersUnavailable, error_code: reminders-unavailable, text_contains: ["Il servizio dei solleciti non e disponibile al momento."], text_not_contains: ["non risultano"], steps: { codes: [intake, gate, reminders-lookup] } }

- id: S12
  title: Le fonti di promesse e piani non rispondono, errore gestito e nessuna tabella di NO
  covers: { outcomes: [D5.Unavailable], rules: [B8] }
  test: SoggettiWorkflowTests.APlansSourceThatIsDown_WithBoth_EndsWithAHandledError_NeverATable
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ZZ-DOWN"' }] }
    - operator: { writes: "Promesse o piani di rientro per ZZ-DOWN?" }
    - expect: { state: failed, outcome: PlansUnavailable, error_code: payment-plans-unavailable, text_contains: ["non e disponibile al momento"], text_not_contains: ["| Codice soggetto", "NO"], steps: { codes: [intake, gate, plans-lookup] } }

- id: S12b
  title: Con entrambe le categorie basta una fonte che non risponde, nessuna tabella
  covers: { outcomes: [D5.Unavailable], rules: [B8] }
  test: SoggettiPlansTests.WithBoth_AndOnlyOneSourceAnswering_NoTableIsShown
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ZZ-PDRDOWN"' }] }
    - operator: { writes: "Promesse o piani di rientro per ZZ-PDRDOWN?" }
    - expect: { state: failed, outcome: PlansUnavailable, error_code: payment-plans-unavailable, text_not_contains: ["| Codice soggetto"], calls: { subject_payment_promises.find: 1, subject_repayment_plans.find: 1 } }

- id: S12c
  title: Il guasto di una fonte non richiesta non conta
  covers: { outcomes: [D5.Found, D7.Table], rules: [B8, B13] }
  test: SoggettiPlansTests.TheFailureOfASourceThatWasNotRequested_DoesNotMatter
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_promises, codes: '"ZZ-PDRDOWN"' }] }
    - operator: { writes: "Promesse di pagamento per ZZ-PDRDOWN?" }
    - expect: { state: completed, outcome: PlansTable, text_contains: ["| ZZ-PDRDOWN | NO |  |  |"], calls: { subject_repayment_plans.find: 0 } }

- id: S13
  title: Un soggetto con sollecito senza descrizione, i dati sono incompleti e non si mostra nessun elenco
  covers: { outcomes: [D4.Incomplete], rules: [B9] }
  test: SoggettiWorkflowTests.ADoubtfulAnswer_EndsWithTheIncompleteError
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ZZ-BAD","ABC123"' }] }
    - operator: { writes: "Ho sollecitato ZZ-BAD e ABC123?" }
    - expect: { state: failed, outcome: RemindersIncomplete, error_code: reminders-incomplete, text_contains: ["I dati dei solleciti sono incompleti: non posso mostrare l'elenco."], text_not_contains: ["ABC123 -"] }

- id: S13b
  title: La fonte dei solleciti non dà l'elemento di un codice, i dati sono incompleti
  covers: { outcomes: [D4.Incomplete], rules: [B9] }
  test: ReminderAnswerFormatterTests (codice mancante)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ZZ-OMIT","ABC123"' }] }
    - operator: { writes: "Ho sollecitato ZZ-OMIT e ABC123?" }
    - expect: { state: failed, outcome: RemindersIncomplete, error_code: reminders-incomplete }

- id: S14
  title: Le fonti di promesse e piani non danno l'elemento di un codice, nessuna tabella
  covers: { outcomes: [D6.Incomplete], rules: [B9] }
  test: SoggettiPlansTests.ASourceThatOmitsACode_IsAnError
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ZZ-BAD"' }] }
    - operator: { writes: "Promesse o piani di rientro per ZZ-BAD?" }
    - expect: { state: failed, outcome: PlansIncomplete, error_code: payment-plans-incomplete, text_contains: ["I dati delle promesse di pagamento e dei piani di rientro sono incompleti: non posso mostrare la tabella."], text_not_contains: ["| Codice soggetto"] }

- id: S14b
  title: Le due fonti si contraddicono sull'esistenza di un soggetto, nessuna tabella
  covers: { outcomes: [D6.Incomplete], rules: [B9] }
  test: SubjectCountsMergerTests (esistenza contraddittoria)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ZZ-MIX"' }] }
    - operator: { writes: "Promesse o piani di rientro per ZZ-MIX?" }
    - expect: { state: failed, outcome: PlansIncomplete, error_code: payment-plans-incomplete, text_not_contains: ["| Codice soggetto"] }

- id: S15
  title: Nessun codice, si chiedono e non si cerca
  covers: { outcomes: [D1.Ask, D2.AskCodes], rules: [B14] }
  test: SoggettiWorkflowTests.WithoutCodes_TheOperatorIsAsked_AsACompletedRun_AndNothingIsSearched
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: "" }] }
    - operator: { writes: "Ho sollecitato i soggetti?" }
    - expect:
        state: completed
        outcome: AskCodes
        route_kind: workflow:soggetti
        text_starts_with: "Per cercare indicami i codici dei soggetti (al massimo 10), scrivendoli qui o indicando la tabella della risposta precedente."
        calls: { subject_reminders.find: 0, subject_payment_promises.find: 0, subject_repayment_plans.find: 0 }
        steps: { codes: [intake, gate, ask] }

- id: S16
  title: Né solleciti né piani nelle parole, si chiede cosa cercare
  covers: { outcomes: [D2.AskIntent], rules: [B3, B14] }
  test: SoggettiWorkflowTests.AnUnclearIntent_IsAskedAndSearchesNothing_OnTheUnresolvedRouteKind
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"ABC123"' }] }
    - operator: { writes: "Controlla il soggetto ABC123" }
    - expect: { state: completed, outcome: AskIntent, text_starts_with: "Vuoi sapere per quali soggetti sono stati avviati solleciti, oppure quali hanno promesse di pagamento o piani di rientro attivi?", calls: { subject_reminders.find: 0, subject_payment_promises.find: 0 } }

- id: S17
  title: Solleciti e piani nella stessa richiesta, si chiede cosa cercare anche se il modello ha letto un intento
  covers: { outcomes: [D2.AskIntent], rules: [B3] }
  test: SoggettiRemindersTests.Gate_AQuestionThatNamesBothOrNeither_IsAsked_WhateverTheModelReads
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123"' }] }
    - operator: { writes: "Ho solleciti e promesse di pagamento per ABC123?" }
    - expect: { state: completed, outcome: AskIntent, calls: { subject_reminders.find: 0, subject_payment_promises.find: 0 } }

- id: S18
  title: Un codice che non è nella richiesta né nella tabella non si cerca mai
  covers: { outcomes: [D2.AskCodesNotFound], rules: [B1, B14] }
  test: SoggettiWorkflowTests.AMaskedOrInventedCode_IsNeverSearched_AndTheOperatorIsToldItWasNotFound
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC999"' }] }
    - operator: { writes: "Ho sollecitato il soggetto Mario Rossi?" }
    - expect:
        state: completed
        outcome: AskCodesNotFound
        text_starts_with: "Non ho trovato i codici dei soggetti nella tua richiesta ne nell'ultima tabella della conversazione, e non cerco per nome. Scrivimeli qui (al massimo 10)."
        text_not_contains: ["ABC999"]
        calls: { subject_reminders.find: 0 }
        steps: { codes: [intake, gate, ask] }

- id: S18b
  title: Un codice mascherato dal modello non si cerca
  covers: { outcomes: [D2.AskCodesNotFound], rules: [B1] }
  test: SubjectCodeGateTests (codice mascherato)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"[PHONE]"' }] }
    - operator: { writes: "Ho sollecitato 3201234567?" }
    - expect: { state: completed, outcome: AskCodesNotFound, text_not_contains: ["[PHONE]", "3201234567"], calls: { subject_reminders.find: 0 } }

- id: S19
  title: Un nome con spazi non è un codice
  covers: { outcomes: [D2.AskCodesNotFound], rules: [B1, B16] }
  test: SubjectCodeGateTests (nome con spazi)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"Alfa Meccanica"' }] }
    - operator: { writes: "Ho sollecitato Alfa Meccanica?" }
    - expect: { state: completed, outcome: AskCodesNotFound, text_not_contains: ["Alfa Meccanica"], calls: { subject_reminders.find: 0 } }

- id: S19b
  title: Un nome senza codici letti, si chiedono i codici e non si cerca per nome
  covers: { outcomes: [D2.AskCodes], rules: [B1, B16] }
  test: SoggettiRemindersTests.Gate_AOneWordNameInATable_CannotBeToldFromACode_ButAMultiWordNameIsNeverSearched
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: "" }] }
    - operator: { writes: "Ho sollecitato Alfa Meccanica?" }
    - expect: { state: completed, outcome: AskCodes, text_not_contains: ["Alfa Meccanica"], calls: { subject_reminders.find: 0 } }

- id: S20
  title: Una parola dell'intento proposta come codice non è un codice, l'altro codice si cerca
  covers: { outcomes: [D1.SearchReminders, D4.Listed], rules: [B4] }
  test: SoggettiRemindersTests.Gate_AWordThatNamesTheIntent_IsNeverACode_SoAMixedQuestionIsStillAsked
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"solleciti","ABC123"' }] }
    - operator: { writes: "solleciti ABC123" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A."], calls: { subject_reminders.find: 1 } }

- id: S20b
  title: Solo parole dell'intento come codici, nessun codice rimasto
  covers: { outcomes: [D2.AskCodesNotFound], rules: [B4] }
  test: SoggettiRemindersTests.Gate_OnlyWordsOfTheIntentAsCodes_AreCountedAsNotUsable_AndTheOperatorIsAsked
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_promises, codes: '"promesse"' }] }
    - operator: { writes: "Quali soggetti hanno promesse?" }
    - expect: { state: completed, outcome: AskCodesNotFound, calls: { subject_payment_promises.find: 0 } }

- id: S21
  title: Più di 10 codici distinti, si cercano i primi 10 e si avvisa
  covers: { outcomes: [D1.SearchReminders, D4.NoneReminded], rules: [B2] }
  test: SoggettiRemindersTests.Gate_MoreThanTenDistinctCodes_KeepTheFirstTenAndFlagTheExtras
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"K01","K02","K03","K04","K05","K06","K07","K08","K09","K10","K11"' }] }
    - operator: { writes: "Ho sollecitato K01, K02, K03, K04, K05, K06, K07, K08, K09, K10, K11, K12?" }
    - expect:
        state: completed
        outcome: RemindersNone
        text_contains: ["Per i soggetti selezionati (K01, K02, K03, K04, K05, K06, K07, K08, K09, K10) non risultano solleciti eseguiti.", "Sono stati elaborati solo i primi 10 codici soggetto distinti."]
        text_not_contains: ["K11", "K12"]
        calls: { subject_reminders.find: 1 }

- id: S22
  title: Un codice ripetuto si cerca una volta sola
  covers: { outcomes: [D4.Listed], rules: [B2] }
  test: SubjectCodeGateTests (doppioni)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123","ABC123"' }] }
    - operator: { writes: "Ho sollecitato ABC123 e ABC123?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A."], calls: { subject_reminders.find: 1 } }

- id: S23
  title: I codici si confrontano esattamente, le maiuscole contano
  covers: { outcomes: [D2.AskCodesNotFound], rules: [B1, B2] }
  test: SubjectCodeGateTests (confronto esatto)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123"' }] }
    - operator: { writes: "Ho sollecitato abc123?" }
    - expect: { state: completed, outcome: AskCodesNotFound, calls: { subject_reminders.find: 0 } }

- id: S24
  title: Soggetti di una tabella di Analytics, i codici letti dal modello passano il controllo
  covers: { outcomes: [D1.SearchReminders, D4.Listed], rules: [B1] }
  test: SoggettiWorkflowTests.ThisSubjects_TheCodesComeFromTheTableOfTheHistory_AndAreTheOnesSearched
  run:
    - setup: { history_table: with_code }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123","OMG777"' }] }
    - operator: { writes: "Per quali di questi debitori sono gia state avviate azioni di sollecito?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A.", "- OMG777 - Omega Service S.r.l. (in attesa di esito)"], calls: { subject_reminders.find: 1 } }

- id: S25
  title: Il modello non dà codici da una tabella lunga, li legge il codice dalla colonna del codice
  covers: { outcomes: [D1.SearchReminders, D4.Listed], rules: [B6] }
  test: SoggettiRemindersTests.Gate_TheModelReadsNoCode_ButTheQuestionPointsAtTheSubjects_TheCodeColumnOfTheLastTableIsRead
  run:
    - setup: { history_table: with_code }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: "" }] }
    - operator: { writes: "Per quali di questi debitori sono gia state avviate azioni di sollecito?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A.", "- OMG777 - Omega Service S.r.l. (in attesa di esito)"], calls: { subject_reminders.find: 1 } }

- id: S26
  title: Un codice del modello che non è nella tabella né nella richiesta non si cerca, anche se la richiesta rimanda alla tabella
  covers: { outcomes: [D2.AskCodesNotFound], rules: [B1] }
  test: SoggettiRemindersTests.Gate_CodesThatAreNotInTheQuestionNorInTheTable_AreNeverSearched
  run:
    - setup: { history_table: with_code }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC999"' }] }
    - operator: { writes: "Per quali di questi debitori sono gia state avviate azioni di sollecito?" }
    - expect: { state: completed, outcome: AskCodesNotFound, calls: { subject_reminders.find: 0 } }

- id: S27
  title: L'ultima tabella non ha la colonna del codice, nessun codice si legge
  covers: { outcomes: [D2.AskCodes], rules: [B6] }
  test: SoggettiRemindersTests.Gate_TheLastTableHasNoCodeColumn_AnOlderTableIsNotUsed
  run:
    - setup: { history_table: without_code }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: "" }] }
    - operator: { writes: "Quali di questi hanno solleciti?" }
    - expect: { state: completed, outcome: AskCodes, calls: { subject_reminders.find: 0 } }

- id: S28
  title: La richiesta chiede quanti, l'avviso che la fonte non dà il numero, mai dopo un errore
  covers: { outcomes: [D4.Listed], rules: [B7] }
  test: SoggettiRemindersTests.Gate_AQuestionAboutHowMany_IsMarked_AndTheRemindersAnswerSaysTheCountIsNotKnown
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123"' }] }
    - operator: { writes: "Quanti solleciti ho per ABC123?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A.", "Nota: la fonte indica solo se sono presenti, non quanti sono."] }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ZZ-DOWN"' }] }
    - operator: { writes: "Quanti solleciti ho per ZZ-DOWN?" }
    - expect: { state: failed, outcome: RemindersUnavailable, text_not_contains: ["Nota: la fonte"] }

- id: S29
  title: La descrizione di una fonte con caratteri di markdown non rompe l'elenco
  covers: { outcomes: [D4.Listed], rules: [B12] }
  test: ReminderAnswerFormatterTests (pulizia dei testi della fonte)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ZZ-MD"' }] }
    - operator: { writes: "Ho sollecitato ZZ-MD?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ['- ZZ-MD - Alfa \| Beta \[srl\]'] }

- id: S30
  title: Cultura inglese, elenco e domande in inglese
  covers: { outcomes: [D4.Listed, D2.AskCodes], rules: [B15] }
  test: SoggettiWorkflowTests.English_AnswersInEnglish
  run:
    - setup: { culture: en-US }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123","ABC124"' }] }
    - operator: { writes: "Have these subjects ever been reminded? ABC123, ABC124" }
    - expect: { state: completed, outcome: RemindersListed, text_starts_with: "Reminder actions were found for the following subjects:", text_contains: ["- ABC123 - Alfa Meccanica S.p.A."], text_not_contains: ["Sono state individuate"] }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: "" }] }
    - operator: { writes: "Have these subjects been reminded?" }
    - expect: { state: completed, outcome: AskCodes, text_starts_with: "To search I need the subject codes (at most 10): write them here or point to the table of the previous answer." }

- id: S30b
  title: Cultura inglese, tabella con le intestazioni e SI e NO in inglese
  covers: { outcomes: [D7.Table], rules: [B15] }
  test: SoggettiPlansTests.English_AnswersWithEnglishHeadersAndYes
  run:
    - setup: { culture: en-US }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"XYZ999","ABC124"' }] }
    - operator: { writes: "Do these subjects have promises or repayment plans? XYZ999, ABC124" }
    - expect: { state: completed, outcome: PlansTable, text_starts_with: "| Subject code | Payment promises | Repayment plans | Notes |", text_contains: ["| XYZ999 | NO | YES |  |", "| ABC124 | NO | NO |  |", "Note: an expired payment promise is still counted."] }

- id: S31
  title: Il modello non risponde con l'oggetto richiesto, la richiesta fallisce e non si cerca
  covers: { outcomes: [I1.Unreadable] }
  test: SoggettiIntakeTests.AModelThatFails_FailsTheStep_WithoutAnAnswer
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: not_object }] }
    - operator: { writes: "Ho sollecitato ABC123?" }
    - expect: { state: failed, outcome: Failed, error_code: workflow-failed, text_contains: ["CreditSoggettiAgent workflow non disponibile al momento."], calls: { subject_reminders.find: 0 }, steps: { codes: [intake] } }

- id: S32
  title: La fonte dei solleciti scade, la richiesta fallisce
  covers: { outcomes: [D3.Error] }
  test: SoggettiWorkflowTests (fonte che lancia)
  run:
    - mock: { fail_next: { tool: subject_reminders.find, answer: Timeout } }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123"' }] }
    - operator: { writes: "Ho sollecitato ABC123?" }
    - expect: { state: failed, outcome: Failed, error_code: workflow-failed, text_contains: ["CreditSoggettiAgent workflow non disponibile al momento."], steps: { codes: [intake, gate, reminders-lookup] } }

- id: S32b
  title: Una fonte di promesse e piani scade, la richiesta fallisce
  covers: { outcomes: [D5.Error] }
  test: SoggettiWorkflowTests (fonte che lancia)
  run:
    - mock: { fail_next: { tool: subject_payment_promises.find, answer: Timeout } }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ABC123"' }] }
    - operator: { writes: "Promesse o piani di rientro per ABC123?" }
    - expect: { state: failed, outcome: Failed, error_code: workflow-failed, steps: { codes: [intake, gate, plans-lookup] } }

- id: S33
  title: Continuazione, i codici dopo la domanda dei codici
  covers: { outcomes: [D2.AskCodes, D4.Listed], rules: [B17], continuation: [AskCodes] }
  test: SoggettiContinuationTests.TheCodesGivenAfterTheRequest_AreJoinedWithTheIntentOfTheRequest
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: "" }] }
    - operator: { writes: "Ho sollecitato i soggetti?" }
    - expect: { state: completed, outcome: AskCodes, calls: { subject_reminders.find: 0 } }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"ABC123"' }, { fixture: rem, codes: "" }] }
    - operator: { writes: "ABC123" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A."], model_calls: { netacredit-soggetti-intake: 3 }, calls: { subject_reminders.find: 1 }, steps: { codes: [intake, gate, reminders-lookup, reminders-answer] } }

- id: S34
  title: Continuazione, l'intento dopo la domanda cosa cercare, i codici dati prima restano
  covers: { outcomes: [D2.AskIntent, D4.Listed], rules: [B17], continuation: [AskIntent] }
  test: SoggettiContinuationTests.TheIntentGivenAfterTheQuestion_KeepsTheCodesGivenBefore
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"ABC123"' }] }
    - operator: { writes: "Controlla il soggetto ABC123" }
    - expect: { state: completed, outcome: AskIntent, calls: { subject_reminders.find: 0 } }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: "" }, { fixture: read_codes, codes: '"ABC123"' }] }
    - operator: { writes: "I solleciti" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A."], model_calls: { netacredit-soggetti-intake: 3 }, calls: { subject_reminders.find: 1 } }

- id: S35
  title: Continuazione, i codici nuovi sostituiscono quelli scartati
  covers: { outcomes: [D2.AskCodesNotFound, D4.Listed], rules: [B17], continuation: [AskCodesNotFound] }
  test: SoggettiContinuationTests.NewCodes_ReplaceTheOnesThatWereDropped
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"MR001"' }] }
    - operator: { writes: "Ho sollecitato il soggetto Mario Rossi?" }
    - expect: { state: completed, outcome: AskCodesNotFound, calls: { subject_reminders.find: 0 } }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"ABC123"' }, { fixture: rem, codes: '"MR001"' }] }
    - operator: { writes: "ABC123" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A."], text_not_contains: ["MR001"], model_calls: { netacredit-soggetti-intake: 3 }, calls: { subject_reminders.find: 1 } }

- id: S36
  title: Continuazione, la categoria dei piani detta prima resta per i codici dati dopo
  covers: { outcomes: [D2.AskCodes, D7.Table], rules: [B17], continuation: [AskCodes] }
  test: SoggettiContinuationTests.TheCategoryOfThePlansGivenBefore_IsKeptForTheCodesGivenAfter
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_promises, codes: "" }] }
    - operator: { writes: "Quali soggetti hanno promesse di pagamento?" }
    - expect: { state: completed, outcome: AskCodes, calls: { subject_payment_promises.find: 0 } }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"ABC125","ABC124"' }, { fixture: plans_promises, codes: "" }] }
    - operator: { writes: "ABC125, ABC124" }
    - expect: { state: completed, outcome: PlansTable, text_contains: ["| ABC125 | SI |  |  |", "| ABC124 | NO |  |  |"], calls: { subject_payment_promises.find: 1, subject_repayment_plans.find: 0 } }

- id: S39
  title: Seguito su un sottoinsieme, i codici dell'elenco dei solleciti sono una fonte e il modello li legge
  covers: { outcomes: [D1.SearchPlans, D7.Table], rules: [B1] }
  test: SoggettiRemindersTests.Gate_TheListOfTheRemindersAnswer_IsASourceOfCodes_ForTheModelAndForTheFallback
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123","ABC124","LMN555"' }] }
    - operator: { writes: "Ho mai sollecitato i soggetti ABC123, ABC124, LMN555?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A.", "- LMN555 - Gamma Logistics S.p.A."] }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_promises, codes: '"ABC123","LMN555"' }] }
    - operator: { writes: "Quali di questi hanno promesse di pagamento?" }
    - expect: { state: completed, outcome: PlansTable, text_contains: ["| ABC123 | SI |  | Almeno una promessa e scaduta. |", "| LMN555 | SI |  |  |"], text_not_contains: ["ABC124"], calls: { subject_payment_promises.find: 1, subject_repayment_plans.find: 0 } }

- id: S40
  title: Seguito su un sottoinsieme, il modello non dà codici e li legge il codice dall'elenco della risposta
  covers: { outcomes: [D1.SearchPlans, D7.Table], rules: [B6] }
  test: SoggettiRemindersTests.Gate_TheListOfTheRemindersAnswer_IsASourceOfCodes_ForTheModelAndForTheFallback
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123","ABC124","LMN555"' }] }
    - operator: { writes: "Ho mai sollecitato i soggetti ABC123, ABC124, LMN555?" }
    - expect: { state: completed, outcome: RemindersListed }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_promises, codes: "" }] }
    - operator: { writes: "Quali di questi hanno promesse di pagamento?" }
    - expect: { state: completed, outcome: PlansTable, text_contains: ["| ABC123 | SI |  | Almeno una promessa e scaduta. |", "| LMN555 | SI |  |  |"], text_not_contains: ["ABC124"] }

- id: S41
  title: Seguito dopo l'elenco dei solleciti, lo stesso per un codice nuovo
  covers: { outcomes: [D1.SearchReminders, D4.Listed], rules: [B18, B17], follow_up: [RemindersListed] }
  test: SoggettiContinuationTests.AFollowUpAfterTheListOfTheReminders_AsksTheSameForTheNewCode
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"OMG777","ABC124"' }] }
    - operator: { writes: "Ho sollecitato OMG777 e ABC124?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- OMG777 - Omega Service S.r.l. (in attesa di esito)"] }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"LMN555"' }, { fixture: rem, codes: '"OMG777","ABC124"' }] }
    - operator: { writes: "E LMN555?" }
    - expect:
        state: completed
        outcome: RemindersListed
        text_contains: ["- LMN555 - Gamma Logistics S.p.A."]
        text_not_contains: ["OMG777"]
        model_calls: { netacredit-soggetti-intake: 3 }
        calls: { subject_reminders.find: 2 }

- id: S42
  title: Senza una risposta di Soggetti prima, una richiesta senza parole dell'intento non eredita nulla
  covers: { outcomes: [D2.AskIntent], rules: [B18, B3] }
  test: SoggettiRemindersTests.Gate_ABareFollowUpWithoutAnAnswerOfTheSubjectsAgentBeforeIt_AsksWhatIsWanted
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"LMN555"' }] }
    - operator: { writes: "E LMN555?" }
    - expect: { state: completed, outcome: AskIntent, model_calls: { netacredit-soggetti-intake: 1 }, calls: { subject_reminders.find: 0, subject_payment_promises.find: 0, subject_repayment_plans.find: 0 } }

- id: S43
  title: Seguito dopo la tabella di promesse e piani, la stessa richiesta per un codice nuovo
  covers: { outcomes: [D1.SearchPlans, D7.Table], rules: [B18, B17], follow_up: [PlansTable] }
  test: SoggettiContinuationTests.AFollowUpAfterTheTableOfPromisesAndPlans_AsksTheSameForTheNewCode
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ABC123","XYZ999"' }] }
    - operator: { writes: "Promesse di pagamento o piani di rientro per ABC123, XYZ999?" }
    - expect: { state: completed, outcome: PlansTable, text_contains: ["| ABC123 | SI | SI | Almeno una promessa e scaduta. |", "| XYZ999 | NO | SI |  |"] }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"ABC125"' }, { fixture: plans_both, codes: '"ABC123","XYZ999"' }] }
    - operator: { writes: "E per ABC125?" }
    - expect:
        state: completed
        outcome: PlansTable
        text_contains: ["| ABC125 | SI | NO |  |"]
        text_not_contains: ["ABC123", "XYZ999"]
        model_calls: { netacredit-soggetti-intake: 3 }
        calls: { subject_payment_promises.find: 2, subject_repayment_plans.find: 2 }

- id: S44
  title: La nota di una fonte sui solleciti non entra nella cronologia e il seguito la riceve senza
  covers: { outcomes: [D4.Listed], rules: [B19, B18] }
  test: HistoryTextOutcomesTests e ReminderAnswerFormatterTests (testo per la cronologia)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"OMG777","ABC124"' }] }
    - operator: { writes: "Ho sollecitato OMG777 e ABC124?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- OMG777 - Omega Service S.r.l. (in attesa di esito)"] }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_none }] }
    - operator: { writes: "e per questi?" }
    - expect:
        state: completed
        outcome: RemindersListed
        text_contains: ["- OMG777 - Omega Service S.r.l. (in attesa di esito)"]
        model_input: { agent: netacredit-soggetti-intake, call: 2, contains: ["- OMG777 - Omega Service S.r.l."], not_contains: ["in attesa di esito"] }

- id: S45
  title: La nota sulle promesse scadute non entra nella cronologia e il seguito riceve la tabella senza note
  covers: { outcomes: [D7.Table], rules: [B19, B18] }
  test: HistoryTextOutcomesTests e SubjectCountsAnswerFormatterTests (testo per la cronologia)
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ABC123","XYZ999"' }] }
    - operator: { writes: "Promesse di pagamento o piani di rientro per ABC123, XYZ999?" }
    - expect: { state: completed, outcome: PlansTable, text_contains: ["| ABC123 | SI | SI | Almeno una promessa e scaduta. |"] }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_none }] }
    - operator: { writes: "e per questi soggetti?" }
    - expect:
        state: completed
        outcome: PlansTable
        text_contains: ["| ABC123 | SI | SI | Almeno una promessa e scaduta. |"]
        model_input: { agent: netacredit-soggetti-intake, call: 2, contains: ["| ABC123 | SI | SI |"], not_contains: ["Almeno una promessa e scaduta."] }

- id: S46
  title: Seguito dopo «nessun sollecito», lo stesso per un codice nuovo
  covers: { outcomes: [D4.NoneReminded, D4.Listed], rules: [B18], follow_up: [RemindersNone] }
  test: SoggettiContinuationTests.AFollowUpAfterTheAnswerWithNoReminders_AsksTheSameForTheNewCode
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC124"' }] }
    - operator: { writes: "Ho sollecitato ABC124?" }
    - expect: { state: completed, outcome: RemindersNone, text_starts_with: "Per i soggetti selezionati (ABC124) non risultano solleciti eseguiti." }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"LMN555"' }, { fixture: rem, codes: '"ABC124"' }] }
    - operator: { writes: "E LMN555?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- LMN555 - Gamma Logistics S.p.A."], calls: { subject_reminders.find: 2 } }

- id: S47
  title: Seguito dopo «nessun dato trovato», la stessa categoria per un codice nuovo
  covers: { outcomes: [D7.NoneFound, D7.Table], rules: [B18], follow_up: [PlansNoneFound] }
  test: SoggettiContinuationTests.AFollowUpAfterTheAnswerWithNoDataFound_KeepsTheCategoryForTheNewCode
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_promises, codes: '"ZZ-404"' }] }
    - operator: { writes: "Promesse di pagamento per ZZ-404?" }
    - expect: { state: completed, outcome: PlansNoneFound, text_starts_with: "Non ho trovato promesse di pagamento per i soggetti selezionati (ZZ-404)." }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: read_codes, codes: '"ABC123"' }, { fixture: plans_promises, codes: '"ZZ-404"' }] }
    - operator: { writes: "E ABC123?" }
    - expect: { state: completed, outcome: PlansTable, text_contains: ["| ABC123 | SI |  | Almeno una promessa e scaduta. |"], calls: { subject_payment_promises.find: 2, subject_repayment_plans.find: 0 } }

- id: S48
  title: Seguito che cambia la categoria sugli stessi soggetti
  covers: { outcomes: [D7.Table], rules: [B18, B5], follow_up: [PlansTable] }
  test: SoggettiContinuationTests.AFollowUpThatChangesTheCategory_KeepsTheSubjectsOfTheRequestBefore
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_both, codes: '"ABC123","XYZ999"' }] }
    - operator: { writes: "Promesse di pagamento o piani di rientro per ABC123, XYZ999?" }
    - expect: { state: completed, outcome: PlansTable }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: plans_promises, codes: "" }, { fixture: plans_both, codes: '"ABC123","XYZ999"' }] }
    - operator: { writes: "E solo le promesse?" }
    - expect:
        state: completed
        outcome: PlansTable
        text_contains: ["| ABC123 | SI |  | Almeno una promessa e scaduta. |", "| XYZ999 | NO |  |  |"]
        calls: { subject_payment_promises.find: 2, subject_repayment_plans.find: 1 }

- id: S49
  title: Una richiesta completa dopo una risposta è una richiesta nuova, nessuna unione
  covers: { outcomes: [D4.Listed], rules: [B18] }
  test: SoggettiContinuationTests.ACompleteRequestAfterAnAnswer_IsNotJoinedWithTheOneBefore
  run:
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"OMG777"' }] }
    - operator: { writes: "Ho sollecitato OMG777?" }
    - expect: { state: completed, outcome: RemindersListed }
    - model: { agent: netacredit-soggetti-intake, replies: [{ fixture: rem, codes: '"ABC123"' }] }
    - operator: { writes: "Ho sollecitato ABC123?" }
    - expect: { state: completed, outcome: RemindersListed, text_contains: ["- ABC123 - Alfa Meccanica S.p.A."], text_not_contains: ["OMG777"], model_calls: { netacredit-soggetti-intake: 2 } }

- id: S37
  title: Tempo massimo superato
  covers: { rules: [B16] }
  test: SoggettiWorkflowTests (tempo massimo)
  executable: false
  reason: il tempo massimo è di 30 secondi di orologio reale e non dell'orologio controllato dal test; provato dai test unitari della capability (stato failed, errorCode workflow-timeout, testo come workflow_failed)

- id: S38
  title: Lettura dei codici da una tabella lunga o con più tabelle, copia fedele e intento
  covers: { rules: [B16] }
  test: credit-soggetti-intake.golden.jsonl (49 casi nel Credit, soglia 90%)
  executable: false
  reason: "la lettura dei codici da una tabella (colonna del codice, più tabelle, segnaposto, injection) è del modello; l'oracolo lo sostituisce con una risposta preparata, quindi non la prova: si valuta con il golden dataset su modello reale"
```

## 17. Copertura

Ogni esito di ogni nodo ha uno scenario eseguibile (S01-S36, S39-S49). Le regole `constraint` hanno almeno uno scenario che le viola (`violated_in`). La regola `guide` B16 è provata solo dal golden dataset del modello (S38) e da S01 per la parte che il codice può controllare. I codici letti dalle risposte precedenti (B6) sono provati da S39 e S40, il seguito di una risposta (B18, regola comune C4) da S41-S43 e S46-S49; l'esclusione delle note dalla cronologia (B19) da S44 e S45. La regola B17 (continuazione) è provata da S33-S36: i codici dopo la domanda dei codici, l'intento dopo la domanda cosa cercare con i codici dati prima, i codici nuovi al posto di quelli scartati, la categoria dei piani detta prima.

## 18. Cosa questa scheda ha insegnato al formalismo

| # | Punto | Decisione |
|---|---|---|
| 1 | Una lettura che prende un **elenco di chiavi** (fino a 10 codici in una chiamata, una risposta con un elemento per codice): lo strumento finto è per una chiave sola | Formalismo §5.2, «Lettura per elenco»: `each` (campo dell'elenco e dell'uscita), `whole` (un codice che fa rispondere la chiamata intera in un altro modo), `omit` (codici per cui la fonte non dà l'elemento) e `common` (campi fuori dall'elenco); lint R22. Realizzato nello strumento finto della piattaforma il 21/12/2026 (Q7) |
| 2 | Il testo di una risposta di workflow è **neutro nella cronologia**: una capability che rilegge la propria risposta (il seguito nudo, l'elenco dei soggetti) non può | Formalismo §3.2.2, `descriptor.history_text`: la capability dichiara i finali da salvare com'è scritto, con una deroga ai dati personali motivata (Q2, Q5); lint R21. Realizzato nella piattaforma il 21/12/2026 (Q7) |
| 3 | Un'**unica capability con due rami di ricerca** (solleciti, promesse e piani) e un controllo comune: un solo `workflow_id` e una sola rotta | §2.2, punto 4 |
| 4 | Lo stesso passo (`answer`) in due nodi che non girano mai nella stessa richiesta: il lint vuole un codice unico per nodo | codici `reminders-answer` e `plans-answer` (§2.2, punto 5) |
| 5 | I **testi in inglese** si provano solo se lo scenario sceglie la cultura | `setup: { culture }` nel vocabolario degli scenari (formalismo §5.1); realizzato nell'oracolo il 21/12/2026 (`OracleHost`, header `Netaos-User-Culture`) |
| 7 | Il **seguito di una risposta** («E XYZ999?») non è un caso di Soggetti: vale per ogni capability | Regola comune C4 (formalismo §3.2.2): `follow_up` sui finali conclusi, `meta.follow_ups_declared`, lint R28 e R29, scenari `covers.follow_up`; la piattaforma estende la continuazione di C1 alle risposte dichiarate seguibili |
| 6 | Una capability **nuova** parte dalle regole comuni C1, C2 e C3: `input_requests_declared`, testi it/en, blocco `steps`, `portal_contract.workflow_steps` | già nel formalismo; la scheda le ha usate dall'inizio senza fatica |
