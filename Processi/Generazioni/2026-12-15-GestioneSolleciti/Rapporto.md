# Rapporto di generazione – GestioneSolleciti (NetaCredit_Agent)

Agente: My NAI Development (bozza v0) · data: 15/12/2026 · scheda: `Processi/Schede/GestioneSolleciti/GestioneSolleciti.scheda.md` v0.6 (L5, hash firmato `8a96ede8666ac422`) · server: `Agents/NetaCreditAgent.Gen` · test: `API.TEST/NetaCreditAgent.Gen.TEST` · oracolo: `API.TEST/NetaCreditAgent.ACCEPTANCE` (`-p:OracleTarget=Gen`).

## 1. Esito

| Voce | Risultato |
|---|---|
| S0 lint della scheda | livello raggiunto L5 (2 avvisi attesi: S22 e S22b non eseguibili) |
| Build del server (`--no-incremental`) | 0 errori, 0 avvisi (TreatWarningsAsErrors e analizzatori `latest-recommended` attivi) |
| Test unitari | **115/115 verdi** (`NetaCreditAgent.Gen.TEST`) |
| Copertura `Capabilities/GestioneSolleciti` | **98,4%** (1205/1225 righe; soglia 80%) |
| Oracolo | **40/40 verdi** |
| Giri di correzione guidati dall'oracolo | **1 su 3** (esecuzione 1: 2/40 verdi; esecuzione 2, dopo la correzione: 40/40; esecuzione 3 di conferma senza modifiche: 40/40) |

Il solo errore della prima esecuzione era di generazione e non della scheda: gli id delle porte H1/H2 coincidevano con gli id degli executor lettori delle stesse porte, e MAF rifiuta il grafo (`Cannot bind executor with ID 'gs-h1-row-choice' … RequestInfoExecutor vs GsRowChoiceExecutor`). Trovato con un test unitario sul motore reale, corretto rinominando gli executor lettori (`*-reader`). Nessun codice riconosce uno scenario.

Pacchetti del progetto di test: quelli della skill più `Microsoft.NET.Test.Sdk` 17.14.1 e `xunit.runner.visualstudio` 3.1.4, necessari per eseguire xUnit (già nella cache NuGet locale). Nessun pacchetto nel server.

## 2. Piano (S2) e file scritti

### 2.1 Nodo della scheda → file e tipo C#

