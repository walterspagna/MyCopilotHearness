---
name: NAI-S-RequirementDecomposition
description: Metodo per verificare la completezza di un requisito di business, porre domande di chiarimento e scomporlo in nodi del workflow dei soli cinque tipi ammessi (I, R, D, H, E) più gli strumenti di dominio che chiamano. Usato da NAI01.
---

# NAI-S-RequirementDecomposition

Formalismo normativo della scheda a valle: `Processi/Scheda-Capability.md` (§3 nodi, §3.2.1 convenzioni di modellazione, §3.2.2 regole comuni C1-C4). In caso di conflitto prevale il formalismo.

## 0. Tipi di nodo (gli unici ammessi)
Ogni passo del workflow finale è un **nodo** di uno solo di questi cinque tipi. Nel workflow non esiste nessun altro tipo: `function_call`, `decision`, `loop` e `human_in_the_loop` **non** sono tipi di nodo.

| Tipo | Nome | Cosa fa | Regole rigide |
|---|---|---|---|
| **I** | Interpretazione (AI) | Capisce cosa vuole l'operatore dal messaggio o dalla cronologia della chat (es. quale riga di una tabella di Analytics, quale terna sezione/anno/numero, «chiamalo» = canale telefonico). Restituisce dati strutturati (JSON). Gira a ogni interazione dell'operatore: all'avvio del workflow o dopo un nodo H. | Un solo turno del modello; nessuno strumento; nessuna decisione di business. **Include il proprio verificatore in codice**: i suoi esiti sono già quelli verificati. Servono tentativi e un esito di rifiuto. |
| **R** | Ragionamento (AI) | Raccoglie informazioni in **sola lettura** seguendo le regole di dominio, valuta i dati e propone una soluzione motivata. Il nodo che dà più valore. | Solo strumenti di lettura; mai strumenti di scrittura. Servono limiti (passi, token, secondi, giri di verifica) e un contratto di uscita tipizzato. |
| **D** | Deterministico (codice) | Verifica i dati, ad es. con una regex o una chiamata API in sola lettura; calcola, valida, instrada. Di solito segue un nodo I per controllare ciò che è stato interpretato. | Nessun modello, nessuna scrittura. **Ogni ramo del workflow è scelto da un nodo D.** Una decisione di business nascosta nel codice diventa un nodo D esplicito. |
| **H** | Human in the loop | Mette in pausa il workflow per chiedere all'operatore una conferma, un'integrazione o una scelta. | Un solo nodo (la piattaforma genera il gate di attesa e il lettore della risposta). `kind`: `approval` \| `choice` \| `text` \| `data` \| `wait`. Servono una scadenza e, se torna indietro, un limite di correzioni. |
| **E** | Esecutivo | Foglia del workflow: compie l'azione dispositiva (scrittura via API, invio di una email). | Sempre **dopo un H di tipo `approval`** il cui `approval_tool` coincide con il `tool` dell'E. Lo strumento è uno strumento di scrittura, distruttivo. Servono chiave di idempotenza e rivalidazione. Esiti: `Saved`, `Conflict`, `Rejected`, `Unknown`. |

Gli **id dei nodi** sono `<Tipo><n>` con un contatore per tipo, in ordine di prima comparsa: `I1`, `D1`, `R1`, `H1`, `E1`, `D2`, ... Non vengono mai rinumerati dopo HITL-D.

