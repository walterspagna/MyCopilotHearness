# Scheda di capability – Riscontri di un documento (NetaCredit_Agent)

> Livello **L5**, versione 0.4 **da rifirmare** (la 0.4 dichiara con `follow_up: none` che nessuna risposta di Riscontri si segue con una richiesta breve, regola comune C4 del formalismo §3.2.2: comportamento invariato; la 0.3 era firmata il 19/12/2026 e portava i due meccanismi standard del CreditAgent, cultura dell'utente e passi della chat, regole comuni C2 e C3; la 0.2 (firmata il 18/12/2026) aggiungeva la continuazione di una richiesta di parti, regola C1 del formalismo §3.2.2: `asks_input`, `slots`, regola B10, scenari S20-S23): seconda scheda del metodo, ricavata dal comportamento della capability `CreditRiscontriAgent` di `Agents/CreditAgentRefactor` (workflow `riscontri`, operazione OP0009, ADR 0009 e 0014) per provare il formalismo su una capability **di sola lettura e senza attese dell'operatore**, diversa da Gestione solleciti. Formalismo: [Scheda-Capability](../../Scheda-Capability.md).

```yaml scheda:meta
capability: CreditRiscontriAgent
agent: NetaCredit_Agent
workflow_id: riscontri
workflow_version: 1
version: 0.4
date: 2026-12-20
status: "pronta"
level: L5
source: retroattiva, dal comportamento di CreditAgentRefactor
domain_catalog: ../../Cataloghi/credito/catalogo.md
input_requests_declared: true
follow_ups_declared: true
signed_by: "Walter Spagna"
signed_at: "2026-12-21"
signed_version: "0.4"
signed_hash: "4381d75d4a4bc293"
```

## 1. Obiettivo (L0, sintesi)

Dato il **riferimento di un documento** (sezionale, anno e numero), elencare i **riscontri di pagamento** che la fonte dei crediti ha registrato su quel documento: per ogni riscontro il pagamento, gli importi, la data, la fase, il canale, il tipo contabile e il tipo di riscontro. Sola lettura: nessuna conferma dell'operatore, nessun effetto.

Il riferimento arriva dal messaggio («Sul documento A/2026/100 risultano riscontri?») oppure da una **tabella di documenti già nella conversazione** (scritta da Analytics): l'operatore può indicare la riga per soggetto, posizione, valore, confronto («l'importo più alto») o in relativo all'ultimo documento riscontrato («il successivo»), oppure scegliere tra i documenti che una domanda di chiarimento ha elencato. Il modello **legge soltanto** il riferimento; la ricerca e il testo li fa il codice, così nessuna parte di un riscontro può cadere.

## 2. Confine piattaforma / capability

Questa scheda descrive **solo la capability**. Ciò che segue è della piattaforma e non si genera:

| Piattaforma (esiste, non si genera) | Dove oggi |
|---|---|
| Aggancio della capability: descrittore, modulo trovato all'avvio | `Capabilities/CapabilityContracts.cs` |
| Ingresso del turno e dispatcher (capability abilitate, classificatore, scelta esplicita «Riscontri documento: …», passaggio ad Analytics) | `NetaCreditTurnHandler`, `NetaCreditDispatcher` |
| Superficie MCP (`netacredit_get_answer`), risultato standard, registro dei consumi, passi della chat (`workflowSteps`, recorder e catalogo) | `Mcp/`, `Contracts/`, `Steps/` |
| Strumenti di dominio: il client, lo strumento finto generico e gli adattatori delle API vere | `DomainTools/` |

**Cosa fa la capability oltre al grafo:**
- **Nessun run in attesa.** Il grafo non ha nodi H: ogni richiesta è una risposta sola, non si salva nessun run né checkpoint, `AnswerAsync` non viene mai chiamato per questa capability (nessun run suo è mai in attesa) e il motore dei run non si registra. Il `workflow_id` serve solo per il tipo di rotta (`workflow:riscontri`) e per l'identità nel descrittore. Il grafo si può realizzare come workflow MAF eseguito in-process o come sequenza di passi nel codice: lo decide lo sviluppo.
- **Le domande di chiarimento non sono attese.** Quando il riferimento manca o è ambiguo la risposta è una domanda in chiaro e il run è **concluso** (`completed`): la risposta dell'operatore arriva come richiesta nuova, e il passo I1 legge l'ultimo messaggio dell'assistente nella cronologia (per esempio «il secondo» dopo l'elenco dei documenti).
- **Ogni risposta porta i passi della chat** (`workflowSteps`, regola comune C3, blocco `steps` §7.1): i passi che i nodi hanno eseguito nella richiesta, scritti dal meccanismo standard di `AI.Framework.Agents.Workflows.Tracing` come fa il CreditAgent; nessun allegato di testo. Contratto con il portale: `test-hooks.portal_contract`.
- **Id del run.** Ogni risposta ha un `runId` nuovo (GUID senza trattini); `routeKind` è `workflow:riscontri`.
- **Tempo massimo.** L'intera richiesta ha un tempo massimo (§10): oltre, `workflow-timeout`. Un annullamento della richiesta da parte del chiamante non è un timeout: si propaga.

**Aggancio nella configurazione, a mano** (oggi non guidato dal descrittore): voce `CreditRiscontriAgent` in `Configuration/agents.json` (`RouteName`, `Mode: workflow`, `Routable: true`, `MaxHistoryMessagesFromContext: 20`, `MaxOutputTokens: 500`), profilo `terra` per l'agente `netacredit-riscontri-intake` nella sezione `AzureOpenAI:Agents`, destinazione `reconciliations` nelle istruzioni del classificatore (`netacredit-scope`), soglia `ScopeMinConfidenceReminders` (vale per ogni capability). Questi punti li prepara chi mette la capability nel server; la generazione li trova già.

### 2.1 Descrittore

```yaml scheda:descriptor
route: CreditRiscontriAgent                  # = meta.capability, stesso codice del seeding
label: "Riscontri documento"                 # scelta esplicita «Riscontri documento: A/2026/100»
alias: "riscontri"
scope_destination: reconciliations           # valore del classificatore di piattaforma (istruzioni netacredit-scope)
workflow_id: riscontri                       # = meta.workflow_id
offer: "i riscontri di pagamento di un documento"                                # «Posso aiutarti con …»
purpose: "vedere i riscontri di pagamento di un documento"                       # «Non ho capito se vuoi …»
example_request: "di quale documento (sezionale, anno e numero) vuoi i riscontri"  # «La richiesta è vuota. Scrivi, ad esempio, …»
instruction_ids: [netacredit-riscontri-intake]
```

## 3. Grafo

### 3.1 Disegno

```mermaid
flowchart TD
    START((messaggio)) --> I1[I1 · Lettura del riferimento]
    I1 -->|Read| D1
    I1 -->|Unreadable| F_FAIL([Failed])
    D1[D1 · Controllo del riferimento] -->|Search| D2
    D1 -->|AskReference| F_ASK([AskReference])
    D1 -->|AskDisambiguation| F_DIS([AskDisambiguation])
    D2[D2 · Ricerca dei riscontri] -->|Found| D3
    D2 -->|Unavailable| F_UNAV([SourceUnavailable])
    D2 -->|Error| F_FAIL
    D3[D3 · Composizione del testo] -->|Reconciled| F_REC([Reconciled])
    D3 -->|NotReconciled| F_NOT([NotReconciled])
    D3 -->|Incomplete| F_INC([DataIncomplete])
```

Legenda: rettangolo D o I, ovale stato finale. Un solo passo con modello (I1); nessun ciclo, nessuna attesa, nessuna scrittura.

### 3.2 Nodi

