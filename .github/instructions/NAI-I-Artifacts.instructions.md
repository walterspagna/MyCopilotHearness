---
applyTo: "Processi/Analisi/Output/**/NAI-*,Processi/Analisi/WorkFile/**/state.json,Processi/Analisi/WorkFile/**/0*.md"
description: "Convenzioni per i file di sessione NAI e gli artefatti di output."
---
- Lingua: italiano. Date `aaaa-mm-gg`. Nomi di nodi e di strumenti `snake_case`. ID del catalogo `OPnnnn`. I testi rivolti all'operatore e i file di istruzioni I/R di un pacchetto della capability usano le lingue dichiarate in `01-capability-context.md` (default it + en).
- I tipi di nodo del workflow sono solo `I`, `R`, `D`, `H`, `E`; gli id dei nodi sono `<Type><n>` (`I1`, `D1`, `R1`, `H1`, `E1`).
- I nomi dei file derivano solo dagli script FileFactory (`new-session`, `new-artifact`); non scrivere mai a mano i timestamp.
- Pacchetto della capability (`Processi/Schede/<Name>/`): `NAI-S-TechnicalSpec/templates/NAI-Capability.template.md` (scheda), `NAI-Instruction-*.template.md` (istruzioni), `NAI-Mock-*.template.mock.yaml` (finti). Le specifiche supplementari usano `NAI-TechnicalSpec.template.md`; i rapporti usano `NAI-S-ReportAndWorkflow/templates/NAI-Report.template.md`. Mantieni tutti i titoli. Non firmare mai una scheda né impostarla a `pronta`. Se `Processi/Schede/<Name>/` esiste già, chiedi all'utente prima di toccarla.
- `state.json` deve restare JSON valido; aggiungi agli array, non riscrivere la cronologia.
- Ogni riferimento al codice: percorso dell'operazione + `Source: CodeBase/<file>:<line>`.
- Bozza del rapporto (fine di F2): `Processi/Analisi/WorkFile/<SessionId>/02-draft-report.md`, modello `NAI-S-ReportAndWorkflow/templates/NAI-Report-Draft.template.md`, nome fisso (sovrascritto a ogni rigenerazione, senza script).
- Fatti sconosciuti: `DA VERIFICARE`, mai valori inventati.
- Mermaid: etichette tra apici, ID di nodo univoci, forma e `classDef` impostate per tipo di nodo dalla sezione 3 di NAI-S-ReportAndWorkflow (rapporto finale) o dalla sezione 5.3 (bozza).
