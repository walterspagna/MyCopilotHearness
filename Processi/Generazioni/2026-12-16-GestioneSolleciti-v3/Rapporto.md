# Rapporto di generazione – Gestione solleciti (v3, 16/12/2026)

Scheda `C:\Lavoro\MyCopilotHearness\Processi\Schede\GestioneSolleciti` versione 0.8, L5, firma `dbe4842e235cf4f7`. Server `Agents/NetaCreditAgent.Gen` (sola piattaforma). Agente: My NAI Development (bozza v0).

## 1. Esito

| Voce | Esito |
|---|---|
| Lint della scheda (S0) | «livello raggiunto: L5» (R23 e R24 di L6 non soddisfatte, come previsto: Q4 aperta) |
| Build del server (non incrementale, `-p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_build\`) | **0 errori, 0 avvisi** (`TreatWarningsAsErrors` e analizzatori `latest-recommended` della piattaforma attivi) |
| Build del progetto di test e dell'oracolo (`-p:OracleTarget=Gen`) | 0 errori, 0 avvisi |
| Test unitari (`API.TEST/NetaCreditAgent.Gen.TEST`) | **107 test, 107 verdi** |
| Copertura di `Capabilities/GestioneSolleciti` (soglia 80%) | **97,0%** (1371/1414 righe); il file più basso è `Mcp/ReminderConfirmation.cs` con 74,2%, poi `GestioneSollecitiModule.cs` con 80,0% |
| Oracolo (`NetaCreditAgent.ACCEPTANCE`, `OracleTarget=Gen`) | **40 verdi su 40** (i 39 scenari eseguibili della scheda e un test proprio dell'oracolo); l'assembly provato contiene `GestioneSollecitiModule` |
| Giri di correzione guidati dall'oracolo | **0** (verde al primo giro; dei 3 ammessi non ne ho usato nessuno) |
| Buchi della scheda | **11** (nessuno ha impedito il verde; §4) |
| Buchi della piattaforma | **4** (nessuno ha richiesto di toccarla; §4) |

Nessun commit, push, migration o pacchetto nuovo fuori dall'elenco della skill. Non ho toccato file della piattaforma, dell'oracolo né il file degli scenari. Cartelle `C:\Temp\nai_gen_*` cancellate a fine lavoro, come `bin/obj` del progetto di test.

I quattro test falliti alla prima esecuzione dei test unitari erano errori delle attese scritte da me (un carattere di escape JSON, il ruolo di un messaggio della cronologia, un codice «bad» che il pattern accetta, un consumo atteso vuoto in un turno in cui il nodo R gira): corretti nei test, nessun cambiamento al codice di produzione.

## 2. Piano (S2) e file scritti

### 2.1 Nodo della scheda → file e tipo C#

Percorsi relativi a `Agents/NetaCreditAgent.Gen/Capabilities/GestioneSolleciti/`.

| Nodo | Tipo C# | File |
|---|---|---|
| I1 Interpretazione della richiesta | `IntakeExecutor` → `IntakeStep` (modello, 2 tentativi) + `IntakeVerifier` (10 codici) + `IntakeDecider` (decisione del codice) | `Flow/IntakeExecutors.cs`, `Intake/IntakeStep.cs`, `Intake/IntakeVerifier.cs` |
| H1 Scelta della riga | porta `UserChoicePort` `gestione-solleciti-h1-row` + lettore `RowChoiceExecutor` | `Flow/IntakeExecutors.cs`, `Flow/WorkflowSupport.cs` (domanda) |
| D1 Ricerca del cliente | `LookupExecutor` su `ReminderStore.GetStateAsync` | `Flow/IntakeExecutors.cs`, `Domain/ReminderStore.cs` |
| D2 Prerequisiti | `PrerequisitesExecutor` (B3) | `Flow/IntakeExecutors.cs` |
| R1 Proposta di sollecito | `ProposalExecutor` → `ProposalStep` (obiettivo, limiti, variante narrow) + `ReadTools` + `ProposalParser` | `Flow/ProposalExecutors.cs`, `Proposal/ProposalStep.cs`, `Proposal/ReadTools.cs`, `Proposal/ProposalParser.cs` |
| D3 Validazione | `ValidationExecutor` + `ProposalRules` (B1, B4) + `FactSource` (`fact_source.get_figures`) | `Flow/ProposalExecutors.cs`, `Proposal/ProposalRules.cs`, `Domain/ReminderStore.cs` |
| D4 Ripiego possibile? | `FallbackExecutor` | `Flow/ProposalExecutors.cs` |
| H3 Come andare avanti | porta `gestione-solleciti-h3-fallback` + lettore `FallbackChoiceExecutor` | `Flow/ProposalExecutors.cs` |
| H2 Conferma della proposta | porta `RequestPort<ApprovalRequest, ApprovalAnswer>` `gestione-solleciti-h2-approval` + lettore `ApprovalExecutor` (ordine dei controlli della scheda) | `Flow/ApprovalExecutors.cs`, `Contracts/Messages.cs` |
| I2 Interpretazione della correzione | `CorrectionExecutor` → `CorrectionStep` + `CorrectionVerifier` | `Flow/ApprovalExecutors.cs`, `Correction/CorrectionStep.cs` |
| E1 Registrazione del sollecito | `RegistrationExecutor` (idempotenza `ConfirmationGate.IdempotencyKey`, `TryBeginEffectAsync`, esito salvato con `CancellationToken.None`) | `Flow/ApprovalExecutors.cs` |
| Grafo | `GestioneSollecitiWorkflow.Build`, id `gestione-solleciti`, **versione 3**; un arco tipizzato per messaggio | `Flow/GestioneSollecitiWorkflow.cs` |

Ogni esito diventa un arco o una `YieldOutput<ReminderResult>`: i 14 stati finali sono in `Contracts/Finals.cs` (stato, codice d'errore, outcome della scheda §3.5) e i testi in `Texts/GestioneSollecitiTexts.cs` (§11).

### 2.2 Blocco della scheda → dove finisce

| Blocco | Dove |
|---|---|
| `meta` | `GestioneSollecitiIds` (`WorkflowId`, `WorkflowVersion = 3`, route) |
| `descriptor` | `GestioneSollecitiDescriptor.Value` in `GestioneSollecitiResults.cs`, usato da `GestioneSollecitiModule` |
| `schemas` | record in `Contracts/Messages.cs`; `CollectionState` con `fingerprint` **data dalla fonte**; `SollecitoProposal` e `ProposalParser` (contratto di R1) |
| `node-details` | step e executor sopra; limiti `Workflows:gestione-solleciti` in `GestioneSollecitiOptions` (`Flow/WorkflowSupport.cs`) |
| `tools` / `operations` | **solo** attraverso `IDomainToolClient`: tool di lettura di R1 in `Proposal/ReadTools.cs`; `reminder_store.get_state` e `reminder_store.register` in `Domain/ReminderStore.cs`; `fact_source.get_figures` in `FactSource` (capability sopra `get_state` e `get_overdue_documents`); `credit_register_reminder` in `Mcp/ReminderMcpTools.cs` + `Mcp/ReminderConfirmation.cs` |
| `casefile` | `CaseState` nel checkpoint (`QueueStateUpdateAsync`, scope `gestione-solleciti`) |
| `texts` | `Texts/GestioneSollecitiTexts.cs` |
| `rules` | B1 guida (`domain.md`) + vincolo in `ProposalRules` (D3); B2/B5 in E1 e nella fonte; B3 in D2; B4 in `ProposalRules`; B9 in `IntakeVerifier`/`IntakeDecider`; B10 in `CorrectionVerifier`; B11 in H2→I2 |
| istruzioni | copiate così come sono in `Instructions/` (4 file) |
| finti | esportati con `scheda_lint.py --export-mocks` in `Mocks/` (5 file `.mock.json`) |
| `test-hooks` | nulla da scrivere: l'oracolo usa i sostituti della piattaforma; il resoconto dei passi come allegato `pandasResult` è in `GestioneSollecitiCapability.WithStepsAsync` |

### 2.3 File scritti (righe)

Capability (`Agents/NetaCreditAgent.Gen/Capabilities/GestioneSolleciti/`):

| File | Righe |
|---|---|
| `GestioneSollecitiCapability.cs` | 225 |
| `GestioneSollecitiIds.cs` | 63 |
| `GestioneSollecitiModule.cs` | 47 |
| `GestioneSollecitiResults.cs` | 190 |
| `Contracts/Finals.cs` | 85 |
| `Contracts/Messages.cs` | 191 |
| `Correction/CorrectionStep.cs` | 154 |
| `Domain/ReminderStore.cs` | 146 |
| `Flow/ApprovalExecutors.cs` | 240 |
| `Flow/GestioneSollecitiWorkflow.cs` | 113 |
| `Flow/IntakeExecutors.cs` | 149 |
| `Flow/ProposalExecutors.cs` | 184 |
| `Flow/WorkflowSupport.cs` | 147 |
| `Intake/IntakeStep.cs` | 251 |
| `Intake/IntakeVerifier.cs` | 148 |
| `Mcp/ReminderConfirmation.cs` | 142 |
| `Mcp/ReminderMcpTools.cs` | 43 |
| `Proposal/ProposalParser.cs` | 173 |
| `Proposal/ProposalRules.cs` | 86 |
| `Proposal/ProposalStep.cs` | 143 |
| `Proposal/ReadTools.cs` | 50 |
| `Texts/GestioneSollecitiTexts.cs` | 219 |
| `Instructions/*.instructions.md` (4, copiati) | 48 + 9 + 30 + 31 |
| `Mocks/*.mock.json` (5, esportati) | 283 + 203 + 142 + 106 + 90 |

Codice scritto a mano: 3.189 righe in 22 file. Test (`API.TEST/NetaCreditAgent.Gen.TEST/`): `NetaCreditAgent.Gen.TEST.csproj` (42), `Capabilities/GestioneSolleciti/Harness.cs` (320), `WorkflowJourneyTests.cs` (690), `RulesAndVerifiersTests.cs` (528).

### 2.4 Tecnica di prova

`WorkflowJourneyTests` pilota la capability come il portale: un servizio vero (`HitlWorkflowRunner`, store in memoria, checkpoint JSON in memoria, `GestioneSollecitiModule.AddServices`), i finti **esportati dalla scheda** (`MockToolEngine` sulle risorse incorporate), modelli e nodo R sostituiti con risposte preparate, orologio finto. Coprono: tutti gli esiti di I1, H1, D1–D4, H2, I2 ed E1; conferma, doppia conferma, versione superata, scadenza, conflitto, cliente bloccato, timeout della fonte, errore della fonte dopo l'avvio della scrittura (esito non noto), effetto già avviato, timeout del turno, errore del modello, identità del tool di conferma. `RulesAndVerifiersTests` prova i verificatori, le regole, le decisioni, i testi, la cronologia, il parser e le opzioni.

## 3. Strumenti finti (sezione richiesta)

**La scheda con i file `mock/` e il formalismo §5.2 sono bastati a scrivere la capability sopra `IDomainToolClient` senza scrivere dati finti.** Non ho scritto fonti dimostrative, dati di clienti, interfacce di test né punti di controllo: i 5 `.mock.json` sono stati esportati (`scheda_lint.py --export-mocks`, «5 strumenti finti esportati»), la capability chiama solo `IDomainToolClient.CallAsync`, e l'oracolo ha accettato il server (40/40: comandi `mock` e attesa `writes` gestiti dalla piattaforma). Gli stessi finti, caricati dalla piattaforma, hanno servito anche i miei test unitari.

Cosa è mancato o ha richiesto una scelta (non ha bloccato nulla):
1. **Dove stanno `tenantId` e `userId`.** Le firme di `operations` li elencano nell'`in`, ma `IDomainToolClient.CallAsync(tool, tenantId, input, ct)` porta solo il tenant a parte. Ho passato il tenant dal proprietario del run e ho messo `userId` nel JSON d'ingresso di `reminder_store.register` (i finti lo ignorano; l'adattatore reale lo prenderà dal token). Né §5.2 né la piattaforma dicono che sia così.
2. **Come trattare l'esito «errore» di una lettura che non è per il modello.** Per `reminder_store.get_state` il finto risponde `null` per un cliente sconosciuto (`missing: null`), ma per le letture del nodo R risponde `{ error: … }`. Per D3 ho trattato sia `null` sia un oggetto con `error` come «cliente non trovato»; il formalismo non lo dice (lo dice solo `out: "CollectionState | null"`).
3. **Tipi dei numeri.** I finti scrivono `3500` (intero) dove la firma dice `decimal`; ho letto i numeri con cultura invariante da JSON number o string. Il formalismo non fissa la rappresentazione.
4. **Chiavi di idempotenza e esito `Unknown`.** `forced: Timeout` diventa `TimeoutException` (documentato in `IDomainToolClient`); uno `status` diverso da Saved/Conflict/Rejected l'ho trattato come `Unknown`. È una scelta prudente, non scritta nella scheda.
5. Nessun bisogno di estendere il formalismo né lo strumento finto della piattaforma.

## 4. Buchi

### 4.1 Buchi della scheda (voce → scelta prudente)

| # | Voce | Buco | Scelta fatta |
|---|---|---|---|
| 1 | §11 `engine.stale_click` («un testo usato come azione») | Non dice quali messaggi sono «azioni» su quale porta. | Id dei pulsanti di H2 (`approve`, `reject`, `channel-*`) scritti su una porta di scelta (H1, H3) → stale `not-pending`; `approve` come messaggio sulla porta di H2 → stale (la conferma passa solo dal tool); `reject` e `channel-<x>` sulla porta di H2 sono azioni; ogni altro testo è `Text`. |
| 2 | §7 I1, verificatore (`bad-columns-shape`, `unknown-property`) | «Una proprietà mancante vale null» ma `tableColumns` è `required` e deve essere un oggetto. | `tableColumns` mancante o `null` → `bad-columns-shape`. |
| 3 | §7 I1, `decision` | Non dice cosa fare con `intent = unclear` né con una colonna con intestazione duplicata. | `unclear` → stato finale `Unclear`; intestazione duplicata o non univoca → `NeedsInput no-column`. |
| 4 | §7 I1, `prompt` | Il separatore delle celle nel blocco `<table>` non è dichiarato. | `Riga \| h1 \| h2`, righe `n \| c1 \| c2` con ` \| ` come separatore; `<` sostituito da `&lt;` anche nelle intestazioni. |
| 5 | §7 I2 | `retry_message` e composizione del messaggio per il modello non dichiarati (solo `context_given`). | Stesso `retry_message` di I1; prompt con «Canale della proposta mostrata» + messaggio come dato. |
| 6 | §7 R1, `goal` (findings) | Separatore dei codici dei rilievi non dichiarato. | `", "`. |
| 7 | §6 `SollecitoProposal.customerCode` (`equals: casefile.customerCode`) | Non dice se il confronto distingue le maiuscole né quale grafia mostrare. | Confronto senza maiuscole, la proposta porta il codice della fonte. |
| 8 | §7 E1 (`errors: TimeoutException → Unknown`) | Altre eccezioni della scrittura dopo `TryBeginEffect` non previste. | Il run fallisce; il tool di conferma rilegge il run e, con effetto senza esito, dice `OutcomeUnknown` (come `timeout_after_effect`). Esito `Unknown` dalla fonte → `OutcomeUnknown`. |
| 9 | §3.5 / §11 — resoconto dei passi (`Steps/`) | Titoli, risultati e `StepName` dei consumi non sono nella scheda. | Titoli in italiano scelti da me (nessun testo dell'operatore né dato del cliente); `StepName` `GestioneSollecitiIntake/Correction/Reasoner/Verifier`. |
| 10 | §7 R1 `node_id: solleciti-reasoner` e scenari `id: R1` | Il legame tra l'id `R1` degli scenari e la chiave del piano non è dichiarato. | Ho usato `solleciti-reasoner` come `NodeId` della spec; l'oracolo lo ha trovato (nessun errore), ma il perché non è nella scheda. |
| 11 | §5 `DispatchTexts` / §3.5 `OutOfScope` («testo del dispatcher … senza analisi dati») | Rimanda a un testo della piattaforma senza dire come ottenerlo. | `DispatchTexts.OutOfScope([descrittore], analytics: false)` della piattaforma. |

### 4.2 Buchi della piattaforma

| # | Dove | Buco | Come l'ho aggirato |
|---|---|---|---|
| 1 | `DomainTools/DomainToolContracts.cs` | `IDomainToolClient` non porta l'utente (solo il tenant): la firma di `reminder_store.register` lo chiede. | `userId` nell'`input` JSON (§3.1). |
| 2 | `Capabilities/CapabilityContracts.cs` / `Services` | Nessun aiuto condiviso per: tradurre `HitlRunResult` in `NetaCreditToolResult`, il tool di conferma con proprietario, `stale` e «esito non noto dopo un errore», lo scoping del timeout del turno. Ogni capability li riscrive. | Scritti nella capability (`GestioneSollecitiResults`, `ReminderConfirmation`); candidati alla promozione. |
| 3 | `AddNetaWorkflows` (framework) | Con più capability vincono i limiti della prima registrata (già noto nel §2 della scheda). | La capability registra i propri limiti con `TryAdd`. |
| 4 | Oracolo / `PlatformDoubles` | Il legame tra l'id del nodo R nello scenario e la `NodeId` della spec non è documentato fuori dall'oracolo (stesso punto del buco 10 della scheda). | Nessuno; funziona. |

Non ho dovuto modificare la piattaforma.

## 5. File letti (prova della generazione alla cieca)

Tutto ciò che ho aperto o elencato, per percorso. Nessun comando `git`; nessuna ricerca sull'intero repository (`grep` solo dentro `NetaCreditAgent.Gen/Reasoning`, `AI.Framework/Conversations`, un file di `AI.Framework/Agents.Core` e `Agents/CreditAgentRefactor`).

**MyCopilotHearness**
- `.github/agents/my-nai-development.agent.md`, `.github/skills/my-nai-sviluppo/SKILL.md` (per intero)
- `Processi/Scheda-Capability.md` (per intero)
- `Processi/Schede/GestioneSolleciti/GestioneSolleciti.scheda.md` (per intero, 1424 righe)
- `Processi/Schede/GestioneSolleciti/instructions/` : `netacredit-solleciti-correction`, `-criteria`, `-domain`, `-intake` (per intero; stampati con un comando di shell, output salvato dallo strumento in `C:\Users\wspagna\AppData\Local\Temp\…copilot-tool-output-…txt`, solo nelle prime 120 righe)
- `Processi/Schede/GestioneSolleciti/mock/`: letti `reminder_store.register`, `reminder_store.get_state`, `demo_credit_get_overdue_documents` (prime 40 righe); **non letti** `demo_credit_get_customer_history` e `demo_credit_get_reconciliations` (solo nome e dimensione in un elenco)
- Elenchi di cartelle (solo nomi): `Processi/Schede/GestioneSolleciti` (ricorsivo), `Processi/Strumenti`, **`Processi/Generazioni`** (per verificare la cartella del rapporto: ha mostrato i nomi delle generazioni precedenti; non ne ho aperto nessuna)
- Eseguito, non letto: `Processi/Strumenti/scheda_lint.py` (lint e `--export-mocks`); `.github/skills/my-nai-sviluppo/coverage_by_folder.py` (eseguito)

**SERVER `Agents/NetaCreditAgent.Gen`** (piattaforma, per intero salvo dove indicato)
`Capabilities/CapabilityContracts.cs`; `DomainTools/DomainToolContracts.cs`, `MockToolEngine.cs`, `MockToolDefinitions.cs` (righe 1–80); `Contracts/NetaCreditContracts.cs`, `TriggerRequirement.cs`; `Services/NetaCreditResults.cs`, `NetaCreditDispatcher.cs`, `NetaCreditTurnHandler.cs`, `HistoryTableReader.cs`, `AgentCatalog.cs`; `Steps/StepLog.cs`, `StepsTrail.cs`, `UsageLedger.cs`; `DependencyInjection.cs`; `Program.cs`; `Testing/IMockToolsControl.cs`; `Configuration/NetaCreditAgentNames.cs`, `agents.json`, `AgentCatalogOptions.cs`, `ReasoningOptions.cs`; `NetaCreditAgent.csproj`, `Directory.Build.props`, `Directory.Packages.props`, `appsettings.json`; `Validation/NetaCreditRequestValidator.cs`; `Agents/NetaCreditScopeClassifierAgent.cs`; `Executors/ScopeVerifier.cs`; `Infrastructure/DevelopmentCallerContext.cs`; `Instructions/netacredit-reasoner.instructions.md`; `Mcp/DelegatedNetaCreditMcpTools.cs`, `NetaCreditToolNames.cs`; `Conversations/DelegatedNetaCreditRunner.cs`, `NetaCreditConversationsExtensions.cs`; `Reasoning/Node/ReasoningNode.cs`, `ReasoningNodeRunner.cs`; `Reasoning/ReasoningPrompts.cs`, `ReasoningLoop.cs` (righe 200–345 e grep), `ReasoningBudget.cs` (1–30), `ReasoningTrace.cs` (1–60), `ToolArguments.cs`; `Reasoning/Plan/PlanTools.cs`; `Reasoning/Verification/DeterministicChecks.cs`. Elenco di tutti i file del server.

**AI.Framework e documenti**
`Docs/Projects/AI-Framework-Agents-Workflows.md`; `AI.Framework/Agents/AI.Framework.Agents.Workflows/` : `Hitl/HitlWorkflowRunner.cs`, `Hitl/HitlRunResult.cs`, `Hitl/HitlRunScope.cs`, `Hitl/HitlServiceCollectionExtensions.cs`, `Limits/WorkflowRunLimits.cs`, `Confirmation/ConfirmationGate.cs`, `Confirmation/EffectRecord.cs` (1–50), `Runs/WorkflowRun.cs`, `Runs/IWorkflowRunStore.cs` (1–60), `Interaction/UserChoiceMessages.cs`, `Checkpointing/InMemoryRunStores.cs` (grep); `AI.Framework/Agents/AI.Framework.Agents.Core/` : `Interaction/UserChoiceResolution.cs`, `Interaction/UserChoiceResolver.cs` (19–112, 200–300), `LlmUsage.cs`, `LlmJsonParser.cs` (grep), `Clients/AgentChatClientFactory.cs`, `Instructions/IInstructionStore.cs`; `AI.Framework/Mcp/AI.Framework.Mcp.Contracts/` : `Workflows/NetaPendingRequest.cs`, `Workflows/NetaPendingResponse.cs`, `Results/NetaToolResult.cs`, `Content/ToolAttachment.cs`, `Content/NetaToolAttachments.cs`; `AI.Framework/Conversations/AI.Framework.Conversations.Mcp/DelegatedToolRunner.cs` (1–140); `AI.Framework/Conversations/AI.Framework.Conversations.Core/Turns/ConversationOwner.cs`; grep in `AI.Framework/Conversations` per `AddWorkflowStores`; elenchi di file di `AI.Framework/Agents`, `AI.Framework/Mcp/AI.Framework.Mcp.Contracts`, `AI.Framework/Conversations/AI.Framework.Conversations.Mcp`.

**Esempio d'uso del motore (`Agents/CreditAgentRefactor`)**
`Workflows/RateizzazioneWorkflow.cs`, `Workflows/CreditRoutingWorkflow.cs`; `Executors/RateizzazioneApprovalExecutor.cs`, `Executors/RateizzazionePlanChoiceExecutor.cs`; `Agents/CreditRateizzazioneAgent.cs`, `Agents/CreditRoutingAgent.cs` (60–160); `Services/InstallmentPlanConfirmation.cs`, `Services/RateizzazioneOutcomeMapper.cs`; `Mcp/InstallmentPlanMcpTools.cs`; grep in `Workflows/RateizzazioneMessages.cs` e `RateizzazioneState.cs`; elenco di file (Workflow/Rateizz/Mcp).

**Scenari esportati e oracolo**
`API.TEST/NetaCreditAgent.ACCEPTANCE/scenarios/gestione-solleciti.scenarios.json` (nomi delle proprietà, `test_hooks`, scenario S01 per intero); **solo nomi e dimensioni** dei file del progetto dell'oracolo (`GestioneSollecitiAcceptanceTests.cs`, `OracleHost.cs`, `PlatformDoubles.cs`, `ScenarioRunner.cs`, csproj): non ne ho aperto il contenuto. Output di `dotnet test` dell'oracolo.

**API.TEST**
`API.TEST/AI.Framework.Agents.Workflows.TEST/AI.Framework.Agents.Workflows.TEST.csproj` (modello del csproj); elenco dei file di `API.TEST/AI.Framework.Conversations.TestSupport`; **elenco dei nomi di tutte le cartelle di `API.TEST`**, che include `NetaCreditAgent.TEST` (la versione a mano): ho visto il nome, non ho aperto nulla. Nessun file di `Agents/NetaCreditAgent/**`, `API/NetaCreditAgent/**`, `API/Services/PartialChatService.*NetaCredit*`, `Docs/Projects/NetaCreditAgent.md`, `Processi/Conversazioni/**` né delle altre generazioni è stato letto.

Nota di processo: due modifiche banali a miei file (rinomina della cartella `Workflow` → `Flow` e sostituzioni di tipo in tre file) le ho fatte con `Set-Content` invece che con lo strumento di modifica; il contenuto era mio, nessun file della piattaforma né dell'oracolo.

## 6. Cosa servirebbe per arrivare al verde

Niente: il verde c'è (40/40, 0 giri). Restano fuori dal verde, come dichiarato dalla scheda:
- S22 e S22b (non eseguibili dall'oracolo: ripresa su un'altra replica, effetto già avviato da un'altra replica): sono provati nei test unitari dal caso «registrazione già tentata» (`ARegistrationThatWasAlreadyTriedIsNotRepeated`) e dal runner con store in memoria; la ripresa su un'altra replica con PostgreSQL reale resta da provare nell'ambiente (non verificato qui).
- L6 (uso reale): Q4 aperta; la capability passa all'API vera con `DomainTools:Modes` e un `IDomainToolAdapter` per strumento, senza cambiare il codice della capability (da provare quando le API esistono).
- Non verificato: avvio del server con un database PostgreSQL vero e un modello vero (l'oracolo usa store in memoria e modelli preparati).
- Nessuna documentazione del repository aggiornata: la skill limita la scrittura a `Capabilities/GestioneSolleciti/`, al progetto di test e al rapporto.