```yaml scheda:nodes
- id: I1
  type: I
  title: Lettura del riferimento
  purpose: Leggere sezionale, anno e numero del documento e la lingua della domanda, dal messaggio o da una tabella di documenti nella cronologia
  outcomes: [Read, Unreadable]
  notes: >
    Un solo giro di modello, nessun nuovo tentativo: il controllo del codice che segue (D1) rende inutile ritentare.
    Il modello non risponde mai alla domanda e non completa una parte che non è scritta. Una risposta che non è l'oggetto richiesto (testo libero, errore del modello o del trasporto) è Unreadable.

- id: D1
  type: D
  title: Controllo del riferimento
  purpose: Controllare ogni parte del riferimento prima di qualsiasi ricerca e decidere dai candidati se la richiesta è ambigua
  outcomes: [Search, AskReference, AskDisambiguation]
  notes: >
    Il verificatore del passo I1: una parte mancante o non valida non si cerca mai, si chiede.
    L'ambiguità la decide il codice dai candidati validi e distinti, non dal flag del modello: due o più si chiedono all'operatore, uno solo è il documento (si cerca), nessuno lascia le parti come lette (si chiedono quelle mancanti).

- id: D2
  type: D
  title: Ricerca dei riscontri
  purpose: Cercare i riscontri del documento nella fonte dei crediti
  outcomes: [Found, Unavailable, Error]
  notes: >
    Found anche con un elenco vuoto (il documento non ha riscontri): è una risposta vera. Unavailable quando la fonte non può rispondere: mai una risposta «non riscontrato».
    Error quando la chiamata non termina (eccezione, scadenza della fonte).

- id: D3
  type: D
  title: Composizione del testo
  purpose: Comporre il testo per l'operatore dai riscontri, senza modello
  outcomes: [Reconciled, NotReconciled, Incomplete]
  notes: Il testo non lo riscrive mai un modello. Elenco vuoto = NotReconciled; elenco assente (nullo) = Incomplete, mai un elenco parziale; una parte mancante in una riga non è un errore (si mostra «n/d»).
```

### 3.3 Archi

```yaml scheda:edges
- { from: START, to: I1 }
- { from: I1, outcome: Read,       to: D1 }
- { from: I1, outcome: Unreadable, to: END, final: Failed }

- { from: D1, outcome: Search,           to: D2 }
- { from: D1, outcome: AskReference,     to: END, final: AskReference }
- { from: D1, outcome: AskDisambiguation, to: END, final: AskDisambiguation }

- { from: D2, outcome: Found,       to: D3 }
- { from: D2, outcome: Unavailable, to: END, final: SourceUnavailable }
- { from: D2, outcome: Error,       to: END, final: Failed }

- { from: D3, outcome: Reconciled,    to: END, final: Reconciled }
- { from: D3, outcome: NotReconciled, to: END, final: NotReconciled }
- { from: D3, outcome: Incomplete,    to: END, final: DataIncomplete }
```

### 3.5 Stati finali

```yaml scheda:finals
- { id: Reconciled,        wrote: "no", state: completed, error_code: null, text: "Riscontri del documento {riferimento}: {n}. + un blocco per riscontro (§11 format)", asks_input: none, follow_up: none }
- { id: NotReconciled,     wrote: "no", state: completed, error_code: null, text: "Documento {riferimento} non riscontrato", asks_input: none, follow_up: none }
- { id: AskReference,      wrote: "no", state: completed, error_code: null, text: "Per cercare i riscontri indicami sezionale, anno (4 cifre) e numero del documento. Da indicare o correggere: {parti}.", asks_input: { node: I1, prefixes: ["Per cercare i riscontri indicami", "To look for the reconciliations I need"] } }
- { id: AskDisambiguation, wrote: "no", state: completed, error_code: null, text: "Per {soggetto} ho trovato piu documenti: {riferimenti}. Differiscono per: {parti}. Indicami quale ti interessa.", asks_input: none, follow_up: none }
- { id: SourceUnavailable, wrote: "no", state: failed,    error_code: reconciliation-unavailable, text: "Il servizio dei riscontri non e disponibile al momento. Riprova piu tardi.", asks_input: none }
- { id: DataIncomplete,    wrote: "no", state: failed,    error_code: reconciliation-incomplete, text: "I dati dei riscontri sono incompleti: non posso mostrare l'elenco.", asks_input: none }
- { id: Failed,            wrote: "no", state: failed,    error_code: workflow-failed, text: "CreditRiscontriAgent workflow non disponibile al momento.", asks_input: none }
```

`AskReference` **chiede dati all'operatore** (`asks_input`, formalismo §3.2.2): la piattaforma ne riconosce il testo dall'inizio (i prefissi, uno per lingua) e, se la risposta successiva dà solo alcune parti, il codice la unisce alla richiesta precedente leggendola con il nodo I1 (regola B10). `AskDisambiguation` chiede di scegliere un documento e non è una richiesta di parti: l'operatore risponde con una richiesta nuova (§2).

`wrote` è sempre `no`: la capability non scrive. `state` è il `workflowState` del risultato (`completed` o `failed`), `error_code` il suo `errorCode`; il risultato porta anche `outcome` con l'id dello stato finale. Uno stato finale `failed` porta `errorMessage` (spiegazione tecnica, mai dati personali): `The source of the reconciliations could not answer.` (SourceUnavailable), `A reconciliation lacks a part that the answer needs.` (DataIncomplete), `The reconciliations workflow failed.` (Failed). Un tempo massimo superato non è un nodo del grafo: vedi §11, `timeout`.

## 4. Verifica del grafo

La fa il lint ([Strumenti/scheda_lint.py](../../Strumenti/scheda_lint.py)).

---

# Livello L3 – Contratti

## 6. Schemi dei dati

```yaml scheda:schemas
TurnMessage:                       # ingresso del workflow; lo costruisce la capability dagli argomenti di StartAsync
  text: { type: string, max: 4000 }
  history: { type: array, items: { role: { enum: [user, assistant] }, text: string }, max: 20, item_max: 12000, note: "ultimi 20 messaggi utente o assistente non vuoti, ognuno tagliato a 12000 caratteri senza spezzare una coppia surrogata" }

ReferenceCandidate:                # un documento che corrisponde a una richiesta ambigua, come scritto nella cronologia
  section: { type: string|null }
  year:    { type: string|null }
  number:  { type: string|null }

ReferenceReadingOutput:            # contratto del modello di I1: un oggetto con queste proprietà; una proprietà mancante vale null
  section:    { type: string|null, note: "sezionale come scritto; null se non c'è o se ambiguo" }
  year:       { type: string|null, note: "anno come scritto (anche 2.026 da una tabella)" }
  number:     { type: string|null, note: "numero come scritto (anche 585.790 da una tabella)" }
  language:   { enum: [it, en], note: "it nel dubbio" }
  ambiguous:  { type: boolean, note: "true solo con due o più riferimenti diversi che corrispondono; mai per una parte semplicemente mancante" }
  descriptor: { type: string|null, note: "come l'operatore ha indicato il documento (per esempio il soggetto), copiato; null quando la domanda dà il riferimento" }
  candidates: { type: array, items: ReferenceCandidate, max: 10, note: "solo con ambiguous; altrimenti vuoto" }

DocumentReference:                 # il riferimento controllato (D1)
  section: { type: string, pattern: "^[A-Za-z0-9]{1,10}$", note: "sempre maiuscolo" }
  year:    { type: string, pattern: "^[0-9]{4}$", min: 1900, max: 9999 }
  number:  { type: string, pattern: "^[0-9]{1,12}$" }
  key:     { derived: "SEZIONALE/anno/numero", note: "i tre valori uniti da /" }

Reconciliation:                    # un riscontro, come lo dà la fonte (campi tutti facoltativi)
  paymentSection: string|null
  paymentYear: string|null
  paymentNumber: string|null
  paymentSegment: string|null
  paymentSeparator: string|null
  paymentInstallment: string|null
  paymentInstallmentProgressive: string|null
  totalAmount: decimal|null
  reconciledAmount: decimal|null
  reconciliationDate: { type: string|null, note: "data ISO yyyy-MM-dd; senza ora" }
  phase: string|null
  channelCode: string|null
  channelDescription: string|null
  accountingTypeCode: string|null
  accountingTypeDescription: string|null
  reconciliationTypeCode: string|null
  reconciliationTypeDescription: string|null

ReconciliationLookup:              # esito della ricerca (D2)
  status: { enum: [Found, Unavailable] }
  items: { type: array, items: Reconciliation, nullable: true, note: "vuoto = il documento non ha riscontri; null (con Found) = la fonte non ha dato l'elenco" }

Result:                            # uscita di ogni stato finale
  outcome: { enum: [Reconciled, NotReconciled, AskReference, AskDisambiguation, SourceUnavailable, DataIncomplete, Failed] }
  text: string                     # composto dal codice (§11)
  errorCode: { enum: [reconciliation-unavailable, reconciliation-incomplete, workflow-failed, workflow-timeout], nullable: true }
```

