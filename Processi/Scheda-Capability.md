# Scheda di capability – formalismo

Specifica della scheda che **NAI_Analysis_Agent** produce e **NAI_Development_Agent** consuma (vedi [Harness-Due-Agenti](Harness-Due-Agenti.md)). Bozza 1 (11/12/2026), ricavata da ciò che serve per scrivere NetaCredit. Il [template di processo](Template/Scheda-Processo.md) resta lo strumento per l'intervista con un operatore; questa scheda ne è l'evoluzione **leggibile da un programma**.

## 1. Forma fisica (proposta)

Un file per capability: `<capability>.scheda.md`, più una cartella `instructions/` con i file `.md` dei nodi I e R, scritti dall'agente di analisi (§7.1).

- **Parti narrative** in Markdown (obiettivo, mappa delle maschere, motivazioni): le legge l'uomo.
- **Parti strutturate** in blocchi YAML con un'etichetta (`yaml scheda:nodes`, `yaml scheda:edges`, …): le legge il programma, che le valida con uno schema JSON (da scrivere) e con le regole di completezza del §6.

Un solo file perché analisi e sviluppo lavorino sulla stessa versione; i blocchi etichettati perché lo strumento li estrae senza interpretare il testo.

## 2. Struttura

| Sezione | Contenuto | Livello di maturità |
|---|---|---|
| `meta` | Versione, data, stato, analista, firma | L0 |
| `identity` | Agente verticale, capability, abilitazione per tenant, capability di analisi dati, dominio dati | L0 |
| `goal` | Esigenza, utenti, frequenza, durata, input di partenza, risultato | L0 |
| `asis` | Mappa del lavoro di oggi, maschera per maschera | L1 |
| `nodes` | I nodi, con tipo e dettagli (§3) | L2–L3 |
| `edges` | Archi con esito, condizione, destinazione, giri massimi | L2 |
| `casefile` | Fascicolo del caso: fatti, tipo, scritto da, fonte, letto da, da rivalidare | L3 |
| `tools` | Strumenti di dominio con firma, natura (lettura / scrittura distruttiva), stato dell'API vera (`status`) e riferimento al catalogo o alla scheda API (§5, §10) | L3 |
| `mock/` | Uno strumento finto per ogni strumento di dominio: risposte per chiave, controlli ed effetti delle scritture (§5.2). File del pacchetto, coperti dalla firma | L3 |
| `texts` | Testi composti dal codice per l'operatore, per ogni stato finale | L3 |
| `rules` | Registro delle regole di business: testo, tipo (guida, criterio, vincolo, scrittura), nodo, file `.md`, fonte, scenario (§7); controlli deterministici, soglie, permessi, dati personali | L4 |
| `scenarios` | Scenari per il collaudo e per i test, con dati inventati | L4 |
| `limits` | Token, tempi, giri, scadenze dell'attesa | L3 |
| `open` | Domande aperte, con chi deve rispondere e se bloccano | tutti |

## 3. I nodi

### 3.1 Campi comuni

```yaml
- id: N1                     # unico; usato negli archi e nei test
  type: I                    # D | I | R | H | E
  title: Interpretazione della richiesta
  purpose: Capire quale cliente e quale canale vuole l'operatore
  input:  { schema: TurnMessage }      # riferimento a #/schemas
  output: { schema: IntakeDecision }
  outcomes: [Ready, ChooseRow, NeedsInput, OutOfScope, Unclear]   # ognuno ha un arco
  limits: { attempts: 2 }
```

Ogni `input` e ogni `output` è uno **schema JSON** (campi, tipi, vincoli, campi obbligatori). Gli esiti sono nomi tipizzati, mai testo libero. **Non usare come nome di esito parole che YAML legge come valori booleani** (`Yes`, `No`, `On`, `Off`, `True`, `False`, `Y`, `N`): un esito `Yes` diventa `true` e il controllo non lo trova più. Si usano nomi parlanti (`Possible` / `NotPossible`).

### 3.2 Campi per tipo