| Nodo | Tipo | Executor (id) | File | Esiti → archi |
|---|---|---|---|---|
| I1 | I | `GsIntakeExecutor` (`gs-i1-intake`) + `GsIntakeInterpreter` + `GsIntakeVerifier` | `GsExecutors.cs`, `GsIntake.cs` | Ready → `GsCandidate` → D1; ChooseRow → `UserChoiceRequest` → porta H1; NeedsInput/OutOfScope/Unclear → `GsResult` (fine) |
| H1 | H choice | porta `gs-h1-row-choice` + `GsRowChoiceExecutor` (`gs-h1-row-choice-reader`) | `GsWorkflow.cs`, `GsExecutors.cs` | Selected → `GsCandidate` → D1; Invalid → ChoiceNotValid |
| D1 | D | `GsCustomerExecutor` (`gs-d1-customer`) | `GsExecutors.cs` | Found → `GsCollectionState` → D2; NotFound → CustomerNotFound |
| D2 | D | `GsPrerequisitesExecutor` (`gs-d2-prerequisites`) | `GsExecutors.cs` | Ok → `GsReasonRequest` → R1; ActivePlan → NotRemindable (B3) |
| R1 | R | `GsReasoningExecutor` (`gs-r1-reasoning`) su `IReasoningNodeRunner` della piattaforma | `GsNodeExecutors.cs`, `GsProposal.cs` | Verified/Unverified → `GsProposalMessage` → D3; LimitReached/NoOutput → `GsFallbackMessage` → D4 |
| D3 | D | `GsValidationExecutor` (`gs-d3-validation`) + `GsProposalRules` + `IGsFactSource` | `GsExecutors.cs`, `GsProposal.cs` | Valid → `GsApprovalRequest` → porta H2; Invalid → `GsReasonRequest` → R1 (giri < 1) o `GsFallbackMessage` → D4; NotFound → CustomerNotFound |
| D4 | D | `GsFallbackExecutor` (`gs-d4-fallback`) | `GsExecutors.cs` | Possible → `UserChoiceRequest` → porta H3; NotPossible → NoProposal |
| H3 | H choice | porta `gs-h3-fallback` + `GsFallbackChoiceExecutor` (`gs-h3-fallback-reader`) | `GsExecutors.cs` | Retry → `GsReasonRequest(narrow)` → R1; Proceed → `GsProposalMessage(partial)` → D3; Cancel → Cancelled; Invalid → ChoiceNotValid |
| H2 | H approval | porta `gs-h2-approval` (`GsApprovalRequest`/`GsApprovalAnswer`) + `GsApprovalExecutor` (`gs-h2-approval-reader`) | `GsNodeExecutors.cs` | Approve+reminder → `GsEffectRequest` → E1; Approve+none → NoAction; Reject → Cancelled; ChangeChannel → `GsProposalMessage` → D3; Text → `GsCorrectionRequest` → I2; Reopen → `GsApprovalRequest` → porta H2 |
| I2 | I | `GsCorrectionExecutor` (`gs-i2-correction`) + `GsCorrectionInterpreter` + `GsCorrectionVerifier` | `GsNodeExecutors.cs`, `GsCorrection.cs` | ChangeChannel → D3; Cancel → Cancelled; Reopen → porta H2 con avviso |
| E1 | E | `GsRegistrationExecutor` (`gs-e1-registration`) | `GsNodeExecutors.cs` | Saved/Conflict/Rejected/Unknown/AlreadyAttempted → `GsResult` |

Grafo: `GsWorkflow.Build` (`GsWorkflow.cs`), workflow `gestione-solleciti` versione 1, un arco tipizzato per esito, uscite da tutti gli executor che chiudono.

### 2.2 Blocco della scheda → dove finisce

