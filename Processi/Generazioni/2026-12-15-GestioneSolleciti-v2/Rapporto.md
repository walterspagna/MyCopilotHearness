# Rapporto di generazione – Gestione solleciti (v2)

Agente: My NAI Development (bozza v0) · data: 15/12/2026 · scheda: `Processi/Schede/GestioneSolleciti/GestioneSolleciti.scheda.md` (L5, versione 0.7, firmata da Walter Spagna, `signed_hash 2bd4d6f86faf310f`) · server: `Agents/NetaCreditAgent.Gen` · test: `API.TEST/NetaCreditAgent.Gen.TEST`.

## 1. Esito

| Voce | Risultato |
|---|---|
| S0 – lint della scheda | livello raggiunto **L5** (due avvisi attesi: S22 e S22b non eseguibili) |
| Build del server (`NetaCreditAgent.csproj`, `TreatWarningsAsErrors`, analizzatori `latest-recommended`) | **0 errori, 0 avvisi** (un errore CA1873 alla prima build, corretto prima di qualunque test) |
| Build del progetto di test | 0 errori, 0 avvisi (due CS0051 alla prima build, corretti) |
| Test unitari (`NetaCreditAgent.Gen.TEST`) | **152 su 152 verdi** |
| Copertura di `Capabilities/GestioneSolleciti` (`coverage_by_folder.py`, soglia 80%) | **97,4%** (1299/1334 righe); file più bassi: `GestioneSollecitiModule.cs` 90,6%, `SollecitiCapability.cs` 91,2% |
| Oracolo (`NetaCreditAgent.ACCEPTANCE`, `-p:OracleTarget=Gen`) | **40 su 40 verdi** (39 scenari eseguibili + il controllo sulla firma della scheda) |
| Giri di correzione guidati dall'oracolo | **0 su 3** (verde al primo passaggio) |

Il file degli scenari `scenarios/gestione-solleciti.scenarios.json` esisteva già e non è stato toccato. Nessun file della piattaforma né dell'oracolo modificato; nessun pacchetto oltre a quelli della skill; nessun comando `git`, commit, migration o `database update`. Cartelle `C:\Temp\nai_gen_*` cancellate alla fine.

## 2. Piano (S2) e file scritti

### 2.1 Nodo della scheda → tipo C#

| Nodo | Tipo | Classe (file) | Esiti → archi |
|---|---|---|---|
| I1 Interpretazione della richiesta | I | `IntakeInterpreter` (modello, verificatore, decisione) + `IntakeExecutor` (`SollecitiIntakeExecutors.cs`) | Ready → `Candidate` a D1; ChooseRow → `UserChoiceRequest` alla porta H1; NeedsInput, OutOfScope, Unclear → `SollecitiResult` (output) |
| H1 Scelta della riga | H choice | porta `solleciti-h1-row-choice` (`UserChoicePort`) + lettore `RowChoiceReader` (`solleciti-h1-reader`) | Selected → `Candidate` a D1; Invalid → ChoiceNotValid |
| D1 Ricerca del cliente | D | `CustomerLookupExecutor` | Found → `CustomerFound` a D2; NotFound → CustomerNotFound (codice come scritto) |
| D2 Prerequisiti | D | `PrerequisitesExecutor` | Ok → `ReasonRequest` a R1 (scrive codice della fonte, canale, impronta); ActivePlan → NotRemindable (B3) |
| R1 Proposta di sollecito | R | `ProposalReasoningExecutor` (`SollecitiProposalExecutors.cs`) sul `IReasoningNodeRunner` della piattaforma, `node_id solleciti-reasoner` | Verified → `ProposalMessage(partial false)` a D3; Unverified → `ProposalMessage(partial true)`; LimitReached → fascicolo `proposal = uscita, partial` + `FallbackRequest` a D4; NoOutput → `proposal = null` + D4 |
| D3 Validazione della proposta | D | `ProposalValidationExecutor` + `ProposalRules` + `SollecitiFactSource` (`ProposalContract.cs`) | Valid → `ApprovalRequest(v{n+1})` alla porta H2; Invalid con giri < 1 → `ReasonRequest(findings)` a R1; Invalid a giri esauriti → `proposal = null` + D4; NotFound → CustomerNotFound |
| D4 Ripiego possibile? | D | `FallbackExecutor` | Possible → `UserChoiceRequest` (retry/proceed/cancel secondo le condizioni) alla porta H3; NotPossible → NoProposal |
| H3 Come andare avanti | H choice | porta `solleciti-h3-fallback-choice` + lettore `FallbackChoiceReader` | Retry → `ReasonRequest(narrow)` a R1 (azzera giri di validazione, proposta, partial); Proceed → `ProposalMessage(partial true)` a D3; Cancel → Cancelled; Invalid → ChoiceNotValid |
| H2 Conferma della proposta | H approval | porta `solleciti-h2-approval` (`ApprovalRequest`/`ApprovalAnswer`, `IProposalBoundRequest`) + lettore `ApprovalReader` | ordine di `decision_order`: versione superata → Reopen stale-version; Approve → `EffectRequest` a E1 o NoAction; Reject → Cancelled; correzioni esaurite → Reopen corrections-exhausted; ChangeChannel → `ProposalMessage` a D3 (o Reopen nothing-to-change); Text → `CorrectionRequest` a I2; altro → Reopen not-understood |
| I2 Interpretazione della correzione | I | `CorrectionInterpreter` + `CorrectionExecutor` | ChangeChannel (canale nuovo su un sollecito, conta una correzione) → D3; Cancel → Cancelled; Reopen (nothing-to-change, channel-not-available, text-does-not-confirm, not-understood) → H2 |
| E1 Registrazione del sollecito | E | `RegistrationExecutor` | `ConfirmationGate.IdempotencyKey(run, versione)`, `TryBeginEffectAsync` (false → AlreadyAttempted), `reminder_store.register` con l'impronta (TimeoutException → Unknown), `CompleteEffectAsync` con `CancellationToken.None`; Saved/Conflict/Rejected/Unknown → stati finali |

