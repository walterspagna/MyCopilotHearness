---
name: NAI-S-TechnicalSpec
description: Come produrre, dopo HITL-3, il pacchetto della scheda di capability (scheda + istruzioni + finti, nodi di tipo I/R/D/H/E) e la specifica supplementare di ogni strumento di dominio nuovo o modificato, pronti per essere consumati da un harness di sviluppo a valle. Usata da NAI04.
---

# NAI-S-TechnicalSpec

Formalismo normativo: `Processi/Scheda-Capability.md` (leggerlo prima di scrivere). Lint: `Processi/Strumenti/scheda_lint.py`, schema: `Processi/Strumenti/scheda-capability.schema.json` (strumenti documentati in `Processi/Strumenti/README.md`). Schede di riferimento: `Processi/Schede/GestioneSolleciti/` (pacchetto completo, con ritardi e attese), `Processi/Schede/Riscontri/` (sola lettura, senza H) e `Processi/Schede/Soggetti/`. In caso di conflitto prevale il formalismo. Il formalismo evolve (regole comuni C1-C6): quando il lint segnala una regola che questa skill non cita, segui il formalismo e comunicalo all'utente, in modo che la skill e i modelli possano essere allineati (HITL-P).

## 1. Prodotti (dopo l'approvazione di HITL-3)
| # | Prodotto | Quando | Modello |
|---|---|---|---|
| A | **Pacchetto della capability** `Processi/Schede/<Name>/`: `<Name>.scheda.md`, `instructions/`, `mock/` (la cartella da cui lo sviluppo lo legge) | sempre, uno per sessione | `templates/NAI-Capability.template.md`, `NAI-Instruction-I.template.md`, `NAI-Instruction-R-domain.template.md`, `NAI-Instruction-R-criteria.template.md`, `NAI-Mock-Read.template.mock.yaml`, `NAI-Mock-Write.template.mock.yaml` |
| B | **Specifica supplementare** `Processi/Analisi/Output/<Slug>/NAI-Spec_<OPnnnn>_<tool>_<ts>.md` | una per ogni strumento di dominio il cui stato nella scheda è `new` o `change` (catalogo `to_implement`, oppure `EXTENSION_PROPOSED`) | `templates/NAI-TechnicalSpec.template.md` |

Il pacchetto è la consegna principale; le specifiche sono il materiale per chi realizza l'API e la fonte dell'`api_card` a cui la scheda fa riferimento.

## 2. Pacchetto della capability
### 2.1 Creazione
`new-artifact -Kind Capability -Slug <Slug> -Name <CapabilityName>` crea `Processi/Schede/<CapabilityName>/`, la scheda vuota, `instructions/` e `mock/`. `<CapabilityName>` = `meta.capability` = `descriptor.route`. Se la cartella esiste già lo script termina con codice 5 e non tocca nulla: chiedi all'utente se aggiornare quel pacchetto sul posto (`-Update`, poi modifica i file esistenti e lascia intatti i `signed_*`) o scegliere un altro nome. Non sovrascrivere mai una scheda in silenzio.

