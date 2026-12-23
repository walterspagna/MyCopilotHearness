# NAI Harness — Requisito → Nodi del workflow → Pacchetto della capability

> **Integrato in MyCopilotHearness** (questa cartella è `Processi/Analisi/`). L'harness di analisi (agenti `NAI00..NAI05`) e l'agente di sviluppo (`My NAI Development`, skill `my-nai-sviluppo`) vivono in un unico repository, sotto la radice comune `Processi/`: il pacchetto della capability scritto da NAI04 in `Processi/Schede/<Nome>/` e **chiuso con l'analista** (fase F4b) è il contratto che l'agente di sviluppo legge, **solo dopo la firma** (L5). Formalismo, lint e schema sono quelli di `Processi/` (fonte unica di verità). Vedi [Integrazione con MyCopilotHearness](#6-integrazione-con-mycopilothearness) più sotto.

Harness agentico per **GitHub Copilot in VS Code** che analizza un requisito aziendale, lo scompone in un workflow di nodi di **soli cinque tipi** (**I** interpretazione, **R** ragionamento, **D** deterministico, **H** human in the loop, **E** esecutivo), mappa sul `CodeBase/` .NET/C# gli strumenti di dominio (chiamate al backend) usati da quei nodi e produce il pacchetto di scheda della capability per l'agente di sviluppo, portandolo con l'analista fino a «pronta per la firma». Gli strumenti di dominio nuovi o modificati ricevono inoltre specifiche tecniche supplementari. Il rapporto elenca gli strumenti di dominio esistenti, mancanti e dubbi, e un workflow di chiamate con i punti human in the loop. Il pacchetto non è firmato dagli agenti: l'analista lo firma con `/NAI-P-Firma` (`Processi/Strumenti/scheda_lint.py --sign`).

> Evoluzione del sistema v1 "CreditAgent" (decompositore + catalog matcher + catalogo delle funzioni). Mantenuti: regole di scomposizione, esiti dell'abbinamento, regola anti-duplicazione, output Mermaid. Novità: ricerca nel codice della CodeBase, catalogo persistente delle operazioni con i percorsi nel codice, HITL-3 obbligatorio, specifiche tecniche, stato della sessione, nomi di file deterministici, pattern di codice con auto-miglioramento, modello a nodi I/R/D/H/E e pacchetto della capability.

### Tipi di nodo
| Tipo | Nome | Ruolo | Regola vincolante |
|---|---|---|---|
| **I** | Interpretazione (AI) | comprende il messaggio / la cronologia della chat dell'operatore; restituisce dati strutturati | include il proprio verificatore in codice; nessuno strumento |
| **R** | Ragionamento (AI) | raccoglie informazioni in sola lettura seguendo le regole di dominio e propone una soluzione motivata | solo strumenti di lettura |
| **D** | Deterministico (codice) | verifica, calcola, legge tramite API in sola lettura, instrada | sceglie ogni ramo; nessun modello, nessuna scrittura |
| **H** | Human in the loop | si ferma per una conferma, un'integrazione o una scelta | `kind`: approval / choice / text / data / wait |
| **E** | Esecutivo | foglia: scrittura tramite API, email | sempre dopo un H `approval`; idempotente, rivalidato |

Solo D, R ed E chiamano il backend: i loro **strumenti di dominio** sono ciò che viene cercato in `CodeBase/` e catalogato. I nodi I e H, e i nodi D senza chiamata al backend, non vengono mai catalogati.

## 1. Architettura

```mermaid
flowchart LR
    U(["User"]) -->|requirement| O["NAI00 Orchestrator"]
    O --> A1["NAI01 Requirement Analyst"]
    A1 -->|HITL-1 questions| U
    A1 --> A2["NAI02 CodeBase Explorer"]
    A2 -->|HITL-P pattern proposals| U
    A2 -->|HITL-D draft report| A5d["NAI05 draft mode"]
    A5d -->|02-draft-report.md| U
    A2 --> A3["NAI03 Catalog Matcher"]
    A3 -->|HITL-2 doubts| U
    A3 -->|HITL-3 verify methods| U
    A3 --> KB[("KnowledgeBase<br/>Operation Catalog")]
    A3 --> A4["NAI04 Spec Writer"]
    A4 --> PKG[("Processi/Schede/Nome<br/>pacchetto della capability")]
    A4 -->|F4b HITL-S domande di chiusura| U
    A4 --> OUT[("Processi/Analisi/Output/Slug<br/>specifiche API + rapporto")]
    A4 --> A5["NAI05 Workflow & Report"]
    A5 --> OUT
    PKG -->|firma /NAI-P-Firma + /NAI-P-Handoff| DEV["My NAI Development"]
    A2 -.sola lettura.-> CB[("CodeBase .NET / C#")]
```

| Fase | Agente | Output principale | Gate |
|---|---|---|---|
| F0 Impostazione | NAI00 | sessione, `state.json` | G0 harness + CodeBase pronti |
| F1 Requisito | NAI01 | `01-clarifications.md`, `01-operations.md`, `01-capability-context.md` | G1 requisito e contesto della capability chiari (HITL-1) |
| F2 Ricerca nel codice | NAI02 | `02-inventory.tsv`, `02-code-candidates.md`, `02-pattern-proposals.md` | G2 candidati con evidenza (HITL-P) |
| F2b Rapporto in bozza | NAI05 (modalità bozza) | `02-draft-report.md` | G2b la bozza copre ogni nodo, **HITL-D chiuso** |
| F3 Abbinamento | NAI03 | `03-matching.md`, aggiornamento del catalogo | G3 HITL-2 chiuso + **HITL-3 approvato** |
| F4 Capability + specifiche | NAI04 | `Processi/Schede/<Capability>/<Capability>.scheda.md`, `instructions/`, `mock/`, più `Processi/Analisi/Output/<Slug>/NAI-Spec_*.md` | G4 pacchetto in bozza sottoposto a lint, una specifica per ogni strumento di dominio nuovo/modificato, scheda non firmata |
| **F4b Chiusura della scheda** | NAI04 (modalità chiusura) | `04-closure-plan.md`, `04-closure-report.md`; scheda, `instructions/`, `mock/` completati | G4b `meta.level: L4` con lint a codice 0, nessuna domanda `generazione` aperta, un finto per strumento, **HITL-S chiuso** (massimo 3 giri) |
| F5 Rapporto | NAI05 | `Processi/Analisi/Output/<Slug>/NAI-Report_*.md` | G5 rapporto completo (con la chiusura), workflow coerente |
| F6 Chiusura | NAI00 | `state.json` completato | — |
| Firma | analista | `/NAI-P-Firma` → `meta.status: pronta`, `signed_*` | L5: lint senza errori |
| Passaggio | analista | `/NAI-P-Handoff` → parametri per `My NAI Development` | scheda L5 con pacchetto completo |

**Perché F4b.** L'agente di sviluppo (passo S0) accetta solo schede L5. La bozza di F4 è L0: ha nodi e contratti ma non gli strumenti finti, gli scenari eseguibili, il blocco `steps` e le risposte dell'analista alle domande bloccanti. F4b le chiude con l'analista, guidata dal lint e senza inventare nulla (metodo: `NAI-S-SheetClosure`).

## 2. Struttura delle cartelle

Il ciclo di vita di una capability sta sotto un'unica radice, `Processi/`; script e agenti usano percorsi relativi alla radice del repository `MyCopilotHearness`:

```
MyCopilotHearness/
├─ .github/
│  ├─ copilot-instructions.md · AGENTS.md (radice)   regole globali, MyCopilotHearness + NAI (sempre attive)
│  ├─ agents/        NAI00..NAI05-A-*.agent.md  (+ my-nai-development, my-semantic-map)
│  ├─ prompts/       NAI-P-*.prompt.md  (/NAI-P-Analyze, /NAI-P-Resume, /NAI-P-Status, /NAI-P-ScanCodeBase, /NAI-P-CatalogReview, /NAI-P-Chiusura, /NAI-P-Firma, /NAI-P-Handoff)
│  ├─ instructions/  NAI-I-*.instructions.md (CodeBase in sola lettura, catalogo, artefatti, file dell'harness)
│  └─ skills/        NAI-S-*/SKILL.md (+ scripts/, templates/)  (+ my-nai-sviluppo, my-parquet-profile)
├─ CodeBase/         codice .NET / .NET Core C# da analizzare (sola lettura, NON versionato: copialo o collegalo in locale)
└─ Processi/
   ├─ Analisi/       ANALISI (harness NAI)
   │  ├─ KnowledgeBase/   NAI-OperationCatalog.md (+ .counter), NAI-CodePatterns.md, NAI-HarnessChangeLog.md
   │  ├─ Input/           requisiti forniti dall'utente (sola lettura, non versionati)
   │  ├─ Output/          <Slug>/ rapporti e specifiche delle API (versionati)
   │  ├─ WorkFile/        <SessionId>/ state.json e file intermedi (non versionati)
   │  └─ Readme.md · QuickGuide.md · NAI-DesignQA.md (questa documentazione)
   ├─ Schede/<Nome>/  CONSEGNA: pacchetti di capability (scritti da NAI04, chiusi in F4b, firmati dall'analista)
   ├─ Generazioni/    SVILUPPO: rapporti e codice dell'agente di sviluppo
   ├─ Scheda-Capability.md · Strumenti/   formalismo, lint e schema (fonte unica di verità)
   └─ Cataloghi/<dominio>/   cataloghi delle API di prodotto per dominio
```

| Cartella | Contenuto | Chi scrive | Versionata |
|---|---|---|---|
| `.github` | componenti dell'harness | manutentori (gli agenti NAI solo dopo HITL-P) | Sì |
| `CodeBase` | codice da cui si ricava la conoscenza | — (sola lettura) | No (ignorata da git; copia separata dei repository del codice) |
| `Processi/Analisi/KnowledgeBase` | catalogo delle operazioni, pattern di codice appresi, registro delle modifiche all'harness | agenti (NAI02 dopo HITL-P, NAI03 dopo HITL-3) | Sì |
| `Processi/Analisi/Input` | requisiti `NAI-Req_<Slug>.md` | utente | No |
| `Processi/Analisi/Output` | rapporti e specifiche delle API per requisito | agenti (NAI04, NAI05) | Sì |
| `Processi/Analisi/WorkFile` | stato della sessione e file intermedi | tutti gli agenti | No |
| `Processi/Schede` | pacchetti di capability (scheda, istruzioni, finti) | NAI04 (nuovo pacchetto e chiusura) · analista (revisione, firma) | Sì |
| `Processi/Generazioni` | rapporti e codice generato | agente di sviluppo | Sì |
| `Processi/` (resto) | formalismo, lint, cataloghi delle API, ADR | analista / manutentori (gli agenti NAI solo in lettura) | Sì |

## 3. Artefatti

| Artefatto | Formato | Nome | Modello | Agente |
|---|---|---|---|---|
| Rapporto del requisito | md | `Processi/Analisi/Output/<Slug>/NAI-Report_<Slug>_<ts>.md` | `NAI-S-ReportAndWorkflow/templates/NAI-Report.template.md` | NAI05 |
| Pacchetto della capability | md + istruzioni + finti YAML | `Processi/Schede/<Name>/<Name>.scheda.md` con `instructions/`, `mock/` (nessun timestamp: la scheda riporta `meta.version`; una cartella esistente non viene mai sovrascritta senza chiedere) | `NAI-S-TechnicalSpec/templates/NAI-Capability.template.md` (+ modelli `NAI-Instruction-*`, `NAI-Mock-*`) | NAI04 |
| Specifica tecnica (strumento di dominio nuovo / modificato) | md | `Processi/Analisi/Output/<Slug>/NAI-Spec_<OPnnnn>_<name>_<ts>.md` | `NAI-S-TechnicalSpec/templates/NAI-TechnicalSpec.template.md` | NAI04 |
| Catalogo delle operazioni | md | `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` | — | NAI03 |
| File di analisi | md / tsv | `Processi/Analisi/WorkFile/<SessionId>/0n-*.md` (`04-closure-plan.md`, `04-closure-report.md` per la chiusura) | formato nelle skill (§format) | NAI01–NAI04 |
| Rapporto in bozza (fine F2) | md | `Processi/Analisi/WorkFile/<SessionId>/02-draft-report.md` | `NAI-S-ReportAndWorkflow/templates/NAI-Report-Draft.template.md` | NAI05 (modalità bozza) |
| Registro di abbinamento e HITL-3 | md | `Processi/Analisi/WorkFile/<SessionId>/03-matching.md` | `NAI-S-CatalogManagement` §7 | NAI03 |
| Stato della sessione | json | `Processi/Analisi/WorkFile/<SessionId>/state.json` | `NAI-S-FileFactory/templates/state.template.json` | tutti |

**Identificatori e timestamp**: generati solo da script (`NAI-S-FileFactory`, `NAI-S-CatalogManagement`). Timestamp `yyyyMMddHHmmssfffffff` (precisione massima), creazione atomica con create-new, suffisso `_NN` in caso di collisione. Gli ID delle operazioni `OPnnnn` provengono da un contatore con lock, mai riutilizzati.

## 4. Standard di denominazione

| Tipo | Schema | Esempio |
|---|---|---|
| Agente | `NAI<nn>-A-<Name>.agent.md` (00 = orchestratore) | `NAI00-A-Orchestrator.agent.md` |
| Prompt | `NAI[nn]-P-<Name>.prompt.md` | `NAI-P-Analyze.prompt.md` |
| Istruzione | `NAI-I-<Name>.instructions.md` | `NAI-I-CodeBaseReadOnly.instructions.md` |
| Skill | `NAI-S-<Name>/SKILL.md` | `NAI-S-DotNetCodeDiscovery/SKILL.md` |
| Output | vedi §3 | `NAI-Spec_OP0007_calculate_installment_plan_202610211046224567890.md` |

## 5. Scelte di progettazione
- **Modello dei nodi**: solo I, R, D, H, E. I rami sono sempre scelti dai nodi D; i cicli sono cicli con un limite; un E è sempre preceduto da un H `approval`. L'unità del catalogo è lo **strumento di dominio**, non il nodo.
- **Classificazione**: esiti interni `MATCH` / `MATCH_PARTIAL` / `EXTENSION_PROPOSED` / `NO_MATCH` (dalla v1) mappati sulle categorie del rapporto esistenti / non trovati (specifica) / dubbi e sullo stato dello strumento nella scheda `existing` / `change` / `new` / `unknown`.
- **Stati del catalogo**: `verified`, `to_implement`, `doubtful` (+ `withdrawn`). Gli agenti scrivono direttamente il catalogo, ma solo dopo HITL-3.
- **Percorso dell'operazione**: `Manager: Ns.Class.Method` · `API: VERB route` (+ Controller) · `Service: Ns.Class.Method`, sempre con `Source: file:line`.
- **Auto-miglioramento**: i pattern di codice scoperti da NAI02 diventano proposte; l'utente le approva (HITL-P); le modifiche vengono registrate.
- **Nessun server MCP** in questa versione (nessun `.vscode/mcp.json`).
- Decisioni di progettazione e Q&A che le hanno prodotte: `NAI-DesignQA.md` (stessa cartella).

## 6. Integrazione con MyCopilotHearness
- **Un solo repository, tre stadi.** Analisi (NAI00–NAI05, prompt `/NAI-P-*`, comprese la chiusura F4b e la firma) → pacchetto della capability in `Processi/Schede/<Nome>/` → sviluppo (agente `My NAI Development`, skill `my-nai-sviluppo`), come progettato in `Processi/Harness-Due-Agenti.md` (NAI_Analysis_Agent = questa pipeline; NAI_Development_Agent = `my-nai-development`). Il collegamento è esplicito: `/NAI-P-Firma` → `/NAI-P-Handoff` → pulsante di handoff di NAI00 verso `My NAI Development`; se lo sviluppo trova una scheda non L5 (passo S0) rimanda a `/NAI-P-Chiusura` o `/NAI-P-Firma`.
- **Lingua**: tutti gli artefatti dell'analisi sono in **italiano**; restano in inglese identificatori, chiavi YAML, percorsi, codice e il ramo `en` dei testi per l'operatore della scheda (regola comune C2).
- **Formalismo, lint, schema: una sola copia**, in `Processi/` (`Scheda-Capability.md`, `Strumenti/scheda_lint.py`, `Strumenti/scheda-capability.schema.json`). Le copie conservate in precedenza nell'harness autonomo (`Input/Modifiche/`) erano più vecchie e non vengono più usate. Il modello della capability (`NAI-Capability.template.md`) segue il formalismo corrente (regole comuni C1–C4: `asks_input`, `follow_up`, `steps`, testi per cultura).
- **Due cataloghi, due scopi — non fonderli**: `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` registra le operazioni trovate **nel codice** (`CodeBase/`, con evidenza `file:line` e un ciclo di vita `verified` / `to_implement` / `doubtful`); `Processi/Cataloghi/<domain>/catalogo.md` registra le **API di prodotto per dominio** che le schede usano come strumenti (firma, stato, `verified` rispetto all'endpoint reale). Il campo `api` dello strumento della scheda è l'`OPnnnn` del primo, `meta.domain_catalog` punta al secondo. Vedi `Processi/Cataloghi/README.md`.
- **Eccezione sui nomi**: i componenti NAI mantengono i loro nomi `NAI*` (NAI00-A-…, NAI-S-…, NAI-P-…, NAI-I-…) invece del prefisso `my-` degli strumenti personali, perché i nomi sono richiamati da ogni artefatto e script dell'harness.
- **Esegui gli script e i prompt dalla radice del repository** (`C:\MyCopilotHearness`): tutti i percorsi (`Processi/Analisi/KnowledgeBase/`, `Processi/Analisi/Output/`, `Processi/Analisi/WorkFile/`, `CodeBase/`, `Processi/`) sono relativi a essa.
- **`CodeBase/` non è versionata**: dopo aver clonato il repository copia (o collega) in `CodeBase/` il codice da analizzare. Senza di essa NAI02/NAI03 lavorano solo sul catalogo (NAI00 lo segnala in F0).
- **Storico**: rapporti, specifiche delle API, file di sessione e requisiti delle analisi svolte con l'harness autonomo (`C:\NAI-Analisi`) non sono stati migrati; il catalogo (`Processi/Analisi/KnowledgeBase/`) sì.