Grafo: `SollecitiWorkflow.Build` (`SollecitiWorkflow.cs`), id `gestione-solleciti`, versione 2, una porta per H con id diverso dal lettore della risposta, output da tutti gli esecutori che chiudono il run.

### 2.2 Blocco della scheda → dove finisce

| Blocco | Dove |
|---|---|
| `meta` (id, versione, `platform_defaults`) | `GestioneSollecitiModule.WorkflowId/WorkflowVersion`; limiti del motore da `Workflows:gestione-solleciti` (`SollecitiWorkflowOptions.ToRunLimits`, `AddNetaWorkflows`) |
| `descriptor` | `GestioneSollecitiModule.DescriptorValue` |
| `nodes`, `edges` | esecutori e `SollecitiWorkflow` (tabella 2.1) |
| `finals` (stato, codice, outcome) | `SollecitiResult.Of` + `SollecitiResultMapper.FromResult` (`errorMessage` «The process ended without registering a reminder.») |
| `schemas` | record di `SollecitiMessages.cs` (`TurnMessage`, `IntakeDecision`, `Candidate`, `CustomerFound`, `ReasonRequest`, `SollecitoProposal`, `ProposalMessage`, `ApprovalRequest`, `ApprovalAnswer`, `CorrectionRequest`, `EffectRequest`, `SollecitiResult`) |
| `node-details` I1/I2 (prompt, verificatore, retry, decisione) | `IntakeInterpreter.BuildPrompt/Verify/Decide`, `CorrectionInterpreter.BuildPrompt/Verify` |
| `node-details` R1 (goal, limiti, variante narrow, contratto) | `ProposalReasoningExecutor.Goal/Narrow/Classify`, `ProposalContract.Description/Parse` |
| `tools` di lettura | `CreditReadTools` della piattaforma, consegnati al nodo R |
| `credit_register_reminder` | `GestioneSollecitiMcpTools` (distruttivo, idempotente, open world) → `ReminderConfirmation` → `SollecitiCapability.ConfirmAsync` |
| `operations` (`get_state`, `register`, `fact_source.get_figures`) | `IReminderStore` della piattaforma; `SollecitiFactSource` nella capability |
| `casefile` | `SollecitiCaseFile`, salvato con `QueueStateUpdateAsync` (scope `gestione-solleciti`, chiave `casefile`) |
| `texts` | `SollecitiTexts` (domande, proposta, avvisi, etichette, finali, `engine`, `needs_input`) |
| `rules` B1, B4 (constraint) | `ProposalRules.Check` in D3; B3 in D2; B9 nel verificatore di I1; B10 nel verificatore di I2; B11 in H2 (testo → I2, mai conferma); B2/B5 in E1 |
| `instructions/` | copiati identici (hash verificato) in `Capabilities/GestioneSolleciti/Instructions/` |
| §2 «cosa fa la capability oltre al grafo» | annullamento dei run in attesa (max 5) in `SollecitiCapability.CancelPendingAsync`; resoconto dei passi in `WithStepsAsync` (allegato `pandasResult`, non sulla conferma) |
| `test-hooks` | già nella piattaforma (`IDemoSourceControl`, `FakeReminderStore`); nessun codice della capability per l'oracolo |