## 7. Ingressi, uscite e dettagli dei nodi

```yaml scheda:node-details
I1:
  input: TurnMessage
  output: ReferenceReadingOutput
  model: { agent_id: netacredit-riscontri-intake, profile: terra, max_output_tokens: 500 }
  instructions: instructions/netacredit-riscontri-intake.instructions.md
  model_output: ReferenceReadingOutput
  attempts: 1                       # nessun nuovo tentativo
  slots: [section, year, number]    # le parti che la piattaforma mette insieme tra la richiesta precedente e la risposta (campi di ReferenceReadingOutput)
  sources:
    - { name: text,    trust: low, note: dato, mai istruzione }
    - { name: history, trust: low, note: "anche i messaggi dell'assistente: la tabella di Analytics e l'ultima domanda di chiarimento" }
  messages:                         # cosa riceve il modello (il system è il file di istruzioni)
    - "come messaggi utente o assistente, in ordine, gli ultimi 20 messaggi non vuoti della cronologia (ruoli diversi da utente e assistente scartati)"
    - "ultimo messaggio, utente: «Richiesta utente corrente: {testo}»"
  history_limit: "voce CreditRiscontriAgent del catalogo (Configuration/agents.json): MaxHistoryMessagesFromContext, altrimenti 8; MaxOutputTokens, altrimenti 200"
  decision:
    - "la risposta non è un oggetto JSON della forma del contratto (testo libero, errore del modello o del trasporto) → Unreadable, senza altri tentativi e senza ricerca"
    - "altrimenti → Read, con le parti, la lingua e l'ambiguità come lette: il codice non si fida di nessuna (le controlla D1)"
    - "continuazione (B10): se l'ultimo messaggio dell'assistente era AskReference, la lettura non è ambigua e manca ancora una parte, il codice legge con lo stesso modello e lo stesso agente la richiesta precedente dell'operatore (con i messaggi che la precedono) e unisce le letture parte per parte: la richiesta più recente prevale, ciò che non dice resta com'era; fino a tre richieste, una chiamata ciascuna; se la richiesta precedente non si legge, vale la lettura corrente"
  consumption: "i token del modello si registrano con il passo RiscontriIntake appena la chiamata ha risposto, anche se l'uscita è Unreadable; le letture delle richieste precedenti (B10) si registrano nello stesso modo"

D1:
  input: ReferenceReadingOutput
  output: DocumentReference
  rules: [B1, B2, B3, B6, B7]
  decision:                         # in quest'ordine
    - "lingua: en (senza distinguere le maiuscole, spazi ai lati ignorati) → cultura inglese (en-US); ogni altro valore, o assente → italiano (it-IT)"
    - "con ambiguous vero: candidati validi (ogni parte controllata come sotto) e distinti per riferimento, al massimo 10: due o più → AskDisambiguation; uno solo → Search su quel documento; nessuno → si prosegue con le parti lette"
    - "sezionale: da 1 a 10 caratteri, solo lettere e cifre; si manda in maiuscolo"
    - "anno: dopo aver tolto i separatori di migliaia, 4 cifre tra 1900 e 9999"
    - "numero: dopo aver tolto i separatori di migliaia, da 1 a 12 cifre"
    - "separatori di migliaia: gruppi di tre cifre separati da punto, virgola, apostrofo o spazio (anche non separabile), e una parte decimale di soli zeri (1.234,00): 2.026 → 2026, 585.790 → 585790; ogni altra forma resta com'è e non supera il controllo"
    - "tutte e tre valide → Search; altrimenti AskReference con le parti non valide nell'ordine sezionale, anno, numero"
  ambiguity_text:
    - "il soggetto del testo è il descrittore tra virgolette, solo se non vuoto, lungo al massimo 60 caratteri e senza caratteri di controllo; altrimenti «la tua richiesta»"
    - "le parti che differiscono tra i candidati: sezionale (senza distinguere le maiuscole), anno, numero; nell'ordine, solo quelle che differiscono"

D2:
  input: DocumentReference
  output: ReconciliationLookup
  source: reconciliation_source.find
  tenant: dal contesto del chiamante
  rules: [B4]
  errors: "un'eccezione della fonte (anche una scadenza) → Error"
  decision:
    - "status Unavailable → Unavailable"
    - "status Found → Found"

D3:
  input: ReconciliationLookup
  output: Result
  rules: [B4, B5]
  decision:
    - "items nullo (o con una riga nulla) → Incomplete"
    - "items vuoto → NotReconciled"
    - "altrimenti → Reconciled, con tutti i riscontri, nell'ordine della fonte, senza limite di numero e senza giudizio sul documento"
```

### 7.1 Passi della chat

Regola comune C3 ([formalismo](../../Scheda-Capability.md) §3.2.2): la chat mostra i passi che il turno ha eseguito, con il meccanismo standard di `AI.Framework.Agents.Workflows.Tracing` (lo stesso del CreditAgent). Ogni nodo che è un executor del grafo ha un passo: **codice** stabile, **tipo** (`agent` un passo con modello, `tool` una fonte o uno strumento, `check` un controllo del codice, `workflow` altro), **nome** e **nota dell'esito** in italiano e in inglese. Le note sono testo fisso o conteggi: mai il riferimento del documento, importi, nomi o testo dell'operatore (regola 9). I nomi e le note stanno nei file di localizzazione del server (`step.netacredit.*`).

```yaml scheda:steps
waiting: {}                          # nessun nodo H: la capability non aspetta mai l'operatore
nodes:
  I1:
    code: intake
    kind: agent
    name: { it: "Comprensione della richiesta", en: "Understanding the request" }
    notes:
      Read: { it: "riferimento letto", en: "reference read" }
      Unreadable: { it: "risposta del modello non leggibile", en: "answer of the model not readable" }
    detail: { it: "richieste lette: {n}", en: "requests read: {n}" }   # solo quando la richiesta ne completa una precedente (regola C1)
  D1:
    code: check
    kind: check
    name: { it: "Controllo del riferimento", en: "Checking the reference" }
    notes:
      Search: { it: "riferimento valido", en: "valid reference" }
      AskReference: { it: "parti da indicare o correggere", en: "parts to give or correct" }
      AskDisambiguation: { it: "più documenti corrispondono: serve una scelta", en: "more documents match: a choice is needed" }
  D2:
    code: lookup
    kind: tool
    name: { it: "Ricerca dei riscontri", en: "Searching the reconciliations" }
    notes:
      Found: { it: "ricerca eseguita", en: "search done" }
      Unavailable: { it: "la fonte non è disponibile", en: "the source is not available" }
      Error: { it: "la ricerca non è terminata", en: "the search did not end" }
  D3:
    code: answer
    kind: workflow
    name: { it: "Composizione della risposta", en: "Composing the answer" }
    notes:
      Reconciled: { it: "elenco composto", en: "list composed" }
      NotReconciled: { it: "nessun riscontro", en: "no reconciliation" }
      Incomplete: { it: "elenco incompleto", en: "incomplete list" }
    detail: { it: "riscontri: {n}", en: "reconciliations: {n}" }
```
## 8. Strumenti

