# Guida rapida — NAI Harness in VS Code

Installazione e primo utilizzo dell'harness agentico che trasforma un requisito aziendale in un workflow di nodi di **soli cinque tipi** (**I** interpretazione AI, **R** ragionamento AI in sola lettura, **D** deterministico, **H** human in the loop, **E** esecutivo), mappa i *tool di dominio* (le chiamate al backend usate dai nodi D/R/E) sulla CodeBase .NET/C#, mantiene aggiornato il catalogo e produce la scheda di capability per l'harness di sviluppo, più le specifiche tecniche dei tool mancanti.

**Prodotto attuale:** il pacchetto della scheda di capability (`<Capability>.scheda.md`, `instructions/`, `mock/`) scritto in `Processi/Schede/<Capability>/` e **chiuso con te** (fase F4b) fino a «pronta per la firma». È il passaggio di consegne allo sviluppo e viene letto dall'agente `My NAI Development` **solo se firmato (L5)**: la firma è tua (`/NAI-P-Firma`). Le specifiche delle operazioni restano materiale supplementare per il team delle API e non sono schede API di dominio. Il formalismo, lo script di lint e lo schema JSON si trovano in `Processi/` (`Scheda-Capability.md`, `Strumenti/`). Tutti gli artefatti sono in italiano.

> **Integrato in MyCopilotHearness.** Questo documento vive in `Processi/Analisi/`; l'harness di analisi condivide il repository con l'agente di sviluppo. Tutti i percorsi sono relativi alla radice di `MyCopilotHearness`. Descrizione dell'integrazione: `Readme.md` §6 (stessa cartella).
Tempo stimato per la prima configurazione: **10 minuti**.

## 1. Prerequisiti

È sufficiente l'accesso in lettura al codice: l'harness non modifica mai la CodeBase.

| Requisito                                         | Verifica            | Note                                                                  |
| ------------------------------------------------- | ------------------- | --------------------------------------------------------------------- |
| Versione aggiornata di Visual Studio Code         | Help > About        | una versione con agenti personalizzati, file di prompt e Agent Skills |
| Estensioni GitHub Copilot + Copilot Chat          | Pannello Extensions | licenza Copilot attiva                                                |
| PowerShell 7 (`pwsh`) o Windows PowerShell 5.1  | `pwsh --version`  | esegue gli script dell'harness su Windows                             |
| Bash (Linux/macOS/WSL/Git Bash) — facoltativo    | `bash --version`  | equivalenti `.sh` degli script                                      |
| Git                                               | `git --version`   | per clonare la CodeBase e versionare l'harness                        |
| Accesso in lettura ai repository .NET / .NET Core | —                  | il codice da analizzare                                               |

Non è necessario installare pacchetti: gli script usano solo funzionalità integrate di PowerShell / Bash.

## 2. Installazione

### 2.1 Ottenere l'harness

Clona (o aggiorna) il repository `MyCopilotHearness`, ad esempio in `C:\MyCopilotHearness`. Questa è la **directory radice dell'harness**: tutti gli script vengono eseguiti da qui. Per la lint della scheda serve Python con `PyYAML` e `jsonschema` (chiedono conferma prima di installarli).

### 2.2 Inserire il codice in CodeBase/

`CodeBase/` **non è versionata** (è nel `.gitignore` di MyCopilotHearness): dopo il clone va popolata in locale. Clona (oppure copia insieme alla cartella `.git`) i repository da analizzare **all'interno** di `CodeBase/`:

```powershell
Set-Location 'C:\MyCopilotHearness'
git clone --branch '<branch-or-tag>' '<HTTPS-clone-URL>' 'CodeBase/<RepoName>'
# ripeti per ogni repository rilevante per i requisiti (Manager, API, Service)
```

- Scegli il branch/tag **prima** dell'analisi: l'harness non esegue mai checkout o pull.
- Possono coesistere più repository: `CodeBase/<Repo1>/`, `CodeBase/<Repo2>/` …
- L'editor contrassegna `CodeBase/**` come **sola lettura** (`files.readonlyInclude` in `.vscode/settings.json`).

