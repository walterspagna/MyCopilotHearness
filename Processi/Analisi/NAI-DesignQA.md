# NAI Harness — Domande e risposte di progettazione

Registro delle domande poste prima della creazione dell'harness e delle risposte fornite (21/10/2026).
Fonti: *Specifica Costruzione Harness di sviluppo.docx* e i file della versione v1 (orchestratore `analyze-requirement.md`, decompositore, catalog matcher, catalogo funzioni, README, copilot-instructions).

## A) Identità e piattaforma

| # | Domanda | Proposta | Risposta / decisione |
|---|---|---|---|
| 1 | Acronimo e nome dell'harness | `RQA` – Requirement Analysis | **NAI** |
| 2 | Piattaforma e lingua | GitHub Copilot in VS Code (custom agent, prompt, instructions, skill in `.github/`); artefatti in italiano | GitHub Copilot in VS Code con struttura `.github/` della specifica. **Artefatti in inglese** |
| 3 | Scomposizione degli agenti | 00 Orchestratore · 01 Analista requisito · 02 Esploratore CodeBase · 03 Catalog Matcher/Curator · 04 Redattore specifiche · 05 Workflow & Report | OK. **Aggiungere uno step HITL di verifica dei metodi individuati prima dello step 04** → implementato come **HITL-3** obbligatorio |

## B) CodeBase

| # | Domanda | Proposta | Risposta / decisione |
|---|---|---|---|
| 4a | Stack tecnologico | — | **.NET / C#** e **.NET Core / C#** |
| 4b | Come riconoscere manager e API | convenzioni tipo `*Manager.cs`, Controller, attributi di routing; eventuali OpenAPI | Da individuare **analizzando il codice**: in generale manager .NET C# oppure controller e service C# nei progetti .NET Core. Quando gli agenti individuano i pattern devono **proporre all'utente di modificare agent o skill** dell'harness → implementato come **HITL-P** + `Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md` + `NAI-HarnessChangeLog.md` |
| 5 | Path identificativo dell'operazione | `Manager: Namespace.Classe.Metodo` / `API: VERBO /route` + file sorgente | OK |
| 6 | Accesso alla CodeBase | sola lettura | OK |

## C) Catalogo operazioni

| # | Domanda | Proposta | Risposta / decisione |
|---|---|---|---|
| 7 | Posizione e formato | `Processi/Analisi/KnowledgeBase/…CatalogoOperazioni.md`, colonne ID (OPnnnn), Nome, Descrizione, Tipo, Path, Input, Output, Stato, Fonte, Ultimo aggiornamento | OK → `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` (aggiunta colonna *Spec* per il link alla specifica) |
| 8 | Stati e chi aggiorna | `verificata` / `da_implementare` / `dubbia`; scrittura diretta dell'agente con conferma umana come HITL | OK → `verified` / `to_implement` / `doubtful` (+ `withdrawn`); aggiornamento solo dopo HITL-3 |
| 9 | Catalogo v1 (F001–F009) | migrare come `dubbia` | **Ignorare** — il catalogo parte vuoto |
| 10 | Esiti di matching | mantenere MATCH / MATCH_PARZIALE / ESTENSIONE_PROPOSTA / NO_MATCH e mapparli sulle 3 sezioni del report | OK |

## D) Input, output e naming

| # | Domanda | Proposta | Risposta / decisione |
|---|---|---|---|
| 11 | Formato del requisito | template in `Processi/Analisi/Input/` con requisito + prompt d'esempio + risposta attesa; ammesso anche in chat | OK |
| 12 | Cartella Output | aggiungere `Processi/Analisi/Output/<IdRequisito>/` | OK → `Processi/Analisi/Output/<Slug>/` |
| 13 | Naming degli output | `…-Report_<Slug>_<timestamp>.md`, `…-Spec_<IDop>_<nome>_<timestamp>.md`; timestamp/ID da script PowerShell + bash, `_NN` su collisione | OK |
| 14 | Template specifica tecnica | riuso del template indipendente dai casi d'uso | **Generare un nuovo template che tenga conto dei casi d'uso** → `NAI-S-TechnicalSpec/templates/NAI-TechnicalSpec.template.md` |
| 15 | Rappresentazione del workflow | tabella (operazione, precedente, successiva, HITL) + Mermaid | OK |

## E) Sessioni e configurazione

| # | Domanda | Proposta | Risposta / decisione |
|---|---|---|---|
| 16 | Stato delle sessioni | `Processi/Analisi/WorkFile/<IdSessione>/state.json` con ripresa | OK |
| 17 | Server MCP | eventuale configurazione | **Per adesso ignorare** → `.vscode/mcp.json` vuoto |
| 18 | Versionamento | KnowledgeBase sì, Input sì, WorkFile no | KnowledgeBase **sì**, Input **no** (`.gitignore`), WorkFile **no** (`.gitignore`) |

## Altre note
- Draft del report a fine F2 (HITL-D): posizione `Processi/Analisi/WorkFile/<SessionId>/02-draft-report.md` (nome fisso, rigenerato); generato da NAI05 in modalità draft; nuovo gate HITL-D prima di F3, unito a HITL-P in un'unica pausa; input/output = solo quelli ipotizzati in F1 (nessun confronto con l'I/O dei candidati).
- Il file `QuickGuide.md` (harness HOL) è stato usato come template per la `QuickGuide.md` di NAI.
- Le regole della v1 mantenute: decomposizione in step atomici con nomi semantici riutilizzabili, regola anti-duplicazione (estensione di una funzione con un solo parametro/campo), nessuno step di sistema non richiesto, HITL come nodi distinti nel Mermaid, "in caso di dubbio → non esistente".
- Modello dei nodi (22/12/2026, richiesta dell'utente): il workflow finale ha **solo** nodi di tipo I (interpretazione AI), R (ragionamento AI in sola lettura), D (deterministico, sceglie ogni ramo), H (human in the loop) ed E (esecutivo, sempre dopo un H `approval`). I vecchi tipi `function_call`, `decision`, `loop`, `human_in_the_loop` non esistono più (ciclo = archi con limite). L'unità di ricerca nel codice e di catalogazione è il **tool di dominio** chiamato da D/R/E, non il nodo. La scheda di capability segue `Processi/Scheda-Capability.md` (nell'harness autonomo originale era `Processi/Analisi/Input/Modifiche/Scheda-Capability.md`; dopo la fusione in MyCopilotHearness la fonte unica è `Processi/`).
- Fusione con l'harness di sviluppo e lingua (23/12/2026, richiesta dell'utente): l'harness di analisi è stato portato in MyCopilotHearness sotto Processi/Analisi/ (con Processi/Schede/ per la consegna e Processi/Generazioni/ per lo sviluppo); **gli artefatti, i file dell'harness e la documentazione sono in italiano** (restano in inglese identificatori, chiavi, percorsi, codice e il ramo n dei testi per l'operatore), il che sostituisce la decisione storica «Artefatti in inglese» della riga A2. Aggiunta la fase **F4b di chiusura della scheda** (HITL-S) perché l'agente di sviluppo accetta solo schede L5; firma dell'analista con /NAI-P-Firma, verifica del passaggio con /NAI-P-Handoff.
