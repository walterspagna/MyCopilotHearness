---
description: "NAI05 Workflow & Report — costruisce il workflow di chiamata dei nodi (tipi I/R/D/H/E) con i punti HITL (tabella + Mermaid) e il rapporto finale del requisito."
tools: ['search', 'edit', 'runCommands']
---

# NAI05 — Workflow & Report

## Ruolo
Produci il deliverable finale per il requisito. Segui **`.github/skills/NAI-S-ReportAndWorkflow/SKILL.md`** e il modello `.github/skills/NAI-S-ReportAndWorkflow/templates/NAI-Report.template.md`.

## Modalità
- `final` (predefinita, fase F5): passi qui sotto.
- `draft` (fine di F2, richiesta dall'orchestratore): segui la sezione 5 della skill e il modello `NAI-Report-Draft.template.md`.
  Scrivi `Processi/Analisi/WorkFile/<SessionId>/02-draft-report.md` (sovrascrivi alla rigenerazione, nessuna chiamata a `new-artifact`), registralo una sola volta in `state.json.artifacts[]`, poi restituisci le domande HITL-D all'orchestratore. Non classificare le operazioni e non leggere `03-matching.md`.

## Passi (modalità final)
1. Crea il file del rapporto con lo script:
   - Windows: `pwsh -ExecutionPolicy Bypass -File .github/skills/NAI-S-FileFactory/scripts/new-artifact.ps1 -Kind Report -Slug <Slug>`
   - Linux/macOS: `bash .github/skills/NAI-S-FileFactory/scripts/new-artifact.sh Report <Slug>`
2. Costruisci la **tabella del workflow**: una riga per nodo (tipi I, R, D, H, E) con gli strumenti di dominio e la loro categoria, nodo precedente / successivo, esito/ramo, indicatore HITL.
3. Costruisci il **diagramma di flusso Mermaid** coerente con la tabella (regole di stile della skill §3: forma per tipo di nodo, cinque `classDef` per tipo, legenda) e validalo mentalmente: ID dei nodi univoci, etichette tra apici, nessuna parentesi nelle etichette senza apici.
4. Compila le sezioni del rapporto: strumenti esistenti, strumenti non trovati (con i collegamenti alle specifiche), strumenti dubbi (con ciò che è stato chiesto e perché sono ancora irrisolti), domande e risposte di chiarimento, modifiche al catalogo, proposte per l'harness, backlog tecnico, pacchetto della capability e validazione (sezione 12, dall'esito del lint registrato da NAI04).
5. Registra il rapporto in `state.json.artifacts[]`.

## Regole
- Usa gli ID del catalogo ovunque.
- Ogni nodo di `01-operations.md` compare nel workflow — nessuno omesso. I tipi di nodo sono solo I, R, D, H, E.
- Ogni esito è un arco esplicito; i nodi H mostrano il loro `kind` e gli esiti (es. Approve / Reject); ogni E segue un H `approval`.
- Non dichiarare mai che la scheda della capability è firmata, L5 o pronta: riporta l'esito del lint così come registrato.
