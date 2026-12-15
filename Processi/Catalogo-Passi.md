# Catalogo dei passi

Cinque tipi di passo. Ogni nodo del workflow è di uno di questi tipi; la scheda del processo li classifica uno per uno.

| Tipo | Nome | Chi decide | Scrive? | Esempio |
|---|---|---|---|---|
| **D** | Deterministico | Il codice | Solo in lettura o calcolo (anche validazione) | Carica il cliente, ricalcola un totale, controlla una regola |
| **I** | Interpretazione | Il codice, su candidati proposti dal modello | **No** | Legge «sposta la seconda rata al 20/02» e restituisce `{ rata: 2, scadenza: 2027-02-20 }` |
| **R** | Ragionamento | Il modello, dentro limiti del codice | **No** | Esplora le posizioni aperte con più API, scrive un piano, propone una soluzione |
| **H** | Umano (HITL) | L'operatore | No | Conferma, scelta tra opzioni, correzione in testo libero |
| **E** | Effetto | Il codice, su proposta approvata | **Sì** | Crea il piano di rientro tramite l'API del prodotto |

**Come distinguere I da R.** I fa **un solo giro** di modello, senza tool: traduce un testo in un dato. R usa tool, costruisce un piano, può fare più giri. Se per capire serve cercare altro con le API, non è più un I ma un R.

## D – Deterministico

- **Quando**: la logica si scrive come regola o chiamata con parametri noti.
- **Ingresso/uscita**: oggetti tipizzati; nessun testo libero del modello.
- **Invarianti**: stessa entrata, stessa uscita; errori tipizzati, instradati dal grafo; nessun effetto.
- **Usi tipici**: caricamento dell'input, controllo dei prerequisiti, validazione della proposta di un R (schema, valori ammessi, cifre ricalcolate dalle fonti), costruzione della proposta da mostrare.
- **Anti-pattern**: un D che chiama il modello; un D che scrive.

## I – Interpretazione

