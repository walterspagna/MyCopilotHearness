---
name: NAI-S-ReportAndWorkflow
description: Come costruire il workflow delle chiamate dei nodi (tabella + Mermaid, solo nodi di tipo I/R/D/H/E) con i punti HITL e il rapporto finale del requisito (strumenti di dominio esistenti, non trovati, dubbi; stato del pacchetto della capability). Usato da NAI05.
---

# NAI-S-ReportAndWorkflow

## 1. Ingressi
`00-requirement.md`, `01-clarifications.md`, `01-capability-context.md`, `01-operations.md`, `03-matching.md`, `state.json`, catalogo, specifiche e pacchetto della capability in `Processi/Analisi/Output/<Slug>/`.

## 2. Tabella del workflow
Una riga per **nodo** di `01-operations.md` (solo tipi I, R, D, H, E), in ordine di esecuzione. Gli strumenti di dominio sono mostrati per nodo con ID di catalogo e categoria.

| Seq | Nodo | Nome | Tipo | Strumenti di dominio (ID · categoria) | Precedente | Successivo | Esito / ramo | HITL |
|---|---|---|---|---|---|---|---|---|
| 1 | I1 | interpret_installment_request | I | — | start | D1 / END | Ready / NeedsInput, OutOfScope, Unclear | no |
| 2 | D1 | get_customer_outstanding_balance | D | OP0002 · existing | I1 | R1 / END | Splittable / NothingDue, NotFound | no |
| 3 | R1 | propose_installment_plan | R | OP0004 · doubtful | D1 | D2 / END | Verified, Unverified / NoOutput | no |
| 4 | D2 | validate_installment_plan | D | — | R1 | H1 / R1 | Valid / Invalid (max_rounds 1) | no |
| 5 | H1 | confirm_installment_plan | H (approval) | — | D2 | E1 / END | Approve / Cancel | **sì** |
| 6 | E1 | create_installment_plan | E | OP0007 · not found (spec) | H1 | END | Saved, Conflict, Rejected, Unknown | no |

Categoria (per strumento): `existing` · `not found (spec)` · `extension (spec)` · `doubtful`; nodi senza strumento catalogato (I, H, D con `Tools: none`): `n/a`. Un nodo con più strumenti li elenca tutti.
Controlli di coerenza: ogni `Precedente`/`Successivo` esiste; **ogni esito di ogni nodo porta a un nodo o a uno stato finale con nome**; ogni ramo è scelto da un nodo D; ogni H ha esiti espliciti e un `kind`; ogni E segue un H di tipo `approval` che lo nomina; nessun nodo R usa uno strumento di scrittura; ogni ciclo ha un limite o passa da un H.

## 3. Regole Mermaid
```mermaid
flowchart TD
    START([Inizio]) --> I1{{"I1 interpret_installment_request"}}
    I1 -- "Ready" --> D1{"D1 get_customer_outstanding_balance<br/>OP0002"}
    I1 -- "NeedsInput" --> END0([Finale NeedsInput])
    D1 -- "Splittable" --> R1[["R1 propose_installment_plan<br/>OP0004 ?"]]
    D1 -- "NothingDue" --> END1([Finale NothingDue])
    R1 -- "Verified" --> D2{"D2 validate_installment_plan"}
    D2 -- "Valid" --> H1[/"H1 conferma piano (approval)"/]
    D2 -- "Invalid, max_rounds 1" --> R1
    H1 -- "Approve" --> E1[("E1 create_installment_plan<br/>OP0007 NEW")]
    H1 -- "Cancel" --> END2([Finale Cancelled])
    E1 -- "Saved" --> END3([Finale Registered])
    classDef typeI fill:#e8d5f5,stroke:#7b3fa0,color:#000
    classDef typeR fill:#d4edda,stroke:#28a745,color:#000
    classDef typeD fill:#e2e3e5,stroke:#6c757d,color:#000
    classDef typeH fill:#d1ecf1,stroke:#17a2b8,color:#000
    classDef typeE fill:#f8d7da,stroke:#dc3545,color:#000
    class I1 typeI
    class R1 typeR
    class D1 typeD
    class D2 typeD
    class H1 typeH
    class E1 typeE
```
- ID dei nodi = id dei nodi (`I1`, `D1`, `R1`, `H1`, `E1`, …); le etichette sempre tra virgolette doppie; niente `()` `[]` `{}` dentro le etichette se non tramite virgolette; usa `<br/>` per andare a capo.
- Forme per tipo: **I** esagono `{{" "}}` · **R** subroutine `[[" "]]` · **D** rombo `{" "}` · **H** parallelogramma `[/" "/]` · **E** cilindro `[(" ")]` · inizio/fine `([ ])`. I cicli sono archi all'indietro etichettati con l'esito (e con `max_rounds` quando presente).
- Ogni esito è un'etichetta di arco. Gli stati finali sono nodi di arrivo etichettati `Finale <id>`.
- Suffisso dello stato dello strumento sulla seconda riga dell'etichetta: existing → `OPnnnn`; new → `OPnnnn NEW`; extension → `OPnnnn EXT`; doubtful → `OPnnnn ?`. Più strumenti: uno per riga.
- Includi sempre le 5 righe `classDef` (una per tipo) e assegna una classe a ogni nodo.
- Legenda: riporta sotto il diagramma una legenda su una riga: `I interpretazione (AI) · R ragionamento (AI, sola lettura) · D deterministico (codice) · H human in the loop · E esecutivo (scrittura)` e il significato dei suffissi.

