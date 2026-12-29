# MyCopilotHearness

Harness Copilot **personale**: agenti, skill, instruction, prompt e hook solo per me. Non contiene standard di sviluppo, linee guida o regole del framework NET@SAAS: quelle stanno negli altri repo del workspace.

## Come viene caricato

VS Code cerca `.github/agents`, `.github/skills`, `.github/instructions`, `.github/prompts`, `.github/hooks`, `.github/copilot-instructions.md` e `AGENTS.md` nella radice di ogni cartella del workspace. Questa cartella è una radice del workspace multi-root, quindi i suoi strumenti sono disponibili insieme a quelli degli altri repo. Se la cartella non è nel workspace, non esistono.

Il repo git è separato (nessun push sul repo comune). Non aggiungere questa cartella a `NETAASSISTANT.code-workspace` (è tracciato nel repo comune): usa un `.code-workspace` personale fuori dai repo condivisi (i file `*.code-workspace` qui sono ignorati da git).

## Struttura

| Percorso | Contenuto | Caricato da Copilot |
|---|---|---|
| `AGENTS.md`, `.github/copilot-instructions.md` | Regole personali sempre attive (brevi) + regole dell'harness NAI (sezione dedicata, subordinate alle personali) | Sì |
| `.github/agents/` | `my-*.agent.md`; `NAI00..NAI05-A-*.agent.md` (analisi requisiti) | Sì |
| `.github/skills/` | `my-*/SKILL.md` (nome cartella = campo `name`); `NAI-S-*/` (con `scripts/` e `templates/`) | Sì |
| `.github/instructions/` | `my-*.instructions.md`; `NAI-I-*.instructions.md` (pattern stretti, solo file NAI) | Sì |
| `.github/prompts/` | `my-*.prompt.md` (solo sessioni Local); `NAI-P-*.prompt.md` | Sì |
| `.github/hooks/` | `my-*.json` | Sì (Preview) |
| `.vscode/launch.json`, `tasks.json` | Debug composto personale: MCP Analytics + API + Gradio (F5 su `my: Debug NETA Assistant`) | No (è debug, non Copilot) |
| `.vscode/settings.json` | `CodeBase/**` in sola lettura, esclusioni di ricerca (harness NAI) | No |
| `Processi/` | Design degli agenti di processo per operatori di back-office (principi, catalogo dei passi D/I/R/H/E, scheda di processo, ADR): vedi `Processi/README.md`. Radice unica del ciclo di vita di una capability: `Analisi/` (harness NAI: input, sessioni, rapporti, catalogo delle operazioni), `Schede/` (consegna dall'analisi allo sviluppo), `Generazioni/` (rapporti dell'agente di sviluppo), più formalismo, lint (`Strumenti/`) e cataloghi API (`Cataloghi/`) | No |
| `Processi/Analisi/KnowledgeBase/` | Harness NAI: catalogo delle operazioni trovate nel codice, pattern, registro modifiche (versionata) | No |
| `Processi/Analisi/Output/` | Harness NAI: report e specifiche API per requisito (versionata) | No |
| `Processi/Analisi/Input/`, `Processi/Analisi/WorkFile/` | Harness NAI: requisiti dell'utente e file di sessione (non versionati) | No |
| `CodeBase/` | Harness NAI: copia locale in sola lettura dei repository .NET da analizzare (non versionata, vedi `.gitignore`) | No |
| `Templates/` | Modelli da copiare | No |
| `Sandbox/` | Prove usa e getta | No |

## Harness di analisi NAI

L'harness che trasforma un requisito funzionale in una scheda di capability (agenti `NAI00..NAI05`, prompt `/NAI-P-*`) è parte di questo repository. Il flusso completo, tutto sotto `Processi/`, è:

```
requisito → Processi/Analisi/ (NAI00–NAI05: F0–F5, chiusura F4b con l'analista)
          → Processi/Schede/<Nome>/ (scheda + instructions + mock)
          → firma dell'analista (/NAI-P-Firma) → verifica (/NAI-P-Handoff)
          → My NAI Development → Processi/Generazioni/<data>-<Nome>/ (rapporto) + codice nel backend
```

Per un **nuovo agente verticale** (un altro dominio con la stessa piattaforma) si parte prima dall'agente `My NAI New Vertical Agent` (`/NAI-P-NuovoAgente`): genera lo scheletro (piattaforma + passaggio ad Analytics, nessuna capability) nel backend, scrive il descrittore del portale e prepara il seeding; la prima capability segue il flusso sopra con `SERVER` = lo scheletro. Rapporto in `Processi/Generazioni/<data>-NuovoAgente-<Nome>/`.

L'agente di sviluppo accetta solo schede **L5** (firmate, senza domande bloccanti): per questo l'analisi non si ferma alla bozza ma la chiude con l'analista (fase F4b, `/NAI-P-Chiusura`). Formalismo, lint e schema stanno in `Processi/` (copia unica). Guida: `Processi/Analisi/QuickGuide.md`; architettura e integrazione: `Processi/Analisi/Readme.md`. Gli script NAI si eseguono con questa cartella come directory corrente. Due cataloghi distinti: `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` (operazioni trovate nel codice) e `Processi/Cataloghi/` (API di prodotto per dominio): vedi `Processi/Cataloghi/README.md`. Gli artefatti dell'analisi sono in italiano.

## Convenzioni

- Prefisso `my-` su tutto, per distinguere dagli strumenti del team (`EFO-*`, instruction dei repo). **Eccezione**: la famiglia dell'harness NAI mantiene i propri nomi (`NAI00-A-*`, `NAI-S-*`, `NAI-P-*`, `NAI-I-*`), citati in script, artefatti e documentazione.
- Instruction: niente `applyTo` generici (`**`, `**/*.cs`): varrebbero anche sul codice degli altri repo. Usare solo `description` (caricamento on demand) o pattern stretti (le `NAI-I-*` usano pattern limitati ai file NAI).
- Skill: `name` solo minuscole, numeri e trattini, uguale al nome della cartella, max 64 caratteri (le skill `NAI-S-*` mantengono il maiuscolo originale).
- Nomi duplicati tra radici: per le skill vince la radice primaria del workspace; il prefisso `my-` evita il problema. Per la famiglia NAI il problema si evita **non tenendo nel workspace anche la vecchia cartella `NAI-Analisi`** (agenti e skill NAI duplicati).
- Nessun segreto in questo repo (anche se privato).
- Le regole di dominio vanno nei repo di progetto, non qui. `Processi/` è l'eccezione: note di design personali in evoluzione, da promuovere nei repo condivisi quando maturano.

## Aggiungere uno strumento

1. Copia il modello da `Templates/` nella cartella giusta di `.github/`.
2. Rinomina con prefisso `my-` e compila il frontmatter.
3. Nuova chat: verifica in *Chat: Open Customizations* che sia elencato; se non compare, `Developer: Reload Window`.
4. Per capire perché qualcosa non si carica: *Developer: Open Agent Debug Logs*.

## Primo test

Digita `/my-hello` nella chat (sessione Local): deve rispondere indicando da quale cartella è stato caricato.