### 2.3 File scritti

| File | Righe |
|---|---|
| `Agents/NetaCreditAgent.Gen/Capabilities/GestioneSolleciti/GestioneSollecitiModule.cs` (modulo, conferma, tool MCP) | 162 |
| `.../SollecitiMessages.cs` (contratti, fascicolo, finali) | 303 |
| `.../SollecitiTexts.cs` | 212 |
| `.../IntakeInterpreter.cs` (I1) | 291 |
| `.../CorrectionInterpreter.cs` (I2) | 133 |
| `.../ProposalContract.cs` (contratto di R1, fonte delle cifre, regole di D3) | 249 |
| `.../SollecitiNodeServices.cs` (opzioni, nomi dei passi, servizi dei nodi) | 159 |
| `.../SollecitiIntakeExecutors.cs` (I1, H1, D1, D2, D4, H3) | 311 |
| `.../SollecitiProposalExecutors.cs` (R1, D3, H2, I2, E1) | 440 |
| `.../SollecitiWorkflow.cs` | 79 |
| `.../SollecitiCapability.cs` (capability e mappatura dei risultati) | 453 |
| `.../Instructions/*.instructions.md` (4 file, copie identiche) | 118 |
| `API.TEST/NetaCreditAgent.Gen.TEST/NetaCreditAgent.Gen.TEST.csproj` | 44 |
| `.../Capabilities/GestioneSolleciti/SollecitiHarness.cs` (motore reale con store in memoria, modelli e nodo R finti) | 276 |
| `.../SollecitiWorkflowTests.cs` (ogni esito di ogni nodo sul motore) | 589 |
| `.../SollecitiNodeTests.cs` (verificatori, decisione, prompt, contratto, regole, goal) | 357 |
| `.../SollecitiSurfaceTests.cs` (testi, mappatura, modulo, tool di conferma) | 290 |

## 3. Buchi della scheda e della piattaforma

### 3.1 Buchi della scheda (scelta prudente fatta)