### 2.3 Aprire la cartella in VS Code

```powershell
code C:\MyCopilotHearness
```

Quando richiesto, considera attendibile l'area di lavoro (è necessario per eseguire gli script). Se lavori in un workspace multi-root con gli altri repository, MyCopilotHearness deve esserne una radice e gli script NAI vanno eseguiti con **quella cartella come directory corrente**.

### 2.4 Verificare che agenti, prompt e skill siano visibili

1. Apri Copilot Chat → **selettore degli agenti**: devono essere visibili sei agenti, da `NAI00-A-Orchestrator` a `NAI05-A-WorkflowReporter` (insieme a `my-nai-development` e `my-semantic-map`).
2. Digita `/` nella chat: devono apparire `/NAI-P-Analyze`, `/NAI-P-Resume`, `/NAI-P-Status`, `/NAI-P-ScanCodeBase`, `/NAI-P-CatalogReview`.
3. Se non compaiono, verifica `.vscode/settings.json` (`chat.agentFilesLocations`, `chat.promptFilesLocations`, `chat.instructionsFilesLocations`, `chat.useAgentSkills`) e ricarica la finestra (Ctrl+Shift+P → **Developer: Reload Window**).

### 2.5 Autorizzare gli script (Windows, una sola volta)

Se i criteri di esecuzione bloccano i file `.ps1`, gli agenti li richiamano con `pwsh -File …`. In alternativa, per l'utente corrente:

```powershell
Set-ExecutionPolicy -Scope CurrentUser RemoteSigned
```

Test rapido dalla directory radice dell'harness:

```powershell
pwsh -File .github/skills/NAI-S-CatalogManagement/scripts/next-operation-id.ps1 -Count 1   # stampa OP0001
Set-Content Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.counter 0 -NoNewline                      # azzera dopo il test
```

## 3. Primo utilizzo

Segui questi passaggi nell'ordine indicato: stato, scansione della CodeBase, requisito, analisi, verifica, revisione.

### Passaggio 1 — Verificare lo stato

```
/NAI-P-Status
```

Vengono mostrati: verifica della configurazione (agenti, skill, file della KnowledgeBase), numero di file `.cs` in `CodeBase/`, statistiche del catalogo e sessioni aperte. Risolvi ogni elemento **mancante** prima di proseguire.

### Passaggio 2 — Scansionare la CodeBase e insegnare all'harness i tuoi pattern (consigliato la prima volta)

```
/NAI-P-ScanCodeBase
```

NAI02 inventaria le classi che terminano con `Manager`, `Controller`, `Service` e i relativi metodi/percorsi pubblici, quindi cerca **convenzioni ricorrenti** ancora sconosciute (ad esempio classi `*Facade`, un `BaseApiController`, la struttura Controller → Service → Manager).
Per ciascuna propone una modifica all'harness (`Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md`, la skill di discovery oppure lo scanner). Rispondi:

- `apply all` / `apply 1,3` → le modifiche vengono applicate e registrate in `Processi/Analisi/KnowledgeBase/NAI-HarnessChangeLog.md`;
- `skip` → non viene modificato nulla.

Le stesse proposte vengono presentate automaticamente durante ogni analisi (HITL-P), quando vengono individuati nuovi pattern.

### Passaggio 3 — Preparare il requisito

Copia `.github/skills/NAI-S-RequirementDecomposition/templates/NAI-Requirement.template.md` in `Processi/Analisi/Input/NAI-Req_<Slug>.md` e compila almeno:

1. **Requisito** — il caso d'uso aziendale;
2. **Esempio di prompt dell'utente** — cosa scrive l'utente;
3. **Risposta attesa** — cosa deve rispondere/fare il sistema.

Scenari alternativi, regole aziendali ed elementi esclusi dall'ambito riducono il numero di domande che riceverai.

### Passaggio 4 — Avviare l'analisi