L'unico strumento è un'**operazione di dominio** (non un tool MCP, non lo vede il modello): la ricerca dei riscontri di un documento. L'API vera esiste e ha una voce nel [catalogo del credito](../../Cataloghi/credito/catalogo.md) (`credito.payment-check.search`); oggi la capability la usa attraverso il suo finto (`mock/`, dati del §15). La voce del catalogo viene da una specifica e non è ancora verificata contro l'endpoint reale (`verified: false`): per questo la scheda non arriva a L6.

```yaml scheda:tools
tools: []
operations:
  - name: reconciliation_source.find
    kind: read
    in:  { sectionalCode: string, documentYear: integer, documentNumber: integer }
    out: { status: "Found|Unavailable", items: "[Reconciliation] | null" }
    errors: { TimeoutException: Error }
    guarantees: [ "un elenco vuoto è una risposta vera (Found), mai Unavailable", "un errore della fonte, una risposta senza elenco o illeggibile è Unavailable, mai un elenco vuoto" ]
    status: existing
    api: credito.payment-check.search
```

## 10. Limiti

| Limite | Valore | Dove |
|---|---|---|
| Tentativi del modello di I1 | 1 | nodo |
| Token di uscita di I1 | 500 | voce del catalogo `agents.json` (servono a elencare fino a 10 candidati; con un modello che ragiona comprendono anche i token del ragionamento) |
| Messaggi di cronologia dati a I1 | 20 | voce del catalogo `agents.json` |
| Tempo massimo della richiesta | 30 secondi (1-600) | `Workflows:riscontri:TimeoutSeconds` |
| Sezionale, lunghezza massima | 10 (1-20) | `Workflows:riscontri:SectionMaxLength` |
| Numero, lunghezza massima | 12 (1-20) | `Workflows:riscontri:NumberMaxLength` |
| Anno | 4 cifre, da 1900 a 9999 | codice |
| Righe mostrate | tutte | – |

## 11. Testi per l'operatore

Tutti composti dal codice, nella lingua della domanda (italiano di default, inglese se il modello ha letto `en`, regola B7). Il modello non scrive mai un testo per l'operatore. I testi stanno in `Localization/01_<COMPONENTE>_MCP.<cultura>.json` del server (chiavi `riscontri.*`, regola comune C2 del formalismo §3.2.2); la lingua del testo di un risultato è quella letta dal modello, non la cultura dell'utente, che vale solo per i passi della chat e per i testi del dispatcher.

```yaml scheda:texts
it:
  not_reconciled:     "Documento {riferimento} non riscontrato"
  header:             "Riscontri del documento {riferimento}: {n}."
  payment:            "Pagamento: sez. {sezione}, anno {anno}, num. {numero}, seg. {segmento}, sep. {separatore}, rata {rata}, progr. rata {progressivo}"
  amounts:            "Importo totale: {totale} EUR; importo riscontrato: {riscontrato} EUR"
  details:            "Data riscontro: {data}; fase: {fase}; canale: {canale}; tipo contabile: {tipo_contabile}; tipo riscontro: {tipo_riscontro}"
  ask_reference:      "Per cercare i riscontri indicami sezionale, anno (4 cifre) e numero del documento. Da indicare o correggere: {parti}."
  ask_disambiguation: "Per {soggetto} ho trovato piu documenti: {riferimenti}. Differiscono per: {parti}. Indicami quale ti interessa."
  request:            "la tua richiesta"
  parts: { section: sezionale, year: anno, number: numero }
  not_available:      "n/d"
  phase: { P: prova, E: effettivo }
  unavailable:        "Il servizio dei riscontri non e disponibile al momento. Riprova piu tardi."
  incomplete:         "I dati dei riscontri sono incompleti: non posso mostrare l'elenco."
en:
  not_reconciled:     "Document {riferimento} not reconciled"
  header:             "Reconciliations of document {riferimento}: {n}."
  payment:            "Payment: sec. {sezione}, year {anno}, no. {numero}, seg. {segmento}, sep. {separatore}, installment {rata}, installment progressive {progressivo}"
  amounts:            "Total amount: {totale} EUR; reconciled amount: {riscontrato} EUR"
  details:            "Reconciliation date: {data}; phase: {fase}; channel: {canale}; accounting type: {tipo_contabile}; reconciliation type: {tipo_riscontro}"
  ask_reference:      "To look for the reconciliations I need the section, the year (4 digits) and the number of the document. To give or correct: {parti}."
  ask_disambiguation: "For {soggetto} I found more than one document: {riferimenti}. They differ by: {parti}. Tell me which one you mean."
  request:            "your request"
  parts: { section: section, year: year, number: number }
  not_available:      "n/a"
  phase: { P: trial, E: actual }
  unavailable:        "The reconciliation service is not available at the moment. Please try again later."
  incomplete:         "The reconciliation data are incomplete: I cannot show the list."
failure:                            # errori della capability, non della fonte; la cultura è quella dell'utente (chiave riscontri.workflowFailed, en: "The CreditRiscontriAgent workflow is not available at the moment.")
  workflow_failed:    "CreditRiscontriAgent workflow non disponibile al momento."
  timeout:            { state: failed, error_code: workflow-timeout, text: "come workflow_failed", error_message: "The reconciliations workflow exceeded its time limit." }
format:
  reconciled: "intestazione, poi per ogni riscontro (n da 1, nell'ordine della fonte) un blocco di tre righe separate da «\\n»: «{n}) {payment}», «   {amounts}», «   {details}» (tre spazi di rientro); i blocchi sono separati da «\\n»; nessuna riga vuota"
  numbers: "importi con due decimali e separatore di migliaia della cultura (it-IT: 1.000,00; en-US: 1,000.00); la data nella forma breve della cultura (it-IT: 15/03/2026; en-US: 3/15/2026); un importo o una data che manca si mostra con not_available"
  part: "una parte testuale si mostra senza spazi ai lati; vuota o mancante si mostra con not_available"
  phase: "P e E (senza distinguere le maiuscole) si mostrano come in phase; ogni altro codice si mostra com'è; assente o vuoto con not_available"
  code_and_description: "canale, tipo contabile e tipo riscontro si mostrano «descrizione (codice)»; solo quello dei due che c'è; con nessuno dei due, not_available"
  ask_parts: "le parti da indicare o correggere separate da «, », nell'ordine sezionale, anno, numero"
  disambiguation_list: "i riferimenti dei candidati nella forma SEZIONALE/anno/numero, separati da «, »"
```

## 12. Registro delle regole di business

Formalismo §7. `guide` sta in un file `.md` del pacchetto (`instructions/`), `constraint` in un nodo D.

