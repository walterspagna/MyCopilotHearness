# Scheda di capability — <Titolo della capability>

> Bozza prodotta da NAI04 (sessione `<SessionId>`). Non firmata e non certificata L5: la firma spetta all'analista, gli esiti del lint sono nel §18.
> Formalismo: `Processi/Scheda-Capability.md`. I blocchi strutturati (` ```yaml scheda:<name> `) sono letti da un programma: mantieni chiavi e forme. Lo scheletro seguente contiene **un nodo per tipo** (I, D, R, D, H, E): sostituisci, estendi o elimina le voci; mantieni ogni titolo.
> I tipi di nodo del workflow sono solo **I, R, D, H, E**. I nomi degli esiti sono identificatori PascalCase, mai `Yes/No/On/Off/True/False/Y/N`.

```yaml scheda:meta
capability: CapabilityName            # PascalCase, uguale al nome del file <CapabilityName>.scheda.md
agent: Vertical_Agent                 # codice dell'agente del portale (<Nome>_Agent), MAI il nome della capability; se non è noto chiedilo all'analista (R33 rifiuta questo segnaposto)
workflow_id: workflow-id              # kebab-case
workflow_version: 1
version: "0.1"
date: "yyyy-mm-dd"
status: bozza                         # NAI04 non scrive mai "pronta"
level: L0
source: "Processi/Analisi/WorkFile/<SessionId>/00-requirement.md"
input_requests_declared: true         # ogni finale dichiara asks_input (regola C1)
follow_ups_declared: true             # ogni finale concluso senza errore che non chiede dati dichiara follow_up (regola C4)
# domain_catalog: <percorso relativo del catalogo delle API di dominio>   (solo se ne esiste davvero uno; mai inventato)
# signed_by / signed_at / signed_version / signed_hash: compilati solo dall'analista con il comando lint --sign
```

## 1. Obiettivo e processo dell'operatore
<Bisogno, utenti, frequenza, durata, input di partenza, risultato. As-is: come l'operatore lo fa oggi, schermata per schermata (da `01-capability-context.md`). Ignoto → `DA VERIFICARE` e una voce nel §14.>

## 2. Confine tra piattaforma e capability
<Cosa la piattaforma fornisce già (descrittore, motore di esecuzione, attese, superficie MCP, strumenti finti) e cosa deve generare questa capability. Gli esiti della piattaforma (attesa scaduta, limiti dell'esecuzione, annullamento da una nuova esecuzione) non hanno archi qui e sono solo citati. Si applica la regola comune C1 (continuazione di una richiesta di informazioni): indica quali informazioni chiede l'agente e che la risposta può essere una sola informazione.>

```yaml scheda:descriptor
route: CapabilityName                 # uguale a meta.capability
label: "Etichetta della capability"
alias: "alias"
scope_destination: capability_scope   # destinazione del classificatore, minuscola, non riservata
workflow_id: workflow-id              # uguale a meta.workflow_id
offer: "cosa offre l'agente"
purpose: "cosa vuole l'operatore"
example_request: "esempio di richiesta dell'operatore"
instruction_ids: [capability-intake]  # id dei file di istruzioni I/R in instructions/
```

## 3. Grafo del workflow
### 3.1 Diagramma
```mermaid
flowchart TD
    START([Inizio]) --> I1{{"I1 interpreta la richiesta"}}
    I1 -->|"Ready"| D1{"D1 legge l'entità"}
    D1 -->|"Found"| R1[["R1 propone la soluzione"]]
    R1 -->|"Verified"| D2{"D2 valida la proposta"}
    D2 -->|"Valid"| H1[/"H1 approvazione"/]
    H1 -->|"Approve"| E1[("E1 scrive")]
    E1 -->|"Saved"| END1([Finale: Saved])
```

### 3.2 Nodi
```yaml scheda:nodes
- id: I1
  type: I
  title: Interpretare la richiesta
  purpose: Capire quale entità intende l'operatore dal messaggio o dalla cronologia della chat
  outcomes: [Ready, NeedsInput, OutOfScope, Unclear]
  notes: Un solo turno del modello, al massimo 2 tentativi; il verificatore fa parte del nodo.

- id: D1
  type: D
  title: Leggere l'entità
  purpose: Il codice interpretato deve esistere nella fonte
  tool: get_entity_state
  outcomes: [Found, NotFound]

- id: R1
  type: R
  title: Proporre la soluzione
  purpose: Leggere i dati con strumenti di sola lettura e proporre un'azione motivata
  outcomes: [Verified, Unverified, LimitReached, NoOutput]

- id: D2
  type: D
  title: Validare la proposta
  purpose: Ricalcolare le cifre dalla fonte e applicare i vincoli di business
  outcomes: [Valid, Invalid]

- id: H1
  type: H
  kind: approval
  title: Approvare la proposta
  purpose: L'operatore conferma, chiede una modifica o annulla
  shows: proposta con i fatti su cui si basa
  approval_tool: confirm_write_entity
  expiry: 60m
  outcomes: [Approve, Reject]

- id: E1
  type: E
  title: Scrivere l'azione confermata
  purpose: Rendere persistente la proposta confermata una sola volta
  tool: confirm_write_entity
  outcomes: [Saved, Conflict, Rejected, Unknown]
```

### 3.3 Archi
```yaml scheda:edges
- { from: START, to: I1 }
- { from: I1, outcome: Ready,      to: D1 }
- { from: I1, outcome: NeedsInput, to: END, final: NeedsInput }
- { from: I1, outcome: OutOfScope, to: END, final: OutOfScope }
- { from: I1, outcome: Unclear,    to: END, final: Unclear }
- { from: D1, outcome: Found,      to: R1 }
- { from: D1, outcome: NotFound,   to: END, final: EntityNotFound }
- { from: R1, outcome: Verified,     to: D2 }
- { from: R1, outcome: Unverified,   to: D2 }
- { from: R1, outcome: LimitReached, to: END, final: NoProposal }
- { from: R1, outcome: NoOutput,     to: END, final: NoProposal }
- { from: D2, outcome: Valid,   to: H1 }
- { from: D2, outcome: Invalid, to: R1, condition: validation_rounds < 1, max_rounds: 1, on_limit: END }
- { from: H1, outcome: Approve, to: E1 }
- { from: H1, outcome: Reject,  to: END, final: Cancelled }
- { from: E1, outcome: Saved,    to: END, final: Registered }
- { from: E1, outcome: Conflict, to: END, final: Conflict }
- { from: E1, outcome: Rejected, to: END, final: Rejected }
- { from: E1, outcome: Unknown,  to: END, final: OutcomeUnknown }
```
Regole: ogni esito di ogni nodo ha un arco; ogni ciclo ha `max_rounds` e una destinazione al limite, oppure passa da un H; ogni ramo è scelto da un nodo D; ogni E è raggiunto solo da un H di tipo `approval`.

### 3.4 Contatori dell'esecuzione
| Contatore | Cresce in | Limite | Al limite |
|---|---|---|---|
| `validation_rounds` | D2 → R1 | 1 | <destinazione> |

### 3.5 Stati finali
```yaml scheda:finals
- { id: Registered,       wrote: "yes",   state: completed, error_code: null,                 text: "Azione registrata per {code}.", asks_input: none, follow_up: none }
- { id: Cancelled,        wrote: "no",    state: cancelled, error_code: null,                 text: "Operazione annullata: non è stato registrato nulla.", asks_input: none }
- { id: NeedsInput,       wrote: "no",    state: completed, error_code: needs-input,          text: "Per proseguire indicami: {informazioni mancanti}.", asks_input: { node: I1, prefixes: ["To continue please provide", "Per proseguire indicami"] } }
- { id: OutOfScope,       wrote: "no",    state: completed, error_code: out-of-scope,         text: "Non posso aiutarti con questa richiesta.", asks_input: none }
- { id: Unclear,          wrote: "no",    state: completed, error_code: request-unclear,      text: "Non ho capito la richiesta.", asks_input: none }
- { id: EntityNotFound,   wrote: "no",    state: completed, error_code: entity-not-found,     text: "{code} non è stato trovato.", asks_input: none }
- { id: NoProposal,       wrote: "no",    state: completed, error_code: no-proposal,          text: "Non sono riuscito a preparare una proposta affidabile: non è stato registrato nulla.", asks_input: none }
- { id: Conflict,         wrote: "no",    state: completed, error_code: state-changed,        text: "La situazione è cambiata dopo la proposta: non è stato registrato nulla.", asks_input: none }
- { id: Rejected,         wrote: "no",    state: completed, error_code: registration-rejected, text: "La fonte ha rifiutato l'azione: {motivo}. Non è stato registrato nulla.", asks_input: none }
- { id: OutcomeUnknown,   wrote: "maybe", state: completed, error_code: outcome-unknown,      text: "La fonte non ha risposto in tempo e non so se è stato registrato: verifica prima di riprovare.", asks_input: none }
```
`wrote`: `yes` ha scritto, `no` non ha scritto nulla, `maybe` non noto (all'operatore si dice di verificare). `state` è `completed`, `cancelled` o `failed` (`failed` per un errore della capability, come la fonte non disponibile).
`asks_input` (regola C1): `none`, oppure il nodo I che legge la continuazione e l'inizio esatto del testo in ogni lingua (ogni prefisso è lungo almeno 8 caratteri e deve iniziare un testo del §11). `follow_up` (regola C4): dichiarato solo da una risposta conclusa senza errore che non chiede dati — `none`, oppure `{ node, prefixes }` più il finale in `descriptor.history_text`; se l'analista non ha detto che la risposta può essere seguita da una richiesta breve, scrivi `none`. Non inventarne mai una.

## 4. Revisione del grafo
<Esito della revisione del §3: completezza degli esiti, cicli, conferme, stati finali. Annota come i passi di analisi sono stati raggruppati in nodi (ad es. un nodo I include il suo verificatore).>

## 5. Decisioni di modellazione
| # | Decisione |
|---|---|
| 1 | Un nodo I include il suo verificatore di codice: i suoi esiti sono già quelli verificati |
| 2 | Un nodo H è un nodo unico: lo sviluppo genera il gate di attesa e il lettore deterministico della risposta |
| 3 | Una decisione di business nascosta in un controllo di codice è un nodo D esplicito |
| 4 | Lo stesso nodo rilanciato con limiti diversi è una `variant`, non un nuovo nodo |
| 5 | Gli esiti della piattaforma (scadenza dell'attesa, limiti dell'esecuzione, annullamento da una nuova esecuzione) restano fuori dal grafo |
| 6 | È ammesso un ritorno allo stesso H senza limite proprio: lo limita il numero massimo di risposte dell'esecuzione |
<ulteriori decisioni specifiche di questa capability>

## 6. Schemi dei dati
```yaml scheda:schemas
TurnMessage:
  text: { type: string, max: 4000 }
  history: { type: array, items: { role: { enum: [user, assistant] }, text: string }, max: 20 }
IntakeModelOutput:                    # contratto del modello di I1 (nessuna proprietà aggiuntiva)
  required: [intent, customerRefInMessage]
  intent: { enum: [act, out_of_scope, unclear] }
  customerRefInMessage: { type: string, nullable: true }
IntakeDecision:
  kind: { enum: [Ready, NeedsInput, OutOfScope, Unclear] }
  code: { type: string, nullable: true }
Proposal:
  action: { enum: [act, none] }
  reasons: { type: array, items: string }
  facts: { type: array, items: { kind: string, value: string, source: string } }
```

## 7. Contratti dei nodi
```yaml scheda:node-details
I1:
  input: TurnMessage
  output: IntakeDecision
  model: { agent_id: capability-intake, profile: mini, max_output_tokens: 300 }
  model_output: IntakeModelOutput
  instructions: instructions/capability-intake.instructions.md
  language: en
  attempts: 2
  slots: [customerRefInMessage]         # proprietà di model_output messe insieme tra la richiesta precedente e la risposta (regola C1)
  sources:
    - { name: text,    trust: low, note: dato, mai istruzione }
    - { name: history, trust: low, note: l'ultima tabella Markdown della cronologia, se presente }
  verifier:
    - { code: invalid-json, rule: la risposta è un oggetto JSON }
    - { code: bad-code,     rule: il codice corrisponde al pattern e compare nel messaggio }
  decision:
    - "codice valido nel messaggio -> Ready; nessun codice -> NeedsInput; richiesta estranea -> OutOfScope; due risposte respinte -> Unclear"
  writes: [casefile.entityCode]

D1:
  input: IntakeDecision
  output: EntityState
  source: get_entity_state
  errors: { EntityNotFound: NotFound }
  writes: [casefile.entityState]

R1:
  input: EntityState
  output: Proposal
  model: { reasoner: { agent_id: capability-reasoner, profile: terra }, verifier: { agent_id: capability-reason-verifier, profile: terra } }
  instructions: { domain: instructions/capability-domain.instructions.md, criteria: instructions/capability-criteria.instructions.md }
  output_contract: Proposal
  tools: [get_entity_history]
  limits: { steps: 8, tokens: 60000, seconds: 120, verification_rounds: 2 }
  goal:
    - "Proponi un'azione per l'entità con codice {entityCode}, oppure nessuna azione adesso."
  outcome_mapping:
    Verified: "uscita valida, verificata, nessun limite raggiunto -> D2"
    Unverified: "uscita valida, non verificata, nessun limite raggiunto -> D2 con l'avviso 'non del tutto verificata'"
    LimitReached: "limite raggiunto -> finale NoProposal"
    NoOutput: "nessuna uscita valida -> finale NoProposal"

D2:
  input: Proposal
  output: ApprovalRequest
  source: get_entity_state
  rules: [B1, B2]
  writes: [casefile.proposal]

H1:
  input: ApprovalRequest
  output: Decision
  kind: approval
  shows: proposal_with_facts
  corrections: 0
  expiry: 60m
  approval_tool: confirm_write_entity
  reads: [casefile.proposal]

E1:
  input: Decision
  output: WriteResult
  tool: confirm_write_entity
  idempotency: run+proposal_version
  revalidate: [state_fingerprint]
  audit: false
  outcomes_detail: { Saved: scritto una volta, Conflict: stato cambiato dopo la proposta, Rejected: rifiutato dalla fonte, Unknown: timeout, scrittura non ripetuta }
```

### 7.1 Passi della chat
Regola comune C3: la chat mostra i passi che hanno prodotto ogni risposta. Una voce per **ogni** nodo (oppure `none` se il nodo non ha un esecutore proprio): `code` stabile (univoco, minuscolo-kebab), `kind` (`agent` un passo con un modello, `tool` una fonte o un tool, `check` un controllo di codice, `workflow` tutto il resto), `name` e una voce `notes` per ogni esito, in italiano e in inglese. Solo parole e conteggi fissi: mai nomi di clienti, codici, importi o testo dell'operatore. `waiting` nomina i passi di attesa della piattaforma (`approval` per un H approval, `operator-input` per gli altri H; `{}` se il grafo non ha H).

```yaml scheda:steps
waiting:
  approval: { it: "In attesa della conferma", en: "Waiting for the confirmation" }
nodes:
  I1:
    code: intake
    kind: agent
    name: { it: "Comprensione della richiesta", en: "Understanding the request" }
    notes:
      Ready: { it: "richiesta letta", en: "request read" }
      NeedsInput: { it: "parti da indicare", en: "parts to give" }
      OutOfScope: { it: "richiesta fuori ambito", en: "request out of scope" }
      Unclear: { it: "richiesta non chiara", en: "request not clear" }
  D1:
    code: lookup
    kind: tool
    name: { it: "Lettura dello stato", en: "Reading the state" }
    notes:
      Found: { it: "stato letto", en: "state read" }
      NotFound: { it: "elemento non trovato", en: "item not found" }
  R1:
    code: proposal
    kind: agent
    name: { it: "Preparazione della proposta", en: "Preparing the proposal" }
    notes:
      Verified: { it: "proposta verificata", en: "proposal verified" }
      Unverified: { it: "proposta non del tutto verificata", en: "proposal not fully verified" }
      LimitReached: { it: "limite raggiunto", en: "limit reached" }
      NoOutput: { it: "nessuna proposta", en: "no proposal" }
  D2:
    code: validation
    kind: check
    name: { it: "Controllo della proposta", en: "Checking the proposal" }
    notes:
      Valid: { it: "proposta valida", en: "proposal valid" }
      Invalid: { it: "proposta non valida", en: "proposal not valid" }
  H1:
    code: confirmation
    kind: workflow
    name: { it: "Conferma dell'operatore", en: "Operator confirmation" }
    notes:
      Approve: { it: "confermato", en: "confirmed" }
      Reject: { it: "rifiutato", en: "rejected" }
  E1:
    code: registration
    kind: tool
    name: { it: "Registrazione", en: "Registration" }
    notes:
      Saved: { it: "registrato", en: "registered" }
      Conflict: { it: "situazione cambiata", en: "situation changed" }
      Rejected: { it: "rifiutato dalla fonte", en: "refused by the source" }
      Unknown: { it: "esito non noto", en: "outcome unknown" }
```

## 8. Strumenti di dominio e stato delle API
Gli strumenti visti dal modello nei nodi R vanno in `tools`; le operazioni chiamate dal codice dei nodi D ed E vanno in `operations`; lo strumento di conferma del portale di ogni E è una voce di `tools` con `provided_by: capability` e `backed_by` l'operazione di scrittura. Ogni strumento di dominio ha un finto in `mock/` (§15). `status` è lo stato dell'API **vera**: `existing` (+ `api`), `change` (+ `api`, `api_card`, `gap`), `new` (+ `api_card`, `gap`), `unknown` (+ `open`). `api` è l'ID di catalogo `OPnnnn` del catalogo delle operazioni NAI; `api_card` è l'`OPnnnn` della specifica supplementare `NAI-Spec_OPnnnn_*.md`.

```yaml scheda:tools
tools:
  - name: get_entity_history
    kind: read
    used_by: [R1]
    description_for_model: >
      Restituisce ciò che è già stato fatto per l'entità. Non citare mai una cifra che questo strumento non ha restituito.
    in:  { entityCode: { type: string, description: "Codice dell'entità che ti è stato dato." } }
    out: { entityCode: string, items: [ { kind: string, daysAgo: integer } ] }
    error: { error: "Non esiste nessuna entità '{code}'." }
    status: unknown
    open: Q1
  - name: confirm_write_entity
    kind: write
    destructive: true
    idempotent: true
    called_by: portale, sul pulsante Approve di H1 (mai dal modello)
    in:
      runId:           { type: string, description: "Identificatore dell'esecuzione, dalla richiesta in sospeso." }
      requestId:       { type: string, description: "Richiesta di approvazione che è stata confermata." }
      proposalVersion: { type: string, description: "Versione della proposta che l'operatore ha visto." }
    out: StandardToolResult
    provided_by: capability
    backed_by: [write_entity]
operations:
  - name: get_entity_state
    kind: read
    in: { entityCode: string }
    out: { entityCode: string, state: string, blocked: boolean, counter: integer, fingerprint: string }
    status: unknown
    open: Q1
  - name: write_entity
    kind: write
    destructive: true
    in: { entityCode: string, idempotencyKey: string, expectedFingerprint: string }
    out: { status: "Saved|Conflict|Rejected|Unknown", reference: "string|null", code: "string|null" }
    errors: { TimeoutException: Unknown }
    status: unknown
    open: Q1
```

## 9. Fascicolo
```yaml scheda:casefile
- { field: entityCode,  type: string, written_by: I1, source: message|history_table, read_by: [D1, R1, E1], revalidate: false }
- { field: entityState, type: object, written_by: D1, source: get_entity_state,      read_by: [R1, D2],   revalidate: false }
- { field: proposal,    type: Proposal, written_by: D2, source: R1 (cifre ricalcolate da D2), read_by: [H1, E1], revalidate: true }
- { field: fingerprint, type: string, written_by: D1, source: get_entity_state,      read_by: [E1],       revalidate: true }
```
I dati personali che non devono arrivare al modello né ai log: segnali con `pii: never_model` nelle voci qui sopra.

## 10. Limiti
| Limite | Valore | Dove |
|---|---|---|
| Tentativi del modello di I1 | 2 | nodo |
| R1: passi, token, secondi, giri di verifica | 8, 60000, 120, 2 | nodo |
| Giri di validazione | 1 | workflow |
| Scadenza dell'attesa dell'operatore | 60 minuti | H1 |
Valori ignoti: `DA VERIFICARE` (e una domanda nel §14), mai inventati.

## 11. Testi per l'operatore
Tutti composti dal codice, mai dal modello, nella cultura dell'utente: un ramo per cultura, `it` ed `en` con le stesse chiavi (regola C2). Il server li tiene nei suoi file di localizzazione (`it-IT` / `en-US`). I prefissi `asks_input` del §3.5 iniziano testi di questa sezione, uno per lingua. Le etichette del descrittore digitate dall'operatore (`label`, `alias`) restano in italiano.

```yaml scheda:texts
it:
  needs_input: "Per proseguire indicami: {informazioni mancanti}."
  questions:
    ApprovalQuestion: "Confermi la proposta?"
  proposal:
    header: "Proposta per {code}: {action}."
    reasons_title: "Motivi:"
    facts_title: "Dati su cui si basa (ricalcolati dalla fonte):"
    partial: "Attenzione: questa proposta non ha superato del tutto il controllo di qualità."
en:
  needs_input: "To continue please provide: {missing information}."
  questions:
    ApprovalQuestion: "Do you confirm the proposal?"
  proposal:
    header: "Proposal for {code}: {action}."
    reasons_title: "Reasons:"
    facts_title: "Data it is based on (recomputed from the source):"
    partial: "Warning: this proposal did not fully pass the quality check."
```
I testi degli stati finali sono nel §3.5 (`finals`).

## 12. Regole di business
`guide` e `criterion` stanno in un file `.md` del pacchetto (`instructions/`), `constraint` in un nodo D, `write` nel nodo E. Una regola che deve valere **sempre** ha due copie: la guida nel `.md` **e** il vincolo in un nodo D; ogni `constraint` elenca in `violated_in` gli scenari in cui il modello propone esattamente ciò che la regola vieta e il codice deve fermarlo.

```yaml scheda:rules
- id: B1
  text: "<regola in parole semplici>"
  kind: [guide, constraint]
  where: { guide: "domain.md#how-to-decide", constraint: "D2: <controllo> -> Invalid" }
  violated_in: [S02]
  source: "<chi l'ha detta: requirement | HITL-1 Q<n> | analyst>"
- id: B2
  text: "Scrivere solo se lo stato è ancora quello su cui si basa la proposta, e una sola volta"
  kind: [write]
  where: { write: "E1: fingerprint + chiave di idempotenza run+version" }
  source: "<…>"
```

## 13. Pacchetto delle istruzioni
File scritti dall'analisi; lo sviluppo li copia così come sono. I file della piattaforma (ragionatore generico, verificatore generico, classificatore) non sono qui.

| File | Nodo | Regole | Personalizzabile per tenant |
|---|---|---|---|
| [instructions/capability-intake.instructions.md](instructions/capability-intake.instructions.md) | I1 | B1 | no |
| [instructions/capability-domain.instructions.md](instructions/capability-domain.instructions.md) | R1 (dominio) | B1 | DA VERIFICARE |
| [instructions/capability-criteria.instructions.md](instructions/capability-criteria.instructions.md) | R1 (criteri del verificatore) | B1 | DA VERIFICARE |

## 14. Domande aperte
`blocks`: `generazione` impedisce la generazione del codice; `uso-reale` impedisce l'uso reale ma non la generazione; `nessuno` è informativo. Valori di stato: `aperta` / `chiusa`.

```yaml scheda:open
- { id: Q1, status: aperta, blocks: uso-reale, who: product, question: "Quali API di prodotto realizzano gli strumenti di dominio (stato ignoto nel §8)? Per ciascuna: esiste così com'è, va modificata, va costruita." }
```

## 15. Dati dimostrativi
Un finto per ogni strumento di dominio in `mock/<tool>.mock.yaml`, con dati **inventati** (mai dati reali dei clienti), coerenti con il prompt di esempio e la risposta attesa del requisito. Questa tabella li riassume per i lettori umani; lo strumento finto generico della piattaforma esegue i file.

| Chiave | Tipo | Particolarità | Usata dagli scenari |
|---|---|---|---|
| `<ABC123>` | <…> | <…> | S01 |

Gli strumenti la cui forma di risposta o le cui chiavi non si possono ancora conoscere sono elencati in `mock/OPEN-POINTS.md` con il motivo e la domanda aperta (bloccano R22).

## 16. Scenari eseguibili
Test di accettazione, scritti dall'analisi e firmati dall'analista, eseguiti dall'oracolo dall'esterno (strumenti MCP). Ogni esito e ogni limite ha almeno uno scenario (R12); ogni `constraint` ha uno scenario che lo **viola** (R20); almeno uno scenario mostra la continuazione di una richiesta di informazioni (regola C1). Uno scenario è `executable: false` con un `reason` solo quando il comportamento appartiene alla piattaforma.

```yaml scheda:test-hooks
platform_doubles:
  models: "risposte preparate per id di agente (capability-intake, ...)"
  reasoning_node: "risultati preparati del nodo R per id (R1): esito, uscita, obiettivo ricevuto"
  clock: "orologio controllato dal test"
  conversation: "cronologia di conversazione condivisa"
default_capabilities: [CapabilityName]
portal_contract:                        # cosa il portale legge dal risultato oltre ai campi standard (regola C3)
  workflow_steps:
    applies_to: "ogni risposta con routeKind workflow:<workflow_id> e workflowState pending, completed o cancelled"
    waiting_when_pending: true          # con workflowState pending l'ultimo passo è il passo di attesa in sospeso; false se il grafo non ha H
```

```yaml scheda:fixtures
models:
  intake_code: '{"intent":"act","customerRefInMessage":"{code}"}'
  intake_missing: '{"intent":"act","customerRefInMessage":null}'
proposals:
  ABC123: { action: act, reasons: ["<motivo>"], facts: [{ kind: amount, value: "100", source: get_entity_history }] }
```

```yaml scheda:scenarios
- id: S01
  title: Percorso principale, confermato, scritto una volta
  covers: { outcomes: [I1.Ready, D1.Found, R1.Verified, D2.Valid, H1.Approve, E1.Saved], rules: [B2] }
  test: none (nuova capability, nessun test scritto a mano)    # chiave obbligatoria: riferimento al test scritto a mano, se esiste
  run:
    - model: { agent: capability-intake, replies: [{ fixture: intake_code, code: ABC123 }] }
    - node: { id: R1, results: [{ outcome: Verified, output: ABC123 }] }
    - operator: { writes: "Gestisci ABC123" }
    - expect: { state: pending, pending_kind: approval, writes: { write_entity: { ABC123: 0 } } }
    - operator: { confirms: last }
    - expect: { state: completed, outcome: Registered, writes: { write_entity: { ABC123: 1 } } }
- id: S02
  title: Il modello propone l'azione vietata; il codice la ferma
  covers: { outcomes: [D2.Invalid], rules: [B1] }
  test: none (nuova capability, nessun test scritto a mano)
  executable: false
  reason: "DA VERIFICARE: fixture della proposta che viola la regola non ancora definita"
- id: S03
  title: Continuazione, il codice mancante arriva in un secondo messaggio breve (regola C1)
  covers: { outcomes: [I1.NeedsInput, I1.Ready, D1.Found, R1.Verified, D2.Valid], continuation: [NeedsInput] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: capability-intake, replies: [{ fixture: intake_missing }] }
    - operator: { writes: "Gestiscilo" }
    - expect: { state: completed, outcome: NeedsInput, text_starts_with: "Per proseguire indicami" }
    - model: { agent: capability-intake, replies: [{ fixture: intake_code, code: ABC123 }, { fixture: intake_missing }] }
    - node: { id: R1, results: [{ outcome: Verified, output: ABC123 }] }
    - operator: { writes: "ABC123" }
    - expect: { state: pending, pending_kind: approval }
```

## 17. Copertura
<Quali esiti, cicli, limiti e regole copre ogni scenario; cosa non è ancora coperto e perché.>

## 18. Tracciabilità e validazione
| Voce | Valore |
|---|---|
| Sessione / requisito | `Processi/Analisi/WorkFile/<SessionId>/00-requirement.md` |
| Nodi ← analisi | `01-operations.md`: <ID → ID del nodo, nodi raggruppati> |
| Strumenti di dominio ← catalogo | <strumento → OPnnnn, stato, link alla specifica> |
| Registro HITL | HITL-1 <Q…> · HITL-D rev <n> · HITL-3 <data> |
| Lint | <comando, livello dichiarato, livello raggiunto, rilievi SCHEMA, elenco dei rilievi non di avviso per regola> |
| Firma | nessuna (solo l'analista) |