### 2.2 Da dove viene ogni blocco
| Blocco della scheda | Fonte | Indicazioni |
|---|---|---|
| `meta`, `descriptor` | `01-capability-context.md` (identità) | `status: bozza`, `level: L0`; valori sconosciuti di agente/route `DA VERIFICARE` + domanda aperta |
| §1 Obiettivo, §2 confine | contesto, requisito | narrativa; regola C1 (continuazione) dichiarata |
| `nodes` | nodi di `01-operations.md` | una voce per nodo, stesso id (`I1`, `D1`, …), solo tipo I/R/D/H/E, esiti tipizzati in PascalCase, `kind` per gli H, `tool` per gli E (= strumento di conferma, §2.4) e per un D che chiama un solo strumento |
| `edges` | `Depends on`, `Flow`, cicli | un arco per esito; ogni ciclo ha `max_rounds` + `on_limit` oppure passa da un H; ogni `END` ha `final:` |
| `finals` | tabella *Stati finali* | `id`, `wrote`, `state`, `error_code`, `text` e sempre `asks_input` (regola C1: `none` o la dichiarazione del nodo I che legge la continuazione); le risposte concluse non di errore che non chiedono dati dichiarano anche `follow_up` (regola C4: `none` o la dichiarazione) — vedi §2.6b |
| `schemas` | I/O di nodi e strumenti | in stile JSON-Schema (`type`, `enum`, `required`, `max`, `pattern`, `ref`); nomi sul filo in camelCase; un nodo I ha anche un contratto in stile `IntakeModelOutput` |
| `node-details` | nodo + strumenti + contesto | campi obbligatori per tipo al §2.3 |
| `tools` / `operations` | tabella *Strumenti di dominio* + `03-matching.md` | §2.4 |
| `casefile` | flusso dei dati di `01-operations.md` | ogni campo ha `source` e almeno un lettore; PII `pii: never_model` |
| `texts` | contesto, stati finali | composti dal codice, mai dal modello; un ramo per cultura (`it`, `en`; regola C2); in ogni ramo `example_message` (un messaggio che la capability capisce) e, se c'è un H o un E, `nothing_done` (cosa non è stato fatto: «non è stato salvato nulla.») — regola C5, §2.6c |
| `steps` (§7.1) | nodi di `01-operations.md` | i passi della chat (regola C3): `waiting` (nomi dei passi di attesa, `{}` se non c'è H) e, per **ogni** nodo, `code` (univoco, minuscolo con trattini), `kind` (`agent`/`tool`/`check`/`workflow`), `name` `{it, en}`, `notes` (una nota `{it, en}` per esito) oppure `none`; solo parole e conteggi fissi, mai nomi di clienti, codici o testi |
| `rules` | registro delle regole di business del contesto | `kind` e `where` (§2.5) |
| `open` | ogni `DA VERIFICARE`, risposte HITL in sospeso, strumenti con stato `unknown` | `status: aperta | chiusa`; `blocks`: `generazione` **solo** se lo sviluppo non può decidere un comportamento visibile all'operatore senza la risposta; il contratto o l'esistenza dell'API vera è `uso-reale` (i finti bastano per generare), non `generazione` (criteri: skill `NAI-S-SheetClosure` §3) |
| `test-hooks`, `fixtures`, `scenarios` | prompt di esempio/risposta attesa del requisito, scenari alternativi | §2.6 |

### 2.3 Campi obbligatori per tipo di nodo (`node-details`)
| Tipo | Deve dichiarare |
|---|---|
| **I** | `input`, `output`, `model` (`agent_id`, `profile`), `model_output`, `instructions` (file), `attempts`, `sources` (**`message`, `history`, `history_table`**, ognuna con `trust: low`), `verifier` (≥ 1 codice di rifiuto, **con un codice di provenienza** `…-not-in-message` / `…-not-in-sources`), `language`, `writes`; un esito di rifiuto (`Unclear`). Un I che non legge nulla dalla tabella dell'analisi o non copia valori lo dichiara: `history_table_not_applicable` / `provenance_not_applicable` con il motivo (regola C6, §2.6c) |
| **R** | `input`, `output`, `model` (ragionatore + verificatore), `instructions` (`domain`, `criteria`), `output_contract`, `tools` (**sola lettura**), `limits` (`steps`, `tokens`, `seconds`, `verification_rounds`), `goal` (composto dal codice, mai dal testo dell'operatore), `outcome_mapping` |
| **D** | `input`, `output`, `source` (operazione di lettura) oppure `rule`, `errors` (tipizzati), `rules`, `writes`; nessun modello, nessuna scrittura |
| **H** | `kind`, `shows`, `options`/`fields`, `corrections` (round massimi, se è in ciclo), `expiry`, `approval_tool` (solo `approval`) |
| **E** | `tool`, `idempotency` (chiave), `revalidate` (cosa viene ricontrollato), `outcomes_detail` (`Saved`, `Conflict`, `Rejected`, `Unknown`), `audit` |

### 2.4 Strumenti di dominio nella scheda (da `03-matching.md`)
- Strumenti usati da **R** → `tools:` (`kind: read`, `used_by`, `description_for_model`, `in`, `out`, `error`).
- Strumenti usati da **D** ed **E** → `operations:` (`kind`, `in`, `out`, `errors`; una scrittura ha `destructive: true`).
- Per ogni **E**: una voce `tools:` di nome `confirm_<write_tool>` con `kind: write`, `destructive: true`, `idempotent: true`, `provided_by: capability`, `backed_by: [<write_tool>]`; sia l'`approval_tool` dell'H precedente sia il `tool` dell'E portano questo nome.
- Ogni strumento di dominio (non `provided_by: capability`) dichiara lo stato dell'**API vera** preso da NAI03: `existing` → `api: OPnnnn`; `change` → `api: OPnnnn`, `api_card: OPnnnn`, `gap`; `new` → `api_card: OPnnnn`, `gap`; `unknown` → `open: Q<n>`. `api_card` è l'`OPnnnn` della specifica supplementare; l'id definitivo della scheda API viene assegnato quando l'API è registrata nel catalogo di dominio (annotarlo in `open`). `meta.domain_catalog` si scrive **solo** se esiste davvero un catalogo di dominio; mai inventato.

### 2.5 Regole di business
Tipi: `guide` (guida al ragionamento, `.md` del nodo I/R), `criterion` (criterio di qualità, `.md` del verificatore), `constraint` (deterministica, **nodo D**), `write` (regola del nodo E: rivalidazione, idempotenza). Una regola che deve valere **sempre** ha due copie: guida nel `.md` e vincolo in un nodo D; ogni `constraint` elenca `violated_in` (scenari in cui il modello propone la cosa vietata e il codice deve fermarla). Le regole vengono solo dal requisito, dalle risposte HITL e dalle evidenze nel codice: non inventarle mai (R15/R20).

### 2.6 Scenari
- Ogni esito di ogni nodo, ogni limite di ciclo e ogni regola ha uno scenario (R12, R15); ogni `constraint` ha uno scenario che la viola (R20); almeno uno scenario mostra la **continuazione** di una richiesta di informazioni (C1).
- `run` usa solo il vocabolario del §5.1 del formalismo (`setup`, `model`, `node`, `mock`, `clock`, `operator`, `expect`). `executable: false` + `reason` solo per comportamenti della piattaforma o quando le fixture non si possono ancora definire (motivo `DA VERIFICARE`).
- Ogni scenario ha una chiave `test` (riferimento a un test scritto a mano, oppure `none (new capability, ...)`).

### 2.6b Regole comuni C1 e C4 (continuazione e follow-up)
- **C1** — ogni stato finale dichiara `asks_input`: `none`, oppure, per uno stato finale che chiede dati all'operatore, `{ node: <I id>, prefixes: [<inizio esatto del testo, uno per cultura>] }`. Il nodo I dichiara `slots` (proprietà del suo `model_output`), una regola `constraint` copre la fusione, e uno scenario eseguibile con `covers.continuation` ha almeno due turni dell'operatore (il secondo risponde con un solo dato). Una scelta tra candidati (H, o uno stato finale che elenca candidati) non è una richiesta di dati. `meta.input_requests_declared: true`.
- **C4** — ogni stato finale concluso, non di errore, che non chiede dati dichiara `follow_up`: `none`, oppure `{ node, prefixes }` più lo stato finale in `descriptor.history_text` e uno scenario eseguibile a due turni con `covers.follow_up`. Chiedi all'analista (NAI01, HITL-1) se a una tale risposta può seguire una breve richiesta («e XYZ999?»); se non si sa o no: `follow_up: none` (nessun cambio di comportamento). Non inventare mai un follow-up. `meta.follow_ups_declared: true`.
- **C2** — `texts` ha un ramo per cultura (`it:` ed `en:`; `finals`/`format` a livello radice) e i `asks_input.prefixes` sono dichiarati per entrambe le lingue. Le etichette/alias del descrittore digitati dall'operatore restano in italiano.
- Contratto di piattaforma dei passi: `test-hooks.portal_contract.workflow_steps` (`applies_to`, `waiting_when_pending`); gli scenari che ne hanno bisogno usano `expect.steps.codes` con codici dichiarati in `steps`.

### 2.6c Regole comuni C5 e C6 (conversazione e fonti dei nodi I)
Sono regole della **piattaforma**: la scheda non ne riscrive i testi, dichiara solo ciò che è suo e lo prova con scenari. `meta.conversation_declared: true`.
- **C5 (conversazione)** — la piattaforma compone gli avvisi e i testi colloquiali (risposta non capita, testo dove serve la conferma, limiti esauriti, risposta superata, attesa scaduta, richiesta non chiara con un esempio). La scheda scrive in `texts.<lingua>`: `example_message` (un messaggio che la capability capisce: dall'esempio dell'analista nel requisito) e `nothing_done` (se c'è un H o un E: la frase che dice cosa non è stato fatto). Per ogni H, nel dettaglio: cosa succede alla risposta non capita (sempre: la domanda torna con l'avviso), al testo su una conferma (mai conferma, lo dice), al limite delle correzioni (si dice il motivo). Gli scenari con `covers.conversation`: `not_understood` (se c'è un H), `text_does_not_confirm` e `stale_answer` (se c'è un H `approval`), `expired` (se c'è un H o un E). **Non** chiedere all'analista i testi degli avvisi: sono della piattaforma (se vuole parole proprie, `texts.<lingua>.notices`).
- **C6 (fonti dei nodi I)** — l'agente verticale ha sempre il dominio Analytics: nella conversazione può esserci la tabella dell'ultima analisi. Ogni nodo I dichiara le fonti `message`, `history`, `history_table` e un verificatore di **provenienza**: il modello non possiede un valore; ciò che dice «come scritto» deve stare nel messaggio, ciò che sta in una riga della tabella lo legge il codice dalla cella a cui il modello punta (colonna e riga), i riferimenti a documenti si accettano solo se sono nel messaggio, in una riga o nell'elenco mostrato, i numeri in formato italiano (`2.026`) li normalizza il codice. Chiedi all'analista (NAI01) **quali dati dell'operatore possono arrivare da una tabella di Analytics** (un soggetto, un documento, un importo): è la sola informazione che il codice non può dedurre. Scenari: `covers.conversation: [table_pointer]` con `setup: { history_table }` (e `table_thousands`, `provenance` se pertinenti).

### 2.7 File di istruzioni e finti
- `instructions/`: un file per ogni nodo I; due per ogni nodo R (domain + criteria). Nomi = `descriptor.instruction_ids` + `.instructions.md`. Contenuto = le regole di business di tipo `guide` / `criterion`; sono **dati sul dominio, non codice**.
- `mock/<tool>.mock.yaml`: uno per ogni strumento di dominio (non `provided_by: capability`), **dati inventati** coerenti con il prompt di esempio e la risposta attesa del requisito, mai dati reali. `key` e `idempotent_by` sono campi `in` dello strumento; **i campi della risposta e dell'effetto devono essere campi `out`** della firma dello strumento; una lettura ha `answers`/`missing`/`computed`, non `checks`/`success`; una scrittura ha `success` (+ `checks`, `forced`, `effects`). Se la forma della risposta o le chiavi non si possono conoscere, non indovinare un valore: quando l'interazione di esempio del requisito mostra dati, ricava il finto da essa (inventato, coerente con l'esempio); altrimenti elenca lo strumento in `mock/OPEN-POINTS.md` (strumento, motivo, domanda aperta) — il lint R22 lo segnalerà — e la fase di chiusura F4b (skill `NAI-S-SheetClosure`) lo chiede all'analista. F4 produce la **bozza**; F4b la chiude fino a «pronta per la firma» (L4 pulito).

### 2.8 Validazione (sempre)
1. Esegui il lint sulla scheda dalla radice del repository: `python Processi/Strumenti/scheda_lint.py <sheet>` (Windows: `py Processi\Strumenti\scheda_lint.py <sheet>`). Richiede PyYAML e jsonschema: se mancano, dillo all'utente e chiedi prima di installarli. Test del lint: `Processi/Strumenti/test_scheda_lint.py`.
2. Correggi ogni errore `SCHEMA` e ogni errore R1-R17 / R21 / R25 / R27 / R30 / R31 che puoi correggere senza inventare fatti; riesegui.
3. Registra nel §18 della scheda e nel rapporto: comando, livello dichiarato, livello raggiunto, esito SCHEMA, **ogni rilievo non di tipo avviso raggruppato per regola**. Il codice di uscita 0 **non** è un verdetto di prontezza.
4. **Non** eseguire mai `--sign`, non impostare mai `status: pronta` né `signed_*`: la firma spetta all'analista. Una bozza di norma termina con rilievi R12/R13/R18/R22/R23/R24; vengono riportati, non nascosti.

### 2.9 Mai nella scheda
Codice o frammenti di implementazione, segreti, URL interni, valori di configurazione, limiti o regole di business inventati.

## 3. Specifica supplementare (strumento di dominio nuovo / modificato)
### 3.1 Modello
`templates/NAI-TechnicalSpec.template.md`. Mantieni tutti i titoli; scrivi `N/A — <motivo>` quando una sezione non si applica. Non eliminare sezioni. La specifica descrive un solo **strumento di dominio**; i suoi metadati indicano i nodi che lo usano, il percorso della scheda e lo stato dello strumento nella scheda.

### 3.2 Come compilarla
| Sezione | Fonte | Indicazioni |
|---|---|---|
| 0 Metadati | catalogo, state.json | ID, nome dello strumento, tipo (nuovo / estensione), sessione, link al rapporto, percorso della scheda e `status` dello strumento |
| 1 Contesto del caso d'uso | `00-requirement.md` | cita il requisito, il prompt di esempio e la risposta attesa **alla lettera**; indica quale parte della risposta fornisce questo strumento |
| 2 Posizione nel workflow | `01-operations.md`, tabella del workflow | nodi che chiamano lo strumento (D / R / E), nodi precedenti/successivi, ramo, H prima/dopo (uno strumento E sta sempre dopo un H `approval`) |
| 3 Descrizione funzionale | requisito + chiarimenti | logica di business in italiano semplice, regole numerate `BR-n` |
| 4 Contratto | I/O dello strumento (`tools`/`operations` della scheda) | richiesta/risposta tipizzate, obbligatori/opzionali, validazione, JSON di esempio derivato dal caso d'uso; stessi campi della firma nella scheda e del finto |
| 5 Scenari e criteri di accettazione | caso d'uso + scenari alternativi + risposte HITL | Dato/Quando/Allora; almeno: scenario principale, ogni esito su cui il nodo chiamante instrada, ogni errore; è ciò che l'API deve soddisfare perché la capability passi dal finto al reale |
| 6 Errori | — | codice di errore, condizione, stato HTTP (API) o eccezione (Manager), messaggio per l'assistente |
| 7 Indicazioni di implementazione | `NAI-CodePatterns.md`, candidati nel codice | livello e progetto di destinazione, codice esistente più vicino da imitare (`file:line`), dipendenze da riusare (id di catalogo), fonti dati |
| 8 Non funzionale | — | sicurezza/autorizzazione (chi può chiamarla, perimetro dei dati per cliente, identità di tenant/utente), idempotenza per gli strumenti di scrittura (chiave, comportamento al nuovo tentativo, rivalidazione), indicazioni sulle prestazioni, trattamento dei PII |
| 9 Indicazioni di test | §5 | casi unitari/di integrazione; necessità di dati di prova (i dati dei finti del pacchetto sono esempi validi) |
| 10 Punti aperti | elementi irrisolti | elementi `DA VERIFICARE` con la persona/il ruolo che può rispondere |
| 11 Tracciabilità | — | slug del requisito, sessione, riferimenti HITL, riga di catalogo, percorso della scheda |

### 3.3 Regole
- **Nessuna regola di business inventata**: tutto ciò che non è nel requisito/nelle risposte/nel codice → §10 `DA VERIFICARE`.
- I valori di esempio devono essere coerenti con il prompt/la risposta di esempio (es. 180 € → 3 × 60 €).
- Per le estensioni: descrivi solo la differenza e mantieni la retrocompatibilità (nuovo input opzionale, nuovo output additivo).
- I nomi nel contratto seguono le convenzioni di codice del livello di destinazione (PascalCase nei DTO C#) mentre il nome dello strumento resta snake_case.