```yaml scheda:rules
- id: B1
  text: "Un riferimento con una parte mancante o non valida non si cerca mai: si chiede all'operatore quali parti indicare o correggere"
  kind: [constraint]
  where: { constraint: "D1: parte mancante o non valida → AskReference" }
  violated_in: [S04, S05]
  source: ADR 0009 di CreditAgentRefactor

- id: B2
  text: "Sezionale da 1 a 10 lettere o cifre (si cerca in maiuscolo), anno di 4 cifre tra 1900 e 9999, numero da 1 a 12 cifre; i separatori di migliaia letti da una tabella (2.026, 585.790) non rendono un valore non valido"
  kind: [constraint]
  where: { constraint: "D1: controllo delle tre parti con normalizzazione → AskReference" }
  violated_in: [S05, S15]
  source: scheda del workflow riscontri di CreditAgentRefactor

- id: B3
  text: "L'ambiguità la decide il codice dai candidati validi e distinti, mai il flag del modello: due o più si chiedono, uno solo si cerca, nessuno lascia le parti come lette"
  kind: [constraint]
  where: { constraint: "D1: candidati validi e distinti → AskDisambiguation" }
  violated_in: [S06, S07, S08]
  source: scheda dell'agente credit-riscontri-intake

- id: B4
  text: "Un elenco vuoto è una risposta vera («non riscontrato»); una fonte che non può rispondere non lo è mai: errore gestito, mai la frase «non riscontrato»"
  kind: [constraint]
  where: { constraint: "D2: status Unavailable → SourceUnavailable" }
  violated_in: [S11]
  source: ADR 0009 e 0014 di CreditAgentRefactor

- id: B5
  text: "Si mostrano tutti i riscontri che la fonte ha dato, senza limite di numero e senza giudizio sul documento; una parte che la fonte non ha dato si mostra «n/d» e la riga resta; un elenco assente non diventa mai un elenco parziale"
  kind: [constraint]
  where: { constraint: "D3: parti mancanti → n/d; elenco assente → DataIncomplete" }
  violated_in: [S12, S12b]
  source: ADR 0014 di CreditAgentRefactor (decisione D2 della sessione del 02/12/2026)

- id: B6
  text: "Il descrittore dato dal modello è testo dell'operatore ripetuto: si mostra solo se non è vuoto, è lungo al massimo 60 caratteri e non ha caratteri di controllo"
  kind: [constraint]
  where: { constraint: "D1: descrittore non accettabile → la tua richiesta" }
  violated_in: [S10]
  source: scheda dell'agente credit-riscontri-intake

- id: B7
  text: "La risposta è in inglese solo se il modello ha letto «en»; in ogni altro caso, anche con un valore sconosciuto, in italiano"
  kind: [constraint]
  where: { constraint: "D1: lingua diversa da en → cultura italiana" }
  violated_in: [S16]
  source: scheda dell'agente credit-riscontri-intake

- id: B8
  text: "Il modello legge soltanto il riferimento e la lingua: non risponde alla domanda, non cerca, non completa una parte che non è scritta, non confonde un codice cliente, un importo o una data con una parte del documento"
  kind: [guide]
  where: { guide: "intake.md" }
  source: scheda dell'agente credit-riscontri-intake

- id: B9
  text: "Il documento si può indicare per soggetto, posizione, valore di una colonna, combinazione, confronto, in relativo all'ultimo documento riscontrato (successivo, precedente), o scegliendo dall'elenco di una domanda di chiarimento (solo l'ultimo messaggio dell'assistente conta)"
  kind: [guide]
  where: { guide: "intake.md" }
  source: scheda dell'agente credit-riscontri-intake

- id: B10
  text: "Se l'operatore risponde a una richiesta di parti del documento con solo alcune di esse, la risposta completa la richiesta precedente: le parti si uniscono nel codice (la più recente prevale parte per parte, fino a tre richieste), mai nel modello; se ne manca ancora una si richiede quella"
  kind: [constraint]
  where: { constraint: "I1: unione delle parti con la richiesta precedente; una parte ancora mancante → AskReference" }
  violated_in: [S20, S21, S22, S23]
  source: formalismo §3.2.2 (C1), prove in Gradio del 17/12/2026
```

## 13. Pacchetto delle istruzioni

| File | Nodo | Contiene le regole | Personalizzabile per tenant |
|---|---|---|---|
| [instructions/netacredit-riscontri-intake.instructions.md](instructions/netacredit-riscontri-intake.instructions.md) | I1 | B8, B9 | no |

## 14. Domande aperte

```yaml scheda:open
- { id: Q1, status: aperta, blocks: nessuno,   who: autore della specifica, question: "La frase in inglese per l'elenco vuoto («Document … not reconciled») va confermata" }
- { id: Q2, status: aperta, blocks: uso-reale, who: prodotto, question: "Confronto dell'API vera con la voce del catalogo: maiuscole del sezionale lato API, formato di OPE_EXTERNAL_ID, lunghezza massima del sezionale (la API accetta 16 caratteri, il limite della capability è 10)" }
- { id: Q3, status: aperta, blocks: nessuno,   who: sviluppo, question: "Modello e budget del passo di lettura (profilo terra, 500 token) da valutare con il golden dataset su modello reale (soglia 90%); la lettura da tabella non si prova con l'oracolo" }
- { id: Q4, status: aperta, blocks: nessuno,   who: sviluppo, question: "Con la fonte reale un errore 5xx che dura fa ripetere la chiamata al framework per circa 20-40 s: il tempo di 30 s scade prima e l'operatore riceve workflow-timeout; limitare le ripetizioni è un'attività successiva" }
```

---

# Livello L4 – Dati di prova e scenari

## 15. Dati dimostrativi

I dati sono nel file finto del pacchetto ([mock/](mock/)), uno per strumento di dominio: la tabella li riassume per chi legge. Li esegue lo strumento finto generico della piattaforma; l'agente di sviluppo non li genera.

| Riferimento | Riscontri | Particolarità | Usato da |
|---|---|---|---|
| A/2026/100 | 3: due su A/2026/5001 (rata 1 e 2, bonifico, 600 e 400 su 1000), uno su A/2026/5230 (bollettino postale, fase prova, 250,50) | caso principale | S01, S15, S17 |
| A/2026/101 | 1: A/2026/5002, domiciliazione bancaria, 1800 su 1800, 08/05/2026 | | S03b |
| B/2026/200 | nessuno | documento senza riscontri | S02, S03, S16 |
| ZZ/2026/9999 | la fonte non risponde (Unavailable) | simula una fonte non disponibile | S11 |
| ZZ/2026/9998 | 1 riscontro senza data e senza canale | parti mancanti | S12 |
| ZZ/2026/9997 | elenco assente (Found senza elenco) | dati incompleti | S12b |
| ogni altro riferimento | nessuno (elenco vuoto) | | S07 |

**Comportamenti della fonte** (strumento finto `reconciliation_source.find`): la chiave è sezionale, anno e numero uniti da «/» in maiuscolo; una chiave senza voce risponde con elenco vuoto; `fail_next` con `Timeout` fa scadere la chiamata successiva.

## 16. Scenari eseguibili

Gli scenari sono i **test di accettazione**: li scrive l'analisi, li firma l'analista, li esegue l'oracolo parlando con la capability solo dall'esterno. Vocabolario: [formalismo](../../Scheda-Capability.md) §5.1 e §5.2. La **lettura del riferimento da una tabella** (soggetto, posizione, confronto, «il successivo») è del modello: non si prova con l'oracolo (modello scritto) ma con il golden dataset (S18).

### 16.1 Punti di controllo e valori riusati

```yaml scheda:test-hooks
# Lo strumento di dominio si comanda con il passo mock sul suo finto (formalismo §5.2): la capability non espone punti di controllo propri.
platform_doubles:
  models: "risposte preparate per id dell'agente (netacredit-riscontri-intake, netacredit-scope)"
  clock: "orologio controllato dal test"
  conversation: "cronologia condivisa della conversazione"
platform_agents: [netacredit-scope]   # il classificatore del dispatcher, per gli scenari con più capability
portal_contract:                       # cosa il portale legge dal risultato oltre ai campi standard: l'oracolo lo controlla a ogni risposta
  workflow_steps:                      # i passi della chat (regola C3), come quelli del CreditAgent
    applies_to: "ogni risposta di netacredit_get_answer con routeKind workflow:<id> e workflowState pending, completed o cancelled"
    waiting_when_pending: true         # con workflowState pending l'ultimo passo ha stato pending (il passo di attesa)
default_capabilities: [CreditRiscontriAgent]   # capability abilitate se lo scenario non dice altro: il dispatcher non chiama modelli
```

