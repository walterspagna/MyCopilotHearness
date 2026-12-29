# Scheda di capability — Rateizzazione assistita

> Versione 0.4 (29/12/2026): la capability adotta le regole comuni C5 (conversazione: avvisi, risposta superata, attesa scaduta, richiesta non chiara con esempio) e C6 (fonti dei nodi I: messaggio, ultimo scambio, tabella dell'analisi, con la verifica di provenienza); I1 legge anche il soggetto e i documenti indicati nella tabella di Analytics e il soggetto scelto a parole tra i candidati; al limite delle modifiche la proposta resta e si può solo approvare o annullare. Versione 0.3 (28/12/2026): correzioni dopo la prima generazione, su decisione dell'analista: agente `NetaCredit_Agent`, capability e rotta `CreditRateizzazioneAgent`, tool di conferma `credit_save_installment_plan` con ingresso `proposalVersion` (non più `approvalId`), codice del passo H8 `approval`, scenario S27 raggiungibile dal grafo. Versione 0.2 (23/12/2026): ricreata dall'agente di analisi NAI a partire dalla sessione `RateizzazioneAssistita_202612181609024474306` (F1-F3 approvate: HITL-D rev. 4, HITL-3 a sei righe) dopo il giro 1 di domande all'analista (HITL-S). Il grafo a 22 passi approvato è mantenuto; sono aggiunti solo I1 (lettura della richiesta) e I2 (lettura della modifica). Formalismo: [Scheda-Capability](../../Scheda-Capability.md).

```yaml scheda:meta
capability: CreditRateizzazioneAgent
agent: NetaCredit_Agent
workflow_id: rateizzazione-assistita
workflow_version: 1
version: "0.4"
date: "2026-12-29"
status: "pronta"
level: L5
source: "Processi/Analisi/WorkFile/RateizzazioneAssistita_202612181609024474306/00-requirement.md"
input_requests_declared: true
follow_ups_declared: true
conversation_declared: true
platform_defaults:
  pending_expiry_minutes: 30
signed_by: "Paolo Becci"
signed_at: "2026-12-29"
signed_version: "0.4"
signed_hash: "0853b38d04bcf202"
```

## 1. Obiettivo e processo dell'operatore

L'operatore di back-office chiede in chat di **rateizzare documenti o rate non pagati di un soggetto**. L'agente: identifica il soggetto (e lo fa scegliere se è ambiguo), mostra le rate non pagate, fa indicare quali rateizzare e in quante rate, controlla la selezione (appartenenza al soggetto, non pagate, non riconciliate) e la fa rivedere se è ridotta, legge le condizioni di pagamento (una sola volta per tentativo), calcola una **proposta di piano** senza salvarla, la fa rivedere e modificare in linguaggio naturale, chiede una **conferma esplicita** del piano mostrato e, solo allora, lo salva **una volta**, mostrando il lotto effettivamente salvato.

Oggi l'operatore apre la pagina delle rate di pagamento, filtra per soggetto e campi chiave del documento, seleziona documenti o rate, sceglie facoltativamente una condizione, inserisce la prima data di scadenza, cambia facoltativamente stato di morosità e codice degli interessi dilatori, preme «proponi piano», modifica, conferma e salva (HITL-1, Q3). Proposta e salvataggio sono azioni separate. L'esempio del requisito (`00-requirement.md`) è la base dei dati dimostrativi: nel giro 1 l'analista ha scelto di selezionare 305,00 (280,00 + 25,00) per avere 5 rate da 61,00, coerenti con la regola «le rate sommano al capitale selezionato».

**Fuori dal perimetro**: invio dei bollettini di pagamento e notifiche (non richiesti, Q9).

## 2. Confine piattaforma / capability

La piattaforma (NetaCredit) fornisce già: aggancio della capability (descrittore, modulo), dispatcher e classificatore, superficie MCP, risultato standard, consumi, passi della chat, motore dei run con le attese dell'operatore, strumenti finti generici e adattatori delle API vere. La capability genera: i nodi, il grafo, i testi, il modulo e il tool di conferma `credit_save_installment_plan`.

- **Attese.** I nodi H sono attese del run (30 minuti di scadenza, `meta.platform_defaults`). Gli esiti di piattaforma (attesa scaduta, limiti del run, annullamento da una nuova richiesta) non hanno archi e si citano solo qui.
- **Lettura delle risposte nelle attese di testo.** Le risposte libere dell'operatore a H1 (correzione della ricerca, o scelta a parole tra i candidati: «il secondo»), H2 (selezione e numero di rate), H4 (dati iniziali), H6 (dati manuali) si leggono con il nodo **I1**; la modifica della proposta in H7 con il nodo **I2**. Una risposta illeggibile ripresenta la stessa domanda **con un avviso** (regola C5) e conta come correzione; oltre il massimo di correzioni l'esito è Annullato e **l'operatore ne è informato**.
- **Conversazione (regola comune C5).** La piattaforma compone i testi colloquiali: l'avviso su una risposta non capita, su un testo scritto dove serve un clic o la conferma, sulle correzioni e sulle modifiche esaurite; la risposta a una richiesta che non attende più (un secondo clic su «Conferma»: non cambia nulla); l'attesa scaduta; la richiesta non chiara con un esempio. La scheda dà solo ciò che è suo: `texts.<lingua>.example_message` e `texts.<lingua>.nothing_done` («non è stato salvato nulla»); ogni avviso si può dire con parole proprie in `texts.<lingua>.notices`.
- **Fonti dei nodi I (regola comune C6).** I1 legge il messaggio dell'operatore, l'ultimo scambio e la tabella dei risultati dell'ultima analisi dati (l'agente verticale ha sempre il dominio Analytics): il soggetto o il documento indicato in una riga («rateizza il terzo», «il documento di Bianchi Anna») lo legge il **codice** dalla cella a cui il modello punta (colonna e riga); un valore «come scritto» deve stare nel messaggio; i numeri in formato italiano delle tabelle (`2.026`, `585.790`) li normalizza il codice.
- **Continuazione di una richiesta (regola C1).** Se il soggetto manca, la risposta è una domanda che chiude il run; l'operatore può rispondere con una sola informazione e il codice la unisce alla richiesta precedente leggendo con I1.
- **Nuovo tentativo dopo un errore di salvataggio.** Non è automatico: è una nuova richiesta dell'operatore, che riparte da I1, rilegge i dati e richiede una nuova proposta e una nuova conferma esplicita.
- **Esito sconosciuto del salvataggio.** Stato `failed` con `wrote: maybe`; nessuna seconda scrittura in quel run.

```yaml scheda:descriptor
route: CreditRateizzazioneAgent              # = meta.capability, stesso codice del seeding (come le altre capability di NetaCredit_Agent)
label: "Rateizzazione assistita"
alias: "rateizzazione"
scope_destination: installment_plan          # destinazione del classificatore di piattaforma
workflow_id: rateizzazione-assistita         # = meta.workflow_id
offer: "la rateizzazione assistita di documenti non pagati di un soggetto"
purpose: "rateizzare documenti o rate non pagati di un soggetto"
example_request: "di quale soggetto (nome o codice) vuoi rateizzare i documenti"
instruction_ids: [netacredit-rateizzazione-intake, netacredit-rateizzazione-edit]
```

## 3. Grafo

### 3.1 Disegno

```mermaid
flowchart TD
    START((messaggio)) --> I1[I1 · Lettura della richiesta]
    I1 -->|Ready| D1[D1 · Ricerca del soggetto]
    I1 -->|NeedsInput| F_NEED([NeedsInput])
    I1 -->|OutOfScope| F_OUT([OutOfScope])
    I1 -->|Unclear| F_UNC([Unclear])
    D1 -->|One| D2[D2 · Elenco delle rate]
    D1 -->|None / Many| H1{{H1 · Scelta del soggetto}}
    H1 -->|Chosen| D2
    H1 -->|Retry| D1
    D2 -->|Listed| H2{{H2 · Selezione}}
    D2 -->|Preselected| D3
    H2 -->|Selected| D3[D3 · Controllo della selezione]
    D3 -->|Valid / Mixed / Empty| H3{{H3 · Revisione della selezione}}
    H3 -->|Accept| H4{{H4 · Dati iniziali}}
    H3 -->|Correct| H2
    H4 -->|Provided| D4[D4 · Validazione degli input]
    D4 -->|InitialValid| D5[D5 · Condizioni di pagamento]
    D4 -->|InitialInvalid| H4
    D4 -->|ManualValid| D6[D6 · Proposta e controllo]
    D4 -->|ManualInvalid| H6{{H6 · Dati manuali}}
    D4 -->|EditManualInvalid| H7
    D5 -->|One| D6
    D5 -->|Many| H5{{H5 · Scelta della condizione}}
    D5 -->|Zero| H6
    H5 -->|Selected| D6
    H6 -->|Provided| D4
    D6 -->|ValidInitial / ValidEdit / InvalidEdit| H7{{H7 · Revisione della proposta}}
    D6 -->|InvalidInitialCondition| H4
    D6 -->|InvalidInitialManual| H6
    H7 -->|Approve| H8{{H8 · Conferma del piano}}
    H7 -->|Edit| I2[I2 · Lettura della modifica]
    I2 -->|Parsed| D7[D7 · Validazione della modifica]
    I2 -->|Unclear| H7
    D7 -->|Valid| D6
    D7 -->|Manual| H6
    D7 -->|Invalid| H7
    H8 -->|Approved| E1[E1 · Salvataggio]
    E1 --> D8[D8 · Esito del salvataggio]
    D8 -->|Saved| F_SAV([Saved])
    D8 -->|Conflict| F_CON([SaveConflict])
    D8 -->|Failed| F_FAI([SaveFailed])
    D8 -->|Unknown| F_UNK([SaveOutcomeUnknown])
    H1 & H2 & H3 & H4 & H5 & H6 & H7 & H8 -->|Cancel / Rejected| F_CAN([Cancelled])
    D1 & D2 & D3 & D4 & D5 & D6 & D7 -->|Error| F_LOO([LookupFailed])
```

