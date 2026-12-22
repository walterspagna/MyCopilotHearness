# Rapporto di generazione – Soggetti a rischio (CreditSoggettiAgent)

Data: 21/12/2026 · Scheda: `Processi/Schede/Soggetti/Soggetti.scheda.md` 0.1, L5, firmata il 21/12/2026 (Walter Spagna), hash `68549dc0cb168952` · Server: `Agents/NetaCreditAgent` · Test: `API.TEST/NetaCreditAgent.TEST` · Oracolo: `API.TEST/NetaCreditAgent.ACCEPTANCE` con `-p:OracleTarget=Hand`.

## 1. Esito

| Voce | Esito |
|---|---|
| **Modalità** | **`con-codice`**, scelta dall'utente (Walter Spagna) prima dell'avvio e passata come parametro; non richiesta di nuovo |
| Controllo della scheda (S0) | `scheda_lint.py`: livello raggiunto **L5** (L6 bloccato dalle domande aperte Q3, come previsto) |
| Partenza dell'oracolo (S0b) | **59 scenari su 59 falliti prima del codice** (`The mocks of the server are not those of the signed card. Missing: [subject_payment_promises.find, subject_reminders.find, subject_repayment_plans.find]`); passava solo il controllo «la scheda è firmata» (60 test, 1 verde) |
| Build (server, test, oracolo) | **0 errori, 0 avvisi** (`TreatWarningsAsErrors`, `-p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_<cosa>\`) |
| Test unitari | **1245 verdi su 1245** (982 esistenti + **263 nuovi** in `TEST/Capabilities/Soggetti/`); i 982 esistenti verdi dopo due ritocchi ai test (§5.3) |
| Copertura `Capabilities/Soggetti` | **99,1 %** (971/980 righe; soglia 80 %); il file più basso 95,9 % (`Flow/Executors.cs`) |
| **Oracolo** | **Soggetti 59/59 verdi** (60/60 con il controllo di firma). Regressione: tutti gli scenari (Soggetti + Riscontri + Gestione solleciti) **126/126 verdi** |
| Giri di correzione guidati dall'oracolo | **0** (verde al primo giro: 1 di 3) |
| Guida alla prova manuale (S8b) | `Docs/NetaCreditAgent-ProvaManuale/Soggetti.md`, rigenerata con lo strumento (`--export-manual-guide`), mai a mano: 61 righe, **56 «a mano»**, **3 «non a mano»** (S31, S32, S32b: il test fa rispondere il modello con un testo non leggibile o impone un errore della fonte), **2 «solo modello vero o test automatici»** (S37 tempo massimo, S38 lettura dei codici da una tabella lunga) |

Nessun commit, push, migration, `database update` né pacchetto nuovo. Cartelle `C:\Temp\nai_gen_*` cancellate alla fine.

## 2. Piano e file scritti

### 2.1 Nodo della scheda → file e tipo C#

| Nodo | Tipo | File e tipo |
|---|---|---|
| I1 Lettura di intento, categoria e codici | I | `Reading/ReadingStep.cs` (`ReadingStep`: una chiamata, profilo `netacredit-soggetti-intake`, continuazione con `ContinuedReading`), `Reading/SubjectReadingParser.cs` (contratto `SubjectReadingOutput`), `Flow/Executors.cs` (`ReadingExecutor`, passo `intake`) |
| D1 Controllo e scelta del ramo | D | `Checking/SubjectGate.cs` (regole B1–B7, B18), `Checking/SubjectWords.cs` (parole dell'intento, categoria, conteggi, rimandi), `Checking/ConversationSubjects.cs` (ultima tabella, colonna del codice, elenco e frase dell'ultima risposta), `Flow/Executors.cs` (`GateExecutor`, passo `gate`) |
| D2 Domanda all'operatore | D | `Flow/Executors.cs` (`AskExecutor`, passo `ask`), testi in `Texts/SoggettiTexts.cs` |
| D3 Ricerca dei solleciti | D | `Source/SubjectSources.cs` + `Flow/Executors.cs` (`RemindersLookupExecutor`, passo `reminders-lookup`) |
| D4 Risposta sui solleciti | D | `Texts/ReminderAnswerFormatter.cs` + `RemindersAnswerExecutor` (passo `reminders-answer`) |
| D5 Ricerca di promesse e piani | D | `Source/SubjectSources.cs` + `PlansLookupExecutor` (passo `plans-lookup`) |
| D6 Unione e controllo | D | `Checking/CountsMerger.cs` + `PlansMergeExecutor` (**nessun passo**, come dalla scheda) |
| D7 Risposta su promesse e piani | D | `Texts/SubjectCountsAnswerFormatter.cs` + `PlansAnswerExecutor` (passo `plans-answer`) |

Esiti → archi (`Flow/SoggettiWorkflow.cs`): I1→D1 (`Read`; `Unreadable` = `Failed` come output dell'executor); D1→D3/D5/D2 con condizione sul ramo del `GateDecision`; D3→D4 (`Found`; `Unavailable` e `Error` sono finali dell'executor); D5→D6→D7; D4, D7, D2 e gli errori producono i finali. Nessun H, nessun E, nessun ciclo, nessun run salvato: il grafo gira in-process come per Riscontri.

### 2.2 Blocco della scheda → dove finisce

| Blocco | Dove |
|---|---|
| `meta`, `descriptor` | `SoggettiIds.cs`, `SoggettiResults.cs` (`SoggettiDescriptor`: rotta, etichetta «Soggetti a rischio», alias, `subjects`, testi del dispatcher, `InputRequestPrefixes`, `FollowUpAnswerPrefixes`, `HistoryTextOutcomes` = RemindersListed, RemindersNone, PlansTable, PlansNoneFound) |
| `schemas`, `finals` | `Contracts/Messages.cs`, `Contracts/Finals.cs` (stato, codice di errore e messaggio tecnico di ognuno dei 12 finali, `workflow-timeout`) |
| `node-details`, `rules` | `SubjectGate`, `ReadingStep` (B17, B18), formatter (B9–B12, B19), `CountsMerger` (B9); B16 nel file di istruzioni copiato com'è |
| `tools` / `mock/` | `Source/SubjectSources.cs` solo via `IDomainToolClient`; finti **esportati** con `--export-mocks` in `Capabilities/Soggetti/Mocks/` (3 file, confrontati dall'oracolo con quelli della scheda firmata) |
| `texts`, `steps` | chiavi `soggetti.*`, `step.netacredit.soggetti.*` e `capability.CreditSoggettiAgent.*` in `Localization/01_NETACREDIT_MCP.{it-IT,en-US}.json` (stesse chiavi), `SoggettiModule.AddSteps` (7 executor, D6 escluso) |
| `limits` | `Flow/SoggettiOptions.cs` (`Workflows:soggetti`: 30 s, 10 codici, 50, 200, 200; validati all'avvio) |
| `test-hooks`, `scenarios` | nulla da scrivere: li esegue l'oracolo; **un solo file di aggancio nell'oracolo** (§5.3) |

### 2.3 File scritti (righe)

Server, `Agents/NetaCreditAgent/Capabilities/Soggetti/` (1.659 righe di C# + 3 finti + istruzioni):
`SoggettiIds.cs` 33 · `SoggettiModule.cs` 49 · `SoggettiResults.cs` 89 · `SoggettiCapability.cs` 142 · `Contracts/Finals.cs` 83 · `Contracts/Messages.cs` 156 · `Checking/SubjectWords.cs` 113 · `Checking/ConversationSubjects.cs` 140 · `Checking/SubjectGate.cs` 113 · `Checking/CountsMerger.cs` 102 · `Reading/SubjectReadingParser.cs` 82 · `Reading/ReadingStep.cs` 187 · `Source/SubjectSources.cs` 120 · `Texts/SoggettiTexts.cs` 108 · `Texts/ReminderAnswerFormatter.cs` 140 · `Texts/SubjectCountsAnswerFormatter.cs` 128 · `Flow/SoggettiOptions.cs` 30 · `Flow/Executors.cs` 321 · `Flow/SoggettiWorkflow.cs` 88 · `Instructions/netacredit-soggetti-intake.instructions.md` 66 (hash identico a quello della scheda) · `Mocks/*.mock.json` 92 + 101 + 88 (esportati).

Test, `API.TEST/NetaCreditAgent.TEST/Capabilities/Soggetti/` (2.051 righe, 263 test): `SoggettiHarness.cs` 141 · `SubjectGateTests.cs` 347 · `SubjectReadingAndSourcesTests.cs` 165 · `SoggettiAnswerFormattersTests.cs` 319 · `SoggettiReadingStepTests.cs` 387 · `SoggettiWorkflowTests.cs` 436 · `SoggettiContractsTests.cs` 256. I doppi di modelli, strumenti e istruzioni (`ScriptedModels`, `ProbeTools`, `SwitchInstructions`, `ProbeLoggerFactory`, `FakeCatalog`) sono quelli generici già presenti nei test di Riscontri: non sanno nulla della capability.

Guida: `Docs/NetaCreditAgent-ProvaManuale/Soggetti.md` (scritta dallo strumento).

## 3. Buchi della scheda e della piattaforma

Per ogni buco: voce della scheda, tipo (P = piattaforma o convenzione, B = business), scelta fatta. **Nessuna domanda all'utente** (invocato come sotto-agente): i buchi di business sono tutti risolti dagli **scenari firmati** (attese eseguibili che decidono il comportamento) oppure sono soglie e vocabolari derivati dalla scheda stessa; li elenco tutti perché vanno confermati o corretti nella scheda (§5.2).

| # | Voce | Tipo | Cosa tace o si contraddice | Scelta |
|---|---|---|---|---|
| G1 | `node-details.I1.decision` (continuazione, «incompleta se manca l'intento oppure non ha codici») contro **S44, S45, S40, S30** | B | Con la regola letta alla lettera, «e per questi?» (lettura vuota), «Quali di questi hanno promesse?» (senza codici) e «Have these subjects been reminded?» dopo una risposta richiederebbero la rilettura della richiesta precedente: una chiamata di modello in più che gli scenari **non preparano** (S44, S45, S40, S30 hanno una sola risposta del modello nel secondo turno e l'oracolo fallisce se resta una risposta non usata o ne manca una). Eppure S41, S43, S46, S47, S48 (dopo una risposta) e S33–S36 (dopo una domanda) la rileggono | La rilettura scatta solo se la lettura è incompleta **e** la richiesta **non rimanda ai soggetti della conversazione** (parole «questi, quelli, quali, those, the above, sopra, precedent…» di D1) **e** o segue una delle tre domande (C1, qualunque lunghezza) o, dopo una risposta (C4), è **breve** (§G2). Per un rimando ai soggetti il codice legge i codici dall'ultima risposta o tabella (B6) e prende le parole dell'intento dalle richieste precedenti dell'operatore **senza modello** (`SubjectReading.ContextRequests`, ultime 2, più recente prima). Da correggere nella scheda: dire in I1 che un rimando ai soggetti non si unisce con il modello |
| G2 | B18 / C4 «una richiesta **breve**» | B | Nessuna soglia di «breve». Gli scenari la fissano: S48 «E solo le promesse?» (4 parole) si unisce, S30 «Have these subjects been reminded?» (5 parole) no | **≤ 4 parole, i codici letti non contati** (`SubjectWords.MaxShortWords`). Vale per il seguito di una risposta; dopo una domanda non c'è limite |
| G3 | B6 «è breve e nomina solo cosa cercare (nessuna parola con maiuscola dopo la prima, nessun numero)» | B | Il criterio è dato ma non dice «breve» | Stessa soglia di G2: ≤ 4 parole, nomina solleciti o piani, nessuna cifra, nessuna parola con la maiuscola dopo la prima. Senza, S30 («Have these subjects been reminded?» dopo una risposta con un elenco) leggerebbe i codici dall'elenco invece di chiederli (l'attesa è `AskCodes`) |
| G4 | `node-details.D1` / B6 «la colonna del codice» | B | Il vocabolario delle intestazioni non c'è in D1; sta solo nelle istruzioni del modello («codice_soggetto, cod_soggetto, codice, codice_cliente, soggetto») | Stesso elenco, più `subject_code` (l'intestazione inglese delle tabelle della capability); intestazione normalizzata (minuscole, separatori → `_`) |
| G5 | `node-details.D4` «descrizione vuota o di soli spazi» | B | Una descrizione **null** per un soggetto con sollecito non è detta (lo schema dice `string|null`, «mai vuota») | **Incomplete** (mai un elenco con un soggetto senza nominativo) |
| G6 | `node-details.D1` «seguito di una risposta (B18)» | B | Dove si prendono le parole dell'intento per un rimando ai soggetti senza rilettura (G1) | Dalle ultime 2 richieste dell'operatore prima della risposta della capability, solo se l'ultimo messaggio dell'assistente è una domanda o una risposta seguibile (S42: senza, `AskIntent`) |
| G7 | `finals[*].follow_up.prefixes` (EN) | P | In inglese i prefissi della scheda non coprono `none_found_both` («No payment promises **or** repayment plans were found…» non inizia né per «No payment promises were found» né per «No repayment plans were found»): quella risposta non sarebbe seguibile | I prefissi del descrittore sono **derivati dai testi** (inizio fino al primo segnaposto, in tutte e due le lingue): coprono ogni testo; un test lo prova. Da correggere nella scheda |
| G8 | `rules.B5` contro `node-details.D1` | B | B5 dice che con entrambe le categorie nominate vale quella letta dal modello; la decisione di D1 dice «entrambe → Both» | Segue D1 (la decisione operativa): entrambe nominate → `Both`; nessuna → modello; poi `Both`. «piani» o «plans» da soli non sono parole della categoria (la lasciano al modello) |
| G9 | `texts.failure.workflow_failed` e `finals.Failed` | P | Il messaggio tecnico di `Failed` per un errore interno di D7 (righe incoerenti) e per l'eccezione non gestita è lo stesso («The subjects workflow failed.») | Lo stesso, `workflow-failed`. Nota del passo di D4 e D7 con la nota extra `answer.failed` («composizione non riuscita»), non nella scheda |
| G10 | `steps.nodes.I1.notes` | P | La scheda ha una nota per `Unreadable` ma non distingue «il modello non risponde» (eccezione) da «risposta non leggibile» | Un'unica nota («risposta del modello non leggibile»); l'eccezione del modello è `Unreadable` come dice `decision` |
| G11 | `descriptor` / skill S4 (`ContinuationRule.AppendTo`) | P | La skill chiede di aggiungere `ContinuationRule` alle istruzioni di ogni nodo I; la scheda dice che il modello **legge la richiesta corrente da sola** e il file di istruzioni dice «the system joins it with the request it answers, you do not» (B17: «mai nel modello») | **Non aggiunta** (la regola direbbe al modello di unire). Verificato da un test. Da decidere nella skill se per le capability con unione nel codice la regola va esclusa |
| G12 | §10 `MaxSubjects` «con la fonte reale al massimo 10, altrimenti l'host non parte» | P | Senza adattatori per le API vere (Q3) non c'è nulla da controllare all'avvio | Non realizzato; il limite 1–50 è validato. Da aggiungere con gli adattatori |
| G13 | Skill S4 / scheda §2: «`ConversationTail.From(history).Render()` nel messaggio del nodo I» | P | La scheda dà i messaggi del nodo I (ultimi 20 messaggi più la richiesta corrente) e non il blocco dell'ultimo scambio | Come Riscontri e come la scheda: la cronologia intera come messaggi; nessun blocco `Render()` (sarebbe un doppione) |
| G14 | Oracolo | P | Il file `SoggettiAcceptanceTests.cs` che lega il file degli scenari al runner non c'era: senza, l'oracolo non esegue nulla di Soggetti | Creato come copia di `RiscontriAcceptanceTests` con i nomi cambiati (§5.3) |
| G15 | `finals`, B7 | B | Se «quanti» vale anche per i seguiti | L'avviso dei conteggi si decide sulle parole della **richiesta corrente** (mai sulle precedenti) |

Colmati per analogia (P): modulo senza motore dei run, `INetaCreditCapability.AnswerAsync` come rifiuto (`HitlErrorCodes.NotPending`), `ReadingStep`/`HistoryOf`/`Cut`/timeout a livello di capability, registro dei consumi `UsageLedger`, localizzazione `NetaCreditTexts`, passi con `LocalizedExecutor`, grafo costruito con `.Observe()`, `IOptions` con `ValidateOnStart` (tutti da Riscontri; vedi §4 e §5.1).

## 4. File letti

Modalità `con-codice`; nessun file dei `VIETATI` aperto (nulla in `Agents/CreditAgentRefactor` è stato letto). Due ricerche con `grep` sull'intero repository per trovare dove Riscontri è agganciato (`CreditRiscontriAgent`, `netacredit-riscontri-intake`) hanno restituito **nomi di file** di `CreditAgentRefactor` e brevi righe di documenti non vietati (`Docs/Projects/CreditAgentRefactor.md`, `Docs/Configurazione.md`) che parlavano di Riscontri e non di Soggetti: segnalato per trasparenza, non usato. Nessun `git log`, `git show` né `git diff` di versioni a mano.

- Skill `my-nai-sviluppo/SKILL.md` (per intero), formalismo `Processi/Scheda-Capability.md` (per intero), scheda `Soggetti.scheda.md` (per intero), `instructions/netacredit-soggetti-intake.instructions.md`; i tre `mock/*.mock.yaml` solo come file esportati (`Mocks/*.mock.json`).
- Piattaforma: `Capabilities/CapabilityContracts.cs`, `Services/` (`ContinuedReading`, `ConversationTail`, `NetaCreditDispatcher`, `NetaCreditResults`, `NetaCreditTexts`, `NetaCreditTurnHandler`, `HistoryTableReader`), `Steps/NetaCreditWorkflowSteps.cs`, `Contracts/NetaCreditContracts.cs`, `Conversations/DelegatedNetaCreditRunner.cs`, `DomainTools/DomainToolContracts.cs`, `Agents/NetaCreditScopeClassifierAgent.cs`, `Executors/ScopeVerifier.cs` e `ExplicitCapabilityVerifier.cs`, `Configuration/agents.json`, `appsettings.json`, `appsettings.development.json`, `DependencyInjection.cs`, `NetaCreditAgent.csproj`, `Directory.Build.props`, `Instructions/netacredit-scope.instructions.md`, file di localizzazione, `evaluation/netacredit-scope.golden.jsonl` (solo il formato), `README.md`; `AI.Framework`: `Tracing/WorkflowStepTrace.cs`, `WorkflowStepCatalog.cs`, `LlmJsonParser.cs`, `NetaWorkflowStep.cs`, `ICallerContext`.
- Altra capability (analogia, permessa in `con-codice`): **Riscontri** `RiscontriModule`, `RiscontriCapability`, `RiscontriResults`, `RiscontriIds`, `Flow/*`, `Reading/*`, `Source/ReconciliationSource`, `Contracts/*`, `Texts/RiscontriTexts` (prime righe), `Mocks`; e il loro test (`RiscontriHarness`, `RiscontriSupport`, `ReadingStepTests`, `RiscontriWorkflowTests`, `RiscontriCapabilityTests`, un pezzo). `GestioneSolleciti`: solo `GestioneSollecitiModule`.
- Test della piattaforma: `CapabilityModulesTests`, `NetaCreditLocalizationFilesTests`, `NetaCreditWorkflowStepsTests`, `MockToolEngineReadByListTests`, `StepNames`, `ScopeGoldenTests` (formato).
- Oracolo: `NetaCreditAgent.ACCEPTANCE.csproj`, `RiscontriAcceptanceTests`, `GestioneSollecitiAcceptanceTests`, `OracleHost`, `PlatformDoubles`, `ScenarioRunner` (per capire come si contano le risposte del modello), `scenarios/soggetti.scenarios.json` (struttura).
- Documenti: `.github/copilot-instructions.md`, `Docs/Projects/NetaCreditAgent.md`; `git status` e `git diff --stat` (solo lettura).

## 5. Solo `con-codice`

### 5.1 Colmati per analogia (buchi di piattaforma, senza chiedere)

| Cosa | Capability e file di riferimento | Dove nel codice |
|---|---|---|
| Modulo senza run, senza tool, `AddSteps` con `LocalizedExecutor` | Riscontri `RiscontriModule.cs` | `SoggettiModule.cs` |
| `StartAsync` in-process, timeout come limite della richiesta, `AnswerAsync` come rifiuto, `HistoryOf`/`Cut` | Riscontri `RiscontriCapability.cs`, `RiscontriResults.cs` | `SoggettiCapability.cs`, `SoggettiResults.cs` |
| Esecuzione del grafo con `InProcessExecution.RunStreamingAsync` | Riscontri `Flow/RiscontriWorkflow.cs` | `Flow/SoggettiWorkflow.cs` |
| Lettura una tantum con consumo registrato, `ContinuedReading`, note del passo con `NetaCreditWorkflowSteps.Note` | Riscontri `Reading/ReadingStep.cs`, `Flow/Executors.cs` | `Reading/ReadingStep.cs`, `Flow/Executors.cs` |
| Strumenti di dominio solo con `IDomainToolClient`, risposta letta con le garanzie della scheda | Riscontri `Source/ReconciliationSource.cs` | `Source/SubjectSources.cs` (esteso alle letture per elenco) |
| Testi in `NetaCreditTexts` e chiavi `capability.<rotta>.*` | Riscontri/Localization | `Texts/SoggettiTexts.cs`, file JSON |
| Finali, tabella dei finali con stato e codici | Riscontri `Contracts/Finals.cs` | `Contracts/Finals.cs` |
| Doppi di test (modelli, strumenti, istruzioni) | test di Riscontri | `SoggettiHarness.cs` |
| `HistoryText` del risultato e prefissi di seguito/domande nel descrittore | piattaforma (`CapabilityContracts.cs`, `DelegatedNetaCreditRunner.ToOutcome`) | `SoggettiResults.Final`, `SoggettiDescriptor` |

### 5.2 Risposte dell'utente (buchi di business)

**Nessuna domanda posta** (sub-agente senza strumento per le domande). I punti G1–G6, G8 e G15 sono buchi di business: li ho risolti con ciò che dicono gli scenari firmati o con la lettura più prudente e li riporto qui perché la scheda li dica esplicitamente. Proposte di correzione:

1. **I1, `decision`**: aggiungere «se la richiesta rimanda ai soggetti della conversazione (parole di D1) non si legge la richiesta precedente: i codici li legge il codice dall'ultima risposta o tabella e le parole dell'intento si prendono dalle ultime due richieste dell'operatore»; definire «breve» (oggi ≤ 4 parole senza i codici) per il seguito di una risposta (C4) e per B6.
2. **B6**: elencare le intestazioni della colonna del codice (oggi: codice_soggetto, cod_soggetto, codice, codice_cliente, soggetto, subject_code).
3. **D4**: dire se una descrizione `null` con sollecito è `Incomplete` (oggi sì).
4. **`finals.*.follow_up.prefixes` (EN)**: aggiungere «No payment promises or repayment plans were found» (G7).
5. **B5**: allineare il testo alla decisione di D1 (entrambe nominate → entrambe).

### 5.3 Ritocchi di piattaforma (da `git status`)

Punti di aggancio previsti (regola 2):
- `Agents/NetaCreditAgent/Configuration/agents.json`: voce `CreditSoggettiAgent` (`Routable`, `RouteName`, `Mode: workflow`, `AllowedTools: []`, `MaxHistoryMessagesFromContext: 20`, `MaxToolIterations: 1`, `MaxOutputTokens: 500`).
- `Agents/NetaCreditAgent/appsettings.json` e `appsettings.development.json`: profilo `AzureOpenAI:Agents:netacredit-soggetti-intake` = `mini`.
- `Agents/NetaCreditAgent/Instructions/netacredit-scope.instructions.md`: destinazione `subjects`, regola di confine di Q1 (Soggetti = solleciti, promesse e piani **già esistenti** di codici soggetto o di una tabella già nella conversazione; Analisi dati = portafoglio o periodo senza codici; Gestione solleciti = un sollecito **nuovo**), 8 esempi, il seguito di una risposta, valori ammessi nell'uscita.
- `Agents/NetaCreditAgent/Localization/01_NETACREDIT_MCP.{it-IT,en-US}.json`: 52 chiavi in più per file (`soggetti.*`, `step.netacredit.soggetti.*`, `capability.CreditSoggettiAgent.*`; stesse chiavi nei due file).
- `Workflows:soggetti`: **non aggiunto** (i default del codice sono i valori della scheda, come per Riscontri). Nessun elenco chiuso di destinazioni nel codice: `ScopeVerifier` e il classificatore leggono i descrittori, **nessun file C# della piattaforma toccato**.

Altri file toccati (necessari, da elencare):
- **`API.TEST/NetaCreditAgent.ACCEPTANCE/SoggettiAcceptanceTests.cs`** (nuovo, 45 righe): il legame tra `scenarios/soggetti.scenarios.json` e il runner, copia di `RiscontriAcceptanceTests` con `CreditSoggettiAgent`. Il file degli scenari non è stato toccato.
- `API.TEST/NetaCreditAgent.TEST/Capabilities/CapabilityModulesTests.cs`: l'elenco atteso delle capability del server ora ha anche `SoggettiIds.Route` (il test contava solo le due).
- `API.TEST/NetaCreditAgent.TEST/Mcp/NetaCreditLocalizationFilesTests.cs`: tre chiavi uguali nelle due lingue per natura (`soggetti.remindersItem`, `soggetti.remindersItemNote`, `soggetti.noCell` = «NO»/«NO») nell'elenco delle eccezioni al controllo «ogni testo è tradotto».
- `Docs/Projects/NetaCreditAgent.md` (riga della cartella, paragrafo «Terza capability», seconda deroga ai dati personali in §5), `Docs/Architettura-GapAnalysis.md` (riga del gap 20: deroga di Soggetti, Q5) e `Agents/NetaCreditAgent/README.md` (una frase): documentazione allineata (regola 8 del repository, e Q5 chiede di dichiarare la deroga in documentazione e gap 20).
- `Docs/NetaCreditAgent-ProvaManuale/Soggetti.md`: scritta dallo strumento. **Rimando mancante** in `Docs/NetaCreditAgent-ProvaManuale.md` (il documento generale, che non si tocca): ha il rimando alle guide di Gestione solleciti e di Riscontri, non a questa.

Non toccati ma da fare per usarla in locale: seeding dell'agente e della capability `CreditSoggettiAgent` sotto `NetaCredit_Agent` (repository SEEDING), voce in `Seed-LocalNetaCreditAgent.ps1` (`$capabilities`), golden del dispatcher per Q1 (serve un modello vero: i casi scriptati di `evaluation/netacredit-scope.golden.jsonl` provano il verificatore, non le istruzioni), golden della lettura (Q4, 49 casi nel Credit, soglia 90 %), adattatori per le API vere (Q3).

Dove non ho toccato: la capability **Riscontri** e **Gestione solleciti** (codice, istruzioni, mock, test e scenari invariati: i loro 66 scenari restano verdi e gli 982 test unitari preesistenti sono verdi).

## 6. Per arrivare al verde

Già verde (oracolo 59/59, 126/126 con le altre capability, unitari 1245/1245, copertura 99,1 %). Resta da fare, non per il verde: correggere la scheda (§5.2), le istruzioni di Q1 e Q4 da provare con un modello vero, il seeding e gli adattatori (Q3).