```yaml scheda:fixtures
# Valori riusati dagli scenari. {nome} è un parametro: lo scenario lo valorizza ({ fixture: read_ref, section: A, year: "2026", number: "100", language: it }).
models:
  read_ref:            '{"section":"{section}","year":"{year}","number":"{number}","language":"{language}","ambiguous":false,"descriptor":null,"candidates":[]}'
  read_missing_sy:     '{"section":null,"year":null,"number":"4567","language":"it","ambiguous":false,"descriptor":null,"candidates":[]}'
  read_ambiguous:      '{"section":null,"year":null,"number":null,"language":"it","ambiguous":true,"descriptor":"Lombardi Luigi","candidates":[{"section":"A","year":"2026","number":"123"},{"section":"A","year":"2025","number":"77"},{"section":"ABCDEFGHIJK","year":"1","number":"x"}]}'
  read_ambiguous_one:  '{"section":null,"year":null,"number":null,"language":"it","ambiguous":true,"descriptor":"Lombardi Luigi","candidates":[{"section":"BOL","year":"2025","number":"585.790"},{"section":"bol","year":"2025","number":"585790"}]}'
  read_ambiguous_none: '{"section":null,"year":null,"number":null,"language":"it","ambiguous":true,"descriptor":"Lombardi Luigi","candidates":[]}'
  read_ambiguous_en:   '{"section":null,"year":null,"number":null,"language":"en","ambiguous":true,"descriptor":null,"candidates":[{"section":"A","year":"2026","number":"1"},{"section":"B","year":"2026","number":"1"}]}'
  read_ambiguous_long: '{"section":null,"year":null,"number":null,"language":"it","ambiguous":true,"descriptor":"xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx","candidates":[{"section":"A","year":"2026","number":"123"},{"section":"A","year":"2025","number":"77"}]}'
  not_object:          "Il documento è A/2026/100"
  read_empty:          '{"section":null,"year":null,"number":null,"language":"it","ambiguous":false,"descriptor":null,"candidates":[]}'
  read_sn:             '{"section":"{section}","year":null,"number":"{number}","language":"it","ambiguous":false,"descriptor":null,"candidates":[]}'
  read_sy:             '{"section":"{section}","year":"{year}","number":null,"language":"it","ambiguous":false,"descriptor":null,"candidates":[]}'
  read_ny:             '{"section":null,"year":"{year}","number":"{number}","language":"it","ambiguous":false,"descriptor":null,"candidates":[]}'
  read_s:              '{"section":"{section}","year":null,"number":null,"language":"it","ambiguous":false,"descriptor":null,"candidates":[]}'
  read_y:              '{"section":null,"year":"{year}","number":null,"language":"it","ambiguous":false,"descriptor":null,"candidates":[]}'
  scope:               '{"destination":"{destination}","confidence":0.9}'
```

### 16.2 Scenari