## 4. Rapporto
Modello `templates/NAI-Report.template.md`. Compila **ogni** sezione; elenchi vuoti → «Nessuno».
Ordinamento in ogni elenco: per sequenza del workflow.
I contatori di riepilogo devono coincidere con gli elenchi (nodi per tipo I/R/D/H/E; strumenti di dominio per categoria). La sezione 12 riporta il pacchetto della capability: percorso, file, comando di lint e risultato (livello dichiarato/raggiunto, SCHEMA, ogni riscontro non di avviso raggruppato per regola), domande aperte che bloccano la generazione / l'uso reale e lo stato della firma (nessuna: solo l'analista).

## 5. Modalità bozza (fine di F2)
Produce `Processi/Analisi/WorkFile/<SessionId>/02-draft-report.md` dal modello `templates/NAI-Report-Draft.template.md`, **prima** dell'abbinamento di F3. Supporta HITL-D, HITL-2 e HITL-3.

### 5.1 Ingressi
`00-requirement.md`, `01-clarifications.md`, `01-capability-context.md`, `01-operations.md`, `02-code-candidates.md`, catalogo (sola lettura). `03-matching.md` non esiste ancora e non va letto né inventato.

### 5.2 Regole
- Gli ID e i nomi dei nodi si prendono da `01-operations.md` e **non vengono mai rinumerati né rinominati** tra bozza e rapporto finale. Le modifiche passano da NAI01 (HITL-D `change`).
- Processi/Analisi/Input/Output sono quelli ipotizzati in F1, copiati così come sono. Tipi/campi sconosciuti: `DA VERIFICARE`. Non confrontarli con l'I/O reale del candidato.
- Nessuna classificazione e nessun nuovo ID `OPnnnn`. Per ogni **strumento di dominio** usa la categoria provvisoria:
  - `candidate-high` - miglior candidato con confidenza `high`;
  - `candidate-low` - miglior candidato con confidenza `medium` o `low`;
  - `no-candidate` - NAI02 non ha trovato nulla;
  - `n/a` - nodi I e H, e nodi D con `Tools: none`.
- Indizio di catalogo: mostra `OPnnnn <stato>` solo se una riga di catalogo ha la stessa intenzione; etichettalo come indizio. Non trattare mai le righe `to_implement` / `doubtful` come esistenti.
- La tabella del workflow (colonne della sezione 2 con categoria provvisoria e senza ID di catalogo) e il Mermaid seguono le sezioni 2-3, con i suffissi provvisori qui sotto.
- Controllo del flusso dei dati: ogni ingresso di un nodo deve provenire da un nodo precedente o dal contesto dell'utente; altrimenti elencalo come `PUNTO APERTO`.
- Controllo del grafo (sezione 5.3 del modello): ogni esito ha un arco o uno stato finale; ogni ciclo ha un limite; ogni E segue un H `approval`; nessun nodo R ha strumenti di scrittura.
- Anteprima delle domande di F3: una riga per ogni strumento `candidate-low`, `no-candidate`, I/O incerto ed esito senza destinazione.
- Domande di HITL-D: solo ciò che cambia nodi, I/O o flusso (max 10), ciascuna con un predefinito proposto.
- Incrementa `Revisione della bozza` a ogni rigenerazione; sovrascrivi il file.
- Registra il file in `state.json.artifacts[]` (una sola volta).

### 5.3 Mermaid (bozza)
Stesse forme e stesse cinque righe `classDef` dei tipi della sezione 3. Suffisso dello strumento (seconda riga dell'etichetta): `candidate-high` -> nessun suffisso; `candidate-low` -> ` ?`; `no-candidate` -> ` NEW?`. Includi ogni `classDef` e assegna una classe a ogni nodo.

### 5.4 Controllo dell'uscita
Ogni nodo di `01-operations.md` compare nelle sezioni 3, 4 (strumenti) e 5; i contatori della sezione 1 coincidono con gli elenchi; ogni `Precedente`/`Successivo` esiste.
