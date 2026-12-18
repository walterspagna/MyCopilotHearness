# Rapporto di generazione – Riscontri documento (v1, 16–17/12/2026)

Scheda `C:\Lavoro\MyCopilotHearness\Processi\Schede\Riscontri\Riscontri.scheda.md` versione 0.1, L5, firma `be18c16b76c0ec64` (Walter Spagna, 17/12/2026). Server `Agents/NetaCreditAgent.Gen`. Agente: My NAI Development (bozza v0).

**Nota sul processo.** Questa generazione è stata fatta in due tempi. Una sessione precedente, interrotta, ha scritto la cartella `Capabilities/Riscontri/` (16 file); io, in questa sessione, **non ho scritto quel codice**: l'ho rivisto contro la scheda (§5), ho scritto i test unitari, ho misurato copertura e oracolo e ho scritto questo rapporto. Di conseguenza non posso attestare io la «cecità» della prima sessione (che cosa abbia letto): posso solo dire che in questa sessione non ho aperto nessun percorso vietato (§6) e che nel codice non ho trovato nomi o strutture non motivati dalla scheda. Il confronto con la versione a mano non l'ho fatto (non potevo).

## 1. Esito

| Voce | Esito |
|---|---|
| Lint della scheda (S0) | «livello raggiunto: L5» (R23 e R24 di L6 non soddisfatte, come previsto: voce del catalogo non `verified`, domanda aperta Q2) |
| Build del server (non incrementale, `-p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_build\`) | **0 errori, 0 avvisi** |
| Build del progetto di test e dell'oracolo (`-p:OracleTarget=Gen`) | 0 errori, 0 avvisi |
| Test unitari di Riscontri (`API.TEST/NetaCreditAgent.Gen.TEST/Capabilities/Riscontri`) | **277 test, 277 verdi** (l'intero progetto, con Solleciti: 384/384) |
| Copertura di `Capabilities/Riscontri` (soglia 80%) | **99,8%** (649/650 righe). Tutti i file al 100% tranne `RiscontriCapability.cs` 98,5% (64/65, una riga non identificata, vedi §5.5). `RiscontriIds.cs` ha solo costanti (nessuna riga misurabile) |
| Oracolo (`NetaCreditAgent.ACCEPTANCE`, `OracleTarget=Gen`) | **60 verdi su 60** (Solleciti + Riscontri), rieseguito in questa sessione sul server com'era, senza modifiche al codice |
| Giri di correzione guidati dall'oracolo | **0** in questa sessione (l'oracolo era già verde; nessuna modifica al codice di produzione) |
| Buchi della scheda | **14** (nessuno ha impedito il verde; §4.1) |
| Buchi della piattaforma | **4** (nessuno ha richiesto di toccarla; §4.2) |
| Difetti del codice generato | **1 trovato dal compilatore** (corretto dall'invocante), **5 minori/latenti** (§5) |

Nessun commit, push, migration o pacchetto nuovo. Non ho toccato `Agents/NetaCreditAgent`, la scheda, gli scenari esportati, la piattaforma, l'oracolo né i file di Solleciti. Cartelle `C:\Temp\nai_gen_*` cancellate a fine lavoro.

**Errori della mia prima esecuzione dei test** (tutti dei test, nessuno del codice di produzione): (a) due errori di compilazione (un `using` mancante per `IAgentCatalog`; un parametro di tipo `internal` in un metodo di test pubblico); (b) 19 test falliti perché `IAgentCatalog` è `internal` e Moq non può creare il proxy (`DynamicProxyGenAssembly2` non ha `InternalsVisibleTo`): sostituito da un finto scritto a mano. Dopo la correzione tutti i test sono passati al giro successivo.

## 2. Piano (S2) e file

### 2.1 Nodo della scheda → file e tipo C#

Percorsi relativi a `Agents/NetaCreditAgent.Gen/Capabilities/Riscontri/`.

| Nodo | Tipo C# | File |
|---|---|---|
| I1 Lettura del riferimento | `ReadingExecutor` → `ReadingStep` (un giro di modello, nessun nuovo tentativo, consumo registrato subito, anche se illeggibile) + `ReferenceReadingParser` | `Flow/Executors.cs`, `Reading/ReadingStep.cs`, `Reading/ReferenceReadingParser.cs` |
| D1 Controllo del riferimento | `CheckExecutor` → `ReferenceChecker` (B1, B2, B3, B6 per la scelta, B7) | `Flow/Executors.cs`, `Checking/ReferenceChecker.cs` |
| D2 Ricerca dei riscontri | `SearchExecutor` → `ReconciliationSource` su `IDomainToolClient` (`reconciliation_source.find`) | `Flow/Executors.cs`, `Source/ReconciliationSource.cs` |
| D3 Composizione del testo | `ComposeExecutor.Compose` (B4, B5) + `RiscontriTexts` | `Flow/Executors.cs`, `Texts/RiscontriTexts.cs` |
| Grafo | `RiscontriWorkflow.Build` (MAF in-process, `RunStreamingAsync`; id `riscontri`, versione 1; nessuna porta H, nessun checkpoint) | `Flow/RiscontriWorkflow.cs` |
| Limiti §10 | `RiscontriOptions` (`Workflows:riscontri`: `TimeoutSeconds` 30 [1–600], `SectionMaxLength` 10 [1–20], `NumberMaxLength` 12 [1–20]) | `Flow/RiscontriOptions.cs` |

Come ogni esito diventa un arco: ogni executor ha un solo tipo di messaggio in uscita verso il nodo successivo (`ReferenceReading`, `SearchRequest`, `FoundMessage`) e chiude con `YieldOutput<RiscontriResult>` ogni stato finale (`Failed`, `AskReference`, `AskDisambiguation`, `SourceUnavailable`, `DataIncomplete`, `NotReconciled`, `Reconciled`); il flusso `Search`/`Found` sono gli unici archi veri. Lo stato finale diventa `workflowState`, `errorCode`, `outcome`, `errorMessage` tramite `Finals` (§3.5 della scheda).

### 2.2 Blocco della scheda → dove finisce

| Blocco | Dove |
|---|---|
| `meta` | `RiscontriIds` (`Route`, `WorkflowId`, `WorkflowVersion = 1`) |
| `descriptor` | `RiscontriDescriptor.Value` in `RiscontriResults.cs`, usato da `RiscontriModule` |
| `finals` | `Contracts/Finals.cs` (7 stati + `workflow-timeout`) |
| `schemas` | `Contracts/Messages.cs` (`TurnMessage`, `ReferenceReading`, `ReferenceCandidate`, `DocumentReference`, `Reconciliation`, `ReconciliationLookup`, `RiscontriResult`) |
| `node-details` | step e executor sopra |
| `tools` / `operations` | `reconciliation_source.find` **solo** attraverso `IDomainToolClient` in `Source/ReconciliationSource.cs`; nessun tool MCP (`tools: []`) |
| `texts` | `Texts/RiscontriTexts.cs` (it/en, formato dei blocchi, numeri e date per cultura) |
| `rules` | B1/B2/B3/B6/B7 in `ReferenceChecker` (+ `RiscontriTexts.AcceptableDescriptor` per B6); B4 in `SearchExecutor` e `ReconciliationSource.Read`; B5 in `ComposeExecutor.Compose` e `RiscontriTexts`; B8/B9 solo nelle istruzioni |
| istruzioni | `Instructions/netacredit-riscontri-intake.instructions.md`: **identico** alla scheda (SHA-256 `74F6FD3B…16AE4FA`, verificato) |
| finti | `Mocks/reconciliation_source.find.mock.json`: **identico** all'esportazione del lint (SHA-256 `F2936E00…70B2`, verificato) |
| `test-hooks` | nulla da scrivere; resoconto dei passi come allegato `pandasResult` in `RiscontriResults.Final` |
| §2 «Cosa fa la capability oltre al grafo» | `RiscontriCapability`: `runId` GUID senza trattini, tempo massimo con annullamento collegato (un annullamento del chiamante si propaga), `AnswerAsync` rifiuta, il modulo non registra il motore dei run né tool MCP |

### 2.3 File scritti

Capability (preesistente, rivista da me; 16 file, 1.488 righe di C# più istruzioni e finto):

| File | Righe |
|---|---|
| `RiscontriCapability.cs` | 144 |
| `RiscontriIds.cs` | 27 |
| `RiscontriModule.cs` | 31 |
| `RiscontriResults.cs` | 90 |
| `Checking/ReferenceChecker.cs` | 164 |
| `Contracts/Finals.cs` | 63 |
| `Contracts/Messages.cs` | 140 |
| `Flow/Executors.cs` | 176 |
| `Flow/RiscontriOptions.cs` | 22 |
| `Flow/RiscontriWorkflow.cs` | 79 |
| `Reading/ReadingStep.cs` | 110 |
| `Reading/ReferenceReadingParser.cs` | 102 |
| `Source/ReconciliationSource.cs` | 107 |
| `Texts/RiscontriTexts.cs` | 233 |
| `Instructions/netacredit-riscontri-intake.instructions.md` (copiato) | 110 |
| `Mocks/reconciliation_source.find.mock.json` (esportato) | 139 |

**Scritti da me in questa sessione** (`API.TEST/NetaCreditAgent.Gen.TEST/Capabilities/Riscontri/`; il `.csproj` non ha richiesto modifiche):

| File | Righe | Contenuto |
|---|---|---|
| `RiscontriHarness.cs` | 175 | capability collegata come l'host, con modelli preparati, finti della scheda, `ProbeTools` (risposta forzata, eccezione, chiamata che non termina), istruzioni e logger che possono fallire, contesto del chiamante sostituibile |
| `ReferenceCheckerTests.cs` | 242 | D1: parti, normalizzazioni, separatori di migliaia, candidati, lingua, limiti configurabili |
| `ReferenceReadingParserTests.cs` | 108 | il parser: oggetto valido, proprietà mancanti, tipi errati, candidati |
| `RiscontriTextsTests.cs` | 272 | testi it/en, blocchi, n/d, fase, codice e descrizione, date, importi, descrittore (B6), segnaposto |
| `ReconciliationSourceTests.cs` | 194 | firma della chiamata, lettura della risposta, garanzie (`Unavailable` mai elenco vuoto) |
| `ReadingStepTests.cs` | 253 | messaggi al modello, consumi, passi, illeggibile, errore, annullamento, limiti di cronologia e token |
| `RiscontriWorkflowTests.cs` | 495 | i percorsi dell'operatore attraverso l'intero grafo (S01–S16, più errori, tempo massimo, annullamento, cronologia, domanda di chiarimento seguita da richiesta nuova) |
| `RiscontriCapabilityTests.cs` | 389 | cronologia, tagli, identità, `AnswerAsync`, descrittore, modulo, limiti, stati finali, risultati, composizione |

### 2.4 Tecnica di prova

`RiscontriWorkflowTests` guida la capability come il dispatcher: servizi veri della piattaforma, il finto **esportato dalla scheda** (`MockToolEngine` sulla risorsa incorporata), il modello sostituito da risposte preparate per id d'agente, nessun orologio da controllare (la capability non lo usa). `ProbeTools` avvolge il motore dei finti per forzare ciò che la scheda non comanda con `fail_next` (risposta senza elenco in un formato diverso, eccezione non di tipo timeout, chiamata che non termina per provare S19). Lo scenario **S19** non è eseguibile dall'oracolo ed è coperto dai test unitari (`ARequestThatExceedsItsTimeLimit…`, con `TimeoutSeconds = 1`: stato `failed`, `workflow-timeout`, messaggio tecnico e testo come `workflow_failed`). Gli scenari S12b e S14, che la scheda dice senza test nel server di origine, hanno qui un test unitario (S14: timeout della fonte con `fail_next` ed eccezione generica; S12b: elenco assente dal finto `ZZ/2026/9997` e riga nulla). **S18** (lettura da tabella) resta del golden dataset su modello reale (non provato qui).

## 3. Strumenti finti

Il finto di `reconciliation_source.find` è stato **esportato dalla scheda** (`scheda_lint.py --export-mocks`) e il file presente nel server ha lo stesso hash dell'esportazione. La capability chiama solo `IDomainToolClient.CallAsync("reconciliation_source.find", tenantId, input, ct)`, con `sectionalCode` stringa, `documentYear` intero, `documentNumber` intero (`long`); non ci sono dati finti, fonti dimostrative né punti di controllo nel codice. Il formalismo §5.2 (chiave composta da tre campi, `forced: Timeout`) e la piattaforma sono bastati.

Scelte che la scheda non detta (non hanno bloccato nulla):
1. Le firme delle `operations` non portano il tenant: la capability lo passa a parte a `CallAsync`, preso dal contesto del chiamante (`ICallerContext.RequireTenantId()`).
2. La rappresentazione dei numeri e dei testi che arrivano dalla fonte: un numero JSON dove c'è un testo (rata, anno) si legge come testo, un importo in testo (`"12.5"`) si legge con cultura invariante; ogni altro tipo vale «parte mancante» (n/d).
3. `status` diverso da `Found` (maiuscole ignorate), risposta `null`, non-oggetto o con `error` → `Unavailable`, mai elenco vuoto (garanzia della scheda).

## 4. Buchi

### 4.1 Buchi della scheda (voce → scelta prudente)

| # | Voce | Buco | Scelta fatta dal codice (rivista e provata dai test) |
|---|---|---|---|
| 1 | §3.5 `finals` e §11 `failure.timeout` | Il tempo massimo superato dice `state`, `error_code`, `text`, `error_message`, ma non `outcome` (che altrove è «l'id dello stato finale» e il tempo massimo «non è un nodo»). | `outcome = Failed`, `routeKind` e `selectedAgent` come gli altri, nessun allegato dei passi. |
| 2 | §7 `node-details.I1.decision` («non è un oggetto JSON della forma del contratto») | Non dice se un JSON in un blocco di codice markdown (```` ```json ````) o con testo attorno è leggibile, né se una parte con il tipo sbagliato (per esempio `"year": 2026` numero invece di testo) rende l'oggetto illeggibile o si coerce. | Rigoroso: il testo deve essere interamente un oggetto JSON; una parte `section/year/number/descriptor` che non è testo/null o `ambiguous` che non è booleano → `Unreadable` (nessuna coercizione). **Rischio reale con un modello vero**: un `year` numerico fa fallire la richiesta (`workflow-failed`) invece di essere letto. Da decidere con il golden dataset (Q3). |
| 3 | §6 `ReferenceReadingOutput.language`, `candidates` | Non dice cosa fare con una `language` che non è testo né con un candidato che non è un oggetto. | `language` non testo → «nel dubbio» (italiano); candidato non oggetto → candidato senza parti (D1 lo scarta). |
| 4 | §6 (`candidates … max: 10`) e §7 `D1.decision` («candidati validi e distinti … al massimo 10») | Il tetto di 10 è sull'uscita del modello o sui candidati validi e distinti? | Il parser accetta tutti; D1 scarta gli invalidi, toglie i doppioni e **poi** tiene i primi 10 (l'elenco mostrato è al più di 10). |
| 5 | §7 `D1.ambiguity_text` / B6 («lungo al massimo 60 caratteri») | La lunghezza si misura prima o dopo aver tolto gli spazi ai lati? E un descrittore con le virgolette dentro? | Si toglie lo spazio ai lati, poi si misura (≤ 60) e si mostra il valore ripulito; virgolette interne mostrate così come sono. Il controllo dei caratteri di controllo (`char.IsControl`) include a capo e tabulazione. |
| 6 | §11 `format.numbers` («un importo o una data che manca si mostra con `not_available`») | L'importo mancante si mostra «n/d» ma il modello del testo ha «EUR» dopo l'importo. | Si sostituisce solo il valore: «Importo totale: n/d EUR». |
| 7 | §6 `Reconciliation.reconciliationDate` («data ISO yyyy-MM-dd; senza ora») e §11 | Cosa fare con una data con l'ora (`2026-03-15T00:00:00`) o in un altro formato. | Solo `yyyy-MM-dd` esatto (spazi ai lati ignorati): ogni altra forma → «n/d» (si preferisce non mostrare una data sbagliata). |
| 8 | §11 `format.numbers` | Importo negativo o a più di due decimali: arrotondamento? | `ToString("N2", cultura)` (arrotondamento standard di .NET). |
| 9 | §11 `format.part` | Una parte fatta di soli spazi o vuota è «n/d»; una parte che contiene il segno `{…}` si mostra come scritta? | Vuota o spazi → `n/d`; un valore che somiglia a un segnaposto non viene riempito di nuovo (una sola passata sul modello). |
| 10 | §2 «Nessun run in attesa» (`AnswerAsync` «non viene mai chiamato») | Che cosa risponde `AnswerAsync` se viene chiamato lo stesso e con quale codice d'errore. | Rifiuto: `workflowState: failed`, `errorCode: not-pending` (`HitlErrorCodes.NotPending`), testo come `workflow_failed`, nessun effetto. |
| 11 | §7 `node-details.I1.history_limit` e `messages` | Due numeri: «gli ultimi 20 messaggi non vuoti» e «`MaxHistoryMessagesFromContext`, altrimenti 8». | Il limite del catalogo (altrimenti 8), mai oltre 20; 0 o negativo → nessun messaggio; il taglio di 12.000 caratteri senza spezzare una coppia surrogata. |
| 12 | §3.5 / resoconto dei passi (`Steps/`) | Titoli, risultati e `StepName` del resoconto non sono nella scheda (solo «il passo `RiscontriIntake`» per i consumi). | Titoli in italiano scelti dal codice, senza testo dell'operatore, riferimento del documento né dati dei riscontri; `StepName` `RiscontriIntake`. |
| 13 | §3.5 (`DataIncomplete`: «items nullo (o con una riga nulla)») | Cosa sia «una riga nulla» quando la fonte manda un elemento che non è un oggetto (testo, numero). | Anche una riga che non è un oggetto vale riga nulla → `DataIncomplete` (mai elenco parziale). |
| 14 | §14 Q1 (frase inglese «Document … not reconciled» da confermare) e §11 `en.*` | Resta aperta e non blocca. | Usata come scritta. |