```
/NAI-P-Analyze Processi/Analisi/Input/NAI-Req_InstallmentPlan.md
```

(oppure incolla il testo del requisito dopo il comando). L'orchestratore crea la sessione `Processi/Analisi/WorkFile/<Slug>_<timestamp>/` ed esegue le fasi da F1 a F5, compresa la **chiusura della scheda (F4b)**.

### Passaggio 5 — Rispondere alle domande (HITL-1, HITL-P, HITL-D, HITL-2, HITL-S)

Il flusso **si interrompe** quando è necessario il tuo intervento e mostra tutte le domande insieme, numerate e ciascuna con un valore predefinito proposto:

- **HITL-1** — il requisito è incompleto o ambiguo;
- **HITL-2** — è stato trovato un metodo, ma non è chiaro se sia davvero adatto;
- **HITL-P** — sono stati individuati nuovi pattern di codice (vedi Passaggio 2);
- **HITL-D** — a fine F2, prima del matching, viene presentato il **draft del report** (`Processi/Analisi/WorkFile/<SessionId>/02-draft-report.md`): nodi I/R/D/H/E con input/output ipotizzati, candidati trovati nel codice per ogni tool di dominio, workflow con diagramma Mermaid e anteprima delle domande di F3. Rispondi `OK` per proseguire oppure `change <nodo>: <modifica>` (il nodo viene aggiornato, la ricerca ripetuta solo per i suoi tool e il draft rigenerato). HITL-D e HITL-P vengono mostrati in un'unica pausa;
- **HITL-S** — dopo la bozza della scheda (F4b) l'agente lancia il lint e ti pone **solo le domande che servono per chiudere la scheda**: regole, limiti e valori di business non detti, conferma dei dati dimostrativi dei finti. Al massimo 8 domande per giro e 3 giri; ogni domanda ha opzioni con un esempio e una risposta consigliata. Il contratto dell'API vera **non** blocca: la capability si genera con i finti.

Rispondi con un unico messaggio, ad esempio `Q1: B · Q2: default · Q3: il cliente viene identificato tramite il numero del contratto`. Scrivendo `use defaults` accetti tutti i valori predefiniti proposti (registrati come assunzioni).

### Passaggio 6 — Verificare i metodi individuati (HITL-3, obbligatorio)

Prima che venga scritta qualsiasi specifica, l'orchestratore mostra una tabella:

| # | Strumento                        | Usato da | Esito    | ID catalogo | Percorso dell'operazione                            | Sorgente                         | Confidenza |
| - | -------------------------------- | -------- | -------- | ---------- | --------------------------------------------------- | -------------------------------- | ---------- |
| 1 | get_customer_outstanding_balance | D1       | MATCH    | (new)      | Manager: Neta.Billing.BalanceManager.GetOutstanding | CodeBase/…/BalanceManager.cs:42 | alta       |
| 2 | create_installment_plan          | E1       | NO_MATCH | (new)      | —                                                  | —                               | —         |

Rispondi per riga (`1 OK · 2 KO use InstallmentManager.Simulate · 3 DOUBTFUL`) oppure scrivi `HITL-3 approved`.
Il catalogo viene aggiornato e le specifiche vengono scritte solo dopo l'approvazione. Prima di approvare, apri le righe indicate in `Source`: è il principale controllo di qualità dell'esecuzione.

### Passaggio 7 — Esaminare i risultati

**Aggiornamento sul passaggio di consegne della capability:** F4 produce la bozza in `Processi/Schede/<Name>/<Name>.scheda.md` con le cartelle affiancate `instructions/` e `mock/` (se la cartella esiste già, NAI04 si ferma e chiede: aggiornare sul posto o scegliere un altro nome); F4b la porta a «pronta per la firma» con le tue risposte. Questa scheda è il passaggio di consegne all'agente `My NAI Development`; i file `NAI-Spec_*.md` restano passaggi di consegne supplementari per le API/operazioni. Una scheda non firmata (non L5) lo sviluppo la rifiuta. Vedi la sezione 12 del rapporto per i punti aperti, lo stato di chiusura e la validazione.

