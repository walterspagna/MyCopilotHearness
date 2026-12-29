# Rapporto di generazione – Rateizzazione assistita (capability `Rateizzazione`)

Data: 23/12/2026 · Scheda: `Processi/Schede/Rateizzazione/Rateizzazione.scheda.md` 0.2, L5, firmata da Paolo Becci il 23/12/2026 (prodotta dall'agente di analisi) · Server: `Agents/NetaCreditAgent` · Test: `API.TEST/NetaCreditAgent.TEST` · Oracolo: `API.TEST/NetaCreditAgent.ACCEPTANCE`.

## 1. Esito

> **Aggiornamento del 29/12/2026 (scheda 0.4, rifirmata a nome di Paolo Becci su istruzione dell'utente, da riconfermare dall'analista): colloquialità e fonti dei nodi I.** Su richiesta dell'utente le caratteristiche colloquiali di Gestione solleciti, Riscontri e Soggetti sono diventate **infrastruttura**: regole comuni C5 (avvisi e testi della piattaforma: risposta non capita, correzioni e modifiche esaurite, testo che non conferma, risposta superata, attesa scaduta, richiesta non chiara con esempio) e C6 (fonti dei nodi I: messaggio, ultimo scambio e tabella di Analytics, con provenienza verificata dal codice), nel formalismo, nel lint (R30-R32) e nelle skill degli agenti di analisi e di sviluppo; codice di piattaforma in `Services/NetaCreditCommonTexts.cs` e `Services/ReadingSources.cs`. La Rateizzazione le adotta: avviso prima della domanda ripresentata in H1-H6 e H8, annullamento con motivo a correzioni esaurite, proposta che resta a modifiche esaurite (H7), secondo clic su «Conferma» e conferma scaduta con testo (stato `failed`/`not-pending` per la risposta superata, perché con un `errorCode` il portale non cancella il marcatore del run in attesa), richiesta non chiara con esempio; I1 legge anche la tabella di Analytics (`subjectColumn`/`subjectRow`, cella letta dal codice, documenti in formato italiano, tabella senza riga → il codice chiede quale), scelta a parole fra i candidati in H1. **Preselezione D2→D3**: se la richiesta dice già documenti e numero di rate e l'elenco li contiene, H2 non si ripete (arco D2→D3 aggiunto al grafo: lo mancava e il run falliva, trovato da un test). **Risultati: lint L5 (R30-R32 ok), test unitari 1377/1377, oracolo 166/166 (S01-S38, S12b), test NetaCredit del portale 55/55, test del lint 112/113** (resta il fallimento già presente di `ReadByListCardTests.test_the_card_reaches_l4_with_no_error_below`: la scheda Soggetti, firmata, raggiunge L5). S33 della scheda è stato riscritto: una risposta **scritta** dopo la scadenza apre una richiesta nuova, la scadenza si vede alla **conferma**. Deroga ai dati personali O7 (gap 20). Non fatto: migrazione delle altre tre capability ai testi comuni; prova con il modello vero e golden dataset di I1 con la tabella.

> **Aggiornamento del 28/12/2026 (scheda 0.3, rifirmata a nome di Paolo Becci su istruzione dell'utente).** Chiusi i buchi 1, 2, 3, 5 e 6 del §3: `meta.agent` = `NetaCredit_Agent`, capability e rotta `CreditRateizzazioneAgent`; S27 corretto nella scheda (`calls: 0`, il motore dei finti conta per coppia strumento e chiave; chiarito nel formalismo, nessuna modifica di piattaforma); tool di conferma `credit_save_installment_plan` con ingresso `proposalVersion` (la scheda diceva `approvalId`); codice del passo di H8 `approval`; domanda O1 chiusa. **Oracolo 156/156 con il file della scheda del repository, 1326 test unitari verdi.** Chiusi nella stessa giornata: l'allow-list del portale dei tool di conferma di NetaCredit ammette ora anche `credit_save_installment_plan` (`NetaCreditAgentConstants.InstallmentPlanApprovalToolName`) e il seeding della capability per `NetaCredit_Agent` è scritto in SEEDING (`02_AgentCapability_v09`, `05_AgentCapabilityTranslation_v08`, non committati). Restano il limite di attesa di 30 minuti (buco di piattaforma 1) e la prova con il modello. I valori dei §1-§3 qui sotto sono quelli del 23/12/2026.

| Voce | Esito |
|---|---|
| **Modalità** | **`con-codice`** (richiesta dell'utente: «procedi ricoprendo eventualmente qualcosa già presente»; in `NetaCreditAgent` non c'era nulla della rateizzazione da ricoprire). Il sub-agente non era disponibile: la procedura S0–S9 della skill l'ha eseguita l'agente di sviluppo NAI in prima persona |
| Controllo della scheda (S0) | `scheda_lint.py`: **L5** (restano R23/R24 sull'uso reale e le domande O1–O4) |
| Partenza dell'oracolo (S0b) | **29 scenari su 29 falliti prima del codice**; passa solo il controllo di firma (30 test, 1 verde) |
| Build | server, test e oracolo **0 errori, 0 avvisi** (`TreatWarningsAsErrors`, `-p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_<cosa>\`) |
| Test unitari | **1326 verdi su 1326** (1245 esistenti + **81 nuovi** in `TEST/Capabilities/Rateizzazione/`); i 1245 esistenti verdi dopo i ritocchi di §5.2 |
| Copertura `Capabilities/Rateizzazione` | **93,3 %** (1483/1590 righe; soglia 80 %); il file più basso `RateizzazioneAgent.cs` 76,3 % (rami di recupero dopo l'inizio dell'effetto, orologio e store che falliscono) |
| Test del portale | `NETAASSISTANT.API.TEST` **3108 verdi, 21 ignorati** |
| **Oracolo** | **155/156 verdi con una copia della scheda con `meta.agent: NetaCredit_Agent`**; con il file del repository (`meta.agent: Rateizzazione`) tutti gli scenari della Rateizzazione danno `agent-disabled` (§3, buco 1). L'unico scenario rosso anche con la copia: **S27** (§3, buco 2). Regressione: Riscontri, Gestione solleciti e Soggetti **tutti verdi** (126/126) |
| Giri di correzione guidati dall'oracolo | **2** (S05: testo della riga dei candidati, poi verde; S27 non risolvibile dal codice della capability) |
| Guida alla prova manuale (S8b) | `Docs/NetaCreditAgent-ProvaManuale/Rateizzazione.md`, esportata con `--export-manual-guide` (scheda non cambiata), mai a mano |

Nessun commit, push, migration, `database update` né pacchetto nuovo. Cartelle `C:\Temp\nai_gen_*` cancellate alla fine.

## 2. Piano e file scritti

### 2.1 Nodo della scheda → file e tipo C#

| Nodo | Tipo | File e tipo |
|---|---|---|
| I1 Lettura della richiesta | I | `Reading/ReadingStep.cs` (una chiamata per tentativo, 2 tentativi, profilo `netacredit-rateizzazione-intake`, continuazione C1), `Reading/ReadingParser.cs` (verifier), `Flow/FlowExecutors.cs` (`IntakeExecutor`, passo `intake`) |
| D1 Soggetto | D | `Source/PlanSources.cs` (`search_customer`) + `SubjectExecutor` |
| H1 Scelta o correzione del soggetto | H | `Flow/WaitExecutors.cs` (`SubjectWaitExecutor`, porta `rateizzazione-h1`) |
| D2 Elenco delle rate | D | `InstallmentsExecutor` (`search_subject_installments`) |
| H2 Selezione | H | `SelectionWaitExecutor` (porta h2) |
| D3 Controllo della selezione | D | `ScreeningExecutor` (`propose_installment_plan` modo `screen`) |
| H3 Revisione della selezione | H | `ReviewSelectionWaitExecutor` (accept / correct / cancel) |
| H4 Input iniziali | H | `InputsWaitExecutor` |
| D4 Validazione degli input | D | `ValidateExecutor` (modo `validate`) |
| D5 Condizioni di pagamento | D | `ConditionsExecutor` (`search_payment_conditions`, una ricerca per tentativo) |
| H5 / H6 Scelta della condizione / dati manuali | H | `ConditionWaitExecutor`, `ManualWaitExecutor` |
| D6 Proposta | D | `ProposalExecutor` (modo `propose`, controllo dei totali) |
| H7 Revisione della proposta | H | `ReviewProposalWaitExecutor` (approva, annulla, o testo libero) |
| I2 / D7 Lettura e controllo della modifica | I / D | `EditReadingExecutor` (`netacredit-rateizzazione-edit`), `EditCheckExecutor` (modo `edit`) |
| H8 Conferma | H | `ApprovalWaitExecutor` (porta tipizzata `rateizzazione-h8` legata alla versione della proposta) |
| E1 Salvataggio | E | `SaveExecutor` (`save_installment_plan`, una sola scrittura, effetto registrato nel run prima della chiamata) |
| D8 Risultato | D | `ResultExecutor` |

Grafo (`Flow/RateizzazioneWorkflow.cs`): un solo tipo di messaggio tra i nodi (`RzMove(To)`) instradato per nodo con condizioni sugli archi, `RzAsk` verso sette porte di domanda, `RzApprovalRequest/Answer` verso la porta di conferma. Orchestratore `RateizzazioneAgent` sul motore `HitlWorkflowRunner`; conferma `RateizzazioneConfirmation` + tool `confirm_save_installment_plan`; un nuovo avvio annulla il run ancora in attesa della stessa conversazione.

### 2.2 File scritti

Server, `Agents/NetaCreditAgent/Capabilities/Rateizzazione/` (≈3.000 righe di C#): `RateizzazioneIds.cs` 84 · `RateizzazioneModule.cs` 78 · `RateizzazioneResults.cs` 126 · `RateizzazioneCapability.cs` 65 · `RateizzazioneAgent.cs` 313 · `RateizzazioneConfirmation.cs` 104 · `Mcp/RateizzazioneMcpTools.cs` 47 · `Contracts/Finals.cs` 72 · `Contracts/Messages.cs` 253 · `Reading/ReadingParser.cs` 266 · `Reading/ReadingStep.cs` 193 · `Source/PlanSources.cs` 283 · `Texts/RateizzazioneTexts.cs` 196 · `Flow/RateizzazioneOptions.cs` 52 · `Flow/RzFlow.cs` 210 · `Flow/FlowExecutors.cs` 661 · `Flow/WaitExecutors.cs` 296 · `Flow/RateizzazioneWorkflow.cs` 144 · istruzioni `netacredit-rateizzazione-intake` e `-edit` (copiate com'erano) · 6 finti `Mocks/*.mock.json` (esportati dalla scheda).

Test, `API.TEST/NetaCreditAgent.TEST/Capabilities/Rateizzazione/` (1.186 righe, 81 test): `RateizzazioneHarness.cs` (la capability sul motore vero, store dei run e dei checkpoint condivisi tra i turni, nuovi servizi a ogni turno, modelli scriptati, finti della scheda) · `RateizzazioneWorkflowTests.cs` (percorsi degli scenari della scheda: principale, soggetto mancante, fuori ambito, richiesta non chiara, scelta del soggetto, esclusioni, input non validi, una condizione, nessuna condizione, modifiche, conferma rifiutata, testo che non salva, conflitto, errore, esito sconosciuto, doppia conferma, run altrui, annullamento del run precedente, passi della chat, tenant del token) · `RateizzazioneRulesTests.cs` (verifier, limiti dei run, timeout del turno, errori, validatore della conferma, tool, mapper dei risultati, testi, opzioni).

Oracolo: `API.TEST/NetaCreditAgent.ACCEPTANCE/RateizzazioneAcceptanceTests.cs` (un solo file di aggancio, come per le altre capability) e `scenarios/rateizzazione.scenarios.json` (29 scenari, esportati dalla scheda).

## 3. Buchi della scheda (da correggere nella scheda)

1. **`meta.agent: Rateizzazione`**: dovrebbe essere `NetaCredit_Agent`, l'agente selezionato che l'oracolo manda a ogni richiesta; con il valore attuale il catalogo rifiuta la rotta e **tutti** gli scenari danno `agent-disabled`. Correggerlo cambia la scheda firmata: serve una nuova firma (Paolo Becci).
2. **S27** (`vanish_after_calls {key: UNICO01/propose/5, calls: 2}`) non è soddisfacibile: il formalismo dice «dopo N chiamate dello **strumento**», il motore dei finti conta **per chiave** (`_callsLeft[(tool, key)]`) e il grafo legge quella chiave una sola volta (D6). Contando per strumento le chiamate di `propose_installment_plan` sarebbero 3 (D3, D4, D6) e lo scenario passerebbe. Modifica di piattaforma **non applicata**: da decidere. Solo Gestione solleciti usa `vanish` finora, con chiave singola.
3. **Codice del passo di H8**: il blocco `steps` dice `confirm`, lo scenario S01 attende `approval`. Scelto `approval` (come le altre capability con conferma).
4. **Testi dei finali** (§3.5 della scheda) senza versione en-US: tradotti dall'agente. Nessun testo per la riga dei soggetti candidati (aggiunta la chiave `rateizzazione.subjectRow`: codice — nome) né per una risposta non capita in H3/H5 (si ripropone la stessa domanda senza avviso).
5. **Nome del tool di conferma** `confirm_save_installment_plan`: non segue `<dominio>_<verbo>_<oggetto>` delle linee guida MCP (proposta: `credit_create_installment_plan`, come nel CreditAgentRefactor); il parametro è `proposalVersion` (l'oracolo invia questo) e non `approvalId`.
6. **Rotta `Rateizzazione`** invece di `CreditRateizzazioneAgent` (domanda O1 aperta): serve nel seeding una capability con codice `Rateizzazione` per `NetaCredit_Agent` (non fatto).
7. Una lista vuota di rate è trattata come «elenco vuoto» (Listed); una selezione senza corrispondenze finisce in `Empty` senza chiamare la fonte; E1 rilegge lo screening con `ScreenCount` prima di scrivere (`Conflict`/`Failed` senza effetto) e se `TryBeginEffectAsync` è falso l'esito è `Unknown`; `NeedsInput` con `error_code` nullo come dalla scheda.

## 4. Buchi della piattaforma

1. **Limite di attesa**: `AddNetaWorkflows` usa `TryAdd` e i moduli sono ordinati per rotta: i limiti del motore sono quelli di Gestione solleciti (attesa 60 minuti). La scadenza di 30 minuti della scheda **non si applica**.
2. **Descrizione di `netacredit_get_answer`** dice ancora «Da non usare per piani di rateizzazione»: non toccata (cambierebbe lo snapshot e la superficie del server); la prima risposta di un utente è comunque decisa dal classificatore.
3. Il motore dei finti non conta per strumento (S27, §3.2) e un numero intero o in virgola mobile scritto da un test in `change` non è letto come importo da `PlanSources` (`Decimal` accetta `decimal`): i test usano `decimal`.
4. Nessun adattatore per le API vere (`DomainTools:Modes` resta `Mock`); la rateizzazione del CreditAgentRefactor non è stata né letta né riusata (vietato dalla richiesta).

## 5. Ritocchi di piattaforma e file letti

### 5.1 Punti di aggancio toccati
`Configuration/agents.json` (voce `Rateizzazione`, Routable, `MaxOutputTokens` 400) · `appsettings.json` (profili `mini` per i due agenti) e `appsettings.development.json` (`Primary`) · `Instructions/netacredit-scope.instructions.md` (destinazione `installment_plan`, regole di confine, esempi; la rateizzazione non è più «other») · `Localization/01_NETACREDIT_MCP.{it-IT,en-US}.json` (+135 chiavi per cultura: `rateizzazione.*`, `step.netacredit.rateizzazione.*`, `capability.Rateizzazione.*`, `mcp.confirm_save_installment_plan.*`).

### 5.2 Test esistenti modificati
`CapabilityModulesTests.cs` (rotta Rateizzazione), `Mcp/NetaCreditMcpTests.cs` (nomi dei tool, asserzioni inglesi del nuovo tool), `Mcp/NetaCreditLocalizationFilesTests.cs` (+3 chiavi uguali nelle due lingue), `Mcp/mcp-surface.conversations.snapshot.json` (rigenerato con `UPDATE_NETACREDIT_FIXTURES=1` solo sul test della superficie: aggiunto `confirm_save_installment_plan`).

### 5.3 Letture e «colmati per analogia»
Letti (modalità `con-codice`): il formalismo, la scheda intera, la capability Gestione solleciti (motore HITL, conferma, tool di scrittura, run) e Soggetti (testi, lettura, `ContinuedReading`), la piattaforma (`CapabilityContracts`, dispatcher, `MockToolEngine`, risultati). Colmati per analogia, senza chiedere: tool distruttivo e idempotente come `credit_register_reminder`, chiave di idempotenza `(run, versione)`, annotazioni MCP, stile dei testi, nomi dei passi, `agents.json`.

## 6. Cosa resta da fare

1. Correggere `meta.agent` e rifirmare la scheda (così l'oracolo del repository è verde) e decidere S27 (contare `vanish_after_calls` per strumento).
2. Decidere il nome del tool di conferma e la rotta (`Rateizzazione` o `CreditRateizzazioneAgent`).
3. Seeding SEEDING della nuova capability per `NetaCredit_Agent` (nuove versioni dei file, traduzioni) e aggiunta a `Seed-LocalNetaCreditAgent.ps1`; abilitazione per tenant.
4. Prova con il modello vero e golden dataset (lettura del soggetto, dei documenti e delle modifiche, «sì, confermo» che non deve salvare): O5.
5. Agganciare le API vere con un `IDomainToolAdapter` per strumento (livello L6 della scheda).
6. `Dispatch.cs` resta `UU` (conflitto preesistente); la chiave del modello nei file di sviluppo va ruotata.