- **Quando**: un testo non strutturato va tradotto in un dato tipizzato. Il testo può essere il messaggio dell'operatore, l'output di un altro agente (per esempio una tabella di Analytics) o il testo estratto da un documento (l'estrazione è un D).
- **Cosa fa**: un solo giro di modello, **nessun tool**, output con schema dichiarato. Il modello propone dei **candidati**; il codice li verifica e decide.
- **Ingresso**: testo da interpretare, fonti etichettate come **dato**, eventuale «cosa sto aspettando» (per leggere risposte brevi come «3» o «c2»).
- **Uscita**: oggetto tipizzato; i valori (numeri, date, importi, ordinali) si copiano **come scritti**, il calcolo lo fa il codice.
- **Invarianti**:
  - nessun tool, nessuna scrittura, nessun testo per l'operatore scritto dal modello;
  - il verificatore è deterministico (formato, vocabolario, intervalli) e può rifiutare e far ripetere, fino a N tentativi, con il motivo del rifiuto come codice e mai con il testo dell'operatore;
  - ciò che il modello restituisce si riconduce alla fonte: un valore che non si ritrova nella fonte (stessa riga della tabella, o scritto nel messaggio) si scarta;
  - un dato mancante o ambiguo diventa una **domanda all'operatore** (un H), senza richiamare il modello;
  - il modello non sceglie il ramo del grafo: lo sceglie un D sul dato verificato;
  - token di uscita e timeout dichiarati.
- **Usi tipici**: comprendere il messaggio che avvia il processo, leggere una tabella di un altro agente, interpretare una **correzione in testo libero** in un punto di attesa H (il codice valida la transizione richiesta), riscrivere un piano modificato quando il codice lo verifica.
- **Anti-pattern**: un I con tool (è un R); un I il cui output finisce in un effetto senza D di validazione e H; testo delle fonti trattato come istruzione; valori copiati dalla fonte senza controllo di provenienza.
- **Base nel codice**: `RateizzazioneIntakeExecutor` con `RateizzazioneIntakeVerifier`, `RateizzazionePlanEditExecutor` con `RateizzazionePlanEditVerifier`.

## R – Ragionamento

- **Quando**: serve esplorare con più chiamate, scegliere cosa guardare, sintetizzare o interpretare.
- **Cosa fa**: segue l'obiettivo del passo, costruisce un piano, chiama tool in sola lettura, scrive appunti, produce una proposta con output tipizzato, viene verificato (controlli del codice, poi agente verificatore).
- **Ingresso**: obiettivo del passo, fascicolo del caso (i fatti già raccolti), contratto dell'output, limiti.
- **Uscita**: oggetto tipizzato (proposta + fatti con provenienza + esito: verificato o no, limite raggiunto, mancanze).
- **Invarianti**:
  - tool solo in sola lettura, dichiarati per nodo;
  - identità dal contesto, mai da parametri;
  - limiti di passi, token e tempo del nodo, contati dal codice;
  - l'uscita passa sempre da un D di validazione prima di arrivare a un H.
- **Anti-pattern**: R che chiama tool di scrittura; R i cui parametri finiscono in un effetto senza D e H; R senza schema dell'output; R che dipende dagli appunti per passare dati ai passi successivi.
- **Base nel codice**: il TestReasonAgent (vedi `Architettura-Scheletro.md` per cosa manca).

## H – Umano

- **Quando**: una verifica o una scelta spetta all'operatore, o l'azione è dispositiva.
- **Forme**: conferma/rifiuto di una proposta; scelta tra opzioni (`userChoice`); correzione in testo libero, che il modello interpreta in una transizione ammessa e il codice valida; domanda laterale in sola lettura che non cambia lo stato del workflow.
- **Invarianti**:
  - la risposta è legata alla richiesta in attesa e alla **versione** della proposta mostrata;
  - il workflow sta in attesa sul checkpoint (nessuno stato nel pod);
  - scadenza dell'attesa dichiarata;
  - ogni risposta è tracciata (chi, quando, versione).
- **Anti-pattern**: conferma implicita; conferma non legata alla versione; testo libero che salta la validazione.
- **Base nel codice**: `HitlWorkflowRunner`, `ConfirmationGate`, `userChoice`.

## E – Effetto

- **Quando**: azione dispositiva (scrittura, invio, cambio di stato) dopo un H approvato.
- **Ingresso**: la proposta approvata (versione confermata), non l'output grezzo del modello.
- **Invarianti**:
  - idempotente (una ripetizione non duplica l'effetto; `HitlRunScope.TryBeginEffectAsync`);
  - rivalida lo stato attuale dell'entità prima di scrivere (concorrenza ottimistica);
  - passa dalle API o dai servizi del prodotto, con i permessi dell'operatore;
  - esito tipizzato (riuscito, rifiutato dalla fonte, conflitto) instradato dal grafo; un rifiuto non si ritenta all'infinito;
  - mai dati personali nel log.
- **Anti-pattern**: E che usa parametri del modello non validati; E che scrive su DB saltando i servizi; E senza idempotenza; E raggiungibile senza passare da un H approvato.
- **Base nel codice**: `credit_create_installment_plan` della rateizzazione assistita.

## Schemi di grafo ricorrenti

- **Lineare**: D → R → D → H → E.
- **Con interpretazione**: D → I → D (instradamento sul dato verificato) → … → H → E; l'I legge anche le correzioni libere nei punti H.
- **Con correzione**: …→ H → (correggi) → I o R → D → H → …, con un massimo di giri dichiarato.
- **Con ripiego**: R con limite raggiunto → H che chiede all'operatore cosa fare (restringere, proseguire a mano) oppure D di ripiego.
- **Con rami**: D di instradamento su un fatto verificabile (tipo di cliente, importo) verso percorsi diversi, ciascuno con i suoi R/E.
- **Sola lettura**: D → R → H (l'operatore riceve la risposta, nessun E).