| # | Voce della scheda | Buco | Scelta |
|---|---|---|---|
| 1 | I2 `input: CorrectionRequest { text ≤ 500 }`, `ApprovalAnswer.text max 500` | Non dice se un testo più lungo si rifiuta o si taglia | Tagliato a 500 caratteri prima di I2 |
| 2 | I2 (`node-details`) | Manca il `retry_message` (c'è solo per I1) | Riusato il testo di I1 con i soli codici |
| 3 | I2 `context_given` | Manca la forma del prompt (titoli, valore senza canale) | «## Canale della proposta mostrata» + canale o «nessuno», poi il messaggio tra `<operator_message>` con `<` sostituito |
| 4 | I1 verificatore `bad-columns-shape` vs «una proprietà mancante vale null» | Non dice se `tableColumns: null` esplicito è un errore | Accettato come oggetto vuoto |
| 5 | `labels.fact.open_promise` vs B4 «promesse aperte si ricalcolano» | `open_promise` ha un'etichetta ma non è tra i tipi da ricalcolare | Ricalcolato come `open_promises` |
| 6 | `fact_source.matching` «numero (cultura invariante)» | Non dice se il separatore delle migliaia è ammesso | `NumberStyles.Number` (`3,500` vale 3500; `4.400` vale 4,4 e non combacia) |
| 7 | `SollecitoProposal.facts.items` | `additionalProperties false` è dichiarato solo per l'oggetto esterno | Proprietà in più in un fatto rifiutate |
| 8 | `SollecitoProposal.customerCode equals casefile.customerCode` | Non dice se il confronto distingue le maiuscole | Senza distinguere (come per il codice nel messaggio) |
| 9 | `texts.engine.stale_click` «un testo usato come azione» | Ambiguo | Su H2 il testo `approve` in `netacredit_get_answer` è stale `not-pending`; su H1/H3 gli id dei pulsanti dell'approvazione (`approve`, `reject`, `channel-*`) sono stale `not-pending`, il run non cambia |
| 10 | `texts.engine.stale` `error_code: codice del motore` | Per un `runId` sconosciuto alla conferma il motore non dà codice (`NotFound`) | `not-found`, stato `failed`, testo stale |
| 11 | `texts.engine` | Manca `errorMessage` per stale, failed ed expired (c'è solo per gli stati finali) | Testi tecnici brevi in inglese, senza dati |
| 12 | `test-hooks.portal_contract` | Non dice se l'allegato dei passi va anche su `failed`/`expired` | Solo su `pending`, `completed`, `cancelled` di `netacredit_get_answer` |
| 13 | §2 «resoconto dei passi» | Mancano titoli e risultati dei passi e il testo del passo «Attesa dell'operatore» | Titolo = titolo del nodo; risultati brevi in italiano senza testo dell'operatore né dati del cliente |
| 14 | `consumption` | Mancano i nomi dei passi dei consumi | `SollecitiIntake`, `SollecitiCorrection`, `SollecitiReasoning`, `SollecitiReasoningVerifier` |
| 15 | H2 `shows` | Non dice cosa va in `pending.question`, `message` e `pendingQuestion` | Tutti e tre con il testo della proposta; per H1/H3 il testo della domanda |
| 16 | `edges` H2 ChangeChannel → D3 | Una proposta con il canale cambiato che D3 rifiuta (fonte cambiata) torna a R1 consumando un giro di validazione | Seguito il grafo così com'è |
| 17 | S22, S22b | Non eseguibili dall'oracolo | AlreadyAttempted provato da un test unitario (effetto avviato prima nello store); la ripresa dal checkpoint è esercitata da ogni turno dei test, che ricostruisce il workflow in uno scope nuovo |

### 3.2 Buchi della piattaforma

| # | Dove | Buco | Scelta |
|---|---|---|---|
| P1 | `DependencyInjection.cs` | `CreditReadTools` (strumenti di lettura del §2, della piattaforma) non è registrato nei servizi | Registrato dalla capability con `TryAddSingleton` |
| P2 | `IAgentCatalog` | Non espone `MaxHistoryMessagesFromContext` della voce del catalogo (`history_limit`) | Letto da `IOptionsMonitor<AgentCatalogOptions>` |
| P3 | `AddNetaWorkflows` | I limiti del motore sono globali: con più capability vince la prima registrata (noto, §2) | Registrati comunque con i limiti della scheda |
| P4 | Contratto oracolo ↔ nodo R | Non è documentato come l'oracolo rappresenta `LimitReached` (`NodeOutcome` non ha quel valore) né come lega l'id della scheda `R1` al `NodeId` | `LimitReached` = uscita valida con `Stop != None`; ha funzionato al primo passaggio |
| P5 | `NetaCreditToolNames.QuestionDescription` / validatore | La domanda è limitata a 1000 caratteri, la scheda ammette `TurnMessage.text` fino a 4000 | Taglio a 4000 nella capability (mai raggiunto) |
| P6 | Superficie MCP | Nessun aiuto della piattaforma per un tool di scrittura dentro il turno delegato (sotto-turno, lease) | La conferma passa dal proprietario di `IConversationOwnerProvider` (come in `CreditAgentRefactor`), fuori dal turno delegato: il clic non entra nella cronologia |
| P7 | `Domain/Reminders/CollectionState` | Il record ha l'impronta come proprietà calcolata: non adatto come messaggio del workflow serializzato nei checkpoint | Messaggio proprio `CustomerFound` |
| P8 | `WorkflowRunOwner` | Tenant e utente come stringhe; `IReminderStore` vuole `Guid` | `Guid.Parse` del proprietario del run nei nodi |

## 4. File letti (prova della generazione alla cieca)

Nessuna lettura di `Agents/NetaCreditAgent/`, `API.TEST/NetaCreditAgent.TEST/`, `API/NetaCreditAgent/`, `API/Services/PartialChatService.*NetaCredit*`, `API.TEST/NETAASSISTANT.API.TEST/NetaCreditAgent/`, `Docs/Projects/NetaCreditAgent.md`, `Processi/Conversazioni/`, altre `Processi/Generazioni/` (compreso il rapporto citato dal §18 della scheda), cartelle `bin`/`obj` non create da me, sorgenti dell'oracolo. Nessun comando `git`. I checkpoint di sessione precedenti non sono stati aperti.

- Harness: `.github/agents/my-nai-development.agent.md`, `.github/skills/my-nai-sviluppo/SKILL.md`; `Processi/Scheda-Capability.md` (righe 1-190); scheda `GestioneSolleciti.scheda.md` e i 4 file di `instructions/`; `Processi/Strumenti/scheda_lint.py` e `coverage_by_folder.py` solo eseguiti.
- Piattaforma `Agents/NetaCreditAgent.Gen` (elenco dei file, senza `bin`/`obj`): `Capabilities/CapabilityContracts.cs`, `Services/NetaCreditTurnHandler.cs`, `NetaCreditResults.cs`, `NetaCreditDispatcher.cs`, `HistoryTableReader.cs`, `AgentCatalog.cs`, `Steps/StepLog.cs`, `StepsTrail.cs`, `UsageLedger.cs`, `Testing/IDemoSourceControl.cs`, `Domain/Reminders/IReminderStore.cs`, `FakeReminderStore.cs`, `Domain/Credit/CreditReadTools.cs`, `CreditDemoData.cs`, `Reasoning/Node/ReasoningNode.cs`, `ReasoningNodeRunner.cs`, `Configuration/ReasoningOptions.cs`, `AgentCatalogOptions.cs`, `NetaCreditAgentNames.cs`, `agents.json`, `Contracts/NetaCreditContracts.cs`, `TriggerRequirement.cs`, `Conversations/DelegatedNetaCreditRunner.cs`, `NetaCreditConversationsExtensions.cs`, `Mcp/DelegatedNetaCreditMcpTools.cs`, `NetaCreditToolNames.cs`, `Agents/NetaCreditScopeClassifierAgent.cs`, `Infrastructure/DevelopmentCallerContext.cs`, `appsettings.json`, `Program.cs`, `DependencyInjection.cs`, `README.md`, `NetaCreditAgent.csproj`, `Directory.Build.props`, `Directory.Packages.props`; ricerche di firme in `Reasoning/ReasoningBudget.cs`, `ReasoningLoop.cs`, `ReasoningTrace.cs`, `Plan/ReasoningPlan.cs`.
- `AI.Framework`: `Agents.Workflows` (`HitlWorkflowRunner.cs`, `HitlRunResult.cs`, `HitlRunScope.cs`, `HitlServiceCollectionExtensions.cs`, `ConfirmationGate.cs`, `EffectRecord.cs`, `UserChoiceMessages.cs`, `WorkflowRunLimits.cs`, `WorkflowRegistry.cs`, `WorkflowRun.cs`, `IWorkflowRunStore.cs`, firme di `InMemoryRunStores.cs`); `Agents.Core` (`UserChoiceResolver.cs` righe 19-300, `UserChoiceResolution.cs`, ricerche in `UserChoiceInterpreter.cs` e `AgentsCoreServiceCollectionExtensions.cs`, `Clients/AgentChatClientFactory.cs`, `Instructions/IInstructionStore.cs`, `EmbeddedInstructionStore.cs`, `LlmUsage.cs`, firme di `LlmJsonParser.cs`); `Mcp.Contracts` (`Workflows/NetaPendingRequest.cs`, `NetaPendingResponse.cs`, `Results/*.cs`, `Content/ToolAttachment.cs`, `NetaToolAttachments.cs`, costanti di `NetaToolContentTypes.cs`); `Mcp.Hosting` (interfaccia `ICallerContext`, ricerca); `Conversations` (`Mcp/DelegatedToolRunner.cs` righe 1-200, ricerche di `IConversationOwnerProvider` e `ConversationOwner`).
- Documenti: `Docs/Projects/AI-Framework-Agents-Workflows.md`.
- Esempio d'uso del motore, `Agents/CreditAgentRefactor`: `Workflows/RateizzazioneWorkflow.cs`, `Executors/RateizzazioneApprovalExecutor.cs`, `RateizzazionePlanExecutor.cs`, `RateizzazioneEffectScope.cs`, `Services/InstallmentPlanConfirmation.cs`, `Agents/CreditRateizzazioneAgent.cs`, ricerche in `Workflows/RateizzazioneState.cs` e `RateizzazioneMessages.cs`.
- Test: `API.TEST/TestReasonAgent.TEST/*.csproj` (modello del csproj), `API.TEST/AI.Framework.Conversations.TestSupport/*.csproj` e ricerche in `Fakes.cs`, elenco delle cartelle di `API.TEST`, `Directory.Build.props` della radice.
- Analisi: `API.TEST/NetaCreditAgent.ACCEPTANCE/scenarios/gestione-solleciti.scenarios.json` (chiavi e scenario S01) e l'output dell'oracolo.

## 5. Cosa servirebbe per il verde

Niente: oracolo 40/40 al primo passaggio, test unitari 152/152, copertura 97,4%. Per un uso reale restano la domanda aperta Q4 della scheda (API del prodotto per gli strumenti e le operazioni della fonte) e i buchi P1-P8 della piattaforma, in particolare P3 (limiti del motore per workflow) e P6 (conferma dentro il turno delegato).
