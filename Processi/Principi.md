# Principi

Valgono per ogni processo. Se un processo ha bisogno di una deroga, si scrive in un ADR del processo.

## 1. Il grafo è il processo, il modello è un esecutore
La sequenza dei passi, le condizioni di passaggio e i punti di attesa dell'operatore stanno nel workflow (codice), non in un prompt. Il modello non decide quale passo viene dopo e non può saltare una verifica. Un nodo R riceve solo il proprio obiettivo, i propri tool, i propri limiti e il contratto dell'output.

## 2. Il modello non scrive mai
I tool a disposizione di un nodo R sono in **sola lettura** e dichiarati per nodo (allow-list); un nodo I non ha tool. Un'azione dispositiva è un nodo E, scritto nel codice, che parte solo da una proposta approvata. I parametri di un effetto non li compone il modello: li ricava il codice dalla proposta approvata, rivalidandoli contro le fonti.

## 3. Output tipizzato, validato dal codice
Un nodo I o R produce un oggetto con uno schema dichiarato (non testo libero). Il codice valida schema, valori ammessi e invarianti prima di passare oltre; tutto ciò che è cifra, data, identificativo o stato si **ricalcola o riconferma dalle fonti** (API), non si fida del testo del modello. Se il modello produce un risultato calcolato (per esempio un piano di rate modificato), il codice lo **verifica** con regole deterministiche (somme, ordine, limiti) e lo rifiuta se non torna.

## 4. Fatti con provenienza
Ciò che il passo ha raccolto è un **fascicolo del caso**: valori tipizzati con la fonte (tool o API, parametri non sensibili, momento). La proposta all'operatore cita i fatti su cui si basa. Gli appunti liberi del nodo R sono un blocco note dell'agente, non il passaggio di consegne tra i passi.

## 5. L'operatore decide, con ciò che ha visto
La conferma è legata alla **versione della proposta** che l'operatore ha visto: se la proposta cambia, la conferma non vale. L'operatore può confermare, scegliere tra opzioni, correggere con testo libero (il codice valida la transizione richiesta) o rimandare a un passo R. Ogni conferma è tracciata (chi, quando, quale versione).

## 6. L'effetto è sicuro da ripetere e da rifiutare
Un nodo E è idempotente (una ripetizione non duplica l'effetto), rivalida lo stato attuale dell'entità prima di scrivere (concorrenza ottimistica; il caso può durare giorni), passa dalle API o dai servizi del prodotto che hanno già validazioni e permessi, e non scrive direttamente sul database.

## 7. Identità e permessi dell'operatore
Tenant e utente vengono dal token, mai dal modello né dalla richiesta. Le chiamate alle API del prodotto avvengono con i permessi dell'operatore (token passthrough o equivalente), così l'agente non può fare ciò che l'operatore non può fare.

## 8. Limiti contati dal codice
Passi, token e tempo di un nodo I o R sono limiti del codice, per nodo. Un limite raggiunto non è un errore: è un esito (`Verified=false`, `LimitReached`) che il grafo instrada (chiedere all'operatore, riprovare con un budget minore, percorso deterministico di ripiego).

## 9. Il testo dei tool è dato, non istruzione
Risultati delle API, appunti e documenti letti non possono cambiare le istruzioni né i parametri di un effetto (prompt injection). L'output di un nodo R non diventa mai parametro di un tool di scrittura senza validazione deterministica e conferma.

## 10. Dati personali
Si decide per processo cosa arriva al modello (`PiiMode`): preferire identificativi opachi che il codice risolve. Una deroga si documenta nella scheda del processo.

## 11. Nessuno stato nel pod
Run, fascicolo e checkpoint stanno nel database del tenant; niente stato in memoria che sopravviva alla richiesta. Un nodo R è in sola lettura, quindi può essere rieseguito se il pod muore a metà; dopo l'approvazione non si riesegue perché il suo output è nel checkpoint.

## 12. Si misura prima di fidarsi
Ogni processo ha un golden dataset di casi reali e una fase **in ombra** (l'agente propone, l'operatore lavora come sempre, si confrontano le uscite) prima di eseguire azioni dispositive.

## 13. Dove non serve l'AI, non si usa
Un passo che si può scrivere come regola o chiamata deterministica è D. Il modello entra solo dove il linguaggio non è riducibile a regole (I) o dove l'esplorazione e la sintesi non lo sono (R). Tra I e R si sceglie il più semplice: I se basta un giro di modello senza tool.

## 14. Le fonti non fidate sono dato, e si controllano
Messaggi, tabelle di altri agenti (Analytics), documenti e risultati dei tool possono contenere istruzioni (prompt injection) o valori sbagliati. Un passo I o R li tratta come dato; ciò che ne ricava si riconduce alla fonte con un controllo del codice (stessa riga, stesso documento, valore presente nel testo) e un valore che non si ritrova si scarta. Un dato mancante o ambiguo diventa una domanda all'operatore, non un'ipotesi del modello.