### 4.2 Buchi della piattaforma

| # | Dove | Buco | Come l'ho aggirato |
|---|---|---|---|
| 1 | `Services/AgentCatalog.cs` | `IAgentCatalog` è `internal` e il progetto non dà `InternalsVisibleTo("DynamicProxyGenAssembly2")`: i test con Moq non possono creare un finto. | Finto scritto a mano nei test. |
| 2 | `Services/NetaCreditResults`, `Capabilities/CapabilityContracts.cs` | Nessun aiuto condiviso per una capability **senza run** (risultato a risposta unica con resoconto dei passi, errore di tempo massimo, rifiuto di `AnswerAsync`): ogni capability costruisce `NetaCreditToolResult` da sé, e proprio qui c'è il difetto di compilazione del §5.1. | Scritto nella capability (`RiscontriResults`). Candidato alla promozione. |
| 3 | Harness di test | I finti riusabili (`ScriptedModels`, `FakeCatalog`, `FakeInstructions`) stanno nel namespace di Solleciti dentro il progetto di test: riusati con un `using` tra capability. | Nessuno; da spostare in una cartella comune quando le capability di test sono più di due. |
| 4 | `AddNetaWorkflows` / `RiscontriModule` | Nessun hook per dire «questa capability non registra il motore dei run»: il modulo semplicemente non lo registra, ma nulla controlla che il dispatcher non cerchi un run per `routeKind workflow:riscontri`. | Nessuno; l'oracolo passa (non ho verificato nel dispatcher come tratta un `routeKind workflow:riscontri` senza run). |