| Blocco | Dove |
|---|---|
| `meta` | `GsNames` (id e versione del workflow, rotta); `platform_defaults` → default di `GsWorkflowOptions` e `WorkflowRunLimits` |
| `schemas` | record in `GsContracts.cs` (`GsTurnMessage`, `GsCandidate`, `GsCollectionState`, `GsReasonRequest`, `GsProposal`, `GsProposalMessage`, `GsApprovalRequest`/`Answer`, `GsEffectRequest`, `GsResult`, `GsOutcome`, `GsErrorCodes`); `IntakeDecision` in `GsIntake.cs`; `CorrectionModelOutput` in `GsCorrection.cs`; `ChoiceRequest/Answer` = `UserChoiceRequest/Answer` del motore |
| `node-details` | verificatori I1/I2 (codici di rifiuto, 2 tentativi, token di uscita 300/100), obiettivo e variante `narrow` di R1, regole di D3, idempotenza e rivalidazione di E1 (`ConfirmationGate.IdempotencyKey`, `HitlRunScope.TryBeginEffectAsync`, `CompleteEffectAsync` con `CancellationToken.None`) |
| `tools` | strumenti di lettura di R1 = `CreditReadTools` della piattaforma; `credit_register_reminder` = `GsReminderMcpTools` (distruttivo, idempotente, open world) + `GsReminderConfirmation`; `reminder_store.*` = `IReminderStore` della piattaforma; `fact_source.get_figures` = `IGsFactSource`/`GsDemoFactSource` (capability) |
| `casefile` | `GsCasefile` nello stato del run (`QueueStateUpdateAsync`, scope `gestione-solleciti`) |
| §10 limiti | `GsWorkflowOptions` (sezione `Workflows:gestione-solleciti` già presente), `ReasoningLoopOptions` (sezione `Reasoning`) |
| `texts`, `finals` | `GsTexts` (italiano, composti dal codice); OutOfScope con `DispatchTexts.OutOfScope` della piattaforma |
| `rules` | B1, B4 → `GsProposalRules` (D3); B3 → D2; B2, B5 → E1 + fonte; B9 → `GsIntakeVerifier`; B10 → `GsCorrectionVerifier` + avviso `channel-not-available`; B11 → `GsCapability.ToApprovalAnswer` (un testo non approva mai) + I2 `affirm`; B6–B8 → istruzioni di R1 |
| `instructions/` | copiate identiche (hash uguali) in `Capabilities/GestioneSolleciti/Instructions/` |
| `test-hooks` | già nella piattaforma (`IDemoSourceControl` su `FakeReminderStore`, doppi dei modelli e del nodo R nell'oracolo) |

### 2.3 File scritti (righe)

Server (`Agents/NetaCreditAgent.Gen/Capabilities/GestioneSolleciti/`): `GestioneSollecitiModule.cs` 50, `GsCapability.cs` 292, `GsContracts.cs` 355, `GsCorrection.cs` 136, `GsExecutorBase.cs` 85, `GsExecutors.cs` 333, `GsIntake.cs` 375, `GsNodeExecutors.cs` 391, `GsProposal.cs` 251, `GsReminderConfirmation.cs` 142, `GsTexts.cs` 219, `GsWorkflow.cs` 156; `Instructions/` 4 file copiati (48, 9, 30, 31).

Test (`API.TEST/NetaCreditAgent.Gen.TEST/`): `NetaCreditAgent.Gen.TEST.csproj` 44, `Capabilities/GestioneSolleciti/GsHarness.cs` 309 (motore reale con store in memoria, fonte dimostrativa, doppi di modelli e nodo R), `GsWorkflowTests.cs` 559 (ogni esito di ogni nodo sul grafo), `GsUnitTests.cs` 488 (verificatori, parser, regole, testi, mappatura del motore, conferma e tool, modulo).

Nessun file della piattaforma o dell'oracolo modificato.

## 3. Buchi della scheda e della piattaforma

### Scheda
| # | Voce della scheda | Buco | Scelta prudente |
|---|---|---|---|
| S1 | §6 `TurnMessage` (`platform: true`) | La piattaforma non ha questo tipo | `GsTurnMessage` nella capability, con i limiti dello schema (4000, 20, 12000) |
| S2 | §7 `I1.verifier` | Nessun codice per una risposta che non è JSON né per una proprietà obbligatoria mancante | codici `not-json` e `missing-property` (rimandati al modello come gli altri) |
| S3 | §7 `I1`, §14 Q1 | Le sezioni del prompt che il codice aggiunge (dati richiesti, colonna «Riga») non sono scritte | titoli in italiano: messaggio e tabella come dati, colonna `Riga` numerata dal codice, sezione «Dati che la richiesta può richiedere» con `customerCode` |
| S4 | §3.5 `finals` / §6 `Result` | Manca il `workflowState` di ogni stato finale; ChoiceNotValid non è un valore di `Result.outcome` | dagli scenari: annullamento dell'operatore → `cancelled`; ChoiceNotValid → `completed`, outcome `Cancelled`, `choice-not-valid`; gli altri → `completed` |
| S5 | §11 | Nessun testo per gli esiti del motore (richiesta superata, attesa scaduta, run fallito, timeout del turno) | testi neutri che dicono sempre «non ho registrato nulla» (`GsTexts.StaleAnswer/Expired/Failed`) |
| S6 | §8 `fact_source.get_figures` | Operazione dichiarata ma non realizzata dalla piattaforma; «giorni di ritardo» definito solo nelle istruzioni del dominio | `GsDemoFactSource`: stato di `IReminderStore` + giorni della fattura scaduta più vecchia di `CreditDemoData` |
| S7 | §15 | «l'agente di sviluppo la genera da questa tabella», ma la fonte dimostrativa è già della piattaforma | usata quella della piattaforma, non rigenerata |
| S8 | §7 `R1.limits`, §10 | Scheda: 8 passi / 60.000 token; `appsettings.json` della piattaforma: 14 / 100.000 | usati i limiti configurati (la scheda li dice configurabili); divergenza da riallineare |
| S9 | §3.3 H3 Retry, `variants.narrow` | Non detto se dopo «Riprova» un nuovo giro D3 → R1 resta `narrow`, né se `validation_rounds` si azzera | resta `narrow` (`casefile.Narrow`), il contatore non si azzera |
| S10 | §3.3 H2 Text `on_limit: H2` | A correzioni esaurite anche «annulla» scritto torna su H2 | seguito alla lettera: si annulla solo col pulsante |
| S11 | §7 H2 | Ordine dei controlli su un pulsante canale (stesso canale vs correzioni esaurite) | prima «non cambia», poi «correzioni esaurite» |
| S12 | §6 `CustomerCode`, `ref-not-in-message` | Non detto se il confronto della parola intera è sensibile alle maiuscole | non sensibile; il codice resta come scritto nel messaggio, D2 scrive quello della fonte |
| S13 | §3.2 H1 `shows` | Formato di id e descrizione delle opzioni | id `r<n>` (come lo schema), etichetta il codice, descrizione «Riga n» |
| S14 | §3.5 NoAction, §11 proposta | Formato dei motivi «uno per riga» e delle cifre | righe con «- »; cifre invarianti senza decimali inutili (3500, 4400) |
| S15 | §2, descrittore | Etichetta, alias, destinazione del classificatore, offerta, scopo ed esempio della capability non sono nella scheda | `Gestione solleciti`, `solleciti`, `reminders` (istruzioni del classificatore), esempio dal testo Unclear |
| S16 | §6 `SollecitoProposal.facts.value` | Stringa: un numero JSON del modello è rifiutato | contratto stretto: il nodo riceve l'errore e riprova |
| S17 | §16 | 2 scenari non eseguibili (S22, S22b): ripresa su altra replica e effetto già avviato | AlreadyAttempted realizzato secondo §7 ma non provato dall'oracolo |
| S18 | §14 Q4 (aperta, uso-reale) | Le API reali non sono note | fonte dimostrativa; non usare con dati veri |

### Piattaforma
| # | Buco | Scelta |
|---|---|---|
| P1 | La piattaforma non registra il motore dei workflow (`AddNetaWorkflows`) | lo registra la capability con i propri limiti: con più capability i limiti del motore sarebbero quelli della prima registrata (`TryAddSingleton`) |
| P2 | Nessun tipo dichiarato per l'allegato del resoconto degli step | allegato `stepsReport` con `StepsReport`/`IStepsTrail` |
| P3 | §2 cita `SollecitiAgent` per l'annullamento dei run superati: nella piattaforma Gen non esiste | non realizzato nella capability (il gestore del turno porta il messaggio al run in attesa) |
| P4 | Vincolo di MAF non documentato: porta ed executor non possono avere lo stesso id | id distinti (`*-reader`); è stato l'unico errore della prima esecuzione dell'oracolo |

## 4. File letti (prova della generazione alla cieca)

- Harness: `.github/agents/my-nai-development.agent.md`, `.github/skills/my-nai-sviluppo/SKILL.md`; eseguiti (non letti) `Processi/Strumenti/scheda_lint.py` e `coverage_by_folder.py`.
- Scheda: `Processi/Schede/GestioneSolleciti/GestioneSolleciti.scheda.md`, `instructions/*.instructions.md` (4). Non letto il formalismo `Processi/Scheda-Capability.md` (la scheda è autosufficiente).
- Piattaforma `Agents/NetaCreditAgent.Gen/`: `README.md`, `NetaCreditAgent.csproj`, `Directory.Build.props`, `Directory.Packages.props`, `Program.cs`, `DependencyInjection.cs`, `appsettings.json`, `Capabilities/CapabilityContracts.cs`, `Configuration/{agents.json, NetaCreditAgentNames.cs, ReasoningOptions.cs}` (+ firme di `AgentCatalogOptions.cs`), `Contracts/{NetaCreditContracts.cs, TriggerRequirement.cs}`, `Conversations/{DelegatedNetaCreditRunner.cs, NetaCreditConversationsExtensions.cs}`, `Domain/Credit/{CreditDemoData.cs, CreditReadTools.cs}`, `Domain/Reminders/{IReminderStore.cs, FakeReminderStore.cs}`, `Mcp/{DelegatedNetaCreditMcpTools.cs, NetaCreditToolNames.cs}`, `Services/{NetaCreditTurnHandler.cs, NetaCreditResults.cs, NetaCreditDispatcher.cs, HistoryTableReader.cs}`, `Agents/NetaCreditScopeClassifierAgent.cs`, `Instructions/netacredit-scope.instructions.md`, `Reasoning/Node/{ReasoningNode.cs, ReasoningNodeRunner.cs}`, `Reasoning/ReasoningBudget.cs` (inizio), `Steps/{StepLog.cs, StepsTrail.cs, UsageLedger.cs}`, `Testing/IDemoSourceControl.cs`; righe cercate con grep in `Executors/ScopeVerifier.cs` e `Executors/ExplicitCapabilityVerifier.cs`.
- `AI.Framework`: `Agents/AI.Framework.Agents.Workflows/{Hitl/*, Confirmation/ConfirmationGate.cs, Interaction/UserChoiceMessages.cs, Limits/WorkflowRunLimits.cs, Registry/WorkflowRegistry.cs, Runs/WorkflowRun.cs}` e firme di `Checkpointing/InMemoryRunStores.cs`; `Agents/AI.Framework.Agents.Core/{Clients/AgentChatClientFactory.cs, Instructions/IInstructionStore.cs, LlmUsage.cs, Interaction/UserChoiceResolver.cs (parte), Interaction/UserChoiceResolution.cs}`; `Mcp/AI.Framework.Mcp.Contracts/{Workflows/*, Results/NetaToolResult, Content/ToolAttachment.cs}`; `Mcp/AI.Framework.Mcp.Hosting` (`ICallerContext`); `Conversations/AI.Framework.Conversations.Mcp/DelegatedToolRunner.cs` (righe 140-180); grep di `ConversationOwner` in `Conversations.Core`.
- Documenti: `Docs/Projects/AI-Framework-Agents-Workflows.md`.
- Esempio ammesso `Agents/CreditAgentRefactor/`: `Workflows/RateizzazioneWorkflow.cs`, `Executors/{RateizzazioneApprovalExecutor.cs, RateizzazionePlanExecutor.cs, RateizzazioneIntakeExecutor.cs (righe 1-120), RateizzazioneRoutingExecutors.cs (inizio)}`, `Agents/CreditRateizzazioneAgent.cs`, `Mcp/InstallmentPlanMcpTools.cs`, `Services/InstallmentPlanConfirmation.cs`, righe di `Workflows/{RateizzazioneState.cs, RateizzazioneMessages.cs}` e `Mcp/CreditToolNames.cs`.
- Test: `API.TEST/AI.Framework.Conversations.TestSupport/{AI.Framework.Conversations.TestSupport.csproj, Fakes.cs (parte)}`; radice `Directory.Build.props`.
- Oracolo: solo `scenarios/gestione-solleciti.scenarios.json` (struttura e S01) e l'output dell'esecuzione; **non** letti `Oracle/*.cs`, `GestioneSollecitiAcceptanceTests.cs` né il `.csproj` dell'oracolo (elencati solo i nomi).
- Mai letti i percorsi vietati. Unica esposizione indiretta: un `git status --short` finale (solo nomi, nessun contenuto) che elenca anche cartelle vietate tra i file non tracciati.

## 5. Cosa resterebbe

Verde raggiunto. Per l'uso reale: chiudere Q4 (API del prodotto per fonte e registrazione, al posto di `CreditDemoData`/`FakeReminderStore`/`GsDemoFactSource`), riallineare i limiti di R1 tra scheda e `appsettings.json` (S8), portare nella piattaforma la registrazione del motore e il tipo dell'allegato degli step (P1, P2), e aggiungere alla scheda i testi degli esiti del motore e la tabella finale → `workflowState` (S4, S5).