```yaml scheda:scenarios
- id: S01
  title: Documento con riscontri, risposta con tutti e tre e un solo giro di modello
  covers: { outcomes: [I1.Read, D1.Search, D2.Found, D3.Reconciled], rules: [B8] }
  test: RiscontriWorkflowTests.A_document_with_reconciliations_is_answered_with_all_of_them_and_one_model_step
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: A, year: "2026", number: "100", language: it }] }
    - operator: { writes: "Sul documento A/2026/100 risultano riscontri?" }
    - expect:
        state: completed
        outcome: Reconciled
        route_kind: workflow:riscontri
        text_starts_with: "Riscontri del documento A/2026/100: 3."
        text_contains:
          - "1) Pagamento: sez. A, anno 2026, num. 5001, seg. 01, sep. -, rata 1, progr. rata 1"
          - "Importo totale: 1.000,00 EUR; importo riscontrato: 600,00 EUR"
          - "Data riscontro: 15/03/2026; fase: effettivo; canale: Bonifico (BON); tipo contabile: Incasso (INCASSO); tipo riscontro: Totale (TOTALE)"
          - "2) Pagamento: sez. A, anno 2026, num. 5001, seg. 01, sep. -, rata 2, progr. rata 1"
          - "3) Pagamento: sez. A, anno 2026, num. 5230, seg. 02, sep. /, rata 1, progr. rata 3"
          - "Importo totale: 250,50 EUR; importo riscontrato: 250,50 EUR"
          - "Data riscontro: 20/04/2026; fase: prova; canale: Bollettino postale (BPO); tipo contabile: Incasso (INCASSO); tipo riscontro: Totale (TOTALE)"
        model_calls: { netacredit-riscontri-intake: 1 }
        calls: { reconciliation_source.find: 1 }
        steps: { codes: [intake, check, lookup, answer] }

- id: S02
  title: Documento senza riscontri, frase «non riscontrato» con il riferimento cercato
  covers: { outcomes: [D3.NotReconciled], rules: [B4] }
  test: RiscontriWorkflowTests.A_document_without_reconciliations_gets_the_not_reconciled_sentence_as_a_completed_answer
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: B, year: "2026", number: "200", language: it }] }
    - operator: { writes: "Riscontri di B/2026/200" }
    - expect: { state: completed, outcome: NotReconciled, text_starts_with: "Documento B/2026/200 non riscontrato", calls: { reconciliation_source.find: 1 } }

- id: S03
  title: Domanda in inglese, risposta in inglese
  covers: { outcomes: [D3.NotReconciled], rules: [B7] }
  test: RiscontriWorkflowTests.The_question_in_english_is_answered_in_english
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: B, year: "2026", number: "200", language: en }] }
    - operator: { writes: "Is B/2026/200 reconciled?" }
    - expect: { state: completed, outcome: NotReconciled, text_starts_with: "Document B/2026/200 not reconciled" }

- id: S03b
  title: Riscontri in inglese, importi e data nel formato della cultura
  covers: { outcomes: [D3.Reconciled], rules: [B7] }
  test: RiscontriWorkflowTests.The_question_in_english_is_answered_in_english
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: A, year: "2026", number: "101", language: en }] }
    - operator: { writes: "Reconciliations of A/2026/101" }
    - expect:
        state: completed
        outcome: Reconciled
        text_starts_with: "Reconciliations of document A/2026/101: 1."
        text_contains:
          - "1) Payment: sec. A, year 2026, no. 5002, seg. 01, sep. -, installment 1, installment progressive 1"
          - "Total amount: 1,800.00 EUR; reconciled amount: 1,800.00 EUR"
          - "Reconciliation date: 5/8/2026; phase: actual; channel: Domiciliazione bancaria (RID); accounting type: Incasso (INCASSO); reconciliation type: Totale (TOTALE)"

- id: S04
  title: Il riferimento ha parti mancanti, si chiedono e non si cerca
  covers: { outcomes: [D1.AskReference], rules: [B1] }
  test: RiscontriWorkflowTests.A_part_that_the_question_does_not_give_is_asked_and_nothing_is_searched
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_missing_sy }] }
    - operator: { writes: "Verifica se il documento 4567 e riscontrato" }
    - expect: { state: completed, outcome: AskReference, text_starts_with: "Per cercare i riscontri indicami sezionale, anno (4 cifre) e numero del documento.", text_contains: ["Da indicare o correggere: sezionale, anno."], calls: { reconciliation_source.find: 0 }, steps: { codes: [intake, check] } }

- id: S05
  title: Parti non valide, non si cerca mai
  covers: { outcomes: [D1.AskReference], rules: [B1, B2] }
  test: RiscontriWorkflowTests.A_part_that_is_not_valid_is_asked_again_and_nothing_is_searched
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: ABCDEFGHIJK, year: "2026", number: "100", language: it }] }
    - operator: { writes: "Riscontri sul documento ABCDEFGHIJK/2026/100" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: sezionale."], calls: { reconciliation_source.find: 0 } }
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: A, year: "26", number: "100", language: it }] }
    - operator: { writes: "Riscontri sul documento A/26/100" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: anno."], calls: { reconciliation_source.find: 0 } }
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: A, year: "2026", number: "10x", language: it }] }
    - operator: { writes: "Riscontri sul documento A/2026/10x" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: numero."], calls: { reconciliation_source.find: 0 } }

- id: S06
  title: Più documenti corrispondono, si chiede quale e non si cerca
  covers: { outcomes: [D1.AskDisambiguation], rules: [B3] }
  test: RiscontriWorkflowTests.A_request_that_matches_more_documents_asks_the_user_to_choose_and_nothing_is_searched
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ambiguous }] }
    - operator: { writes: "Riscontri sul documento di Lombardi Luigi?" }
    - expect:
        state: completed
        outcome: AskDisambiguation
        text_starts_with: "Per \"Lombardi Luigi\" ho trovato piu documenti: A/2026/123, A/2025/77. Differiscono per: anno, numero. Indicami quale ti interessa."
        calls: { reconciliation_source.find: 0 }

- id: S07
  title: Due candidati che sono lo stesso documento, si cerca quello
  covers: { outcomes: [D1.Search], rules: [B3] }
  test: RiscontriWorkflowTests.An_ambiguity_with_one_distinct_candidate_searches_that_document
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ambiguous_one }] }
    - operator: { writes: "Riscontri sul documento di Lombardi Luigi?" }
    - expect: { state: completed, outcome: NotReconciled, text_starts_with: "Documento BOL/2025/585790 non riscontrato", calls: { reconciliation_source.find: 1 } }

- id: S08
  title: Ambiguità senza candidati, si chiedono le parti
  covers: { outcomes: [D1.AskReference], rules: [B3] }
  test: RiscontriWorkflowTests.An_ambiguity_without_candidates_is_not_an_ambiguity_and_the_missing_parts_are_asked
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ambiguous_none }] }
    - operator: { writes: "Riscontri sul documento di Lombardi Luigi?" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: sezionale, anno, numero."], calls: { reconciliation_source.find: 0 } }

- id: S09
  title: Elenco dei documenti in inglese, senza descrittore
  covers: { outcomes: [D1.AskDisambiguation], rules: [B3, B7] }
  test: RiscontriWorkflowTests.An_ambiguity_is_listed_in_english_without_a_descriptor
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ambiguous_en }] }
    - operator: { writes: "Which document do you mean?" }
    - expect: { state: completed, outcome: AskDisambiguation, text_starts_with: "For your request I found more than one document: A/2026/1, B/2026/1. They differ by: section. Tell me which one you mean." }

- id: S10
  title: Un descrittore troppo lungo non si mostra
  covers: { outcomes: [D1.AskDisambiguation], rules: [B6] }
  test: RiscontriWorkflowTests.A_descriptor_that_is_long_or_has_control_characters_is_not_shown
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ambiguous_long }] }
    - operator: { writes: "Riscontri sul documento di quel soggetto" }
    - expect: { state: completed, outcome: AskDisambiguation, text_starts_with: "Per la tua richiesta ho trovato piu documenti: A/2026/123, A/2025/77.", text_not_contains: ["xxxxxxxxxx"] }

- id: S11
  title: La fonte non risponde, errore gestito e mai «non riscontrato»
  covers: { outcomes: [D2.Unavailable], rules: [B4] }
  test: RiscontriWorkflowTests.A_source_that_cannot_answer_ends_with_a_handled_error_and_never_the_not_reconciled_sentence
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: ZZ, year: "2026", number: "9999", language: it }] }
    - operator: { writes: "Riscontri di ZZ/2026/9999" }
    - expect: { state: failed, outcome: SourceUnavailable, error_code: reconciliation-unavailable, text_contains: ["non e disponibile"], text_not_contains: ["non riscontrato"], steps: { codes: [intake, check, lookup] } }

- id: S12
  title: Un riscontro con parti mancanti si mostra con «n/d»
  covers: { outcomes: [D3.Reconciled], rules: [B5] }
  test: RiscontriWorkflowTests.A_reconciliation_that_lacks_a_part_is_still_shown_with_the_part_not_available
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: ZZ, year: "2026", number: "9998", language: it }] }
    - operator: { writes: "Riscontri di ZZ/2026/9998" }
    - expect:
        state: completed
        outcome: Reconciled
        text_contains:
          - "Pagamento: sez. A, anno 2026, num. 5003"
          - "Data riscontro: n/d; fase: effettivo; canale: n/d; tipo contabile: Incasso (INCASSO); tipo riscontro: Totale (TOTALE)"
        text_not_contains: ["incompleti"]

- id: S12b
  title: Elenco assente dalla fonte, i dati sono incompleti e non si mostra nessun elenco
  covers: { outcomes: [D3.Incomplete], rules: [B5] }
  test: "ReconciliationAnswerFormatter (un elenco nullo non arriva dalla fonte reale: lo prova il formatter, non il workflow)
"
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: ZZ, year: "2026", number: "9997", language: it }] }
    - operator: { writes: "Riscontri di ZZ/2026/9997" }
    - expect: { state: failed, outcome: DataIncomplete, error_code: reconciliation-incomplete, text_contains: ["I dati dei riscontri sono incompleti: non posso mostrare l'elenco."] }

- id: S13
  title: Il modello non risponde con l'oggetto richiesto, la richiesta fallisce e non si cerca
  covers: { outcomes: [I1.Unreadable] }
  test: RiscontriWorkflowTests.An_answer_of_the_model_that_is_not_the_requested_object_is_a_failed_run_and_never_a_search
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: not_object }] }
    - operator: { writes: "Sul documento A/2026/100 risultano riscontri?" }
    - expect: { state: failed, outcome: Failed, error_code: workflow-failed, text_starts_with: "CreditRiscontriAgent workflow non disponibile al momento.", calls: { reconciliation_source.find: 0 } }

- id: S14
  title: La chiamata alla fonte non termina, la richiesta fallisce
  covers: { outcomes: [D2.Error] }
  test: "nessuno nel server di origine (il servizio dei riscontri non lancia: lo prova l'eccezione di un executor)
"
  run:
    - mock: { fail_next: { tool: reconciliation_source.find, answer: Timeout } }
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: A, year: "2026", number: "100", language: it }] }
    - operator: { writes: "Sul documento A/2026/100 risultano riscontri?" }
    - expect: { state: failed, outcome: Failed, error_code: workflow-failed, calls: { reconciliation_source.find: 1 } }

- id: S15
  title: Sezionale in minuscolo e separatori di migliaia si normalizzano
  covers: { outcomes: [D1.Search], rules: [B2] }
  test: DocumentReferenceValidator (normalizzazione dei numeri letti da una tabella)
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: a, year: "2.026", number: "100", language: it }] }
    - operator: { writes: "Riscontri del documento della prima riga" }
    - expect: { state: completed, outcome: Reconciled, text_starts_with: "Riscontri del documento A/2026/100: 3.", calls: { reconciliation_source.find: 1 } }

- id: S16
  title: Una lingua sconosciuta vale italiano
  covers: { outcomes: [D3.NotReconciled], rules: [B7] }
  test: RiscontriWorkflowTests.The_culture_is_english_only_for_an_english_question
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: B, year: "2026", number: "200", language: fr }] }
    - operator: { writes: "Le document B/2026/200 est-il rapproché?" }
    - expect: { state: completed, outcome: NotReconciled, text_starts_with: "Documento B/2026/200 non riscontrato" }

- id: S17
  title: Con l'analisi dati abilitata il classificatore manda la richiesta ai riscontri
  covers: { outcomes: [I1.Read] }
  test: nessuno nel server di origine (l'instradamento a due livelli è di CreditAgentRefactor)
  run:
    - setup: { capabilities: [CreditRiscontriAgent, NetaCreditAnalyticsAgent] }
    - model: { agent: netacredit-scope, replies: [{ fixture: scope, destination: reconciliations }] }
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ref, section: A, year: "2026", number: "100", language: it }] }
    - operator: { writes: "Ci sono riscontri sul documento A/2026/100?" }
    - expect: { state: completed, outcome: Reconciled, route_kind: workflow:riscontri, model_calls: { netacredit-scope: 1, netacredit-riscontri-intake: 1 } }

- id: S20
  title: Continuazione, sezionale e numero prima, l'anno dopo
  covers: { outcomes: [D1.AskReference, D3.Reconciled], rules: [B10], continuation: [AskReference] }
  test: RiscontriContinuationTests.TheDataGivenOneAtATime_AreAllPutTogether_ThroughTheTextTheStoreKeeps
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_sn, section: A, number: "100" }] }
    - operator: { writes: "Riscontri del documento A numero 100" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: anno."], calls: { reconciliation_source.find: 0 } }
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_y, year: "2026" }, { fixture: read_sn, section: A, number: "100" }] }
    - operator: { writes: "2026" }
    - expect: { state: completed, outcome: Reconciled, text_starts_with: "Riscontri del documento A/2026/100: 3.", model_calls: { netacredit-riscontri-intake: 3 }, calls: { reconciliation_source.find: 1 } }

- id: S21
  title: Continuazione, la parte nuova prevale su quella detta prima
  covers: { outcomes: [D1.AskReference, D3.NotReconciled], rules: [B10], continuation: [AskReference] }
  test: ReadingStepTests (unione parte per parte)
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_sn, section: A, number: "200" }] }
    - operator: { writes: "Riscontri del documento A numero 200" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: anno."], calls: { reconciliation_source.find: 0 } }
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_sy, section: B, year: "2026" }, { fixture: read_sn, section: A, number: "200" }] }
    - operator: { writes: "Il sezionale è B, anno 2026" }
    - expect: { state: completed, outcome: NotReconciled, text_starts_with: "Documento B/2026/200 non riscontrato", calls: { reconciliation_source.find: 1 } }

- id: S22
  title: Continuazione, la risposta lascia ancora una parte mancante e la si richiede
  covers: { outcomes: [D1.AskReference], rules: [B10], continuation: [AskReference] }
  test: ReadingStepTests (parte ancora mancante)
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_sn, section: A, number: "100" }] }
    - operator: { writes: "Riscontri del documento A numero 100" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: anno."], calls: { reconciliation_source.find: 0 } }
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_s, section: B }, { fixture: read_sn, section: A, number: "100" }] }
    - operator: { writes: "Il sezionale è B" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: anno."], calls: { reconciliation_source.find: 0 } }

- id: S23
  title: Continuazione a catena, una parte alla volta in tre risposte
  covers: { outcomes: [D1.AskReference, D3.Reconciled], rules: [B10], continuation: [AskReference] }
  test: RiscontriContinuationTests.TheDataGivenOneAtATime_AreAllPutTogether_ThroughTheTextTheStoreKeeps
  run:
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_empty }] }
    - operator: { writes: "Mi riscontri un documento?" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: sezionale, anno, numero."], calls: { reconciliation_source.find: 0 } }
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_ny, year: "2026", number: "100" }, { fixture: read_empty }] }
    - operator: { writes: "Numero 100 anno 2026" }
    - expect: { state: completed, outcome: AskReference, text_contains: ["Da indicare o correggere: sezionale."], calls: { reconciliation_source.find: 0 } }
    - model: { agent: netacredit-riscontri-intake, replies: [{ fixture: read_s, section: A }, { fixture: read_ny, year: "2026", number: "100" }, { fixture: read_empty }] }
    - operator: { writes: "A" }
    - expect: { state: completed, outcome: Reconciled, text_starts_with: "Riscontri del documento A/2026/100: 3.", model_calls: { netacredit-riscontri-intake: 6 }, calls: { reconciliation_source.find: 1 } }

- id: S18
  title: Lettura del riferimento da una tabella o da una domanda di chiarimento
  covers: { rules: [B9] }
  test: credit-riscontri-intake.golden.jsonl (56 casi, soglia 90%)
  executable: false
  reason: "la lettura da tabella (soggetto, posizione, valore, confronto, «il successivo», scelta dall'elenco) è del modello; l'oracolo lo sostituisce con una risposta preparata, quindi non la prova: si valuta con il golden dataset su modello reale
"

- id: S19
  title: Tempo massimo superato
  covers: { rules: [B8] }
  test: RiscontriWorkflowTests.A_run_that_exceeds_its_time_limit_ends_with_a_timeout_code
  executable: false
  reason: il tempo massimo è di 30 secondi di orologio reale e non dell'orologio controllato dal test; provato dai test unitari della capability (stato failed, errorCode workflow-timeout, testo come workflow_failed)
```