**Corrispondenza della terminologia precedente** (sessioni e righe di catalogo create prima di questa regola):
- `function_call` che legge/valida → **D** (oppure **R** se richiede ragionamento su più strumenti di lettura); che scrive → **E** (preceduto da un H `approval`);
- `decision` → **D** con esiti tipizzati (un arco per esito);
- `loop` → non è un nodo: un **ciclo** di archi con `max_rounds` e una destinazione `on_limit`, oppure un ciclo che passa da un H (ogni giro richiede una risposta dell'operatore);
- `human_in_the_loop` → **H** con un `kind`.

**Strumenti di dominio.** I nodi D, R ed E chiamano il backend del prodotto tramite **strumenti di dominio** (una firma in termini di dominio: nome, natura `read|write`, ingressi, uscite, errori). Gli strumenti di dominio - non i nodi - sono ciò che NAI02 cerca in `CodeBase/` e che NAI03 abbina/cataloga (`OPnnnn`). Un nodo D senza chiamata al backend (regex, confronto, instradamento, aritmetica su dati già presenti nel fascicolo) ha `Tools: none` ed è interno alla capability: non viene cercato né catalogato.

## 1. Formato di ingresso
Un requisito è composto da tre parti (modello: `templates/NAI-Requirement.template.md`):
- **Requisito** — descrizione in linguaggio naturale del caso d'uso;
- **Esempio di prompt dell'utente** — un messaggio tipico dell'utente finale;
- **Risposta attesa** — cosa deve restituire/fare il sistema.
Facoltativi: attori/ruoli, precondizioni, regole di business, fuori ambito, API o moduli noti.

## 2. Lista di controllo della completezza (HITL-1)
Poni una domanda solo se la risposta cambia l'elenco delle operazioni o i loro ingressi/uscite.

| # | Controllo | Domanda tipica |
|---|---|---|
| C1 | Attore e canale sono chiari | «Chi invia la richiesta (cliente finale, operatore di back-office)?» |
| C2 | L'identificazione del cliente/entità è definita | «Come si identifica il cliente: utente loggato, codice fiscale, numero di contratto?» |
| C3 | I dati necessari alla risposta sono rintracciabili | «Quali dati devono comparire nella risposta (importo, scadenza, …)?» |
| C4 | I rami sono definiti | «Cosa succede se non c'è nessun importo scoperto?» |
| C5 | Le regole/i limiti di business sono dichiarati | «Ci sono limiti sul numero di rate / importo minimo?» |
| C6 | Punti di conferma/consenso | «L'utente deve confermare prima che il piano venga creato?» |
| C7 | Gli effetti collaterali sono espliciti | «Il sistema deve salvare/inviare qualcosa, o solo proporre?» |
| C8 | Confini dell'ambito | «La consegna dei bollettini di pagamento è nell'ambito?» |
| C9 | Stati finali e cosa ha scritto ciascuno | «Se l'esito del salvataggio è sconosciuto, bisogna dire all'operatore di verificare?» |
| C10 | Limiti: tentativi, giri di correzione, scadenza dell'attesa | «Quante correzioni può chiedere l'operatore prima che restino solo conferma/annulla?» |

Le domande sul **contesto della capability** (sezione 2.1) si pongono nello stesso giro, ma solo quando la risposta cambia la scheda; il resto diventa domande `open` della scheda (mai inventate).

Formato della domanda (in `01-clarifications.md`):
```
### Q<n> — <argomento>
- Perché conta: <impatto sulle operazioni>
- Opzioni: A) … B) … C) altro
- Predefinito proposto: <A>
```
Al massimo 10 domande per giro. Se l'utente risponde «usa i predefiniti», applica i predefiniti proposti e registrali come ipotesi.

### 2.1 Contesto della capability (`01-capability-context.md`)
Scritto da NAI01 a partire dal requisito e dalle risposte; alimenta i blocchi della scheda `meta`, `descriptor`, `limits`, `rules`, `open`. I valori sconosciuti restano `DA VERIFICARE`.

| Voce | Contenuto | Blocco della scheda |
|---|---|---|
| Identità | agente verticale, nome della capability (PascalCase), `workflow_id` (kebab-case), abilitazione del tenant, capability di analisi dei dati, dominio dei dati | `meta`, `descriptor` |
| Obiettivo | bisogno, utenti, frequenza, durata, input di partenza, risultato | §1 Obiettivo |
| Stato attuale | come lo fa oggi l'operatore, schermata per schermata (L1) | §1 / `asis` |
| Stati finali | una riga per stato di arrivo: id, `state` (completed / cancelled / failed), `wrote` (yes / no / maybe), `error_code` | `finals` |
| Limiti | tentativi del modello, giri di correzione, scadenza dell'attesa, limiti del run | `limits`, limiti dei nodi |
| Dati personali | campi che non devono mai arrivare al modello né ai log (`pii: never_model`) | `casefile`, `tools` |
| Lingua | lingua dei file di istruzioni I/R (default italiano); i testi per l'operatore sono scritti in italiano e in inglese, un ramo per cultura (regola C2) | `texts`, `language` del nodo |
| Regole di business | registro `B1…`: testo, natura (`guide` \| `criterion` \| `constraint` \| `write`), fonte (chi l'ha detto), «si può violare senza danno?» (se **no** → due copie: guida nel `.md` **e** vincolo in un nodo D) | `rules` |
| Continuazione (regola C1) | quali informazioni chiede l'agente quando qualcosa manca, così che una risposta di una parola completi la richiesta; per ogni stato finale: chiede dati all'operatore (`asks_input`)? | `trigger_data`, `slots` del nodo I, `finals`, scenario |
| Seguito (regola C4) | per ogni risposta conclusa che non chiede dati: può essere seguita da una richiesta breve («e XYZ999?», «e solo le promesse?»)? Chiedi all'analista; sconosciuto o no → `none` (mai inventarne una) | `finals` (`follow_up`), scenario |
| Fonti di un dato (regola C6) | per ogni dato che l'operatore dà: lo scrive nel messaggio, lo indica in una **riga della tabella dell'ultima analisi** («il terzo», «quello con lo scaduto più alto»: ogni agente verticale ha sempre il dominio Analytics), o entrambe? Un soggetto, un documento, un importo, un numero di documento in formato italiano (`2.026`)? Chiedi all'analista cosa può arrivare da una tabella; il codice legge la cella, il modello non copia mai il valore | `sources` e `verifier` (provenienza) del nodo I, scenario `covers.conversation: [table_pointer]` |
| Conversazione (regola C5) | un esempio di messaggio che l'agente capisce (`example_message`) e, se ci sono attese o scritture, come dire cosa non è stato fatto (`nothing_done`: «non è stato salvato nulla.»). Gli avvisi, la risposta superata e l'attesa scaduta sono della piattaforma: non chiederli | `texts.<lingua>`, scenari `covers.conversation` |

## 3. Regole di scomposizione
1. Un nodo = un'azione elementare di un solo tipo. Se servono dati da fonti diverse, dividilo, tranne un nodo R, che può chiamare più strumenti di lettura.
2. Parti con un nodo **I** quando il messaggio dell'operatore (o la cronologia della chat) va interpretato; aggiungi un **I** dopo ogni H di tipo `text` o `choice` la cui risposta a testo libero va letta. La verifica dell'interpretazione fa parte del nodo I; i controlli di business su di essa sono nodi **D** separati.
3. Ogni ramo è scelto da un nodo **D** con esiti tipizzati. Non lasciare mai una decisione implicita in un altro nodo.
4. Usa **R** solo dove leggere dati e pesare regole di dominio produce una proposta; non dargli mai strumenti di scrittura.
5. Conferme, scelte, integrazioni dell'utente → **H** con `kind`. Ogni scrittura richiede un H `approval` immediatamente prima del suo **E** (l'E è una foglia).
6. Le iterazioni sono cicli, non nodi: ogni ciclo dichiara `max_rounds` e dove va al raggiungimento del limite, oppure passa da un H.
7. Non inventare passi di sistema (log, notifica, audit) se non richiesti.
8. Dai a ogni nodo e a ogni strumento di dominio un **nome semantico e riusabile**: `snake_case`, verbo + oggetto, in inglese, indipendente dal dominio
   (`get_customer_outstanding_balance`, non `get_unpaid_march_bill`).
   Verbi preferiti: `get`, `search`, `check`, `calculate`, `create`, `update`, `delete`, `send`, `generate`, `validate`, `interpret`, `propose`, `confirm`.
9. Se il catalogo contiene già una voce con la **stessa intenzione**, riusane il nome per lo strumento di dominio (l'abbinamento lo esegue comunque NAI03).
10. I nomi degli esiti sono identificatori tipizzati in PascalCase (`Ready`, `NotFound`, `Approve`). Non usare mai `Yes`, `No`, `On`, `Off`, `True`, `False`, `Y`, `N` (YAML li legge come booleani). Ogni esito di ogni nodo deve portare da qualche parte (nodo successivo o stato finale con nome).
11. Dichiara ogni ipotesi sotto il nodo (`- Assumption: …`).
12. Non andare mai oltre il requisito.

## 4. Formato di uscita (`01-operations.md`)
```
# Nodi del workflow — <Slug>

### <ID>: <semantic_name>
- Type: I | R | D | H | E
- Description: <una frase: cosa e perché>
- Input: <campo: tipo, campo: tipo>
- Output: <campo: tipo, campo: tipo>
- Outcomes: [<Esito>, <Esito>]
- Depends on: <ID[, esito]> | start
- Tools: <tool_name (read|write)>[, <tool_name (read|write)>] | none        (solo D, R, E)
- Kind: approval | choice | text | data | wait                              (solo H)
- Approval for: <id dell'E>                                                 (solo H di tipo approval)
- Limits: <tentativi / passi / giri / scadenza>                             (I, R, H, cicli)
- Assumption: <facoltativa>

## Strumenti di dominio
| Strumento | Natura | Usato da | Ingresso | Uscita | Note |
|---|---|---|---|---|---|
| <snake_case> | read \| write (destructive) | <ID>[, <ID>] | <campo: tipo> | <campo: tipo> | <errori, PII> |

## Stati finali
| Finale | state | wrote | error_code | Quando |
|---|---|---|---|---|
| <Saved> | completed \| cancelled \| failed | yes \| no \| maybe | <codice o null> | <nodo.esito> |

Flusso: START → I1 → (Ready) D1 → … / (Rejected) END <Finale> …  (cicli: `H2 → D3 [max_rounds 2, on_limit H2]`)
```
Tipi dei campi: `string`, `integer`, `decimal`, `boolean`, `date`, `datetime`, `object`, `array[<elemento>]`, enumerazioni come `[a, b]`.
La tabella **Strumenti di dominio** è l'unica unità cercata in `CodeBase/` (NAI02) e abbinata al catalogo (NAI03).

## 5. Esempio few-shot
**Requisito**: piano di rateizzazione per una bolletta non pagata.
**Prompt di esempio**: «Vorrei pagare a rate la bolletta di marzo, non sono riuscito a pagarla.»
**Risposta attesa**: «Il suo importo scoperto è di 180 €. Propongo 3 rate mensili da 60 €. Conferma?»

```
### I1: interpret_installment_request
- Type: I
- Description: capisce che l'operatore vuole rateizzare una bolletta non pagata e di quale cliente si tratta, dal messaggio o dalla cronologia della chat
- Input: message: string, history: array[object]
- Output: intent: [split_bill, out_of_scope, unclear], customer_ref: string (facoltativo)
- Outcomes: [Ready, NeedsInput, OutOfScope, Unclear]
- Depends on: start
- Tools: none
- Limits: tentativi 2

### D1: get_customer_outstanding_balance
- Type: D
- Description: legge se il cliente ha importi non pagati e il totale, poi instrada
- Input: customer_ref: string
- Output: has_outstanding: boolean, outstanding_amount: decimal
- Outcomes: [Splittable, NothingDue, NotFound]
- Depends on: I1, Ready
- Tools: get_customer_outstanding_balance (read)

### R1: propose_installment_plan
- Type: R
- Description: legge il saldo e le regole di pagamento e propone un piano con le sue motivazioni
- Input: customer_ref: string, outstanding_amount: decimal
- Output: installments: array[{number, amount, due_date}], reasons: array[string]
- Outcomes: [Verified, Unverified, NoOutput]
- Depends on: D1, Splittable
- Tools: get_installment_plan_rules (read)
- Limits: passi 8, token 60000, secondi 120, giri di verifica 2

### D2: validate_installment_plan
- Type: D
- Description: ricalcola dalla fonte la somma delle rate e applica i limiti su numero e importo minimo
- Input: installments: array
- Output: valid: boolean
- Outcomes: [Valid, Invalid]
- Depends on: R1, Verified
- Tools: none

### H1: confirm_installment_plan
- Type: H
- Description: mostra il piano e attende una conferma esplicita, una richiesta di modifica o l'annullamento
- Input: installments: array
- Output: choice: [approve, change, cancel]
- Outcomes: [Approve, Change, Cancel]
- Depends on: D2, Valid
- Kind: approval
- Approval for: E1
- Limits: correzioni 2, scadenza 60m

### E1: create_installment_plan
- Type: E
- Description: salva una sola volta il piano confermato
- Input: customer_ref: string, installments: array, idempotency_key: string
- Output: plan_status: [Saved, Conflict, Rejected, Unknown]
- Outcomes: [Saved, Conflict, Rejected, Unknown]
- Depends on: H1, Approve
- Tools: create_installment_plan (write)

## Strumenti di dominio
| Strumento | Natura | Usato da | Ingresso | Uscita | Note |
|---|---|---|---|---|---|
| get_customer_outstanding_balance | read | D1 | customer_ref: string | has_outstanding: boolean, outstanding_amount: decimal | errore di non trovato |
| get_installment_plan_rules | read | R1 | customer_ref: string | min_amount: decimal, max_installments: integer | — |
| create_installment_plan | write (destructive) | E1 | customer_ref: string, installments: array, idempotency_key: string | plan_status, plan_id | idempotente per chiave |

## Stati finali
| Finale | state | wrote | error_code | Quando |
|---|---|---|---|---|
| Registered | completed | yes | null | E1.Saved |
| NothingDue | completed | no | nothing-due | D1.NothingDue |
| Cancelled | cancelled | no | null | H1.Cancel |
| OutcomeUnknown | completed | maybe | outcome-unknown | E1.Unknown |

Flusso: START → I1 → (Ready) D1 → (Splittable) R1 → (Verified) D2 → (Valid) H1 → (Approve) E1 → (Saved) END Registered
 / D1 (NothingDue) END / H1 (Change) D2 [max_rounds 2, on_limit H1] / H1 (Cancel) END Cancelled
```