Non ho dovuto modificare la piattaforma.

## 5. Revisione del codice contro la scheda (passo 2) e difetti del codice generato

### 5.1 Difetto trovato dal compilatore (corretto dall'invocante prima di questa sessione)
`RiscontriResults.Final`: `Attachments = spec.State == "failed" ? [] : [ToolAttachment…]` dava **CS8601** (la collezione `[]` nel ramo dell'operatore condizionale non ha un tipo di destinazione). Ora compila (build 0 errori, 0 avvisi). È un errore di generazione: la scheda lo diceva (nessun allegato quando il run è fallito) e il codice lo faceva, ma non compilava.

### 5.2 Conformità alla scheda
Rivisto nodo per nodo: I1 (un solo giro, nessun nuovo tentativo, consumo registrato subito, anche per l'uscita illeggibile, nessun testo dell'operatore nei log), D1 (ordine delle decisioni, lingua, ambiguità decisa dai candidati e non dal flag, ordine delle parti non valide, `AskDisambiguation` con le sole parti che differiscono), D2 (tenant dal contesto, eccezione → `Failed`, `Unavailable` mai «non riscontrato», la cancellazione non è un errore), D3 (nullo/riga nulla → `DataIncomplete`, vuoto → `NotReconciled`, tutti i riscontri nell'ordine della fonte, nessun limite), testi it/en, formato dei blocchi (`\n`, tre spazi), codici e messaggi tecnici dei 7 stati finali. **Non ho trovato scostamenti dalla scheda** che i test o l'oracolo mostrino sbagliati; il codice di produzione non è stato modificato.

### 5.3 Difetti minori e latenti (non corretti, perché il codice è corretto per i casi della scheda)
1. **`RiscontriCapability.Cut(text, max)`** con `max = 0` e testo non vuoto legge `text[-1]` (eccezione). Oggi è chiamata solo con costanti (4000, 12000): latente.
2. **`ReferenceReadingParser`**: rigido (vedi buco 2): un JSON in un blocco markdown o con un numero al posto di un testo è `Unreadable`. Con un modello vero può far fallire richieste leggibili.
3. **`ComposeExecutor.Compose`**: dopo aver controllato che nessuna riga sia nulla fa comunque `items.OfType<Reconciliation>()` (inutile ma innocuo).
4. **`RiscontriWorkflow.Build`**: gli archi hanno `condition: _ => true`; i tre archi sono tipizzati per messaggio, la condizione è ridondante.
5. **`ReferenceChecker.Digits`**: accetta separatori misti (`1.234,567` → 1234567): la scheda dice «gruppi di tre cifre separati da punto, virgola, apostrofo o spazio», quindi è conforme, ma un numero `1,234` (decimale all'inglese) vale 1234.

### 5.4 Test della scheda che non hanno un test del server di origine
S12b, S14, S15, S17 non hanno un test «di origine» (§16.2): ora S12b, S14 e S15 hanno anche un test unitario; S17 (classificatore → riscontri, con più capability) è solo nell'oracolo (i 60 test sono 40 di Solleciti, 19 scenari eseguibili di Riscontri e 1 test proprio dell'oracolo). S18 (lettura da tabella): fuori da questa prova (golden dataset).

### 5.5 Riga non coperta
Una sola riga di `RiscontriCapability.cs` (64/65) non è coperta. Non l'ho identificata: i file della copertura sono stati cancellati con i temporanei e non l'ho rimisurata. Probabilmente è nel `catch` generico (`cancellationToken.ThrowIfCancellationRequested()` quando l'eccezione arriva con il token del chiamante già annullato), ma è un'ipotesi. La copertura resta 99,8%.

## 6. File letti (prova della generazione alla cieca)

Tutto ciò che ho aperto o elencato in questa sessione. Nessun comando `git`; nessuna ricerca sull'intero repository. **Nessun percorso vietato**: non ho aperto nulla in `Agents/CreditAgentRefactor/` (nemmeno i percorsi consentiti dalla skill, perché il codice era già scritto e non mi serviva un esempio del motore), né `Agents/NetaCreditAgent/**`, `API.TEST/NetaCreditAgent.TEST/**`, `API/NetaCreditAgent/**`, né i test, ADR e istruzioni citati dall'invocante.

**MyCopilotHearness**
- `.github/skills/my-nai-sviluppo/SKILL.md` (per intero)
- `Processi/Schede/Riscontri/Riscontri.scheda.md` (per intero, 739 righe)
- `Processi/Schede/Riscontri/` (elenco), `instructions/netacredit-riscontri-intake.instructions.md` e `mock/reconciliation_source.find.mock.yaml` (solo **hash/elenco**, non il contenuto)
- `Processi/Generazioni/2026-12-16-GestioneSolleciti-v3/Rapporto.md` (righe 1–160): **su indicazione esplicita dell'invocante, per il formato del rapporto** (la skill vieta altre generazioni: eccezione consapevole, non ne ho tratto informazioni sul comportamento di Riscontri)
- Eseguito, non letto: `Processi/Strumenti/scheda_lint.py` (lint e `--export-mocks` in una cartella temporanea, poi cancellata); `.github/skills/my-nai-sviluppo/coverage_by_folder.py`
- Non ho riletto `Processi/Scheda-Capability.md` per intero in questa sessione (il formalismo era già applicato dalla sessione precedente; mi sono bastate la scheda e la skill).

**SERVER `Agents/NetaCreditAgent.Gen`** (piattaforma + la capability che rivedevo)
`Capabilities/CapabilityContracts.cs`; `Capabilities/Riscontri/**` (tutti i 16 file); `DomainTools/DomainToolContracts.cs`; `Testing/IMockToolsControl.cs`; `Steps/StepLog.cs`, `Steps/UsageLedger.cs`; ricerche mirate (`grep`, solo dentro il server) per `IAgentCatalog`, `IMockToolsControl`, `IDomainToolClient`, `MockToolEngine`, `MockToolDefinitions`, `AgentCatalogOptions`/`AgentSettings`, `ConsumptionOf`, `DevelopmentCallerContext`.

**AI.Framework**
`AI.Framework/Mcp/AI.Framework.Mcp.Contracts/Consumption/LlmConsumption.cs`; `AI.Framework/Agents/AI.Framework.Agents.Workflows/Runs/WorkflowRun.cs`; ricerche mirate per `ICallerContext`, `GetText`, `ToolAttachment`, `HitlErrorCodes.NotPending`.

**Test della cartella `TEST`** (scritti dalla generazione di Solleciti, nel mio perimetro): `Capabilities/GestioneSolleciti/Harness.cs` (per intero, per riusare `ScriptedModels`, `FakeCatalog`, `FakeInstructions`), `Capabilities/GestioneSolleciti/WorkflowJourneyTests.cs` (righe 1–60, per lo stile), `NetaCreditAgent.Gen.TEST.csproj`.

## 7. Cosa servirebbe

Il verde c'è (build, 277/277, copertura 99,8%, oracolo 60/60). Prima di arrivare a L6 o a un uso reale, secondo la scheda e questo rapporto:
1. Q2: confronto dell'API vera `credito.payment-check.search` con la voce del catalogo (verificata) e la lunghezza massima del sezionale (16 lato API, 10 lato capability).
2. Q3: valutare con il golden dataset su modello vero il parser di I1, in particolare un `year` numerico o un JSON in un blocco markdown (buco della scheda n. 2).
3. Q4: limitare le ripetizioni del framework con la fonte reale, altrimenti un 5xx che dura diventa `workflow-timeout`.
4. Decisioni di scheda sui buchi 1, 2, 4, 6, 7, 10 (le più visibili all'operatore o al portale).
