# MyCopilotHearness

Questa cartella è un harness Copilot personale, non un'applicazione.

- Modifica solo file di questa cartella; non toccare le altre cartelle del workspace.
- Ogni nuovo strumento ha prefisso `my-` e segue i modelli in `Templates/`. Eccezione: la famiglia NAI (analisi requisiti, vedi sotto) mantiene i nomi `NAI*`.
- Qui non vanno regole di dominio, standard del framework o segreti. Unica eccezione: `Processi/` contiene note di design personali sugli agenti di processo (non standard NET@SAAS, non linee guida del team), da promuovere ai repository condivisi quando maturano.
- Prima di scrivere frontmatter, verifica la sintassi corrente nella documentazione ufficiale di VS Code.
- Non fare commit né push senza chiedere.
- **Due tipi di ritocco** (decisione del 18/12/2026): un ritocco **spot** su un punto preciso si fa direttamente sul codice e genera uno **scostamento dalla scheda**, che si annota nel documento del progetto (da riportare nella scheda alla prossima versione); un ritocco **generale** lo dice l'utente nella richiesta e deve valere per tutte le capability: si mette a fattor comune (regola in `Processi/Scheda-Capability.md` §3.2.2, piattaforma, skill dell'agente di sviluppo) e non si ripete in ogni scheda. Regole comuni finora: C1 (continuazione delle richieste di informazioni), C2 (cultura dell'utente: testi da chiavi it/en), C3 (passi della chat, `workflowSteps`) e C4 (seguito di una risposta: «E XYZ999?» riprende dalla richiesta precedente ciò che manca).

# Harness NAI — contesto minimo per gli agenti

**Harness**: NAI — requisito funzionale → nodi di workflow (I, R, D, H, E) + strumenti di dominio → abbinamento al codice e al catalogo → pacchetto della scheda di capability **chiuso con l'analista** + specifiche API supplementari + rapporto. Il pacchetto è scritto in `Processi/Schede/<Nome>/` e letto dall'agente di sviluppo `my-nai-development`, che accetta solo schede **firmate (L5)**.
**Piattaforma**: agenti personalizzati di GitHub Copilot in VS Code. **Lingua degli artefatti**: italiano (restano in inglese identificatori, chiavi, percorsi, codice e il ramo `en` dei testi per l'operatore).
**Stack di CodeBase**: .NET Framework / C# (Manager) e .NET Core / C# (Controller + Service). `CodeBase/` è una copia locale, non versionata.
**Tipi di nodo (solo questi)**: **I** interpretazione (AI) · **R** ragionamento (AI, sola lettura) · **D** deterministico (codice, sceglie ogni ramo) · **H** human in the loop · **E** esecutivo (scrittura, sempre dopo un H `approval`).

## Agenti
| ID | Agente | Fase |
|---|---|---|
| NAI00 | Orchestrator | coordina F0–F6, custodisce gate e HITL |
| NAI01 | RequirementAnalyst | chiarimenti + contesto della capability + scomposizione in nodi I/R/D/H/E e strumenti di dominio |
| NAI02 | CodeBaseExplorer | cerca in `CodeBase/` i manager / controller / service candidati per ogni strumento di dominio |
| NAI03 | CatalogMatcher | abbina strumenti di dominio, catalogo e codice, classifica, aggiorna il catalogo dopo HITL-3 |
| NAI04 | SpecWriter | scheda, istruzioni e finti (F4); **chiusura della scheda con l'analista (F4b, HITL-S)**; specifica supplementare per ogni strumento nuovo o da modificare; esegue il lint |
| NAI05 | WorkflowReporter | bozza del rapporto a fine F2 (HITL-D), poi tabella del workflow, diagramma Mermaid, rapporto finale |
| — | `my-nai-development` | sviluppo del codice di una capability dalla sua scheda firmata (fase successiva all'analisi) |
| — | `my-nai-new-vertical-agent` | creazione di un **nuovo agente verticale** (piattaforma + passaggio ad Analytics, nessuna capability) dallo scheletro del backend: chiede nomi e scelte, genera server, test e oracolo, scrive il descrittore del portale, prepara il seeding in modo propositivo (skill `my-nai-nuovo-agente`, prompt `/NAI-P-NuovoAgente`); precede lo sviluppo della prima capability |

Prompt: `/NAI-P-Analyze` (analisi completa), `/NAI-P-Resume`, `/NAI-P-Status`, `/NAI-P-ScanCodeBase`, `/NAI-P-CatalogReview`, `/NAI-P-Chiusura` (chiude una scheda già bozzata), `/NAI-P-Firma` (firma dell'analista), `/NAI-P-Handoff` (verifica del passaggio allo sviluppo), `/NAI-P-NuovoAgente` (nuovo agente verticale).

## Regole ferree (NAI)
1. `CodeBase/` e `Processi/Analisi/Input/` sono in sola lettura.
2. Id, timestamp e nomi di file vengono dagli script, mai dal modello.
3. Fermate obbligatorie a HITL-D (revisione della bozza del rapporto, prima di F3), HITL-3 (prima di NAI04) e HITL-S (domande di chiusura, F4b).
4. Sconosciuto = `doubtful`. Mai inventare operazioni, regole di business, limiti o dati (i dati dimostrativi si ricavano dall'esempio dell'analista).
5. I file dell'harness NAI cambiano solo dopo approvazione dell'utente (HITL-P).
6. I tipi di nodo sono solo I, R, D, H, E. Nessun agente firma una scheda: la firma è dell'analista (`/NAI-P-Firma`).
7. `Processi/` è in sola lettura per NAI, tranne il pacchetto di capability in `Processi/Schede/<Nome>/` scritto da NAI04 (mai sovrascrivere un pacchetto esistente senza chiedere).
8. Mai passare allo sviluppo una scheda che non sia L5: le lacune si chiudono in F4b.

Regole complete: `.github/copilot-instructions.md`. Uso: `Processi/Analisi/QuickGuide.md`. Architettura: `Processi/Analisi/Readme.md`. Formalismo e lint: `Processi/Scheda-Capability.md`, `Processi/Strumenti/`.