| Tipo | Campi specifici | Note |
|---|---|---|
| **D** | `operation` (cosa calcola o legge), `source` (strumento della sezione `tools`), `errors` (errori tipizzati) | Nessun modello, nessuna scrittura. Il ramo lo sceglie sempre un D |
| **I** | `sources` (testo e fonti da interpretare, con il grado di fiducia), `model` (profilo), `verifier` (controlli del codice sull'uscita), `attempts`, `instructions` (id del file), `language` | Un solo giro di modello; l'uscita è verificata dal codice |
| **R** | `goal` (modello di obiettivo composto dal codice), `tools` (solo lettura), `limits` (passi, token, tempo, giri di verifica), `notes` (pubblicate e importate), `criteria` (id del file dei criteri), `output_contract`, `instructions` | Mai strumenti di scrittura |
| **H** | `kind` (`approval`, `choice`, `text`, `data`, `wait`), `shows` (cosa vede l'operatore), `options` o `fields`, `corrections` (giri massimi), `expiry`, `approval_tool` (solo per `approval` di un E) | Il tipo di conferma si decide in analisi |
| **E** | `tool` (scrittura, distruttivo), `idempotency` (chiave), `revalidate` (cosa si ricontrolla), `outcomes` (Saved, Conflict, Rejected, Unknown), `audit` | Un E è sempre dopo un H di tipo `approval` |

`wait` e `data` sono varianti di H già previste dal motore dei workflow ma non ancora usate; si adottano al primo caso che le richiede.

### 3.2.1 Convenzioni di modellazione (decise sulla scheda di Gestione solleciti, 14/12/2026)

1. Un nodo **I comprende il suo verificatore del codice**: gli esiti sono già quelli verificati.
2. Un nodo **H è un solo nodo**: lo sviluppo genera la porta di attesa e il lettore deterministico della risposta.
3. Una **decisione di business** nascosta in un controllo del codice diventa un **nodo D esplicito**.
4. Lo stesso nodo rilanciato con limiti diversi è una **variante** (`variants`), non un nodo nuovo.
5. Gli **esiti di piattaforma** (scadenza dell'attesa, limiti del run, annullamento da un run nuovo) restano fuori dal grafo e si citano nel confine piattaforma/capability.
6. Un **ritorno sullo stesso H** senza limite proprio è ammesso: lo limita il numero massimo di risposte del run.

### 3.2.2 Regole comuni a tutte le capability (decise il 18/12/2026)

Valgono per ogni capability e **non si ripetono nella scheda**: le realizza la piattaforma o l'agente di sviluppo, e la scheda le richiama solo dove serve un dato proprio (quali informazioni si chiedono).

**C1 – Continuazione di una richiesta di informazioni.** L'agente verticale è colloquiale. Quando l'agente chiede all'operatore informazioni che gli servono per andare avanti (un nodo I che dà un esito «mancano dei dati», un H di scelta o di chiarimento, un finale che chiede di completare o correggere), vale sempre:
- l'operatore può rispondere anche con **una sola** delle informazioni chieste, in poche parole, senza ripetere la richiesta intera;
- ciò che l'operatore aveva già detto resta valido; il nuovo valore si aggiunge; se l'operatore ripete una parte già detta, **vince la nuova**;
- se manca ancora qualcosa, l'agente **continua a chiedere solo le parti mancanti**;
- una richiesta che è chiaramente un'altra cosa non è una continuazione e si legge da sola.
Per farlo ogni passo che legge un messaggio dell'operatore (il dispatcher interno **e** i nodi I) riceve oltre al messaggio la **cronologia**: almeno l'ultimo messaggio dell'assistente e la richiesta dell'operatore che lo precede. L'ultimo messaggio dell'assistente conta solo se è un testo breve (mai una tabella di risultati).

Nella piattaforma (NetaCreditAgent): `ConversationTail` e `ContinuationRule` (`Services/ConversationTail.cs`: ultimo scambio e testo comune aggiunto alle istruzioni di ogni nodo I) e **`ContinuedReading`** (`Services/ContinuedReading.cs`: l'unione la fa il **codice**). Il descrittore dichiara i testi con cui la capability chiede dati (`InputRequestPrefixes`, `IsInputRequest`): le domande sono testi del codice, quindi riconosciute con certezza. Il nodo I legge una richiesta alla volta; se l'ultimo messaggio dell'assistente è una domanda di dati della capability e la lettura è incompleta, `ContinuedReading.ContinueAsync` legge anche la richiesta precedente (a catena, al massimo 3) e unisce per campo, con la nuova che vince. Il classificatore del primo livello riceve lo scambio, la regola e il **fatto** «l'ultima domanda era una richiesta di dati della destinazione D». Una capability nuova **deve** dichiarare i prefissi nel descrittore, leggere con `ContinuedReading` e costruire il messaggio del nodo I con `ConversationTail.From(history).Render()`.

**Cosa scrive la scheda per C1** (solo ciò che è proprio della capability; il lint R25 e R26 lo controlla):
- nel blocco `finals`, **ogni stato finale che chiede dati all'operatore** dichiara `asks_input: { node: <nodo I che legge la risposta>, prefixes: [<inizio del testo, uno per lingua>] }`. I prefissi sono l'inizio esatto dei testi della sezione `texts` che la piattaforma riconosce nella cronologia (il codice ne ricava `InputRequestPrefixes`). Una scelta tra documenti o righe (H, o un finale che elenca candidati) non è una richiesta di dati: non lo dichiara;
- in `node-details`, il nodo I indicato dichiara `slots`: le proprietà del **contratto del modello** (`model_output`, altrimenti `output`) che il codice mette insieme tra la richiesta precedente e la risposta. Un nome semplice, oppure `{ name, empty: [<valori che il modello dà quando non ha capito, da trattare come vuoti>] }` (per esempio `intent` con `unclear`). Nel `decision` si descrive come si unisce (di norma: la lettura più recente prevale proprietà per proprietà) e dove si ferma (di norma tre richieste);
- una regola di business di tipo `constraint` (nodo I) e almeno uno scenario con `covers.continuation: [<finale>]`, **eseguibile** e con almeno **due turni** dell'operatore: il primo scatena la richiesta di dati, il secondo risponde con una parte sola. Il passo `model` precedente al secondo turno prepara una risposta per la lettura corrente e una per ogni richiesta precedente da rileggere, nell'ordine in cui il codice le chiama (la corrente per prima).
Il lint **avvisa** quando un esito che dice «mancano dati» (`NeedsInput`, `Ask…`, `Missing…`) porta a un finale senza `asks_input`: il controllo sui nomi è un'euristica e un avviso non blocca. **Per le schede nuove la dichiarazione è obbligatoria**: `meta.input_requests_declared: true` richiede che **ogni** stato finale dichiari `asks_input`, con nodo e prefissi se chiede dati, oppure `asks_input: none` se non ne chiede; la mancanza è un errore di R25 (L3). L'analista decide finale per finale invece di lasciarlo indovinare dal nome dell'esito. Le schede già firmate (Riscontri 0.2, Gestione solleciti 0.9) non hanno il flag: lo adottano alla prossima versione, con una nuova firma. Un H non ha `asks_input`: l'operatore risponde al run in attesa, non con un messaggio nuovo.

### 3.3 Esempio: da NetaCredit

I valori dei limiti sono quelli di NetaCredit; la numerazione dei nodi è illustrativa (nel codice gli esecutori hanno nomi, non numeri).

```yaml
nodes:
  - id: N1
    type: I
    title: Interpretazione della richiesta
    input:  { schema: TurnMessage }
    output: { schema: IntakeDecision }
    sources: [{ name: message, trust: low }, { name: history_table, trust: low }]
    model: { profile: terra }
    verifier: [customer_code_pattern, code_from_named_row_only]
    outcomes: [Ready, ChooseRow, NeedsInput, OutOfScope, Unclear]
    attempts: 2
  - id: N4
    type: R
    title: Proposta di sollecito
    tools: [demo_credit_get_customer_history, demo_credit_get_overdue_documents, demo_credit_get_reconciliations]
    limits: { steps: 8, tokens: 60000, seconds: 120, verification_rounds: 2 }
    output_contract: { schema: SollecitoProposal }
    outcomes: [Verified, Unverified, NoOutput]
  - id: H2
    type: H
    kind: approval
    shows: proposal_with_facts
    corrections: 2
    expiry: 60m
    approval_tool: credit_register_reminder
  - id: E1
    type: E
    tool: credit_register_reminder
    idempotency: run+proposal_version
    revalidate: [state_fingerprint]
    outcomes: [Saved, Conflict, Rejected, Unknown]
```

## 4. Gli archi

```yaml
edges:
  - { from: N1, outcome: Ready,      to: N2 }
  - { from: N1, outcome: ChooseRow,  to: H1 }
  - { from: N1, outcome: NeedsInput, to: END, final: NeedsInput }
  - { from: N4, outcome: Verified,   to: N5 }
  - { from: N4, outcome: NoOutput,   to: H3 }
  - { from: H2, outcome: Approve,    to: E1 }
  - { from: H2, outcome: ChangeChannel, to: N5, max_rounds: 2 }
```

Regole: ogni esito di ogni nodo ha un arco; ogni ciclo ha `max_rounds` e una destinazione al limite; gli stati finali (`END`) hanno un testo nella sezione `texts` e dichiarano se hanno scritto qualcosa.

## 5. Strumenti, fascicolo, testi

La capability vede le API del prodotto come **strumenti di dominio**: una firma in termini di dominio (ingresso, uscita, errori) che non dipende da come e quando l'API vera sarà fatta. Ogni strumento di dominio ha sempre uno **strumento finto** (§5.2): la capability si genera, si prova e si collauda su quello, e passa all'API vera con una modifica di configurazione dell'ambiente, non della scheda (§8).

Due elenchi nel blocco `tools`: `tools` (strumenti visti dal modello nei nodi R, più i tool di conferma del portale) e `operations` (operazioni chiamate dal codice dei nodi D ed E). Le regole sono le stesse.

| Campo | Valori | Significato |
|---|---|---|
| `kind` | `read`, `write` | Lettura o scrittura; una scrittura ha `destructive` |
| `in`, `out` | campi con tipo, o il nome di uno schema del blocco `schemas` | La firma di dominio |
| `status` | `existing`, `change`, `new`, `unknown` | Stato dell'**API vera**: esiste così, esiste ma va modificata, va fatta, non si sa ancora |
| `api` | id del catalogo del dominio | Obbligatorio per `existing` e `change`: l'API che lo realizza (§10) |
| `api_card` | id della scheda API | Obbligatorio per `change` e `new`: cosa va fatto o cambiato (§10) |
| `gap` | testo | Per `change` e `new`: cosa manca, in una frase |
| `open` | id di una domanda del blocco `open` | Obbligatorio per `unknown`: la domanda che lo chiarirà |
| `provided_by: capability` | – | Lo strumento è della capability (un tool di conferma del portale, un calcolo sopra altri strumenti): niente `status` né finto; `backed_by` elenca gli strumenti di dominio che usa |

```yaml
tools:
  - name: credit_get_overdue_documents
    kind: read
    used_by: [R1]
    in:  { customerCode: { type: string } }
    out: { customerCode: string, totalOpenAmount: decimal, documents: [ { reference: string, openAmount: decimal, daysPastDue: integer } ] }
    status: change
    api: credito.statement.open-items              # the API exists...
    api_card: credito.statement.overdue-items      # ...but needs the filter on the due date
    gap: "manca il filtro delle sole partite scadute"
  - name: credit_register_reminder
    kind: write
    destructive: true          # annotazione MCP; obbligatoria per ogni E
    provided_by: capability    # tool di conferma del portale
    backed_by: [reminder_store.register]
    in: { runId: string, requestId: string, proposalVersion: string }
    out: NetaCreditToolResult
operations:
  - name: reminder_store.register
    kind: write
    destructive: true
    in: { customerCode: CustomerCode, channel: Channel, idempotencyKey: string, expectedFingerprint: string }
    out: { status: "Saved|Conflict|Rejected|Unknown", reminderId: "string|null", code: "string|null" }
    status: unknown
    open: Q4
casefile:
  - { field: customerCode, type: string, written_by: N1, source: message|history_table, read_by: [N2, N4, E1], revalidate: false }
  - { field: fingerprint,  type: string, written_by: N3, source: demo_source,           read_by: [E1],         revalidate: true }
texts:
  - { id: Registered, when: E1.Saved, text: "Sollecito registrato per il cliente {code} tramite {channel}", wrote: true }
```

Nessun fatto del fascicolo senza `source`; i dati personali che non devono arrivare al modello o ai log sono marcati (`pii: never_model`).

### 5.1 Scenari eseguibili

Gli scenari sono i **test di accettazione** della capability: li scrive l'analisi, li firma l'analista e li esegue l'**oracolo**, che parla con la capability solo dall'esterno (tool MCP, come il portale). Lo stesso scenario vale per il codice scritto a mano e per quello generato. I test unitari con la copertura restano dello sviluppo ([Harness-Due-Agenti](Harness-Due-Agenti.md) §5.1).

Tre blocchi:
- `test-hooks`: i **sostituti della piattaforma** (modelli per id dell'agente, risultati del nodo R, orologio, cronologia della conversazione), `platform_agents` (agenti di modello della piattaforma che uno scenario può preparare), `default_capabilities` e `portal_contract`: ciò che il portale legge dal risultato oltre ai campi standard (per NetaCredit l'allegato con il resoconto dei passi, tipo `pandasResult`), che l'oracolo controlla a ogni risposta senza bisogno di un'attesa nello scenario. Gli strumenti di dominio non hanno punti di controllo propri: li comanda il passo `mock` sugli strumenti finti (§5.2);
- `fixtures`: valori riusati. `models` sono risposte di modello con parametri `{nome}`; `proposals` sono uscite del nodo R; `tables` sono tabelle della cronologia condivisa;
- `scenarios`: ogni scenario ha `id`, `title`, `covers` (`outcomes`, `rules`, e `continuation`: i finali che chiedono dati di cui lo scenario prova la continuazione, §3.2.2), `test` (riferimento al test scritto a mano) e `run`, oppure `executable: false` con `reason` quando il comportamento è della piattaforma.

Passi di `run`, eseguiti in ordine:

| Passo | Forma | Cosa fa |
|---|---|---|
| `setup` | `{ capabilities: [..], history_table: <tabella> }` | Capability abilitate (se assente, `default_capabilities`) e tabella nella cronologia condivisa |
| `model` | `{ agent: <id>, replies: [testo \| { fixture: <nome>, <param>: <valore> }] }` | Accoda le risposte del modello di quell'agente (un agente di un nodo I o di `platform_agents`) |
| `node` | `{ id: <nodo R>, results: [{ outcome: Verified\|Unverified\|LimitReached\|NoOutput, output: <proposta> }] }` | Accoda i risultati del nodo R, senza modello |
| `mock` | `{ fail_next: { tool, answer } }`, `{ change: { tool, key, set, increment } }`, `{ vanish_after_calls: { tool, key, calls } }` | Comanda uno strumento finto (§5.2) |
| `clock` | `{ advance_minutes: <n> }` | Avanza l'orologio (scadenza delle attese) |
| `operator` | `{ writes: <testo> }`, `{ clicks: <id> }`, `{ confirms: last \| <nome> }`, più `capture: <nome>` | Un turno dell'operatore: messaggio, clic su un pulsante o un'opzione, conferma di una proposta. `capture` dà un nome alla richiesta in attesa, per confermarla più tardi |
| `expect` | chiavi sotto | Controlla l'ultima risposta e lo stato osservabile |

Chiavi di `expect`: `state` (`pending`, `completed`, `cancelled`, `expired`, `failed`), `outcome` (uno stato finale), `error_code`, `error_code_present`, `route_kind`, `pending_kind` (`approval`, `choice`, `none`), `version`, `actions`, `options`, `text_contains`, `text_not_contains`, `text_starts_with`, `writes` (`{ strumento: { chiave: n } }`: scritture riuscite dello strumento finto per quella chiave), `calls` (`{ strumento: n }`: chiamate dello strumento finto, di lettura o di scrittura, di tutto lo scenario; serve a provare che una ricerca **non** è partita), `model_calls` (`{ agente: n }`), `node_calls`, `node_goal` (`{ call, contains, not_contains }`: l'obiettivo ricevuto dal nodo R), `consumption_empty`, `run_changed`, `request_changed`.

Esempio:

```yaml
- id: S01
  title: Sollecito, conferma, registrazione una volta
  covers: { outcomes: [I1.Ready, R1.Verified, H2.Approve, E1.Saved], rules: [B4] }
  run:
    - model: { agent: netacredit-solleciti-intake, replies: [{ fixture: intake_code, code: ABC123 }] }
    - node: { id: R1, results: [{ outcome: Verified, output: ABC123 }] }
    - operator: { writes: "Sollecita ABC123" }
    - expect: { state: pending, pending_kind: approval, writes: { reminder_store.register: { ABC123: 0 } } }
    - operator: { confirms: last }
    - expect: { state: completed, outcome: Registered, writes: { reminder_store.register: { ABC123: 1 } } }
```

`scheda_lint.py --export-scenarios <file.json>` scrive gli scenari eseguibili con fixture e parametri già risolti, più gli strumenti finti del pacchetto: l'oracolo legge solo quel file.

**L'oracolo** (primo esempio: `API.TEST/NetaCreditAgent.ACCEPTANCE` nel repository NETAASSISTANT) avvia il server intero e lo chiama solo sui suoi tool MCP con il token e gli header del portale. Sostituisce quello che `platform_doubles` elenca e nient'altro; comanda gli strumenti finti attraverso il controllo che la **piattaforma** offre per tutte le capability (nessuna interfaccia di test scritta dalla capability). Non conosce nessuna classe della capability, per questo gli stessi test provano sia il codice scritto a mano sia quello generato.

### 5.2 Strumenti finti

Ogni strumento di dominio (non `provided_by: capability`) ha un file `mock/<nome>.mock.yaml` nel pacchetto. Lo scrive l'agente di analisi con dati **inventati**, mai dati reali di clienti; lo esegue lo strumento finto generico della **piattaforma**; l'agente di sviluppo non scrive dati finti. La firma della scheda copre anche questi file, perché le attese degli scenari dipendono dai dati.

| Campo | Per | Significato |
|---|---|---|
| `tool` | tutti | Nome dello strumento, uguale a quello del blocco `tools` |
| `key` | tutti | Il campo d'ingresso che sceglie la risposta, oppure un **elenco** di campi (un documento è sezionale, anno e numero): i valori, senza spazi ai lati, si uniscono con «/» e si confrontano senza maiuscole (`A/2026/100`). Le chiavi di `answers` e dei comandi `mock` sono nella stessa forma |
| `missing` | lettura | Risposta per una chiave senza voce: `null`, oppure `{ error: "testo con {campo d'ingresso}" }` |
| `computed` | lettura | Campi ricalcolati a ogni risposta. Oggi un solo calcolo: `digest`, un'impronta stabile degli altri campi della risposta (cambia se uno di essi cambia) |
| `answers` | tutti | Lettura: la risposta intera per ogni valore della chiave. Scrittura: solo le chiavi con una risposta propria, che prevale su controlli e successo |
| `idempotent_by` | scrittura | Campo d'ingresso: lo stesso valore riceve la risposta della prima chiamata e non cambia nulla |
| `checks` | scrittura | Controlli in ordine; il primo che vale dà la risposta. Condizioni: `missing: <strumento>` (la chiave non ha voce in quello strumento), `not_in: { <campo>: [valori] }`, `equals: { tool, field, value }`, `differs: { input, tool, field }` (il campo d'ingresso è diverso dal campo della risposta di un altro strumento per la stessa chiave) |
| `success` | scrittura | `answer` della scrittura riuscita (`{seq}` è un contatore: `REM-{seq:5}` → `REM-00001`) ed `effects`: modifiche alle risposte di altri strumenti per la stessa chiave (`{ tool, set, increment }`) |
| `forced` | tutti | Risposte che uno scenario impone alla chiamata successiva (`fail_next`); il valore `timeout` fa scadere la chiamata (un'eccezione di scadenza, come una fonte vera), e per una scrittura una chiamata scaduta non viene ricordata per l'idempotenza |

```yaml
# mock/reminder_store.register.mock.yaml
tool: reminder_store.register
key: customerCode
idempotent_by: idempotencyKey
checks:
  - { when: { missing: reminder_store.get_state }, answer: { status: Rejected, reminderId: null, code: customer-not-found } }
  - { when: { not_in: { channel: [email, phone, letter] } }, answer: { status: Rejected, reminderId: null, code: channel-not-accepted } }
  - { when: { equals: { tool: reminder_store.get_state, field: blocked, value: true } }, answer: { status: Rejected, reminderId: null, code: customer-blocked } }
  - { when: { differs: { input: expectedFingerprint, tool: reminder_store.get_state, field: fingerprint } }, answer: { status: Conflict, reminderId: null, code: state-changed } }
success:
  answer: { status: Saved, reminderId: "REM-{seq:5}", code: null }
  effects: [ { tool: reminder_store.get_state, increment: { remindersSent: 1 } } ]
forced:
  Conflict: { status: Conflict, reminderId: null, code: state-changed }
  Rejected: { status: Rejected, reminderId: null, code: customer-blocked }
  Timeout: timeout
```

Ordine di una scrittura: idempotenza, risposta imposta da `fail_next`, risposta propria della chiave, controlli, successo.

**Comandi degli scenari** (passo `mock`): `fail_next` impone una risposta di `forced` alla chiamata successiva di quello strumento; `change` modifica la risposta di una chiave da quel momento (`set` sostituisce campi, `increment` li somma: per esempio una promessa aperta che nasce); `vanish_after_calls` fa sparire la chiave dopo quel numero di chiamate dello strumento, mentre i controlli delle scritture la vedono ancora (una fonte che perde un record tra due letture). L'attesa `writes` conta le scritture riuscite per chiave.

**Tenant.** Il finto risponde allo stesso modo per ogni tenant. Gli effetti di una scrittura valgono per il tenant della chiamata; i comandi degli scenari per tutti.

**Cosa il finto non fa.** Non calcola risposte da tabelle (una lettura ha la risposta già pronta per ogni chiave) e non conosce le regole di business. Una regola della fonte che decide un esito (per esempio il cliente bloccato) entra nei `checks`. Se un comportamento non si esprime con questi campi, va aggiunto al formalismo e allo strumento finto della piattaforma, non scritto nella capability.

**Dal finto al vero.** Lo strumento finto e l'adattatore dell'API vera stanno dietro la stessa interfaccia dello strumento di dominio; quale dei due si usa lo dice la configurazione dell'ambiente, per strumento. Prima di accendere l'API vera: il lint a L6 confronta la firma dello strumento con quella del catalogo (R23), poi l'oracolo gira in un ambiente di test sull'API vera.

## 6. Regole di completezza (il lint)

Lo strumento restituisce **una riga per regola violata**, con la voce della scheda. Il livello L5 richiede zero violazioni bloccanti.

| # | Regola |
|---|---|
| R1 | Ogni nodo ha tipo, scopo, schema di ingresso e di uscita |
| R2 | Ogni esito di ogni nodo ha un arco con destinazione |
| R3 | Ogni ciclo ha un numero massimo di giri e una destinazione al limite |
| R4 | Ogni E è preceduto da un H di tipo `approval`, e quell'H ha `approval_tool` uguale al `tool` dell'E |
| R5 | Il tool di ogni E è `kind: write` e `destructive: true`; nessun nodo R usa strumenti di scrittura |
| R6 | Ogni E dichiara chiave di idempotenza e rivalidazione prima della scrittura |
| R7 | Ogni nodo I ha verifica del codice sull'uscita, tentativi massimi e un esito di rifiuto |
| R8 | Ogni nodo R ha limiti (passi, token, tempo) e un contratto di output tipizzato |
| R9 | Ogni fatto del fascicolo ha una fonte e almeno un nodo che lo legge |
| R10 | Ogni stato finale ha un testo e dichiara se ha scritto qualcosa |
| R11 | Ogni strumento ha firma (`in`, `out`). Uno strumento di dominio ha `status`, e con esso `api` (per `existing`, `change`), `api_card` e `gap` (per `change`, `new`), `open` verso una domanda del blocco `open` (per `unknown`); uno della capability ha `backed_by` verso strumenti di dominio |
| R12 | Ogni esito e ogni limite ha almeno uno scenario |
| R13 | Nessun «da chiarire» bloccante nella sezione `open` |
| R14 | Ogni H dichiara il tipo di conferma e la scadenza dell'attesa |
| R15 | Ogni regola di business ha tipo, nodo, fonte e scenario; una regola `constraint` ha un nodo D, una `guide` o `criterion` un file `.md` nel pacchetto (§7) |
| R16 | Gli esiti sono nomi: nessun valore che YAML legge come booleano (`Yes`, `No`, `On`, `Off`…) |
| R17 | I riferimenti tra blocchi esistono (nodi, strumenti, regole, file di istruzioni, esiti citati negli scenari) |
| R18 | Per L5: `meta.status = pronta`, `signed_by` e `signed_at` valorizzati, `signed_version` uguale a `version` e `signed_hash` uguale all'impronta attuale di blocchi strutturati e istruzioni: una modifica dopo la firma la invalida ([firma](Strumenti/README.md#firma)) |
| R19 | Ogni scenario è eseguibile (`run` con il vocabolario del §5.1) o dichiara `executable: false` con un motivo; passi, fixture, parametri, agenti, nodi R, esiti e nomi catturati esistono |
| R20 | Ogni regola `constraint` dichiara `violated_in`: scenari eseguibili che la coprono e in cui l'ingresso la **viola** (il nodo R o il modello propongono la cosa vietata) e il codice la deve fermare. Avviso se nessuna attesa di quegli scenari controlla il codice o il testo prodotto dal vincolo (§7) |
| R21 | La scheda ha il blocco `descriptor` (aggancio alla piattaforma: rotta uguale a `meta.capability`, etichetta, alias, destinazione del classificatore non riservata, workflow uguale a `meta.workflow_id`, testi del dispatcher, istruzioni presenti nel pacchetto) |
| R22 | Ogni strumento di dominio ha il suo finto in `mock/` (§5.2): `key` e `idempotent_by` sono campi d'ingresso, i campi delle risposte e degli effetti sono campi d'uscita, le condizioni e gli effetti citano strumenti con un finto; una lettura non ha `checks` né `success`, una scrittura ha `success` |
| R23 | (L6) Ogni strumento di dominio è `existing`, ha nel catalogo del dominio (`meta.domain_catalog`) una voce `available` e `verified`, dello stesso tipo, con gli stessi campi d'ingresso e d'uscita |
| R24 | (L6) Nessuna domanda aperta che blocca l'uso reale |
| R25 | (L3) Ogni stato finale che chiede dati dichiara `asks_input`: il nodo è un I, i prefissi iniziano un testo di `texts`, il nodo dichiara `slots` e sono campi del contratto del modello (§3.2.2, C1). Avviso per un finale raggiunto da un esito `NeedsInput`/`Ask…`/`Missing…` senza `asks_input`; **errore** per ogni finale senza dichiarazione (`asks_input` oppure `none`) se `meta.input_requests_declared` è vero (obbligatorio per le schede nuove) |
| R26 | (L4) Ogni finale con `asks_input` ha uno scenario `covers.continuation` eseguibile con almeno due turni dell'operatore; `continuation` cita solo finali che chiedono dati |

R10 chiede anche, per ogni stato finale, `state` (`completed`, `cancelled` o `failed`, il `workflowState` del risultato: `failed` per un errore della capability, come la fonte non disponibile) ed `error_code`. R16 vale anche per i nomi dei campi: `on`, `off`, `yes`, `no` sono letti da YAML come booleani.
Il lint è [Strumenti/scheda_lint.py](Strumenti/scheda_lint.py), con lo [schema JSON](Strumenti/scheda-capability.schema.json) dei blocchi e la tabella regole → livelli nel [README](Strumenti/README.md). R3 nel lint: un ciclo è limitato se passa da un H (ogni giro richiede una risposta dell'operatore, limitata dal run) o da un arco con `max_rounds`.

Blocchi strutturati riconosciuti: `meta`, `nodes`, `edges`, `finals` (stati finali con `wrote: yes | no | maybe`), `schemas`, `node-details`, `tools`, `casefile`, `texts`, `rules`, `descriptor` (R21), `test-hooks`, `fixtures`, `scenarios` (§5.1), `open` (domande con `blocks: generazione | uso-reale | nessuno`). Prima scheda che li usa tutti: [Gestione solleciti](Schede/GestioneSolleciti/GestioneSolleciti.scheda.md).

**Due traguardi.** L5 (**pronta per la generazione**) ammette strumenti finti: basta per generare lo scheletro e collaudarlo con l'oracolo. L6 (**pronta per l'uso reale**) chiede che ogni strumento abbia un'API vera nel catalogo, con la stessa firma, e nessuna domanda aperta che blocca l'uso reale. Una scheda resta a L5 finché le API non sono pronte; il passaggio a L6 cambia lo `status` degli strumenti, quindi richiede una nuova versione e una nuova firma.

## 7. Regole di business: chi le scrive e dove stanno

**Le regole di business le raccoglie e le scrive l'agente di analisi con l'analista; l'agente di sviluppo non ne definisce nessuna**, nemmeno nei file di istruzioni. Lo sviluppo le colloca dove la scheda dice e le fa rispettare dal codice.

Ogni regola entra in un **registro** della sezione `rules`, con un tipo che dice dove vive:

| Tipo | Dove vive | Chi la applica | Esempio (NetaCredit) |
|---|---|---|---|
| **Guida al ragionamento** | File `.md` del nodo R (o I) | Il modello, come istruzione | «Scegli un canale diverso dall'ultimo che non ha risposto» |
| **Criterio di qualità** | File `.md` dei criteri del verificatore | Il verificatore a modello | «Un'azione `none` è spiegata» |
| **Vincolo deterministico** | Nodo D (codice) | Il codice, sempre | «Con una promessa aperta non si sollecita» |
| **Regola di scrittura** | Nodo E (rivalidazione, idempotenza) | Il codice | «Si registra solo se lo stato del cliente non è cambiato» |

Una regola che deve valere **sempre** non può stare solo in un `.md`: il modello la può ignorare. Per questo l'agente di analisi, per ogni regola, chiede «può essere violata senza danno?». Se no, la regola ha **due copie**: la guida nel `.md` (perché il modello proponga bene) e il vincolo nel nodo D (perché il codice rifiuti una proposta sbagliata). È lo schema già usato per la promessa aperta nei solleciti.

**Un vincolo si prova violandolo.** Uno scenario in cui il modello propone già la cosa giusta non esercita il vincolo: il codice potrebbe mancare e lo scenario passerebbe comunque (lo ha mostrato la controprova dell'oracolo di NetaCredit, [Harness-Due-Agenti](Harness-Due-Agenti.md) §5.1). Per questo ogni regola `constraint` elenca in `violated_in` gli scenari in cui il nodo R, o il modello di un nodo I, propone proprio ciò che il vincolo vieta, e le attese di quegli scenari controllano che il codice lo fermi (regola R20).

```yaml
rules:
  - id: B1
    text: Con una promessa di pagamento aperta non si sollecita
    kind: [guide, constraint]        # guide | criterion | constraint | write
    nodes: { guide: N4, constraint: N5 }
    file: instructions/solleciti-domain.md#come-decidere
    source: analista (colloquio 11/12/2026)
    scenario: S07
    violated_in: [S07b]              # obbligatorio per un constraint: scenari che violano il vincolo
```

### 7.1 Pacchetto della scheda

La scheda è un **pacchetto**: il file `<capability>.scheda.md`, la cartella `instructions/` con i `.md` dei nodi I e R (dominio e criteri) e la cartella `mock/` con gli strumenti finti (§5.2), tutti scritti dall'agente di analisi. Per ognuno la scheda dichiara chi lo personalizza per tenant (gap 18). L'agente di sviluppo li copia nel componente così come sono e scrive solo la cornice tecnica: l'istruzione generica del ragionatore, il contratto del JSON di output e il collegamento agli strumenti.

### 7.2 Controlli

- Ogni regola ha tipo, nodo, fonte (chi l'ha detta) e uno scenario che la prova.
- Una regola di tipo `constraint` senza nodo D, o una `guide` senza file, è una violazione del lint.
- Il file `.md` è revisionato dall'analista: è il punto dove il suo sapere diventa comportamento dell'agente.

## 8. Cosa NON entra nella scheda

- Codice o frammenti di implementazione (la scheda descrive, lo sviluppo realizza).
- Segreti, URL interni, valori di configurazione: stanno nella configurazione dell'ambiente.

## 9. Cosa il formalismo non copre ancora

Estensioni previste, da aggiungere al primo caso che le richiede: più scritture in un processo (con annullamento), cicli su liste di elementi, attesa di un evento o di un tempo (`wait`), raccolta guidata di dati (`data`), composizione di workflow, permessi per ruolo, strumenti finti che calcolano le risposte da tabelle di dominio.

## 10. Catalogo delle API e schede API

L'analisi produce due cose: la **scheda di capability** e, per ogni strumento `change` o `new`, una **scheda API** da dare a chi realizza le API (il team del prodotto, o gli agenti EFO per un backend NET@SAAS). Le API che esistono già non si descrivono in ogni scheda: stanno nel **catalogo del dominio**, condiviso tra le capability.

```
Processi/Cataloghi/<dominio>/
├── catalogo.md                 # blocco yaml catalogo:apis
└── api/<id>.api.md             # una scheda per API da fare o da cambiare, blocco yaml api:card
```

La scheda di capability indica il suo catalogo in `meta.domain_catalog` (percorso relativo) e cita le voci per id in `tools[].api` e `tools[].api_card`.

**Voce del catalogo:**

| Campo | Significato |
|---|---|
| `id` | `<dominio>.<area>.<nome>`, stabile |
| `title`, `kind`, `destructive` | Cosa fa; lettura o scrittura |
| `status` | `available` (esiste), `in-change` (esiste, è in modifica: ha `api_card`), `planned` (va fatta: ha `api_card`) |
| `verified` | `true` solo se la firma è stata confrontata con l'endpoint reale; altrimenti viene da una specifica |
| `endpoint` | Metodo e percorso, senza host (`POST /Credit/InstallmentPlan/SavePlan`) |
| `system` | Dove vive (per esempio «credito on-premises tramite APIM») |
| `in`, `out`, `errors` | Firma: campi con tipo; errori o esiti di rifiuto |
| `idempotency`, `identity`, `pii` | Come si comporta con una chiamata ripetuta, da dove prende tenant e utente, quali dati personali porta |
| `evidence` | Da dove viene la descrizione (documento, ADR, codice) |
| `used_by` | Capability e strumenti che la usano |

**Scheda API** (`change` o `new`): `id`, `status` (`new`, `change`), `title`, `requested_by` (capability, strumento, percorso della scheda), `purpose`, `kind`, `destructive`, `in`, `out`, `errors`, `idempotency`, `identity`, `pii`, `change` (per `change`: la voce del catalogo e cosa cambia), `examples` (il file finto dello strumento: i dati inventati sono già esempi di risposta), `acceptance` (cosa deve valere perché la capability possa passare al vero), `open` (domande per chi la realizza).

Il lint controlla anche questi file: `scheda_lint.py <catalogo.md>` e `scheda_lint.py <id>.api.md` (regole K e A del [README](Strumenti/README.md)). Quando l'API è fatta, la voce del catalogo passa ad `available` (e `verified` dopo il confronto con l'endpoint), la scheda API si archivia, lo strumento della scheda di capability passa a `existing`.