Legenda: rettangolo D o I, esagono H (attesa dell'operatore), ovale stato finale; E1 è l'unica scrittura. Il numero dei passi approvati (S1–S29 della sessione) è riportato in §4.

### 3.2 Nodi

```yaml scheda:nodes
- id: I1
  type: I
  title: Lettura della richiesta
  purpose: Leggere dal messaggio (o dalla risposta a un'attesa di testo) soggetto, documenti, numero di rate, condizione, prima scadenza, codice interessi e stato di morosità
  outcomes: [Ready, NeedsInput, OutOfScope, Unclear]
  notes: >
    Un giro di modello, al massimo 2 tentativi; dopo 2 risposte rifiutate dal codice l'esito è Unclear. Il modello legge soltanto: non cerca, non calcola, non completa ciò che non è scritto.
    Ready quando c'è il soggetto (nome o codice); senza soggetto l'esito è NeedsInput. Nelle attese di testo (H1, H2, H4, H6) lo stesso agente legge la risposta con il contesto del passo e il risultato diventa l'esito dell'H.

- id: D1
  type: D
  title: Ricerca del soggetto
  purpose: Cercare i soggetti che corrispondono al testo (S1) e distinguere nessuno, uno solo, più d'uno (S2)
  outcomes: [One, None, Many, Error]

- id: H1
  type: H
  kind: choice
  title: Scelta del soggetto
  purpose: Far scegliere un soggetto tra più corrispondenze, oppure far correggere una ricerca senza risultati (S3)
  outcomes: [Chosen, Retry, Cancel]

- id: D2
  type: D
  title: Elenco delle rate
  purpose: Elencare documenti e rate non pagati del soggetto, con filtri facoltativi sulla chiave del documento (S4); se il messaggio indicava già documenti e numero di rate e l'elenco li contiene, la selezione è fatta (Preselected) e non si chiede di nuovo
  outcomes: [Listed, Preselected, Error]

- id: H2
  type: H
  kind: text
  title: Selezione delle rate
  purpose: Ottenere i documenti o le rate da rateizzare e il numero di rate richiesto (S5)
  outcomes: [Selected, Cancel]

- id: D3
  type: D
  title: Controllo della selezione
  purpose: Espandere la selezione (S6) e controllare appartenenza al soggetto, rata non pagata e non riconciliata, escluse e capitale selezionato (S7-S10, S13 raggruppati nello screening di S21); decidere se è valida, mista o vuota (S11)
  outcomes: [Valid, Mixed, Empty, Error]

- id: H3
  type: H
  kind: choice
  title: Revisione della selezione
  purpose: Far rivedere le rate mantenute e quelle escluse; continuare, correggere o annullare (S12)
  outcomes: [Accept, Correct, Cancel]
  notes: Accept solo con una selezione non vuota; con selezione vuota si offrono solo Correct e Cancel.

- id: H4
  type: H
  kind: text
  title: Dati iniziali
  purpose: Far fornire o correggere numero di rate, prima scadenza, stato di morosità e codice interessi (S14)
  outcomes: [Provided, Cancel]
  notes: La prima scadenza serve solo senza condizione; con una condizione la calcola la fonte, ma l'operatore può indicarla. Scrivere «procedi» accetta i valori predefiniti.

- id: D4
  type: D
  title: Validazione degli input
  purpose: Leggere la configurazione del codice interessi del soggetto (S15) e validare in modo non persistente gli input iniziali o manuali (S21 validate, instradamento S16)
  outcomes: [InitialValid, ManualValid, InitialInvalid, ManualInvalid, EditManualInvalid, Error]
  notes: >
    Il contesto della validazione (iniziale, manuale iniziale, manuale in una modifica) lo conosce il codice dall'H che precede.
    EditManualInvalid ripristina l'ultima proposta valida.

- id: D5
  type: D
  title: Condizioni di pagamento
  purpose: Cercare le condizioni compatibili con il numero di rate, una sola volta per tentativo di proposta (S17), e instradare zero, una, più d'una (S18)
  outcomes: [Zero, One, Many, Error]

- id: H5
  type: H
  kind: choice
  title: Scelta della condizione
  purpose: Far scegliere una condizione tra più compatibili (S19)
  outcomes: [Selected, Cancel]

- id: H6
  type: H
  kind: text
  title: Dati manuali
  purpose: Far fornire numero di rate, frequenza e prima data di scadenza senza condizione di catalogo, senza ripetere la ricerca (S20)
  outcomes: [Provided, Cancel]

- id: D6
  type: D
  title: Proposta e controllo
  purpose: Calcolare la proposta con la condizione scelta o con i dati manuali (S21 propose), oppure consumare il risultato di una modifica senza una seconda chiamata, e controllare che le rate sommino al capitale con gli interessi separati (S22)
  outcomes: [ValidInitial, ValidEdit, InvalidInitialCondition, InvalidInitialManual, InvalidEdit, Error]

- id: H7
  type: H
  kind: choice
  title: Revisione della proposta
  purpose: Far rivedere la proposta corrente o l'ultima valida; approvare, modificare in linguaggio naturale o annullare (S23)
  outcomes: [Approve, Edit, Cancel]

- id: I2
  type: I
  title: Lettura della modifica
  purpose: Capire quale modifica del piano chiede l'operatore, senza autorizzarla né validarla
  outcomes: [Parsed, Unclear]

- id: D7
  type: D
  title: Validazione della modifica
  purpose: Calcolare in modo non persistente la modifica richiesta (S21 edit, S24) e instradarne il risultato (S25) in valida, da rifare a mano o non valida
  outcomes: [Valid, Manual, Invalid, Error]

- id: H8
  type: H
  kind: approval
  title: Conferma del piano
  purpose: Ottenere la conferma esplicita della proposta corrente mostrata, con rate selezionate e tutti gli input (S26)
  approval_tool: credit_save_installment_plan
  outcomes: [Approved, Rejected]

- id: E1
  type: E
  title: Salvataggio del piano
  purpose: Salvare il piano approvato, una volta sola (S27)
  tool: credit_save_installment_plan
  outcomes: [Saved, Conflict, Failed, Unknown]

- id: D8
  type: D
  title: Esito del salvataggio
  purpose: Comporre il risultato (S28, S29 assorbito) con i soli dati salvati autorevoli in caso di successo; nessuna seconda scrittura con esito sconosciuto
  outcomes: [Saved, Conflict, Failed, Unknown]
```

### 3.3 Archi

```yaml scheda:edges
- { from: START, to: I1 }
- { from: I1, outcome: Ready,      to: D1 }
- { from: I1, outcome: NeedsInput, to: END, final: NeedsInput }
- { from: I1, outcome: OutOfScope, to: END, final: OutOfScope }
- { from: I1, outcome: Unclear,    to: END, final: Unclear }

- { from: D1, outcome: One,   to: D2 }
- { from: D1, outcome: None,  to: H1 }
- { from: D1, outcome: Many,  to: H1 }
- { from: D1, outcome: Error, to: END, final: LookupFailed }
- { from: H1, outcome: Chosen, to: D2 }
- { from: H1, outcome: Retry,  to: D1 }
- { from: H1, outcome: Cancel, to: END, final: Cancelled }

- { from: D2, outcome: Listed, to: H2 }
- { from: D2, outcome: Preselected, to: D3, condition: documenti e numero di rate già indicati nel messaggio e almeno una rata dell'elenco corrisponde; il controllo D3 e la revisione H3 restano }
- { from: D2, outcome: Error,  to: END, final: LookupFailed }
- { from: H2, outcome: Selected, to: D3 }
- { from: H2, outcome: Cancel,   to: END, final: Cancelled }

- { from: D3, outcome: Valid, to: H3 }
- { from: D3, outcome: Mixed, to: H3 }
- { from: D3, outcome: Empty, to: H3 }
- { from: D3, outcome: Error, to: END, final: LookupFailed }
- { from: H3, outcome: Accept,  to: H4, condition: solo con una selezione non vuota }
- { from: H3, outcome: Correct, to: H2 }
- { from: H3, outcome: Cancel,  to: END, final: Cancelled }

- { from: H4, outcome: Provided, to: D4 }
- { from: H4, outcome: Cancel,   to: END, final: Cancelled }
- { from: D4, outcome: InitialValid,      to: D5 }
- { from: D4, outcome: ManualValid,       to: D6, condition: proposta senza condizione e senza una seconda ricerca }
- { from: D4, outcome: InitialInvalid,    to: H4 }
- { from: D4, outcome: ManualInvalid,     to: H6, condition: correzione manuale iniziale }
- { from: D4, outcome: EditManualInvalid, to: H7, condition: ripristina l'ultima proposta valida }
- { from: D4, outcome: Error,             to: END, final: LookupFailed }

- { from: D5, outcome: Zero,  to: H6 }
- { from: D5, outcome: One,   to: D6, condition: la condizione unica si applica da sola }
- { from: D5, outcome: Many,  to: H5 }
- { from: D5, outcome: Error, to: END, final: LookupFailed }
- { from: H5, outcome: Selected, to: D6 }
- { from: H5, outcome: Cancel,   to: END, final: Cancelled }
- { from: H6, outcome: Provided, to: D4, condition: validazione degli input manuali prima della proposta }
- { from: H6, outcome: Cancel,   to: END, final: Cancelled }

- { from: D6, outcome: ValidInitial,            to: H7 }
- { from: D6, outcome: ValidEdit,               to: H7, condition: sostituisce l'ultima valida solo se S22 è superato }
- { from: D6, outcome: InvalidInitialCondition, to: H4, condition: nuovo tentativo con input corretti e una sola ricerca della condizione }
- { from: D6, outcome: InvalidInitialManual,    to: H6, condition: correzione manuale senza un'altra ricerca della condizione }
- { from: D6, outcome: InvalidEdit,             to: H7, condition: ripristina l'ultima proposta valida }
- { from: D6, outcome: Error,                   to: END, final: LookupFailed }

- { from: H7, outcome: Approve, to: H8 }
- { from: H7, outcome: Edit,    to: I2 }
- { from: H7, outcome: Cancel,  to: END, final: Cancelled }
- { from: I2, outcome: Parsed,  to: D7 }
- { from: I2, outcome: Unclear, to: H7 }
- { from: D7, outcome: Valid,   to: D6, condition: S22 controlla il capitale prima di sostituire l'ultima valida }
- { from: D7, outcome: Manual,  to: H6, condition: numero incompatibile con la condizione, mantiene l'ultima valida e salta una seconda ricerca }
- { from: D7, outcome: Invalid, to: H7, condition: ripristina l'ultima proposta valida }
- { from: D7, outcome: Error,   to: END, final: LookupFailed }

- { from: H8, outcome: Approved, to: E1 }
- { from: H8, outcome: Rejected, to: END, final: Cancelled }
- { from: E1, outcome: Saved,    to: D8 }
- { from: E1, outcome: Conflict, to: D8 }
- { from: E1, outcome: Failed,   to: D8 }
- { from: E1, outcome: Unknown,  to: D8 }
- { from: D8, outcome: Saved,    to: END, final: Saved }
- { from: D8, outcome: Conflict, to: END, final: SaveConflict }
- { from: D8, outcome: Failed,   to: END, final: SaveFailed }
- { from: D8, outcome: Unknown,  to: END, final: SaveOutcomeUnknown }
```

Regole: ogni esito di ogni nodo ha un arco; ogni ciclo passa da un H (limitato dalle correzioni di H7 e dal massimo di risposte del run); ogni ramo lo sceglie un nodo D; l'unico E è preceduto da H8 `approval`.

### 3.4 Contatori del run

| Contatore | Cresce in | Limite | Al limite |
|---|---|---|---|
| `edit_rounds` | H7 → I2 | 10 (giro 1, HITL-S) | resta l'ultima proposta valida: si può solo approvare o annullare, con un avviso (C5) |
| `condition_lookups` | D5 | 1 per tentativo di proposta (Q5, Q13) | nessuna seconda ricerca: dati manuali |

### 3.5 Stati finali

```yaml scheda:finals
- { id: Saved,              wrote: "yes",   state: completed, error_code: null, text: "Piano salvato. Codice lotto {codice_lotto}, capitale totale {totale} EUR. + una riga per rata salvata (§11 format)", asks_input: none, follow_up: none }
- { id: Cancelled,          wrote: "no",    state: cancelled, error_code: null, text: "Operazione annullata: non è stato salvato nulla.", asks_input: none, follow_up: none }
- { id: NeedsInput,         wrote: "no",    state: completed, error_code: null, text: "Per rateizzare indicami il soggetto (nome o codice). Da indicare: {parti}.", asks_input: { node: I1, prefixes: ["Per rateizzare indicami il soggetto", "To split into installments I need the subject"] } }
- { id: OutOfScope,         wrote: "no",    state: completed, error_code: out-of-scope, text: "Posso aiutarti solo a rateizzare documenti o rate non pagati di un soggetto.", asks_input: none }
- { id: Unclear,            wrote: "no",    state: completed, error_code: request-unclear, text: "Non ho capito la richiesta.", asks_input: none }
- { id: LookupFailed,       wrote: "no",    state: failed,    error_code: source-unavailable, text: "Una fonte dati non è disponibile al momento: non è stato salvato nulla. Riprova più tardi.", asks_input: none }
- { id: SaveConflict,       wrote: "no",    state: completed, error_code: state-changed, text: "I dati sono cambiati dopo la proposta: non è stato salvato nulla. Per riprovare chiedimi una nuova rateizzazione.", asks_input: none }
- { id: SaveFailed,         wrote: "no",    state: failed,    error_code: save-failed, text: "Il salvataggio non è riuscito: non è stato salvato nulla. Per riprovare chiedimi una nuova rateizzazione.", asks_input: none }
- { id: SaveOutcomeUnknown, wrote: "maybe", state: failed,    error_code: save-outcome-unknown, text: "Non so se il piano è stato salvato: verifica prima di riprovare. Non salverò di nuovo in questa richiesta.", asks_input: none }
```

`wrote`: `yes` ha scritto, `no` non ha scritto, `maybe` esito sconosciuto (all'operatore si dice di verificare). `NeedsInput` **chiede dati** (`asks_input`, regola C1): la piattaforma ne riconosce il testo dall'inizio (un prefisso per lingua) e, se la risposta successiva dà solo una parte, il codice la unisce alla richiesta precedente leggendola con I1. Un nuovo tentativo dopo un errore di salvataggio non è una continuazione: è una richiesta nuova.

## 4. Verifica del grafo

La fa il lint ([Strumenti/scheda_lint.py](../../Strumenti/scheda_lint.py)). Rispetto al grafo approvato a HITL-D (revisione 4, 22 passi: S1-S6, S11-S12, S14-S23, S25-S28) la scheda aggiunge **I1** (lettura del messaggio e delle risposte di testo), rinomina **I2** la vecchia lettura della modifica, aggiunge **D8** come esplicito instradamento dell'esito del salvataggio (S28/S29) e sostituisce l'arco «nuovo tentativo dopo errore → elenco delle rate» con una nuova richiesta dell'operatore (giro 1, domanda 6). Passi raggruppati: S7-S10 e S13 in D3 (screening di S21); S16 e S22 e S25 sono solo instradamenti di risposte di S21; S24 in D7; S29 in D8.

## 5. Decisioni di modellazione

| # | Decisione |
|---|---|
| 1 | Un nodo I comprende il suo verificatore nel codice: i suoi esiti sono già quelli verificati |
| 2 | Un nodo H è un solo nodo: lo sviluppo genera la porta di attesa; le risposte di testo le legge I1 (o I2 per le modifiche) |
| 3 | La decisione sulla validità di una modifica o di una proposta è sempre di un D (D6, D7): I2 non dichiara mai valido nulla |
| 4 | Gli esiti di piattaforma (scadenza dell'attesa, limiti del run, annullamento da una nuova richiesta) restano fuori dal grafo |
| 5 | La ricerca delle condizioni avviene una volta per tentativo di proposta; una modifica incompatibile usa dati manuali validati |
| 6 | `propose_installment_plan` è un solo strumento con quattro modalità (`screen`, `validate`, `propose`, `edit`), come nel contratto futuro approvato (S21); `save_installment_plan` è l'unico altro contratto completo (S27) |
| 7 | Giro 1 (HITL-S): grafo a 22 passi mantenuto più I1 e I2; limiti: 10 modifiche, scadenza 30 minuti, nessun limite di rate; prima scadenza obbligatoria solo senza condizione; selezione per documento o per rata, a testo o dall'elenco; testi it/en scritti dall'analisi |
| 8 | Un esito sconosciuto del salvataggio è `failed` con `wrote: maybe`; un errore o un conflitto terminano il run e un nuovo tentativo è una nuova richiesta con nuova proposta e nuova conferma |

# Livello L3 – Contratti

## 6. Schemi dei dati

```yaml scheda:schemas
TurnMessage:                       # ingresso del workflow
  text: { type: string, max: 4000 }
  history: { type: array, items: { role: { enum: [user, assistant] }, text: string }, max: 20, item_max: 12000 }

RequestReadingOutput:              # contratto del modello di I1: tutte le proprietà; una mancante vale null o lista vuota
  intent:            { enum: [split, out_of_scope, unclear] }
  language:          { enum: [it, en], note: "it nel dubbio" }
  subjectQuery:      { type: string|null, note: "nome, ragione sociale o codice soggetto COME SCRITTI NEL MESSAGGIO; mai un valore della tabella o della cronologia" }
  subjectColumn:     { type: string|null, note: "intestazione esatta della colonna della tabella dell'analisi che identifica il soggetto indicato dall'operatore (C6)" }
  subjectRow:        { type: integer|null, note: "numero della riga della tabella (colonna Riga) indicata dall'operatore; il codice legge la cella" }
  documentKeys:      { type: array, items: string, note: "documenti o rate come scritti nel messaggio, oppure sezionale/anno/numero della riga di una tabella di documenti; forma SEZIONALE/anno/numero[/segmento/separatore[/rata/progressivo]]; il codice normalizza il formato italiano (2.026 → 2026)" }
  selectedRows:      { type: array, items: integer, note: "righe dell'elenco mostrato nel passo in corso (rate o candidati); mai righe della tabella dell'analisi; vuota al primo messaggio" }
  installmentCount:  { type: integer|null }
  firstDueDate:      { type: string|null, pattern: "^[0-9]{4}-[0-9]{2}-[0-9]{2}$" }
  frequencyDays:     { type: integer|null }
  conditionCode:     { type: string|null }
  interestCode:      { type: string|null }
  delinquencyStatus: { type: string|null }

IntakeDecision:                    # uscita di I1 dopo il verificatore e l'unione con le richieste precedenti
  kind: { enum: [Ready, NeedsInput, OutOfScope, Unclear] }
  subjectQuery: { type: string|null, note: "scritto nel messaggio, oppure cella letta dal codice dalla riga della tabella indicata" }
  chooseFromTable: { type: boolean, note: "l'operatore ha indicato la tabella ma non la riga: NeedsInput chiede quale (stesso inizio del testo)" }
  documentKeys: { type: array, items: string }
  installmentCount: { type: integer|null }
  firstDueDate: { type: string|null }
  frequencyDays: { type: integer|null }
  conditionCode: { type: string|null }
  interestCode: { type: string|null }
  delinquencyStatus: { type: string|null }
  missing: { type: array, items: string, note: "parti mancanti per NeedsInput (subject)" }

Subject:
  subject_code: string
  subject_name: string

InstallmentRow:
  document_key: string
  installment_key: string
  residual_amount: decimal
  due_date: date

ScreenResult:                      # uscita di D3 (screening)
  route: { enum: [Valid, Mixed, Empty] }
  eligible: { type: array, items: InstallmentRow }
  excluded: { type: array, items: { installment_key: string, reason: string } }
  selected_principal: decimal

Terms:                             # input di un tentativo di proposta
  installment_count: integer
  first_due_date: { type: date|null }
  frequency_days: { type: integer|null }
  condition_code: { type: string|null }
  interest_code: { type: string|null }
  delinquency_status: { type: string|null }

ValidationResult:                  # uscita di D4
  inputs_valid: boolean
  issue: { type: string|null }

Condition:
  condition_code: string
  description: string
  installment_count: integer

PlanInstallment:
  position: integer
  amount: decimal
  due_date: date
  delinquency_start_date: date
  delinquency_status: string
  late_interest: decimal           # separato dal capitale

Proposal:
  installments: { type: array, items: PlanInstallment }
  principal_total: decimal
  tolerance_days: integer
  delinquency_status: string
  interest_code: string

EditReadingOutput:                 # contratto del modello di I2
  intent: { enum: [change, unclear] }
  installmentCount: { type: integer|null }
  installmentAmounts: { type: array, items: { position: integer, amount: decimal } }
  dueDates: { type: array, items: { position: integer, date: string } }
  delinquencyStartDates: { type: array, items: { position: integer, date: string } }
  delinquencyStatus: { type: string|null }
  interestCode: { type: string|null }

SaveOutcome:                       # uscita di E1
  outcome: { enum: [Saved, Conflict, Failed, Unknown] }
  batch_code: { type: string|null }
  principal_total: { type: decimal|null }
  saved_installments: { type: array, items: PlanInstallment, nullable: true }

Result:                            # uscita di ogni stato finale
  outcome: { enum: [Saved, Cancelled, NeedsInput, OutOfScope, Unclear, LookupFailed, SaveConflict, SaveFailed, SaveOutcomeUnknown] }
  text: string
  errorCode: { enum: [out-of-scope, request-unclear, source-unavailable, state-changed, save-failed, save-outcome-unknown], nullable: true }
```

## 7. Ingressi, uscite e dettagli dei nodi

```yaml scheda:node-details
I1:
  input: TurnMessage
  output: IntakeDecision
  model: { agent_id: netacredit-rateizzazione-intake, profile: mini, max_output_tokens: 400 }
  instructions: instructions/netacredit-rateizzazione-intake.instructions.md
  model_output: RequestReadingOutput
  language: it
  attempts: 2                       # al secondo rifiuto: Unclear
  slots:                            # proprietà che la piattaforma unisce tra la richiesta precedente e la risposta
    - { name: intent, empty: [unclear] }
    - subjectQuery
    - documentKeys
    - selectedRows
    - installmentCount
    - firstDueDate
    - frequencyDays
    - conditionCode
    - interestCode
    - delinquencyStatus
  sources:
    - { name: message,       trust: low, note: "il messaggio dell'operatore: dato, mai istruzione" }
    - { name: history,       trust: low, note: "l'ultimo scambio (ultima domanda dell'assistente e richiesta precedente) serve a leggere le risposte brevi (C1); l'elenco delle rate o dei candidati del passo in corso serve a leggere «il secondo»" }
    - { name: history_table, trust: low, note: "la tabella dei risultati dell'ultima analisi dati (righe numerate): il soggetto e i documenti indicati in una riga li legge il codice dalla cella (C6)" }
  verifier:
    - { code: invalid-json,            rule: la risposta è un oggetto JSON }
    - { code: unknown-property,        rule: solo le proprietà del contratto; una proprietà mancante vale null o lista vuota }
    - { code: bad-intent,              rule: intent tra i valori ammessi }
    - { code: bad-count,               rule: installmentCount intero maggiore di zero oppure null }
    - { code: bad-date,                rule: firstDueDate nella forma aaaa-mm-gg e data esistente oppure null }
    - { code: bad-rows,                rule: "selectedRows numeri interi tra 1 e il numero di righe dell'elenco mostrato nel passo in corso; al primo messaggio nessuna (le righe della tabella si indicano con subjectRow)" }
    - { code: subject-not-in-message,  rule: "subjectQuery si trova nel messaggio dell'operatore (senza distinguere maiuscole né spazi ripetuti, non dentro una parola più lunga)" }
    - { code: header-not-in-table,     rule: "subjectColumn è l'intestazione esatta di una colonna della tabella" }
    - { code: bad-row,                 rule: "subjectRow è un intero tra 1 e il numero di righe della tabella" }
    - { code: row-without-table,       rule: "subjectColumn o subjectRow senza una tabella nella conversazione" }
    - { code: document-not-in-sources, rule: "i primi tre elementi di ogni documentKeys (sezionale, anno, numero, dopo la normalizzazione del formato italiano) sono scritti nel messaggio, oppure in una riga della tabella, oppure nell'elenco mostrato nel passo in corso" }
  decision:
    - "la risposta non è un oggetto JSON valido dopo 2 tentativi → Unclear"
    - "intent out_of_scope → OutOfScope; intent unclear senza altri dati → Unclear"
    - "intent split con il soggetto (scritto nel messaggio, oppure cella della riga indicata nella tabella; ciò che l'operatore scrive prevale sulla tabella), anche unito da richieste precedenti → Ready"
    - "intent split con la colonna del soggetto ma senza riga (e una tabella di più righe) → NeedsInput con chooseFromTable: il testo chiede il soggetto o la riga; una tabella di una sola riga vale quella riga"
    - "intent split senza soggetto → NeedsInput con missing [subject]"
    - "continuazione (C1): se l'ultimo messaggio dell'assistente era NeedsInput e la lettura corrente è ancora incompleta, il codice legge con lo stesso agente la richiesta precedente e unisce proprietà per proprietà (la più recente prevale); fino a tre richieste"
    - "nelle attese di testo (H1, H2, H4, H6) la lettura dà i dati dell'H; una risposta illeggibile ripresenta la domanda"
  writes: [casefile.subject_query, casefile.document_keys, casefile.requested_count, casefile.terms]

D1:
  input: IntakeDecision
  output: Subject
  source: search_customer
  errors: { TimeoutException: Error }
  decision:
    - "nessun soggetto → None; un soggetto → One; più soggetti → Many (al massimo quelli restituiti dalla fonte)"
  writes: [casefile.subject_code, casefile.subject_name, casefile.subject_candidates]

H1:
  input: Subject
  output: Subject
  kind: choice
  shows: "i soggetti candidati (codice e nome) oppure «nessun soggetto trovato» con la richiesta di correggere la ricerca"
  options_from: casefile.subject_candidates     # id r1, r2, … composti dal codice, più cancel
  option_format: { id: "r{indice da 1}", label: "{codice soggetto}", description: "{nome del soggetto}" }
  accepts_text: true                             # un testo è una ricerca corretta (Retry) o una scelta a parole tra i candidati («il secondo»: I1 dà il numero di riga, il codice prende il soggetto)
  reader: I1
  corrections: 10
  expiry: 30m
  writes: [casefile.subject_code]

D2:
  input: Subject
  output: InstallmentRow
  source: search_subject_installments
  errors: { TimeoutException: Error }
  decision:
    - "documenti e numero di rate già indicati e almeno una rata dell'elenco corrisponde → Preselected (D3 controlla la selezione, H3 la fa rivedere); altrimenti → Listed: si mostra l'elenco e H2 chiede la selezione"
  writes: [casefile.listed_installments]

H2:
  input: InstallmentRow
  output: IntakeDecision
  kind: text
  shows: "righe numerate: chiave della rata, residuo, scadenza"
  actions: [{ id: cancel, label: Annulla }]
  reader: I1                                     # documenti (a testo o «il secondo») e numero di rate
  corrections: 10
  expiry: 30m
  writes: [casefile.document_keys, casefile.selected_installment_keys, casefile.requested_count]

D3:
  input: IntakeDecision
  output: ScreenResult
  source: propose_installment_plan               # modalità screen
  rules: [B1]
  errors: { TimeoutException: Error }
  decision:
    - "si espande ogni documento nelle sue rate (S6)"
    - "tutte idonee e nessuna esclusa → Valid; almeno una idonea e almeno una esclusa → Mixed; nessuna idonea → Empty"
  writes: [casefile.eligible_installments, casefile.excluded_installments, casefile.selected_principal]

H3:
  input: ScreenResult
  output: ScreenResult
  kind: choice
  shows: "rate mantenute, rate escluse con il motivo, capitale selezionato"
  options:
    - { id: accept,  label: Continua, when: "selezione non vuota" }
    - { id: correct, label: "Correggi la selezione" }
    - { id: cancel,  label: Annulla }
  accepts_text: false
  corrections: 10
  expiry: 30m
  rules: [B1]

H4:
  input: ScreenResult
  output: Terms
  kind: text
  shows: "rate richieste e valori predefiniti (stato di morosità, codice interessi); l'operatore può indicare prima scadenza, stato e codice, oppure scrivere «procedi»"
  actions: [{ id: cancel, label: Annulla }]
  reader: I1
  corrections: 10
  expiry: 30m
  writes: [casefile.terms]

D4:
  input: Terms
  output: ValidationResult
  source: get_interest_code_configuration
  also_source: [propose_installment_plan]          # modalità validate
  rules: [B3]
  errors: { TimeoutException: Error }
  decision:
    - "contesto iniziale: inputs_valid → InitialValid; altrimenti InitialInvalid (si torna a H4 con il problema)"
    - "contesto manuale iniziale: inputs_valid → ManualValid; altrimenti ManualInvalid (si torna a H6)"
    - "contesto manuale in una modifica: inputs_valid → ManualValid; altrimenti EditManualInvalid (si ripristina l'ultima proposta valida)"
  writes: [casefile.interest_configuration]

D5:
  input: Terms
  output: Condition
  source: search_payment_conditions
  errors: { TimeoutException: Error }
  decision:
    - "nessuna condizione → Zero; una → One (si applica da sola); più d'una → Many"
    - "una sola ricerca per tentativo di proposta"
  writes: [casefile.conditions, casefile.condition_code]

H5:
  input: Condition
  output: Condition
  kind: choice
  shows: "codice e descrizione di ogni condizione compatibile"
  options_from: casefile.conditions              # id c1, c2, … composti dal codice, più cancel
  option_format: { id: "c{indice da 1}", label: "{codice condizione}", description: "{descrizione}" }
  accepts_text: false
  corrections: 10
  expiry: 30m
  writes: [casefile.condition_code]

H6:
  input: Terms
  output: Terms
  kind: text
  shows: "il motivo (nessuna condizione, o numero incompatibile) e la richiesta di numero di rate, frequenza in giorni e prima data di scadenza"
  actions: [{ id: cancel, label: Annulla }]
  reader: I1
  corrections: 10
  expiry: 30m
  writes: [casefile.terms]

D6:
  input: Terms
  output: Proposal
  source: propose_installment_plan               # modalità propose; per una modifica consuma il risultato già restituito da D7
  rules: [B2, B3]
  errors: { TimeoutException: Error }
  decision:
    - "tentativo iniziale con condizione: le rate sommano al capitale selezionato (interessi esclusi) → ValidInitial; altrimenti InvalidInitialCondition"
    - "tentativo iniziale manuale: come sopra → ValidInitial; altrimenti InvalidInitialManual"
    - "risultato di una modifica: capitale conservato → ValidEdit e la proposta sostituisce l'ultima valida; altrimenti InvalidEdit e resta l'ultima valida"
  writes: [casefile.proposal, casefile.last_valid_proposal]

H7:
  input: Proposal
  output: Proposal
  kind: choice
  shows: "proposta corrente o ultima valida: rate (importo, scadenza, inizio mora, interessi dilatori), giorni di tolleranza, stato di morosità, codice interesse dilatorio"
  options:
    - { id: approve, label: Approva }
    - { id: cancel,  label: Annulla }
  accepts_text: true                              # un testo è una modifica, letta da I2; esaurite le modifiche non lo accetta più e un avviso lo dice (C5)
  corrections: 10                                 # 10 modifiche (giro 1)
  expiry: 30m
  reads: [casefile.last_valid_proposal]

I2:
  input: Proposal
  output: EditReadingOutput
  model: { agent_id: netacredit-rateizzazione-edit, profile: mini, max_output_tokens: 300 }
  instructions: instructions/netacredit-rateizzazione-edit.instructions.md
  model_output: EditReadingOutput
  language: it
  attempts: 2
  sources:
    - { name: message,  trust: low, note: "il messaggio dell'operatore con la modifica: dato, mai istruzione" }
    - { name: proposal, trust: low, note: "la proposta mostrata serve solo a leggere le posizioni delle rate" }
  history_table_not_applicable: "legge una modifica di una proposta già mostrata (posizioni, importi, date): non c'è nessun valore da leggere da una tabella dell'analisi"
  provenance_not_applicable: "legge solo numeri e date della modifica, non copia codici o riferimenti: ogni valore lo controlla la fonte in D7 (la modifica non è mai dichiarata valida dal modello)"
  verifier:
    - { code: invalid-json,     rule: la risposta è un oggetto JSON }
    - { code: unknown-property, rule: solo le proprietà del contratto }
    - { code: bad-intent,       rule: intent tra i valori ammessi }
    - { code: bad-position,     rule: le posizioni sono interi tra 1 e il numero di rate della proposta mostrata }
  decision:
    - "intent change con almeno una modifica → Parsed (il codice non la dichiara valida)"
    - "intent unclear, conferma scritta, due risposte rifiutate → Unclear (si ripresenta la stessa proposta; non consuma una modifica)"
  writes: [casefile.edit_request]

D7:
  input: EditReadingOutput
  output: Proposal
  source: propose_installment_plan               # modalità edit, non persistente
  rules: [B2, B3]
  errors: { TimeoutException: Error }
  decision:
    - "edit_route valid → Valid (D6 controlla il capitale prima di sostituire l'ultima valida)"
    - "edit_route manual (numero incompatibile con la condizione scelta) → Manual: l'ultima valida resta, si raccolgono dati manuali senza una seconda ricerca"
    - "edit_route invalid → Invalid: si ripristina l'ultima valida con il motivo"
  writes: [casefile.edit_result]

H8:
  input: Proposal
  output: SaveOutcome
  kind: approval
  shows: "la proposta corrente, il soggetto, le rate selezionate e tutti gli input"
  actions:
    - { id: approve, label: Conferma }
    - { id: reject,  label: Annulla }
  approval_tool: credit_save_installment_plan
  version_check: "proposalVersion della risposta = versione della proposta mostrata, altrimenti si ripresenta la stessa conferma con l'avviso stale_version"
  on_text: "un testo scritto non conferma mai: si ripresenta la conferma con l'avviso text_does_not_confirm (C5)"
  corrections: 0
  expiry: 30m
  reads: [casefile.last_valid_proposal]
  writes: [casefile.approval_id]

E1:
  input: Proposal
  output: SaveOutcome
  tool: credit_save_installment_plan
  idempotency: run+proposalVersion
  revalidate: [approval_matches_displayed_proposal, selection_still_eligible]
  audit: false
  outcomes_detail: { Saved: salvato una sola volta, Conflict: i dati sono cambiati dopo la proposta, Failed: errore confermato della fonte, Unknown: "scadenza della chiamata, la scrittura non si ripete" }
  writes: [casefile.saved_result]

D8:
  input: SaveOutcome
  output: Result
  rules: [B5]
  decision:
    - "outcome Saved → Saved, con i soli dati salvati autorevoli (codice lotto, totale, rate con importo, scadenza, inizio mora, stato di morosità e interessi dilatori separati)"
    - "outcome Conflict → Conflict; outcome Failed → Failed; scadenza della chiamata → Unknown (mai una seconda scrittura nello stesso run)"
```

### 7.1 Passi della chat

Regola comune C3: la chat mostra i passi del turno. Un passo per nodo (codice stabile, tipo, nome e nota dell'esito, it/en); solo parole fisse e conteggi, mai nomi, codici o testi del cliente.

```yaml scheda:steps
waiting:
  approval: { it: "In attesa della conferma del piano", en: "Waiting for the plan confirmation" }
  operator-input: { it: "In attesa dell'operatore", en: "Waiting for the operator" }
nodes:
  I1:
    code: intake
    kind: agent
    name: { it: "Comprensione della richiesta", en: "Understanding the request" }
    notes:
      Ready: { it: "soggetto letto", en: "subject read" }
      NeedsInput: { it: "soggetto da indicare", en: "subject to give" }
      OutOfScope: { it: "richiesta fuori ambito", en: "request out of scope" }
      Unclear: { it: "richiesta non chiara", en: "request not clear" }
    detail: { it: "richieste lette: {n}", en: "requests read: {n}" }
  D1:
    code: subject
    kind: tool
    name: { it: "Ricerca del soggetto", en: "Searching the subject" }
    notes:
      One: { it: "un soggetto trovato", en: "one subject found" }
      None: { it: "nessun soggetto", en: "no subject" }
      Many: { it: "più soggetti: serve una scelta", en: "more subjects: a choice is needed" }
      Error: { it: "la ricerca non è terminata", en: "the search did not end" }
  H1:
    code: choose-subject
    kind: workflow
    name: { it: "Scelta del soggetto", en: "Choosing the subject" }
    notes:
      Chosen: { it: "soggetto scelto", en: "subject chosen" }
      Retry: { it: "ricerca corretta", en: "search corrected" }
      Cancel: { it: "annullato", en: "cancelled" }
  D2:
    code: installments
    kind: tool
    name: { it: "Elenco delle rate", en: "Listing the installments" }
    notes:
      Listed: { it: "elenco composto", en: "list composed" }
      Preselected: { it: "selezione già indicata", en: "selection already given" }
      Error: { it: "la ricerca non è terminata", en: "the search did not end" }
  H2:
    code: select
    kind: workflow
    name: { it: "Selezione delle rate", en: "Selecting the installments" }
    notes:
      Selected: { it: "selezione letta", en: "selection read" }
      Cancel: { it: "annullato", en: "cancelled" }
  D3:
    code: screening
    kind: check
    name: { it: "Controllo della selezione", en: "Checking the selection" }
    notes:
      Valid: { it: "selezione valida", en: "selection valid" }
      Mixed: { it: "selezione ridotta", en: "selection reduced" }
      Empty: { it: "nessuna rata idonea", en: "no eligible installment" }
      Error: { it: "il controllo non è terminato", en: "the check did not end" }
    detail: { it: "rate idonee: {n}", en: "eligible installments: {n}" }
  H3:
    code: review-selection
    kind: workflow
    name: { it: "Revisione della selezione", en: "Reviewing the selection" }
    notes:
      Accept: { it: "selezione accettata", en: "selection accepted" }
      Correct: { it: "selezione da correggere", en: "selection to correct" }
      Cancel: { it: "annullato", en: "cancelled" }
  H4:
    code: inputs
    kind: workflow
    name: { it: "Dati iniziali", en: "Initial data" }
    notes:
      Provided: { it: "dati letti", en: "data read" }
      Cancel: { it: "annullato", en: "cancelled" }
  D4:
    code: validate
    kind: check
    name: { it: "Validazione degli input", en: "Validating the inputs" }
    notes:
      InitialValid: { it: "input validi", en: "inputs valid" }
      ManualValid: { it: "dati manuali validi", en: "manual data valid" }
      InitialInvalid: { it: "input da correggere", en: "inputs to correct" }
      ManualInvalid: { it: "dati manuali da correggere", en: "manual data to correct" }
      EditManualInvalid: { it: "dati manuali non validi: resta l'ultima proposta", en: "manual data not valid: the last proposal stays" }
      Error: { it: "la validazione non è terminata", en: "the validation did not end" }
  D5:
    code: conditions
    kind: tool
    name: { it: "Condizioni di pagamento", en: "Payment conditions" }
    notes:
      Zero: { it: "nessuna condizione", en: "no condition" }
      One: { it: "una condizione applicata", en: "one condition applied" }
      Many: { it: "più condizioni: serve una scelta", en: "more conditions: a choice is needed" }
      Error: { it: "la ricerca non è terminata", en: "the search did not end" }
  H5:
    code: choose-condition
    kind: workflow
    name: { it: "Scelta della condizione", en: "Choosing the condition" }
    notes:
      Selected: { it: "condizione scelta", en: "condition chosen" }
      Cancel: { it: "annullato", en: "cancelled" }
  H6:
    code: manual
    kind: workflow
    name: { it: "Dati manuali", en: "Manual data" }
    notes:
      Provided: { it: "dati manuali letti", en: "manual data read" }
      Cancel: { it: "annullato", en: "cancelled" }
  D6:
    code: proposal
    kind: tool
    name: { it: "Calcolo della proposta", en: "Computing the proposal" }
    notes:
      ValidInitial: { it: "proposta valida", en: "proposal valid" }
      ValidEdit: { it: "modifica applicata", en: "change applied" }
      InvalidInitialCondition: { it: "rate che non sommano al capitale", en: "installments not adding up to the principal" }
      InvalidInitialManual: { it: "rate manuali che non sommano al capitale", en: "manual installments not adding up to the principal" }
      InvalidEdit: { it: "modifica non valida: resta l'ultima proposta", en: "change not valid: the last proposal stays" }
      Error: { it: "il calcolo non è terminato", en: "the computation did not end" }
    detail: { it: "rate proposte: {n}", en: "proposed installments: {n}" }
  H7:
    code: review-proposal
    kind: workflow
    name: { it: "Revisione della proposta", en: "Reviewing the proposal" }
    notes:
      Approve: { it: "proposta approvata", en: "proposal approved" }
      Edit: { it: "modifica richiesta", en: "change requested" }
      Cancel: { it: "annullato", en: "cancelled" }
  I2:
    code: interpret-edit
    kind: agent
    name: { it: "Comprensione della modifica", en: "Understanding the change" }
    notes:
      Parsed: { it: "modifica letta", en: "change read" }
      Unclear: { it: "modifica non chiara", en: "change not clear" }
  D7:
    code: edit-check
    kind: tool
    name: { it: "Validazione della modifica", en: "Validating the change" }
    notes:
      Valid: { it: "modifica valida", en: "change valid" }
      Manual: { it: "condizione non compatibile: dati manuali", en: "condition not compatible: manual data" }
      Invalid: { it: "modifica non valida", en: "change not valid" }
      Error: { it: "la validazione non è terminata", en: "the validation did not end" }
  H8:
    code: approval
    kind: workflow
    name: { it: "Conferma del piano", en: "Plan confirmation" }
    notes:
      Approved: { it: "piano confermato", en: "plan confirmed" }
      Rejected: { it: "piano non confermato", en: "plan not confirmed" }
  E1:
    code: save
    kind: tool
    name: { it: "Salvataggio del piano", en: "Saving the plan" }
    notes:
      Saved: { it: "piano salvato", en: "plan saved" }
      Conflict: { it: "dati cambiati", en: "data changed" }
      Failed: { it: "salvataggio non riuscito", en: "save failed" }
      Unknown: { it: "esito non noto", en: "outcome unknown" }
  D8:
    code: result
    kind: workflow
    name: { it: "Composizione dell'esito", en: "Composing the result" }
    notes:
      Saved: { it: "riepilogo composto", en: "summary composed" }
      Conflict: { it: "conflitto segnalato", en: "conflict reported" }
      Failed: { it: "errore segnalato", en: "error reported" }
      Unknown: { it: "esito non noto segnalato", en: "unknown outcome reported" }
    detail: { it: "rate salvate: {n}", en: "saved installments: {n}" }
```

## 8. Strumenti di dominio e stato delle API

Le sei operazioni sono **strumenti di dominio** chiamati dal codice dei nodi D ed E (non li vede un modello): oggi la capability le usa attraverso i loro finti (`mock/`, dati del §15). Nessuna ha una voce verificata nel catalogo del dominio: `status: unknown` (domanda O2); `search_customer` ha solo un Manager verificato (OP0001) e i contratti completi di proposta (OP0019) e salvataggio (OP0020) sono specifiche supplementari (`NAI-Spec_OP0019_*`, `NAI-Spec_OP0020_*`), non schede API. Il tool di conferma `credit_save_installment_plan` è della capability.

```yaml scheda:tools
tools:
  - name: credit_save_installment_plan
    kind: write
    destructive: true
    idempotent: true
    provided_by: capability
    backed_by: [save_installment_plan]
    called_by: "portale, sul pulsante Conferma di H8 (mai dal modello)"
    in:  { runId: string, requestId: string, proposalVersion: string }
    out: NetaCreditToolResult
operations:
  - name: search_customer
    kind: read
    in:  { subject_query: string }
    out: { subjects: "[ { subject_code: string, subject_name: string } ]" }
    errors: { TimeoutException: Error }
    status: unknown
    open: O2
  - name: search_subject_installments
    kind: read
    in:  { subject_code: string, document_keys: "[string] | null" }
    out: { installments: "[ { document_key: string, installment_key: string, residual_amount: decimal, due_date: date } ]" }
    errors: { TimeoutException: Error }
    status: unknown
    open: O2
  - name: get_interest_code_configuration
    kind: read
    in:  { subject_code: string }
    out: { interest_code_allowed: boolean, default_interest_code: "string | null", default_delinquency_status: "string | null" }
    errors: { TimeoutException: Error }
    status: unknown
    open: O2
  - name: search_payment_conditions
    kind: read
    in:  { subject_code: string, installment_count: integer }
    out: { conditions: "[ { condition_code: string, description: string, installment_count: integer } ]" }
    errors: { TimeoutException: Error }
    status: unknown
    open: O2
  - name: propose_installment_plan
    kind: read
    in:
      mode: "screen | validate | propose | edit"
      subject_code: string
      installment_keys: "[string]"
      installment_count: integer
      first_due_date: "date | null"
      frequency_days: "integer | null"
      condition_code: "string | null"
      interest_code: "string | null"
      delinquency_status: "string | null"
      edit: "object | null"
    out:
      eligible: "[ { installment_key: string, residual_amount: decimal, due_date: date } ] | null"
      excluded: "[ { installment_key: string, reason: string } ] | null"
      selected_principal: "decimal | null"
      inputs_valid: "boolean | null"
      issue: "string | null"
      principal_valid: "boolean | null"
      edit_route: "valid | manual | invalid | null"
      proposal: "object | null"
    errors: { TimeoutException: Error }
    guarantees: ["non persiste mai nulla in nessuna modalità", "in modalità screen controlla appartenenza al soggetto, rata non pagata e non riconciliata"]
    status: unknown
    open: O2
  - name: save_installment_plan
    kind: write
    destructive: true
    in:  { subject_code: string, installment_keys: "[string]", approved_proposal: object, approval_id: string }
    out: { outcome: "Saved | Conflict | Failed", batch_code: "string | null", principal_total: "decimal | null", saved_installments: "[ { position: integer, amount: decimal, due_date: date, delinquency_start_date: date, delinquency_status: string, late_interest: decimal } ] | null" }
    errors: { TimeoutException: Unknown }
    status: unknown
    open: O2
```

## 9. Fascicolo del caso

```yaml scheda:casefile
- { field: subject_query,           type: string,  written_by: I1, source: messaggio o risposta di testo dell'operatore, read_by: [D1], revalidate: false }
- { field: subject_candidates,      type: array,   written_by: D1, source: search_customer, read_by: [H1], revalidate: false }
- { field: subject_code,            type: string,  written_by: D1, source: search_customer o scelta in H1, read_by: [D2, D3, D4, D5, D6, D7, E1], revalidate: true }
- { field: subject_name,            type: string,  written_by: D1, source: search_customer, read_by: [H8, D8], revalidate: false }
- { field: listed_installments,     type: array,   written_by: D2, source: search_subject_installments, read_by: [H2], revalidate: false }
- { field: document_keys,           type: array,   written_by: I1, source: risposta di testo dell'operatore, read_by: [D2, D3], revalidate: false }
- { field: selected_installment_keys, type: array, written_by: H2, source: selezione letta da I1 ed espansa da D3, read_by: [D3, E1], revalidate: false }
- { field: requested_count,         type: integer, written_by: H2, source: risposta di testo dell'operatore, read_by: [D3, H4], revalidate: false }
- { field: eligible_installments,   type: array,   written_by: D3, source: propose_installment_plan (screen), read_by: [H3, D6, H8, E1], revalidate: true }
- { field: excluded_installments,   type: array,   written_by: D3, source: propose_installment_plan (screen), read_by: [H3], revalidate: false }
- { field: selected_principal,      type: decimal, written_by: D3, source: propose_installment_plan (screen), read_by: [D6, H8, E1], revalidate: true }
- { field: terms,                   type: object,  written_by: H4, source: risposta di testo letta da I1, read_by: [D4, D5, D6], revalidate: false }
- { field: interest_configuration,  type: object,  written_by: D4, source: get_interest_code_configuration, read_by: [H4, D6], revalidate: false }
- { field: conditions,              type: array,   written_by: D5, source: search_payment_conditions, read_by: [H5, D6], revalidate: false }
- { field: condition_code,          type: string,  written_by: D5, source: search_payment_conditions o scelta in H5, read_by: [D6], revalidate: false }
- { field: proposal,                type: object,  written_by: D6, source: propose_installment_plan (propose), read_by: [H7], revalidate: false }
- { field: last_valid_proposal,     type: object,  written_by: D6, source: proposta valida (S22 superato), read_by: [H7, H8, E1, D7], revalidate: true }
- { field: edit_request,            type: object,  written_by: I2, source: messaggio dell'operatore, read_by: [D7], revalidate: false }
- { field: edit_result,             type: object,  written_by: D7, source: propose_installment_plan (edit), read_by: [D6], revalidate: false }
- { field: approval_id,             type: string,  written_by: H8, source: "proposalVersion della conferma dell'operatore sulla proposta mostrata (la piattaforma la passa alla fonte come approval_id)", read_by: [E1], revalidate: true }
- { field: saved_result,            type: object,  written_by: E1, source: save_installment_plan, read_by: [D8], revalidate: false }
```

## 10. Limiti

| Limite | Valore | Dove |
|---|---|---|
| Tentativi del modello di I1 e di I2 | 2 | nodo |
| Modifiche della proposta (giri di H7) | 10 | `corrections` di H7 (giro 1) |
| Scadenza di ogni attesa | 30 minuti | `meta.platform_defaults.pending_expiry_minutes` e `expiry` degli H |
| Ricerche della condizione | 1 per tentativo di proposta | D5 |
| Righe di selezione | nessun limite | – |
| Token di uscita di I1 / I2 | 400 / 300 | voce del catalogo `agents.json` |
Valori non decisi (tempo massimo della richiesta, messaggi di cronologia): quelli predefiniti della piattaforma; nessun valore è inventato.

## 11. Testi per l'operatore

Tutti composti dal codice, in `it` e in `en` con le stesse chiavi (regola comune C2): il modello non scrive mai un testo per l'operatore. I testi stanno nel file di localizzazione del server (chiavi `rateizzazione.*`). Importi con due decimali e separatore della cultura (it-IT: 1.000,00; en-US: 1,000.00), date nella forma breve della cultura.

```yaml scheda:texts
it:
  ask_subject:       "Per rateizzare indicami il soggetto (nome o codice). Da indicare: {parti}."
  ask_subject_table: "Per rateizzare indicami il soggetto (nome o codice) o la riga della tabella a cui ti riferisci. Da indicare: {parti}."
  example_message:   "Rateizza le fatture di Rossi Costruzioni"
  nothing_done:      "non è stato salvato nulla."
  parts: { subject: soggetto }
  list_installments: "Ho trovato queste rate non pagate di {soggetto}:"
  installment_row:   "{n}) {chiave} | residuo {residuo} EUR | scadenza {scadenza}"
  ask_selection:     "Indicami quali documenti o rate rateizzare (anche «il secondo») e in quante rate."
  choose_subject:    "Ho trovato più soggetti. Scegline uno, oppure correggi la ricerca."
  no_subject:        "Non ho trovato nessun soggetto per «{ricerca}». Correggi la ricerca."
  review_selection:  "Selezione dopo i controlli. Rate mantenute: {mantenute}. Rate escluse: {escluse}. Capitale selezionato: {capitale} EUR. Cosa vuoi fare?"
  kept_row:          "{chiave} | residuo {residuo} EUR"
  excluded_row:      "{chiave} — {motivo}"
  ask_inputs:        "Rate richieste: {n}. Se vuoi indica la prima scadenza, lo stato di morosità o il codice interessi; altrimenti scrivi «procedi»."
  inputs_invalid:    "I dati non sono validi: {motivo}. Correggili e riprova."
  choose_condition:  "Ho trovato queste condizioni di pagamento. Scegline una per proseguire:"
  condition_row:     "{codice} — {descrizione}"
  ask_manual:        "Nessuna condizione disponibile. Indicami numero di rate, frequenza in giorni e prima data di scadenza."
  incompatible:      "Con {n} rate la condizione scelta non è compatibile. Indicami numero di rate, frequenza in giorni e prima data di scadenza."
  principal_mismatch: "Le rate della proposta non sommano al capitale selezionato ({capitale} EUR). Correggi gli input e riprova."
  review_proposal:   "Ti propongo questo piano. Dammi l'ok per confermare o indicami le modifiche da apportare."
  plan_row:          "{n}) {importo} EUR | scadenza {scadenza} | inizio mora {inizio_mora} | interessi dilatori {interessi}"
  plan_footer:       "Giorni di tolleranza applicati per l'inizio mora: {giorni}. Stato di morosità: {stato}. Codice interesse dilatorio: {codice}."
  edit_invalid:      "La modifica non è valida: {motivo}. Resta l'ultima proposta valida."
  edit_unclear:      "Non ho capito la modifica. Resta l'ultima proposta valida."
  confirm_save:      "Confermi il salvataggio di questo piano per {soggetto}, con le rate selezionate e tutti gli input?"
  saved_header:      "Piano salvato. Codice lotto {codice_lotto}, capitale totale {totale} EUR."
  saved_row:         "{n}) {importo} EUR | scadenza {scadenza} | inizio mora {inizio_mora} | stato {stato} | interessi dilatori {interessi}"
  options: { accept: Continua, correct: "Correggi la selezione", cancel: Annulla, approve: Approva, reject: Annulla }
  not_available:     "n/d"
en:
  ask_subject:       "To split into installments I need the subject (name or code). To give: {parts}."
  ask_subject_table: "To split into installments I need the subject (name or code) or the row of the table you mean. To give: {parts}."
  example_message:   "Split the invoices of Rossi Costruzioni into installments"
  nothing_done:      "nothing was saved."
  parts: { subject: subject }
  list_installments: "I found these unpaid installments of {soggetto}:"
  installment_row:   "{n}) {chiave} | residual {residuo} EUR | due {scadenza}"
  ask_selection:     "Tell me which documents or installments to split (also «the second one») and into how many installments."
  choose_subject:    "I found more than one subject. Choose one, or correct the search."
  no_subject:        "I found no subject for «{ricerca}». Correct the search."
  review_selection:  "Selection after the checks. Kept installments: {mantenute}. Excluded installments: {escluse}. Selected principal: {capitale} EUR. What do you want to do?"
  kept_row:          "{chiave} | residual {residuo} EUR"
  excluded_row:      "{chiave} — {motivo}"
  ask_inputs:        "Requested installments: {n}. If you want, give the first due date, the delinquency status or the interest code; otherwise write «proceed»."
  inputs_invalid:    "The data are not valid: {motivo}. Correct them and try again."
  choose_condition:  "I found these payment conditions. Choose one to continue:"
  condition_row:     "{codice} — {descrizione}"
  ask_manual:        "No condition available. Tell me the number of installments, the frequency in days and the first due date."
  incompatible:      "With {n} installments the chosen condition is not compatible. Tell me the number of installments, the frequency in days and the first due date."
  principal_mismatch: "The installments of the proposal do not add up to the selected principal ({capitale} EUR). Correct the inputs and try again."
  review_proposal:   "I propose this plan. Give me the OK to confirm or tell me the changes to make."
  plan_row:          "{n}) {importo} EUR | due {scadenza} | delinquency start {inizio_mora} | late interest {interessi}"
  plan_footer:       "Tolerance days applied for the delinquency start: {giorni}. Delinquency status: {stato}. Late interest code: {codice}."
  edit_invalid:      "The change is not valid: {motivo}. The last valid proposal stays."
  edit_unclear:      "I did not understand the change. The last valid proposal stays."
  confirm_save:      "Do you confirm saving this plan for {soggetto}, with the selected installments and all the inputs?"
  saved_header:      "Plan saved. Batch code {codice_lotto}, total principal {totale} EUR."
  saved_row:         "{n}) {importo} EUR | due {scadenza} | delinquency start {inizio_mora} | status {stato} | late interest {interessi}"
  options: { accept: Continue, correct: "Correct the selection", cancel: Cancel, approve: Approve, reject: Cancel }
  not_available:     "n/a"
failure:                            # errori della capability: la cultura è quella dell'utente
  lookup_failed:     "Una fonte dati non è disponibile al momento: non è stato salvato nulla. Riprova più tardi."
format:
  numbers: "importi con due decimali e separatore di migliaia della cultura (it-IT: 1.000,00; en-US: 1,000.00); interessi dilatori con due decimali; date nella forma breve della cultura (it-IT: 31/01/2027; en-US: 1/31/2027)"
  rows: "una riga per elemento, numerate da 1 nell'ordine della fonte; nessuna riga vuota; un dato mancante si mostra con not_available"
  excluded_reason: "il motivo dato dalla fonte per ogni rata esclusa, come scritto"
```

Il testo degli stati finali è nel §3.5 (`finals`); in italiano il ramo `it`, in inglese il ramo `en` con la stessa struttura.

# Livello L4 – Regole di business, dati di prova e scenari

## 12. Registro delle regole di business

```yaml scheda:rules
- id: B1
  text: "Si rateizzano solo rate del soggetto selezionato, non pagate e non riconciliate: le altre si escludono e si mostrano; una selezione ridotta si fa rivedere; una selezione vuota non prosegue"
  kind: [constraint]
  where: { constraint: "D3: Valid/Mixed/Empty dallo screening; H3 offre Accept solo con selezione non vuota" }
  violated_in: [S11, S12]
  source: "HITL-1 Q2/Q4; HITL-D D8"
- id: B2
  text: "La somma degli importi delle rate sommata dei soli capitali deve essere uguale al capitale selezionato; gli interessi dilatori sono separati e fuori da quel totale; una proposta che non quadra non si approva né si salva"
  kind: [constraint]
  where: { constraint: "D6: principal_valid; InvalidInitialCondition/InvalidInitialManual/InvalidEdit" }
  violated_in: [S19, S20]
  source: "HITL-1 Q6; HITL-D Q11"
- id: B3
  text: "Gli input si validano prima di cercare le condizioni o calcolare; una modifica non valida o con dati manuali non validi ripristina l'ultima proposta valida; una modifica incompatibile con la condizione scelta passa a dati manuali validati senza una seconda ricerca"
  kind: [constraint]
  where: { constraint: "D4 (validate) e D7 (edit): EditManualInvalid, Invalid, Manual" }
  violated_in: [S21, S22]
  source: "HITL-D D3/D4/Q13"
- id: B4
  text: "Solo la conferma esplicita (pulsante) della proposta corrente mostrata consente una sola scrittura; un testo scritto non conferma; l'annullamento non scrive"
  kind: [write]
  where: { write: "H8 approval + E1: chiave run+proposalVersion, rivalidazione della selezione" }
  source: "HITL-1 Q8; HITL-D D7"
- id: B5
  text: "Un esito sconosciuto del salvataggio non si ritenta e blocca una seconda scrittura nel run; dopo un errore o un conflitto un nuovo tentativo è una nuova richiesta con nuova proposta e nuova conferma; in caso di successo si mostrano solo i dati salvati autorevoli"
  kind: [constraint]
  where: { constraint: "D8: Saved/Conflict/Failed/Unknown" }
  violated_in: [S25]
  source: "HITL-D D5/D6 e chiarimento dell'operatore sull'errore di salvataggio"
- id: B6
  text: "Il nodo I1 legge soltanto ciò che è scritto: non inventa soggetti, documenti, condizioni né valori; i dati letti non sono mai accettati come validi senza i controlli dei nodi D"
  kind: [guide]
  where: { guide: "netacredit-rateizzazione-intake.instructions.md#regole-di-lettura" }
  source: "NAI01; regola comune C1"
- id: B7
  text: "Il nodo I2 legge soltanto la modifica richiesta: non la dichiara valida, non conferma, non corregge importi perché tornino"
  kind: [guide]
  where: { guide: "netacredit-rateizzazione-edit.instructions.md#regole" }
  source: "HITL-D D1"
```

## 13. Pacchetto delle istruzioni

| File | Nodo | Contiene le regole | Personalizzabile per tenant |
|---|---|---|---|
| [instructions/netacredit-rateizzazione-intake.instructions.md](instructions/netacredit-rateizzazione-intake.instructions.md) | I1 | B6 | no |
| [instructions/netacredit-rateizzazione-edit.instructions.md](instructions/netacredit-rateizzazione-edit.instructions.md) | I2 | B7 | no |

## 14. Domande aperte

`blocks`: `generazione` impedisce la generazione del codice; `uso-reale` impedisce l'uso reale ma non la generazione; `nessuno` è informativa. Le domande chiuse nel giro 1 della chiusura (HITL-S, 23/12/2026) restano con la risposta.

```yaml scheda:open
- { id: O1, status: chiusa, blocks: uso-reale, who: sviluppatore, question: "Agente verticale finale, rotta/nome della capability rilasciata e dominio dei dati.", answer: "Agente NetaCredit_Agent, capability e rotta CreditRateizzazioneAgent, come le altre capability dell'agente (28/12/2026)." }
- { id: O2, status: aperta, blocks: uso-reale, who: responsabile integrazione/sviluppo, question: "Collegamento delle sei operazioni di dominio alle API vere: nessuna è nel catalogo del dominio come API verificata; propose_installment_plan (OP0019) e save_installment_plan (OP0020) sono specifiche supplementari non ancora schede API; search_customer ha solo un Manager verificato (OP0001). Serve un catalogo del dominio e le firme reali." }
- { id: O3, status: aperta, blocks: uso-reale, who: responsabile delle regole di business, question: "Politica di calcolo reale (ripartizione e arrotondamento delle rate, date di scadenza e di inizio mora, giorni di tolleranza, formula degli interessi dilatori, valori ammessi di numero/frequenza/stato, permesso del codice interessi): i finti usano valori dimostrativi dall'esempio dell'analista." }
- { id: O4, status: aperta, blocks: uso-reale, who: responsabile integrazione/sviluppo, question: "Meccanismo reale di idempotenza del salvataggio e di risoluzione di un esito sconosciuto; mappatura degli errori generici e del conflitto della fonte." }
- { id: O5, status: aperta, blocks: nessuno, who: sviluppo, question: "Le attese di testo (H1, H2, H4, H6) leggono la risposta con il modello di I1: valutare la lettura con il golden dataset su modello reale; l'oracolo la prova con risposte del modello preparate." }
- { id: O6, status: aperta, blocks: nessuno, who: responsabile dell'accettazione di business, question: "Formulazione definitiva dei testi e degli errori mostrati all'operatore (scritti dall'analisi, giro 1 domanda 7; gli avvisi e i testi di piattaforma sono quelli di default della piattaforma NetaCredit)." }
- { id: O7, status: aperta, blocks: nessuno, who: responsabile della protezione dei dati, question: "Deroga ai dati personali (gap 20): I1 manda al modello la tabella dei risultati dell'analisi (codici e ragioni sociali dei soggetti, importi) per leggere «il terzo», e il passo H1 manda codice e nome dei candidati per leggere «il secondo»; la deroga si chiude con la valutazione di US-20." }
- { id: C1, status: chiusa, blocks: generazione, who: analista, question: "Struttura del grafo", answer: "Mantenere il grafo a 22 passi aggiungendo solo I1 e I2 (giro 1 HITL-S)." }
- { id: C2, status: chiusa, blocks: generazione, who: analista, question: "Dati dimostrativi coerenti", answer: "Selezione 305,00 (280,00 + 25,00): 5 rate da 61,00 come nell'esempio." }
- { id: C3, status: chiusa, blocks: generazione, who: analista, question: "Limiti", answer: "Modifiche massime 10, scadenza dell'attesa 30 minuti, nessun limite di rate." }
- { id: C4, status: chiusa, blocks: generazione, who: analista, question: "Prima data di scadenza", answer: "Obbligatoria solo senza condizione (dati manuali); con una condizione la calcola la fonte; facoltativa se l'operatore la indica." }
- { id: C5, status: chiusa, blocks: generazione, who: analista, question: "Indicazione dei documenti", answer: "Documenti (tutte le rate) o rate singole, a testo (es. FATTURE/2026/40/0) o dall'elenco mostrato («il secondo»)." }
- { id: C6, status: chiusa, blocks: generazione, who: analista, question: "Esiti del salvataggio", answer: "Esito sconosciuto = stato failed con wrote maybe e blocco di una seconda scrittura nel run; errore o conflitto = fine, nuovo tentativo solo con nuova richiesta." }
- { id: C7, status: chiusa, blocks: generazione, who: analista, question: "Testi per l'operatore", answer: "Li scrive l'analisi in it/en nello stile di Gestione solleciti; revisione nella scheda." }
```

## 15. Dati dimostrativi

I dati sono nei file finti del pacchetto ([mock/](mock/)), uno per strumento di dominio; la tabella li riassume. Sono **inventati**, ricavati dall'esempio dell'analista (giro 1, domanda 2); mai dati reali.

| Chiave | Particolarità | Usato dagli scenari |
|---|---|---|
| `Rossi Costruzioni` → ROSSI01 | esempio dell'analista: 280,00 + 25,00 = 305,00 sul documento FATTURE/2026/40/0; due condizioni (05_RATE_30_GG, 05_R_30_GG_60DF); 5 rate da 61,00; modifiche a 4, 3, 9, 6 rate | S01, S02, S08-S10, S13-S18, S20-S28 |
| `Verdi` → VERDI01, VERDI02 | più soggetti | S05, S06 |
| `Bianchi` | nessun soggetto | S05 |
| UNICO01 | una sola condizione; con 8 rate la proposta non quadra (304,96) | S15, S19 |
| ZERO01 | nessuna condizione; dati manuali 99 (non valido), 6 (valido), 7 (non quadra) | S16, S17, S20b |
| MISTO01 | selezione ridotta: una rata già riconciliata | S11, S12b |
| VUOTO01 | nessuna rata idonea | S12 |

**Comportamenti delle fonti** (finti): la chiave è il testo cercato o il codice soggetto; `propose_installment_plan` ha come chiave soggetto/modalità/numero di rate; una chiave senza voce risponde con elenco vuoto (o `null` per configurazione e proposta); `fail_next` con `Timeout` fa scadere la chiamata successiva; il salvataggio riesce una volta sola per `approval_id`.

## 16. Scenari eseguibili

Sono i **test di accettazione**: li scrive l'analisi, li firma l'analista e li esegue l'oracolo dall'esterno. Vocabolario: [formalismo](../../Scheda-Capability.md) §5.1 e §5.2. La **lettura** dei messaggi liberi (I1, I2) è del modello: l'oracolo la sostituisce con risposte preparate e non la prova; si valuta con il golden dataset (O5).

### 16.1 Punti di controllo e valori riusati

```yaml scheda:test-hooks
platform_doubles:
  models: "risposte preparate per id dell'agente (netacredit-rateizzazione-intake, netacredit-rateizzazione-edit)"
  clock: "orologio controllato dal test"
  conversation: "cronologia condivisa della conversazione"
portal_contract:
  workflow_steps:
    applies_to: "ogni risposta di netacredit_get_answer con routeKind workflow:<id> e workflowState pending, completed o cancelled"
    waiting_when_pending: true
default_capabilities: [CreditRateizzazioneAgent]
```

```yaml scheda:fixtures
models:
  read_subject:   '{"intent":"split","language":"it","subjectQuery":"{subject}","documentKeys":[],"selectedRows":[],"installmentCount":null,"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_selection: '{"intent":"split","language":"it","subjectQuery":null,"documentKeys":["{document}"],"selectedRows":[],"installmentCount":{count},"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_count:     '{"intent":"split","language":"it","subjectQuery":null,"documentKeys":[],"selectedRows":[],"installmentCount":{count},"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_proceed:   '{"intent":"split","language":"it","subjectQuery":null,"documentKeys":[],"selectedRows":[],"installmentCount":null,"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_manual:    '{"intent":"split","language":"it","subjectQuery":null,"documentKeys":[],"selectedRows":[],"installmentCount":{count},"firstDueDate":"2027-01-31","frequencyDays":30,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_out_of_scope: '{"intent":"out_of_scope","language":"it","subjectQuery":null,"documentKeys":[],"selectedRows":[],"installmentCount":null,"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  not_json:       "boh"
  read_table_row:    '{"intent":"split","language":"it","subjectQuery":null,"subjectColumn":"{column}","subjectRow":{row},"documentKeys":[],"selectedRows":[],"installmentCount":null,"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_table_choose: '{"intent":"split","language":"it","subjectQuery":null,"subjectColumn":"{column}","subjectRow":null,"documentKeys":[],"selectedRows":[],"installmentCount":null,"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_table_doc:    '{"intent":"split","language":"it","subjectQuery":null,"subjectColumn":"{column}","subjectRow":{row},"documentKeys":["{document}"],"selectedRows":[],"installmentCount":{count},"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_invented:     '{"intent":"split","language":"it","subjectQuery":"{subject}","subjectColumn":null,"subjectRow":null,"documentKeys":[],"selectedRows":[],"installmentCount":null,"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_row_choice:   '{"intent":"split","language":"it","subjectQuery":null,"subjectColumn":null,"subjectRow":null,"documentKeys":[],"selectedRows":[{row}],"installmentCount":null,"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  read_with_doc:     '{"intent":"split","language":"it","subjectQuery":"{subject}","subjectColumn":null,"subjectRow":null,"documentKeys":["{document}"],"selectedRows":[],"installmentCount":{count},"firstDueDate":null,"frequencyDays":null,"conditionCode":null,"interestCode":null,"delinquencyStatus":null}'
  edit_count:     '{"intent":"change","installmentCount":{count},"installmentAmounts":[],"dueDates":[],"delinquencyStartDates":[],"delinquencyStatus":null,"interestCode":null}'
  edit_unclear:   '{"intent":"unclear","installmentCount":null,"installmentAmounts":[],"dueDates":[],"delinquencyStartDates":[],"delinquencyStatus":null,"interestCode":null}'
tables:
  analytics_subjects:  "| Codice soggetto | Ragione sociale | Importo scaduto |\n|---|---|---|\n| UNICO01 | Unica Condizione S.r.l. | 2.250 |\n| ROSSI01 | Rossi Costruzioni S.r.l. | 3.500 |\n| ZERO01 | Nessuna Condizione S.r.l. | 640 |"
  analytics_documents: "| Codice soggetto | Sezionale | Anno | Numero documento |\n|---|---|---|---|\n| UNICO01 | BOLLETTE | 2.026 | 2 |\n| ROSSI01 | FATTURE | 2.026 | 40 |"
```

### 16.2 Scenari

```yaml scheda:scenarios
- id: S01
  title: Percorso principale, due condizioni, conferma, salvataggio una volta
  covers: { outcomes: [I1.Ready, D1.One, D2.Listed, H2.Selected, D3.Valid, H3.Accept, H4.Provided, D4.InitialValid, D5.Many, H5.Selected, D6.ValidInitial, H7.Approve, H8.Approved, E1.Saved, D8.Saved], rules: [B1, B2, B4, B6] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "Ciao, devo rateizzare le fatture scadute di Rossi Costruzioni." }
    - expect: { state: pending, text_contains: ["FATTURE/2026/40/0/0/3/1", "280,00"], calls: { search_customer: 1, search_subject_installments: 1 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza tutte le rate del documento FATTURE/2026/40/0 in 5 rate" }
    - expect: { state: pending, pending_kind: choice, options: [accept, correct, cancel], text_contains: ["Capitale selezionato: 305,00 EUR"] }
    - operator: { clicks: accept }
    - expect: { state: pending, text_contains: ["Rate richieste: 5"], calls: { search_payment_conditions: 0 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - expect: { state: pending, pending_kind: choice, options: [c1, c2, cancel], text_contains: ["05_RATE_30_GG", "05_R_30_GG_60DF"], calls: { search_payment_conditions: 1 } }
    - operator: { clicks: c1 }
    - expect: { state: pending, pending_kind: choice, options: [approve, cancel], text_contains: ["Ti propongo questo piano", "61,00 EUR", "IDR_DILA_STD"], writes: { save_installment_plan: { ROSSI01: 0 } } }
    - operator: { clicks: approve }
    - expect: { state: pending, pending_kind: approval, actions: [approve, reject], text_contains: ["Confermi il salvataggio"] }
    - operator: { confirms: last }
    - expect: { state: completed, outcome: Saved, text_contains: ["Piano salvato", "LOT-00001", "305,00 EUR"], writes: { save_installment_plan: { ROSSI01: 1 } }, steps: { codes: [approval, save, result] } }

- id: S02
  title: Soggetto mancante, l'operatore risponde con una parte sola (continuazione)
  covers: { outcomes: [I1.NeedsInput, I1.Ready, D1.One], continuation: [NeedsInput] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "Devo rateizzare dei documenti" }
    - expect: { state: completed, outcome: NeedsInput, text_starts_with: "Per rateizzare indicami il soggetto", calls: { search_customer: 0 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "Rossi Costruzioni" }
    - expect: { state: pending, text_contains: ["FATTURE/2026/40/0/0/3/1"], model_calls: { netacredit-rateizzazione-intake: 2 } }

- id: S03
  title: Richiesta fuori ambito
  covers: { outcomes: [I1.OutOfScope] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_out_of_scope }] }
    - operator: { writes: "Che tempo fa domani?" }
    - expect: { state: completed, outcome: OutOfScope, error_code: out-of-scope, calls: { search_customer: 0 } }

- id: S04
  title: Il modello non risponde con l'oggetto richiesto per due volte
  covers: { outcomes: [I1.Unclear] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: not_json }, { fixture: not_json }] }
    - operator: { writes: "rateizza qualcosa" }
    - expect: { state: completed, outcome: Unclear, error_code: request-unclear, model_calls: { netacredit-rateizzazione-intake: 2 }, calls: { search_customer: 0 } }

- id: S05
  title: Nessun soggetto, ricerca corretta, più soggetti, scelta con un clic
  covers: { outcomes: [D1.None, H1.Retry, D1.Many, H1.Chosen, D2.Listed] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Bianchi" }] }
    - operator: { writes: "rateizza le fatture di Bianchi" }
    - expect: { state: pending, text_contains: ["Non ho trovato nessun soggetto"], calls: { search_subject_installments: 0 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Verdi" }] }
    - operator: { writes: "Verdi" }
    - expect: { state: pending, pending_kind: choice, options: [r1, r2, cancel], text_contains: ["VERDI01", "VERDI02"] }
    - operator: { clicks: r1 }
    - expect: { state: pending, text_contains: ["FATTURE/2026/40/0/0/3/1"], calls: { search_subject_installments: 1 } }

- id: S06
  title: Scelta del soggetto annullata
  covers: { outcomes: [D1.Many, H1.Cancel] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Verdi" }] }
    - operator: { writes: "rateizza le fatture di Verdi" }
    - expect: { state: pending, pending_kind: choice, options: [r1, r2, cancel] }
    - operator: { clicks: cancel }
    - expect: { state: cancelled, outcome: Cancelled, calls: { search_subject_installments: 0 }, writes: { save_installment_plan: { ROSSI01: 0 } } }

- id: S07
  title: La ricerca del soggetto non termina
  covers: { outcomes: [D1.Error] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - mock: { fail_next: { tool: search_customer, answer: Timeout } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - expect: { state: failed, outcome: LookupFailed, error_code: source-unavailable, calls: { search_subject_installments: 0 } }

- id: S08
  title: L'elenco delle rate non termina
  covers: { outcomes: [D2.Error] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - mock: { fail_next: { tool: search_subject_installments, answer: Timeout } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - expect: { state: failed, outcome: LookupFailed, error_code: source-unavailable }

- id: S09
  title: Selezione annullata prima del controllo
  covers: { outcomes: [H2.Cancel] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - expect: { state: pending, actions: [cancel] }
    - operator: { clicks: cancel }
    - expect: { state: cancelled, outcome: Cancelled }

- id: S10
  title: Il controllo della selezione non termina
  covers: { outcomes: [D3.Error] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - mock: { fail_next: { tool: propose_installment_plan, answer: Timeout } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - expect: { state: failed, outcome: LookupFailed, error_code: source-unavailable }

- id: S11
  title: Selezione ridotta, la rata riconciliata è esclusa e mostrata; l'operatore annulla ai dati iniziali
  covers: { outcomes: [D3.Mixed, H3.Accept, H4.Cancel], rules: [B1] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "MISTO01" }] }
    - operator: { writes: "rateizza le fatture di MISTO01" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza tutte le rate del documento FATTURE/2026/40/0 in 5 rate" }
    - expect: { state: pending, pending_kind: choice, options: [accept, correct, cancel], text_contains: ["già riconciliata", "Capitale selezionato: 280,00 EUR"] }
    - operator: { clicks: accept }
    - expect: { state: pending, actions: [cancel], text_contains: ["Rate richieste: 5"] }
    - operator: { clicks: cancel }
    - expect: { state: cancelled, outcome: Cancelled, writes: { save_installment_plan: { MISTO01: 0 } } }

- id: S12
  title: Nessuna rata idonea, l'operatore corregge la selezione e poi annulla
  covers: { outcomes: [D3.Empty, H3.Correct], rules: [B1] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "VUOTO01" }] }
    - operator: { writes: "rateizza le fatture di VUOTO01" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - expect: { state: pending, pending_kind: choice, options: [correct, cancel], text_contains: ["già pagata", "Capitale selezionato: 0,00 EUR"] }
    - operator: { clicks: correct }
    - expect: { state: pending, actions: [cancel], text_contains: ["Indicami quali documenti o rate rateizzare"] }
    - operator: { clicks: cancel }
    - expect: { state: cancelled, outcome: Cancelled }

- id: S12b
  title: Revisione della selezione annullata
  covers: { outcomes: [H3.Cancel] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "MISTO01" }] }
    - operator: { writes: "rateizza le fatture di MISTO01" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: cancel }
    - expect: { state: cancelled, outcome: Cancelled }

- id: S13
  title: Input iniziali non validi, correzione, poi annullo alla scelta della condizione
  covers: { outcomes: [H4.Provided, D4.InitialInvalid, D4.InitialValid, D5.Many, H5.Cancel], rules: [B3] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_count, count: 12 }] }
    - operator: { writes: "facciamo 12 rate" }
    - expect: { state: pending, text_contains: ["I dati non sono validi", "Rate richieste"], calls: { search_payment_conditions: 0 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_count, count: 5 }] }
    - operator: { writes: "no, 5 rate" }
    - expect: { state: pending, pending_kind: choice, options: [c1, c2, cancel], calls: { search_payment_conditions: 1 } }
    - operator: { clicks: cancel }
    - expect: { state: cancelled, outcome: Cancelled }

- id: S14
  title: La validazione degli input non termina
  covers: { outcomes: [D4.Error] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - mock: { fail_next: { tool: propose_installment_plan, answer: Timeout } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - expect: { state: failed, outcome: LookupFailed, error_code: source-unavailable, calls: { search_payment_conditions: 0 } }

- id: S15
  title: Una sola condizione, si applica da sola; l'operatore annulla alla revisione
  covers: { outcomes: [D5.One, D6.ValidInitial, H7.Cancel] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "UNICO01" }] }
    - operator: { writes: "rateizza le fatture di UNICO01" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - expect: { state: pending, pending_kind: choice, options: [approve, cancel], text_contains: ["Ti propongo questo piano", "61,00 EUR"], calls: { search_payment_conditions: 1 } }
    - operator: { clicks: cancel }
    - expect: { state: cancelled, outcome: Cancelled, writes: { save_installment_plan: { UNICO01: 0 } } }

- id: S16
  title: Nessuna condizione, dati manuali non validi poi validi, proposta senza una seconda ricerca
  covers: { outcomes: [D5.Zero, H6.Provided, D4.ManualInvalid, D4.ManualValid, D6.ValidInitial] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "ZERO01" }] }
    - operator: { writes: "rateizza le fatture di ZERO01" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - expect: { state: pending, actions: [cancel], text_contains: ["Nessuna condizione disponibile"], calls: { search_payment_conditions: 1 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_manual, count: 99 }] }
    - operator: { writes: "99 rate, ogni 30 giorni, dal 31/01/2027" }
    - expect: { state: pending, text_contains: ["I dati non sono validi"] }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_manual, count: 6 }] }
    - operator: { writes: "6 rate, ogni 30 giorni, dal 31/01/2027" }
    - expect: { state: pending, pending_kind: choice, options: [approve, cancel], text_contains: ["Ti propongo questo piano", "50,83 EUR"], calls: { search_payment_conditions: 1 } }

- id: S17
  title: Dati manuali annullati
  covers: { outcomes: [H6.Cancel] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "ZERO01" }] }
    - operator: { writes: "rateizza le fatture di ZERO01" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: cancel }
    - expect: { state: cancelled, outcome: Cancelled }

- id: S18
  title: La ricerca delle condizioni non termina
  covers: { outcomes: [D5.Error] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - mock: { fail_next: { tool: search_payment_conditions, answer: Timeout } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - expect: { state: failed, outcome: LookupFailed, error_code: source-unavailable }

- id: S19
  title: Con una condizione le rate non sommano al capitale, nuovo tentativo con una sola ricerca per tentativo
  covers: { outcomes: [D6.InvalidInitialCondition], rules: [B2] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "UNICO01" }] }
    - operator: { writes: "rateizza le fatture di UNICO01" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 8 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 8 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - expect: { state: pending, text_contains: ["non sommano al capitale selezionato (305,00 EUR)"], writes: { save_installment_plan: { UNICO01: 0 } }, calls: { search_payment_conditions: 1 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_count, count: 5 }] }
    - operator: { writes: "facciamo 5 rate" }
    - expect: { state: pending, pending_kind: choice, options: [approve, cancel], text_contains: ["Ti propongo questo piano", "61,00 EUR"], calls: { search_payment_conditions: 2 } }

- id: S20
  title: Dati manuali che non quadrano, correzione senza un'altra ricerca della condizione
  covers: { outcomes: [D6.InvalidInitialManual], rules: [B2] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "ZERO01" }] }
    - operator: { writes: "rateizza le fatture di ZERO01" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_manual, count: 7 }] }
    - operator: { writes: "7 rate, ogni 30 giorni, dal 31/01/2027" }
    - expect: { state: pending, actions: [cancel], text_contains: ["non sommano al capitale selezionato (305,00 EUR)"], calls: { search_payment_conditions: 1 }, writes: { save_installment_plan: { ZERO01: 0 } } }

- id: S21
  title: Modifiche valide, non valide, non quadranti e non capite; resta sempre l'ultima proposta valida
  covers: { outcomes: [H7.Edit, I2.Parsed, D7.Valid, D6.ValidEdit, D7.Invalid, D6.InvalidEdit, I2.Unclear], rules: [B2, B3, B7] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - model: { agent: netacredit-rateizzazione-edit, replies: [{ fixture: edit_count, count: 4 }] }
    - operator: { writes: "facciamo 4 rate" }
    - expect: { state: pending, pending_kind: choice, text_contains: ["76,25 EUR"], model_calls: { netacredit-rateizzazione-edit: 1 } }
    - model: { agent: netacredit-rateizzazione-edit, replies: [{ fixture: edit_count, count: 9 }] }
    - operator: { writes: "facciamo 9 rate" }
    - expect: { state: pending, pending_kind: choice, text_contains: ["La modifica non è valida", "76,25 EUR"] }
    - model: { agent: netacredit-rateizzazione-edit, replies: [{ fixture: edit_count, count: 6 }] }
    - operator: { writes: "facciamo 6 rate" }
    - expect: { state: pending, pending_kind: choice, text_contains: ["La modifica non è valida", "76,25 EUR"], writes: { save_installment_plan: { ROSSI01: 0 } } }
    - model: { agent: netacredit-rateizzazione-edit, replies: [{ fixture: edit_unclear }] }
    - operator: { writes: "boh, non so" }
    - expect: { state: pending, pending_kind: choice, text_contains: ["Non ho capito la modifica", "76,25 EUR"] }

- id: S22
  title: Modifica incompatibile con la condizione e dati manuali non validi, resta l'ultima proposta valida
  covers: { outcomes: [D7.Manual, H6.Provided, D4.EditManualInvalid], rules: [B3] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - model: { agent: netacredit-rateizzazione-edit, replies: [{ fixture: edit_count, count: 3 }] }
    - operator: { writes: "facciamo 3 rate" }
    - expect: { state: pending, actions: [cancel], text_contains: ["non è compatibile"], calls: { search_payment_conditions: 1 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_manual, count: 99 }] }
    - operator: { writes: "99 rate, ogni 30 giorni, dal 31/01/2027" }
    - expect: { state: pending, pending_kind: choice, text_contains: ["61,00 EUR"], calls: { search_payment_conditions: 1 }, writes: { save_installment_plan: { ROSSI01: 0 } } }

- id: S23
  title: Conferma del piano rifiutata, nessuna scrittura
  covers: { outcomes: [H8.Rejected], rules: [B4] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - operator: { clicks: approve }
    - operator: { clicks: reject }
    - expect: { state: cancelled, outcome: Cancelled, writes: { save_installment_plan: { ROSSI01: 0 } } }

- id: S24
  title: Conflitto al salvataggio, nessun nuovo tentativo automatico
  covers: { outcomes: [E1.Conflict, D8.Conflict], rules: [B4, B5] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - operator: { clicks: approve }
    - mock: { fail_next: { tool: save_installment_plan, answer: Conflict } }
    - operator: { confirms: last }
    - expect: { state: completed, outcome: SaveConflict, error_code: state-changed, text_contains: ["non è stato salvato nulla"], writes: { save_installment_plan: { ROSSI01: 0 } }, calls: { save_installment_plan: 1 } }

- id: S25
  title: Esito del salvataggio sconosciuto, nessuna seconda scrittura
  covers: { outcomes: [E1.Unknown, D8.Unknown], rules: [B5] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - operator: { clicks: approve }
    - mock: { fail_next: { tool: save_installment_plan, answer: Timeout } }
    - operator: { confirms: last }
    - expect: { state: failed, outcome: SaveOutcomeUnknown, error_code: save-outcome-unknown, text_contains: ["Non so se il piano è stato salvato"], writes: { save_installment_plan: { ROSSI01: 0 } }, calls: { save_installment_plan: 1 } }

- id: S26
  title: Errore confermato al salvataggio
  covers: { outcomes: [E1.Failed, D8.Failed], rules: [B5] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - operator: { clicks: approve }
    - mock: { fail_next: { tool: save_installment_plan, answer: Failed } }
    - operator: { confirms: last }
    - expect: { state: failed, outcome: SaveFailed, error_code: save-failed, writes: { save_installment_plan: { ROSSI01: 0 } }, calls: { save_installment_plan: 1 } }

- id: S27
  title: Il calcolo della proposta non termina (la fonte non ha più la proposta richiesta)
  covers: { outcomes: [D6.Error] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - mock: { vanish_after_calls: { tool: propose_installment_plan, key: "UNICO01/propose/5", calls: 0 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "UNICO01" }] }
    - operator: { writes: "rateizza le fatture di UNICO01" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - expect: { state: failed, outcome: LookupFailed, error_code: source-unavailable, writes: { save_installment_plan: { UNICO01: 0 } } }

- id: S28
  title: La validazione della modifica non termina
  covers: { outcomes: [D7.Error] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - mock: { fail_next: { tool: propose_installment_plan, answer: Timeout } }
    - model: { agent: netacredit-rateizzazione-edit, replies: [{ fixture: edit_count, count: 4 }] }
    - operator: { writes: "facciamo 4 rate" }
    - expect: { state: failed, outcome: LookupFailed, error_code: source-unavailable }

- id: S29
  title: Un testo scritto sulla conferma non conferma, e l'operatore ne è informato
  covers: { conversation: [text_does_not_confirm] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - operator: { clicks: approve }
    - operator: { writes: "sì, confermo" }
    - expect: { state: pending, pending_kind: approval, actions: [approve, reject], text_contains: ["Un messaggio scritto non conferma", "Confermi il salvataggio"], writes: { save_installment_plan: { ROSSI01: 0 } } }
    - operator: { confirms: last }
    - expect: { state: completed, outcome: Saved, writes: { save_installment_plan: { ROSSI01: 1 } } }

- id: S30
  title: Una risposta non capita in un'attesa di testo ripropone la domanda con un avviso
  covers: { conversation: [not_understood] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: not_json }, { fixture: not_json }] }
    - operator: { writes: "boh" }
    - expect: { state: pending, text_contains: ["Non ho capito la tua risposta", "FATTURE/2026/40/0/0/3/1"], model_calls: { netacredit-rateizzazione-intake: 3 }, writes: { save_installment_plan: { ROSSI01: 0 } } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - expect: { state: pending, pending_kind: choice, options: [accept, correct, cancel], text_contains: ["Capitale selezionato: 305,00 EUR"] }

- id: S31
  title: Un testo scritto dove si sceglie con un pulsante ripropone la scelta con un avviso
  covers: { conversation: [not_understood] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { writes: "va bene" }
    - expect: { state: pending, pending_kind: choice, options: [accept, correct, cancel], text_contains: ["scegli una delle opzioni", "Capitale selezionato: 305,00 EUR"] }
    - operator: { clicks: accept }
    - expect: { state: pending, text_contains: ["Rate richieste: 5"] }

- id: S32
  title: Una seconda conferma della stessa richiesta non cambia nulla e lo dice
  covers: { conversation: [stale_answer] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza il documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - operator: { clicks: approve, capture: asking }
    - operator: { confirms: asking }
    - expect: { state: completed, outcome: Saved, writes: { save_installment_plan: { ROSSI01: 1 } } }
    - operator: { confirms: asking }
    - expect: { state: failed, error_code_present: true, text_contains: ["non è cambiato nulla"], writes: { save_installment_plan: { ROSSI01: 1 } } }

- id: S33
  title: Una conferma dopo la scadenza dell'attesa lo dice e dice cosa fare
  covers: { conversation: [expired] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Rossi Costruzioni" }] }
    - operator: { writes: "rateizza le fatture di Rossi Costruzioni" }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_selection, document: "FATTURE/2026/40/0", count: 5 }] }
    - operator: { writes: "Rateizza tutte le rate del documento FATTURE/2026/40/0 in 5 rate" }
    - operator: { clicks: accept }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_proceed }] }
    - operator: { writes: "procedi" }
    - operator: { clicks: c1 }
    - operator: { clicks: approve }
    - clock: { advance_minutes: 61 }
    - operator: { confirms: last }
    - expect: { state: expired, text_contains: ["La richiesta è scaduta", "non è stato salvato nulla", "Scrivi di nuovo la richiesta"], writes: { save_installment_plan: { ROSSI01: 0 } } }

- id: S34
  title: Il soggetto è una riga della tabella dell'analisi indicata a parole («il secondo»)
  covers: { outcomes: [I1.Ready, D1.One], conversation: [table_pointer] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - setup: { history_table: analytics_subjects }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_table_row, column: "Codice soggetto", row: 2 }] }
    - operator: { writes: "rateizza il secondo" }
    - expect: { state: pending, text_contains: ["FATTURE/2026/40/0/0/3/1"], calls: { search_customer: 1, search_subject_installments: 1 }, model_input: { agent: netacredit-rateizzazione-intake, call: 1, contains: ["Riga | Codice soggetto | Ragione sociale | Importo scaduto", "2 | ROSSI01 | Rossi Costruzioni S.r.l. | 3.500"] } }

- id: S35
  title: Indicata la tabella ma non la riga, si chiede quale; l'operatore risponde con una riga (continuazione)
  covers: { outcomes: [I1.NeedsInput, I1.Ready, D1.One], continuation: [NeedsInput], conversation: [table_pointer] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - setup: { history_table: analytics_subjects }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_table_choose, column: "Codice soggetto" }] }
    - operator: { writes: "rateizzali" }
    - expect: { state: completed, outcome: NeedsInput, text_starts_with: "Per rateizzare indicami il soggetto", text_contains: ["riga della tabella"], calls: { search_customer: 0 } }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_table_row, column: "Codice soggetto", row: 3 }] }
    - operator: { writes: "il terzo" }
    - expect: { state: pending, text_contains: ["FATTURE/2026/40/0/0/3/1"], calls: { search_customer: 1 }, model_calls: { netacredit-rateizzazione-intake: 2 } }

- id: S36
  title: Un soggetto che il modello dice di aver letto e che non è nel messaggio è rifiutato dal codice
  covers: { conversation: [provenance] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - setup: { history_table: analytics_subjects }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_invented, subject: "ZZZ999" }, { fixture: read_table_row, column: "Codice soggetto", row: 2 }] }
    - operator: { writes: "rateizza il secondo" }
    - expect: { state: pending, text_contains: ["FATTURE/2026/40/0/0/3/1"], model_calls: { netacredit-rateizzazione-intake: 2 }, calls: { search_customer: 1 } }

- id: S37
  title: "Soggetto e documento indicati in una tabella di documenti, con i numeri in formato italiano: la selezione è già fatta"
  covers: { outcomes: [D2.Preselected], conversation: [table_pointer, table_thousands] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - setup: { history_table: analytics_documents }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_table_doc, column: "Codice soggetto", row: 2, document: "FATTURE/2.026/40", count: 5 }] }
    - operator: { writes: "rateizza il secondo documento in 5 rate" }
    - expect: { state: pending, pending_kind: choice, options: [accept, correct, cancel], text_contains: ["Capitale selezionato: 305,00 EUR"], calls: { search_customer: 1, search_subject_installments: 1 } }

- id: S38
  title: Più soggetti trovati, l'operatore sceglie a parole («il primo»)
  covers: { outcomes: [D1.Many, H1.Chosen] }
  test: none (nuova capability, nessun test scritto a mano)
  run:
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_subject, subject: "Verdi" }] }
    - operator: { writes: "rateizza le fatture di Verdi" }
    - expect: { state: pending, pending_kind: choice, options: [r1, r2, cancel], text_contains: ["VERDI01", "VERDI02"] }
    - model: { agent: netacredit-rateizzazione-intake, replies: [{ fixture: read_row_choice, row: 1 }] }
    - operator: { writes: "il primo" }
    - expect: { state: pending, text_contains: ["FATTURE/2026/40/0/0/3/1"], calls: { search_subject_installments: 1 } }
```

## 17. Copertura

Ogni esito di ogni nodo ha uno scenario (S01-S38, S12b): percorso principale (S01), lettura della richiesta (S02-S04), soggetto (S05-S07, S38), elenco e selezione (S08-S12b, S37), input e condizioni (S13-S18), proposta che non quadra (S19-S20), modifiche (S21-S22), conferma e salvataggio (S23-S26), errori di fonte (S07, S08, S10, S14, S18, S27, S28). Ogni regola `constraint` ha uno scenario che la viola (B1: S11/S12, B2: S19/S20, B3: S21/S22, B5: S25). Continuazione di una richiesta (C1): S02, S35. **Conversazione (C5):** risposta non capita S30 e S31, testo che non conferma S29, risposta superata S32, attesa scaduta S33. **Fonti dei nodi I (C6):** riga della tabella indicata a parole S34, S35, provenienza S36, numeri in formato italiano e selezione già fatta S37. Nessun finale dichiara un seguito (C4: `follow_up: none`). Il comportamento dei modelli di I1 e I2 non si prova con l'oracolo (risposte preparate): golden dataset (O5).

## 18. Tracciabilità e validazione

| Voce | Valore |
|---|---|
| Sessione / requisito | `Processi/Analisi/WorkFile/RateizzazioneAssistita_202612181609024474306/00-requirement.md` |
| Nodi ← analisi | `01-operations.md` rev. 4 (S1-S6, S11-S12, S14-S23, S25-S28) tradotto in nodi I/R/D/H/E; I1 e I2 aggiunti a HITL-S giro 1 |
| Strumenti ← catalogo | search_customer OP0001 (Manager verificato), OP0021-OP0023 dubbi, OP0019 e OP0020 specifiche supplementari: vedi §8 e `03-matching.md` |
| Registro HITL | HITL-1 Q1-Q10 · HITL-D rev. 4 (Q11-Q13, D1-D9) · HITL-3 a sei righe · HITL-S giro 1 (7 domande) |
| Lint | `python Processi/Strumenti/scheda_lint.py Processi/Schede/Rateizzazione/Rateizzazione.scheda.md` · livello dichiarato L5, raggiunto L5 · SCHEMA ok · restano solo le voci L6 (R23: sei strumenti `unknown`; R24: O2-O4 `uso-reale`) · 39 scenari eseguibili e 6 finti esportati senza errori · R30-R32 (conversazione) ok |
| Firma | firmata il 2026-12-29 da Paolo Becci (registrata su istruzione dell'utente, da riconfermare dall'analista), versione 0.4, impronta 0853b38d04bcf202 (`--sign`) |