Apri `Processi/Analisi/Output/<Slug>/` e `Processi/Schede/<Name>/` in quest'ordine:

| # | File                                      | A quale domanda risponde                                                         |
| - | ----------------------------------------- | -------------------------------------------------------------------------------- |
| 1 | `NAI-Report_<Slug>_<ts>.md` §1 Riepilogo | quanti nodi per tipo (I/R/D/H/E) e quanti tool di dominio esistono o mancano  |
| 2 | Report §4–§6                           | quali tool esistono, devono essere implementati o sono dubbi                     |
| 3 | Report §7                                | in quale ordine vengono eseguiti i nodi e dove interviene l'utente (H)           |
| 4 | `Processi/Schede/<Name>/<Name>.scheda.md`, `instructions/`, `mock/` | bozza del grafo della capability, contratti, finti e scenari di accettazione |
| 5 | `NAI-Spec_<OPnnnn>_<name>_<ts>.md` | contratti di implementazione supplementari delle API/operazioni |
| 5 | Report §8–§10                          | modifiche al catalogo, proposte per l'harness e backlog tecnico                  |
| 6 | `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` | il catalogo aggiornato                                                           |

Presta particolare attenzione a **§6 Tool dubbi**, al **§12 Capability package** del report (esito del lint, stato di chiusura, domande aperte `uso-reale`) e ai **§10 Punti aperti** di ogni specifica (`DA VERIFICARE`). Poi: rivedi la scheda, firmala con `/NAI-P-Firma <scheda>` (solo tu firmi; ogni modifica successiva invalida la firma) e verifica il passaggio con `/NAI-P-Handoff <scheda>`; infine lancia `My NAI Development` con i parametri preparati.

## 4. Utilizzi successivi

### Passaggio 1 — Allineare la CodeBase

Sposta ogni repository in `CodeBase/` sul branch/tag da analizzare (`git -C CodeBase/<Repo> checkout <ref>`) ed esegui pull se necessario. Verifica che non ci siano modifiche locali: `git -C CodeBase/<Repo> status --short`.

### Passaggio 2 — Verificare lo stato e il catalogo

Esegui `/NAI-P-Status`. Se è stata rilasciata una nuova versione del codice dopo l'ultima esecuzione, esegui `/NAI-P-CatalogReview`: le operazioni `to_implement` ora presenti nel codice diventano `verified` (con la tua approvazione).

### Passaggio 3 — Analizzare il nuovo requisito

Esegui `/NAI-P-Analyze Processi/Analisi/Input/NAI-Req_<Slug>.md`. Le operazioni già `verified` nel catalogo vengono riutilizzate: a ogni esecuzione l'analisi diventa più rapida e coerente.

### Passaggio 4 — HITL, revisione e passaggio di consegne

Procedi come indicato nei Passaggi 5–7 della §3. Poi firma la scheda (`/NAI-P-Firma`), verifica il passaggio (`/NAI-P-Handoff`) e passa lo sviluppo a `My NAI Development` (Appendice B).

## 5. Comandi disponibili

Convenzione dei prefissi: `NAI-P-` prompt eseguito nella chat · `NAI-S-` skill caricata dagli agenti · `NAI-I-` istruzione applicata ai file corrispondenti · `NAInn-A-` agente.

| Comando                  | Quando usarlo                                                                         |
| ------------------------ | ------------------------------------------------------------------------------------- |
| `/NAI-P-Status`        | prima di iniziare, per verificare lo stato                                            |
| `/NAI-P-ScanCodeBase`  | la prima volta o dopo modifiche importanti al codice, per individuare i pattern       |
| `/NAI-P-Analyze`       | per ogni nuovo requisito (analisi completa fino alla scheda pronta per la firma)      |
| `/NAI-P-Resume`        | per riprendere una sessione interrotta                                                |
| `/NAI-P-Chiusura`      | per chiudere con l'analista una scheda già bozzata (fase F4b) o rifare la chiusura    |
| `/NAI-P-Firma`         | l'analista firma la scheda (lint `--sign`) dopo una conferma esplicita                |
| `/NAI-P-Handoff`       | verifica che la scheda sia L5 e prepara i parametri per `My NAI Development`          |
| `/NAI-P-CatalogReview` | periodicamente, per verificare di nuovo le operazioni `to_implement` / `doubtful` |