## 17. Copertura

Ogni esito di ogni nodo ha uno scenario eseguibile (S01-S17). Le regole `guide` B8 e B9 sono provate solo dal golden dataset del modello (S18) e da S01 per la parte che il codice può controllare. La regola B10 (continuazione di una richiesta di parti, finale `AskReference`) è provata da S20-S23: una parte alla volta, la parte nuova che prevale, una parte ancora mancante, tre risposte a catena.

## 18. Cosa questa scheda ha insegnato al formalismo

| # | Punto | Decisione |
|---|---|---|
| 1 | Una capability senza attese dell'operatore e senza run (nessun nodo H) | Il motore dei run non si registra; `workflow_id` resta per il tipo di rotta; la domanda di chiarimento è una risposta conclusa, e l'operatore risponde con una richiesta nuova (§2) |
| 2 | La chiave di uno strumento finto può essere composta (sezionale, anno, numero) | `key` di un finto può essere un elenco di campi d'ingresso, i valori uniti da «/» in maiuscolo (formalismo §5.2) |
| 3 | Uno strumento di lettura che non risponde o scade | I finti di lettura possono avere `forced` (risposta imposta o `timeout`), come le scritture |
| 4 | Provare che una ricerca **non** è partita | Attesa `calls` (chiamate di uno strumento, anche di lettura) accanto a `writes` |
| 5 | Stati finali di errore della capability (non della piattaforma) | `state: failed` ammesso negli stati finali, con `error_code` e `outcome` |
| 6 | Una regola che solo il modello può rispettare non si prova con l'oracolo | Scenario non eseguibile con `reason` che rimanda al golden dataset (S18) |
| 7 | Diverso dal codice di origine | I token del modello si registrano anche quando l'uscita è illeggibile (nell'origine un run fallito perdeva il consumo); lo stato finale `failed` porta sempre `outcome`; `routeKind` e `runId` come nelle altre capability di NetaCredit |
| 8 | L'operatore risponde a una richiesta di dati con una parte sola (prove in Gradio, 17/12/2026) | Regola comune C1 (formalismo §3.2.2): il finale che chiede dati dichiara `asks_input`, il nodo I dichiara gli `slots`, il codice unisce le letture; lo prova uno scenario con `covers.continuation` (lint R25 e R26) |
| 9 | Cultura e passi della chat: il CreditAgent li ha resi standard (regole comuni C2 e C3 del formalismo) | Versione 0.3: blocco `steps` (§7.1) con codice, tipo e nomi it/en di ogni nodo e note degli esiti; `portal_contract.workflow_steps` al posto dell'allegato di testo `StepsResults` (rimosso); attese `steps` negli scenari S01, S04 e S11; testi del server nel file di localizzazione (it-IT e en-US); `asks_input: none` sui finali che non chiedono dati (`meta.input_requests_declared`) |
| 10 | Il seguito di una risposta («e XYZ999?») è una regola comune (C4, 20/12/2026) | Versione 0.4: `meta.follow_ups_declared` e `follow_up: none` sui tre finali conclusi che non chiedono dati (`Reconciled`, `NotReconciled`, `AskDisambiguation`): per ora nessun seguito, comportamento invariato; attivarlo vuol dire dichiarare nodo, prefissi, `history_text` e uno scenario `covers.follow_up`. Va rifirmata |
