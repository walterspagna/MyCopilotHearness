# Scheda di processo – <nome del processo>

> Si compila **con un operatore reale** che esegue il processo ogni giorno, non da soli. Dove una risposta manca, si scrive «da chiarire» e si porta nelle domande aperte.

| Voce | Valore |
|---|---|
| Versione / data | |
| Compilata con | (operatore, ruolo, reparto) |
| Prodotto / applicativo | |
| Stato | bozza / validata dall'operatore / in sviluppo / in ombra / in produzione |

## 1. Obiettivo e frequenza
- Esigenza a cui risponde il processo, in una frase:
- Chi lo esegue, quante volte al giorno, in quanto tempo oggi:
- Input di partenza (cliente, fornitura, documento, altro) e come arriva:
- Risultato atteso (risposta, documento, azione dispositiva):
- Il processo dura più di una sessione di lavoro? (giorni di attesa, passaggi ad altri reparti):

## 2. Mappa del processo (come lo fa l'operatore oggi)
Un passo per riga, con la maschera o funzione che usa oggi.

| # | Passo | Maschera / funzione attuale | Cosa guarda o decide l'operatore | Cosa appunta |
|---|---|---|---|---|
| 1 | | | | |

## 3. Classificazione dei passi

| # | Tipo (D/I/R/H/E) | Perché | API / strumenti | Input | Output (schema) | Fatti raccolti (con fonte) |
|---|---|---|---|---|---|---|
| 1 | | | | | | |

Per ogni passo I: testo e fonti da interpretare, schema dell'output, controlli del verificatore, tentativi massimi, cosa diventa domanda all'operatore.
Per ogni passo R: obiettivo in una frase, tool in sola lettura ammessi, limiti (passi, token, tempo), criteri di qualità della risposta.

## 4. Punti di attesa dell'operatore (H)
| Dopo il passo | Cosa vede l'operatore | Opzioni | Correzione in testo libero ammessa? | Scadenza dell'attesa |
|---|---|---|---|---|

## 5. Azioni dispositive (E)
| Passo | Cosa scrive | API / servizio | Idempotenza (come si riconosce una ripetizione) | Rivalidazione prima della scrittura | Cosa succede se la fonte rifiuta |
|---|---|---|---|---|---|

## 6. Grafo e fascicolo del caso
Questa sezione è ciò che permette di scrivere il workflow: i nodi delle sezioni 3-5 con le loro transizioni. Ogni esito di ogni nodo ha una destinazione; un esito senza destinazione è una voce mancante della scheda.

**Nodi**: un id per nodo (`N1`, `N2`, …, `H1`, …) uguale a quello usato nelle sezioni 3-5.

**Transizioni**

| Nodo | Esito (nome tipizzato) | Condizione | Nodo successivo | Giri massimi |
|---|---|---|---|---|
| | `Ok` | | | |
| | `Errore` / `Ambiguo` / `Verified=false` / `LimitReached` / `Rifiutato` / `Conflict` / … | | | |

- Esiti da considerare per tipo: **D** (esito di business, errore tipizzato), **I** (valido, ambiguo, rifiutato dopo N tentativi), **R** (`Verified`, `LimitReached`, mancanze), **H** (conferma, scelta, correzione, rifiuto, scadenza), **E** (`Saved`, `Conflict`, `Rejected`, `Unknown`).
- Il ramo lo sceglie sempre un D sul dato verificato, mai il modello.
- Ogni ciclo (correzione, ripiego) dichiara il numero massimo di giri e cosa succede al limite.
- Stati finali: elencare ciascuno, con il testo per l'operatore (composto dal codice) e se ha scritto qualcosa.

**Fascicolo del caso** (ciò che passa da un nodo al successivo; non si usano gli appunti dell'agente)

| Fatto / campo | Tipo | Scritto da (nodo) | Fonte (API, tool, messaggio) | Letto da (nodi) | Da rivalidare prima dell'effetto? |
|---|---|---|---|---|---|
| | | | | | |

- Ogni fatto ha la sua fonte: un valore senza fonte non entra nel fascicolo.
- Il fascicolo può invecchiare (casi di giorni): indicare cosa si rivalida prima di E.
- Dati personali: indicare cosa del fascicolo non deve mai arrivare al modello né ai log.

## 7. Verifiche e criteri
- Controlli deterministici sull'output dei passi R (cifre ricalcolate, valori ammessi, invarianti di business):
- Cosa fa un operatore esperto per «attenta verifica» prima dell'azione dispositiva:
- Casi limite ed eccezioni note (clienti particolari, importi soglia, stati anomali):

## 8. Permessi e dati
- Ruoli che possono eseguire il processo e le singole azioni dispositive:
- Dati personali o sensibili coinvolti; cosa può arrivare al modello (`PiiMode`), identificativi opachi previsti:
- Tenant / ambiti:

## 9. Cosa sta solo nelle maschere
Logica, regole o controlli che oggi vivono solo nel front-end e non nelle API (o che l'operatore fa «a occhio»):

## 10. Interazione in chat
- Domande frequenti che l'operatore farebbe durante il processo (sola lettura):
- Contenuti da mostrare (tabelle, documenti, Excel/PDF) o pagine da aprire nel front-end esistente:

## 11. Valutazione
- Casi reali per il golden dataset (quanti, come si ottengono, anonimizzazione):
- Metriche (tempo, correttezza della proposta, tasso di correzione dell'operatore):
- Piano per la fase in ombra:

## 12. Domande aperte
| # | Domanda | A chi | Stato |
|---|---|---|---|