Puoi anche selezionare un singolo agente nell'apposito selettore (ad esempio `NAI04-A-SpecWriter`) per rieseguire una fase nella sessione corrente; l'orchestratore offre inoltre **pulsanti di passaggio** per spostarsi tra le fasi.

## 6. Panoramica degli agenti

| Agente                   | Attività                                                                           | File prodotti                                                                |
| ------------------------ | ----------------------------------------------------------------------------------- | ---------------------------------------------------------------------------- |
| NAI00 Orchestrator       | esegue le fasi, verifica i gate, gestisce HITL e stato della sessione               | `state.json`                                                               |
| NAI01 RequirementAnalyst | verifica il requisito e il contesto della capability, scompone il requisito in nodi I/R/D/H/E e strumenti di dominio | `01-clarifications.md`, `01-operations.md`, `01-capability-context.md` |
| NAI02 CodeBaseExplorer   | inventaria il codice, individua metodi candidati, propone nuovi pattern             | `02-inventory.tsv`, `02-code-candidates.md`, `02-pattern-proposals.md` |
| NAI03 CatalogMatcher     | classifica le operazioni, prepara HITL-2/HITL-3, aggiorna il catalogo               | `03-matching.md`, catalogo                                                 |
| NAI04 SpecWriter         | scrive la bozza del pacchetto della scheda di capability e le specifiche supplementari per le API mancanti/estese (F4); **chiude la scheda con l'analista (F4b)** | `Processi/Schede/<Name>/`, `NAI-Spec_*.md`, `04-closure-plan.md`, `04-closure-report.md` |
| NAI05 WorkflowReporter   | a fine F2 produce il draft del report (HITL-D); in F5 crea la tabella del flusso e il diagramma Mermaid e il report finale | `02-draft-report.md`, `NAI-Report_*.md`                                  |

## 7. Classificazione dei tool di dominio

Si classificano i **tool di dominio** (chiamate al backend dei nodi D, R ed E), non i nodi.

| Esito (interno)                 | Significato                                                                                    | Nel report                             | Stato nel catalogo                          | `status` del tool nella scheda |
| ------------------------------- | ---------------------------------------------------------------------------------------------- | -------------------------------------- | ------------------------------------------- | ------------------------------ |
| `MATCH`                       | stesso scopo, input/output compatibili                                                         | Tool esistenti                         | `verified`                                | `existing`                   |
| `EXTENSION_PROPOSED`          | un metodo esistente può coprire il caso aggiungendo un input facoltativo o un campo di output | Non trovato → specifica di estensione | la riga esistente resta `verified` + nota | `change`                     |
| `NO_MATCH`                    | nessun tool copre il caso                                                                      | Non trovato → nuova specifica         | `to_implement`                            | `new`                        |
| `MATCH_PARTIAL` (non risolto) | stesso scopo ma I/O incompatibili, oppure bassa confidenza anche dopo le domande               | Tool dubbi                             | `doubtful`                                | `unknown` + domanda aperta   |
| `n/a`                         | nodi I e H, nodi D senza chiamata al backend                                                   | solo nel flusso                        | non catalogato                              | —                             |

Formati di **percorso dell'operazione** utilizzati ovunque:
`Manager: Namespace.Class.Method` · `API: POST api/installment/plan` + `Controller: Namespace.Class.Method` · `Service: Namespace.Class.Method`, sempre con `Source: CodeBase/<file>:<line>`.

## 8. Il catalogo delle operazioni

`Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` è la memoria dell'harness:

| ID | Nome | Descrizione di business | Tipo | Percorso | Input | Output | Stato | Fonte | Specifica | Ultimo aggiornamento |
| -- | ---- | ----------------------- | ---- | -------- | ----- | ------ | ----- | ----- | --------- | -------------------- |

- Gli ID `OPnnnn` vengono generati da `next-operation-id` (contatore protetto `NAI-OperationCatalog.counter`): **non** modificarli mai manualmente né riutilizzarli; una voce scartata diventa `withdrawn`.
- Le righe vengono aggiunte in fondo; per quelle esistenti cambiano solo lo stato, il collegamento alla specifica e le note.
- Solo le voci `verified` vengono riutilizzate come esistenti; se ci sono corrispondenze con voci `to_implement`/`doubtful`, si riutilizza lo stesso ID invece di creare duplicati.
- Il catalogo è versionato: esegui il commit dopo ogni esecuzione approvata, così i colleghi condividono le conoscenze.

## 9. Sessioni e ripresa

Ogni analisi si trova in `Processi/Analisi/WorkFile/<Slug>_<timestamp>/` (non versionata):

| File                                                                         | Contenuto                                                          |
| ---------------------------------------------------------------------------- | ------------------------------------------------------------------ |
| `state.json`                                                               | stati delle fasi, domande/risposte HITL, modifiche al catalogo, artefatti |
| `00-requirement.md`                                                        | requisito così come ricevuto                                       |
| `01-clarifications.md`, `01-operations.md`                               | domande, nodi del workflow (I/R/D/H/E), strumenti di dominio, stati finali |
| `02-inventory.tsv`, `02-code-candidates.md`, `02-pattern-proposals.md` | ricerca nel codice                                                 |
| `02-draft-report.md`                                                        | rapporto in bozza (prima dell'abbinamento) esaminato in HITL-D     |
| `03-matching.md`                                                           | esiti, domande HITL-2, tabella HITL-3                              |

Per riprendere: `/NAI-P-Resume <SessionId>` (oppure senza ID per elencare le sessioni aperte). L'orchestratore riparte dalla prima fase non completata e mostra di nuovo le domande in sospeso.
Esempio: *"Riprendi la sessione InstallmentPlan_202610211035121234567. HITL-3 approvato tranne la riga 3, che è DOUBTFUL."*

## 10. Insegnare i pattern di codice all'harness

L'harness parte da convenzioni .NET generiche (Manager / Controller / Service). Quando NAI02 riconosce pattern specifici del progetto, propone una modifica corredata da prove (`file:line`) e da un diff per:

- `Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md` (preferito: conoscenza di progetto);
- `.github/skills/NAI-S-DotNetCodeDiscovery/SKILL.md` (metodo);
- `find-candidates.ps1/.sh` (ad es. un `ClassPattern` più ampio);
- `NAI02-A-CodeBaseExplorer.agent.md` (comportamento).

Non viene applicato nulla senza la tua approvazione; ogni modifica viene registrata in `Processi/Analisi/KnowledgeBase/NAI-HarnessChangeLog.md`. Esamina e sottoponi a commit queste modifiche come faresti con il codice.

## 11. Diagnostica

| Sintomo                                                     | Causa probabile                                                                             | Soluzione                                                                                                                                                                                     |
| ----------------------------------------------------------- | ------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Gli agenti non compaiono nel selettore                      | percorso degli agenti non configurato                                                       | controlla `chat.agentFilesLocations` e ricarica la finestra                                                                                                                                 |
| Mancano i comandi `/NAI-P-*`                              | percorso dei prompt non configurato                                                         | controlla `chat.promptFilesLocations`                                                                                                                                                       |
| Le skill non vengono caricate / avviso sul nome della skill | Agent Skills disabilitate oppure la versione di VS Code richiede nomi di skill in minuscolo | abilita `chat.useAgentSkills`; se necessario, rinomina la cartella **e** il campo `name:` usando solo lettere minuscole (ad esempio `nai-s-filefactory`) e aggiorna i riferimenti |
| Uno strumento dell'agente risulta sconosciuto               | i nomi degli strumenti variano tra le versioni di VS Code                                   | modifica l'elenco `tools:` nell'intestazione dell'agente (ad esempio `runCommands` ↔ `runInTerminal`)                                                                                  |
| Script bloccato su Windows                                  | criteri di esecuzione                                                                       | usa `pwsh -File …` oppure `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned`                                                                                                          |
| "Catalog locked"                                            | file `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.lock` obsoleto                                   | verifica che non siano in esecuzione script, quindi elimina il file di lock                                                                                                                   |
| Inventario senza candidati                                  | `CodeBase/` vuota o nomi di classe non standard                                           | clona il codice; esegui `/NAI-P-ScanCodeBase` e approva un pattern più ampio                                                                                                               |
| Troppe domande HITL-2                                       | requisito vago o convenzioni di denominazione insolite                                      | arricchisci il requisito (sezioni 6–9 del modello); insegna i pattern                                                                                                                        |
| La specifica contiene molti `DA VERIFICARE`               | regole aziendali assenti dal requisito e dal codice                                         | rispondi ai punti aperti, poi chiedi a NAI04 di aggiornare la specifica                                                                                                                       |
| Mermaid non viene visualizzato                              | etichetta con caratteri speciali non racchiusa tra virgolette                               | chiedi a NAI05 di rigenerarlo seguendo la §3 della skill                                                                                                                                     |

### Eseguire gli script manualmente

Dalla directory radice dell'harness:

```powershell
pwsh -File .github/skills/NAI-S-FileFactory/scripts/new-session.ps1 -Slug Test
pwsh -File .github/skills/NAI-S-DotNetCodeDiscovery/scripts/find-candidates.ps1 -Out Processi/Analisi/WorkFile/inventory.tsv
pwsh -File .github/skills/NAI-S-CatalogManagement/scripts/next-operation-id.ps1 -Count 2
pwsh -File .github/skills/NAI-S-FileFactory/scripts/new-artifact.ps1 -Kind Spec -Slug Test -OpId OP0001 -Name get_customer_id
pwsh -File .github/skills/NAI-S-FileFactory/scripts/new-artifact.ps1 -Kind Capability -Slug Test -Name TestCapability
```

Bash: stessi nomi con estensione `.sh` e argomenti posizionali (`new-session.sh Test`, `find-candidates.sh Processi/Analisi/WorkFile/inventory.tsv`, `next-operation-id.sh 2`, `new-artifact.sh Spec Test OP0001 get_customer_id`, `new-artifact.sh Capability Test TestCapability`).

## 12. Cosa non fa mai l'harness

- non modifica `CodeBase/` né esegue comandi che la alterino (nessun build, checkout o pull);
- non modifica `Processi/Analisi/Input/`;
- non inventa operazioni, metodi, ID, timestamp o regole aziendali: ciò che è sconosciuto diventa `doubtful` / `DA VERIFICARE`;
- non scrive specifiche né aggiorna il catalogo prima dell'approvazione **HITL-3**;
- non modifica i propri agenti, skill o pattern senza la tua approvazione (HITL-P);
- non implementa codice: la scheda e le specifiche vengono passate all'agente di sviluppo (`my-nai-development`, nello stesso repository) e agli sviluppatori delle API.

## 13. Riferimenti

| Documento                                             | Contenuto                                             |
| ----------------------------------------------------- | ----------------------------------------------------- |
| `Processi/Analisi/Readme.md`                            | architettura, fasi, standard di cartelle e di denominazione, integrazione con MyCopilotHearness |
| `AGENTS.md` (radice)                                | contesto minimo per gli agenti (MyCopilotHearness + NAI) |
| `Processi/Analisi/NAI-DesignQA.md`                      | domande e risposte di progettazione che hanno dato forma a questo harness |
| `Processi/Scheda-Capability.md`, `Processi/Strumenti/` | formalismo, lint e schema della scheda di capability |
| `.github/copilot-instructions.md`                   | regole globali sempre attive                          |
| `.github/skills/*/SKILL.md`                         | metodo per ogni fase                                  |
| `.github/skills/NAI-S-TechnicalSpec/templates/`     | modello della specifica tecnica                       |
| `.github/skills/NAI-S-ReportAndWorkflow/templates/` | modello del rapporto                                  |
| `Processi/Analisi/KnowledgeBase/*`                                   | catalogo, pattern di codice, registro delle modifiche |

## Appendice A. Esempio di esecuzione (abbreviato)

Requisito *"Piano di rateizzazione per una bolletta non pagata"* — prompt *"Vorrei pagare a rate la bolletta di marzo"* — risposta attesa *"L'importo insoluto è di €180. Propongo 3 rate da €60. Confermi?"*

1. HITL-1: *Come viene identificato il cliente? → utente autenticato. L'invio dei bollettini di pagamento rientra nell'ambito? → no.*
2. Nodi del workflow: `I1 interpret_installment_request` → `D1 get_customer_outstanding_balance` (esiti `Splittable` / `NothingDue`) → `R1 propose_installment_plan` → `D2 validate_installment_plan` → `H1 confirm_installment_plan` (kind `approval`) → `E1 create_installment_plan`.
3. Ricerca per tool di dominio: `BalanceManager.GetOutstanding` (alta confidenza), nessun risultato per `propose_installment_plan`, `InstallmentService.Create` (confidenza media).
4. HITL-3: righe 1–2 OK, riga 3 DOUBTFUL.
5. Risultati: 2 tool esistenti (`verified`), 1 specifica `NAI-Spec_OP0003_propose_installment_plan_…md` (`to_implement`), 1 tool dubbio (`create_installment_plan`), pacchetto di capability con 6 nodi (1 I, 1 R, 2 D, 1 H, 1 E).

## Appendice B. Passaggio delle specifiche all'harness di sviluppo

**Passaggio di consegne attuale:** il pacchetto della capability (scheda, istruzioni e YAML dei finti) si trova già in `Processi/Schede/<Name>/`, dove lo legge l'agente `My NAI Development`. Chiudi le voci bloccanti con `/NAI-P-Chiusura`, firma con `/NAI-P-Firma` (lint a L5) e verifica con `/NAI-P-Handoff`; lo sviluppo rifiuta le schede non L5 (passo S0). Le specifiche per singola operazione sono input supplementari per gli sviluppatori delle API.

- Esegui il commit di `Processi/Schede/<Name>/`, `Processi/Analisi/Output/<Slug>/` e `Processi/Analisi/KnowledgeBase/` per condividere scheda, specifiche e catalogo.
- Fornisci i file delle specifiche agli sviluppatori delle API solo dopo aver risolto o accettato esplicitamente i punti aperti (§10 di ogni specifica).
- Dopo l'implementazione e il rilascio, esegui `/NAI-P-CatalogReview`: le operazioni passano da `to_implement` a `verified` con il relativo percorso reale nel codice.

## Appendice C. Criteri di versionamento

| Percorso                                                         | Versionato                | Motivo                                                                                                                                     |
| ---------------------------------------------------------------- | ------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| `.github/`, `.vscode/`, file `*.md` nella directory radice | sì                       | comportamento dell'harness                                                                                                                 |
| `Processi/Analisi/KnowledgeBase/`                                               | sì                       | catalogo e pattern appresi condivisi                                                                                                       |
| `Processi/Analisi/Output/`, `Processi/`                                         | sì                       | report e specifiche da consegnare; schede di capability, formalismo, lint e cataloghi API                                                  |
| `CodeBase/`                                                    | no (`.gitignore`)       | copia locale dei repository del codice, che restano versionati nei rispettivi repository; l'harness la legge soltanto                       |
| `Processi/Analisi/Input/`                                                       | no (`.gitignore`)       | materiale dell'utente, che può contenere dati sensibili                                                                                   |
| `Processi/Analisi/WorkFile/`                                                    | no (`.gitignore`)       | stato della sessione, rigenerabile                                                                                                         |
