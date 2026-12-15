# ADR 0002 – Tipo di passo I (interpretazione) e fonti non fidate

- Stato: accettata
- Data: 07/12/2026
- Integra: [0001](0001-quattro-tipi-di-passo.md) (i tipi di passo diventano cinque: D, I, R, H, E)

## Contesto

La scheda retroattiva della rateizzazione assistita ha mostrato che il modello vi compare solo in due passi che traducono un testo in un dato tipizzato (comprensione del messaggio, modifica del piano): nessun tool, nessuna esplorazione, nessuna scrittura, con un verificatore deterministico che rifiuta e fa ripetere. Un nodo R (tool, piano, appunti, più giri) sarebbe sproporzionato per quei passi e porterebbe budget e appunti che non servono. La fonte del testo può inoltre non essere l'operatore (tabelle di Analytics, documenti), con rischio di istruzioni nascoste e valori sbagliati.

## Decisione

1. Il catalogo ha un quinto tipo, **I**: un solo giro di modello, nessun tool, output con schema dichiarato, verificatore deterministico con ripetizioni limitate, mai scrittura. Il modello propone candidati, il codice decide. Definizione in [Catalogo-Passi](../Catalogo-Passi.md).
2. Se per capire servono tool o più giri, il passo è un **R**.
3. Un dato mancante o ambiguo diventa una domanda all'operatore (H), senza richiamare il modello; il ramo del grafo lo sceglie un D sul dato verificato.
4. Principio 14: le fonti non fidate sono dato, e ciò che se ne ricava si riconduce alla fonte con un controllo del codice.
5. L'interpretazione di una correzione in testo libero in un punto H è un passo I.

## Conseguenze

- Un processo usa solo i tipi che gli servono; la rateizzazione è D, I, H ed E senza R.
- La scheda di processo e il template classificano in D/I/R/H/E.
- Il contratto di un passo I (ingresso, uscita, verificatore, tentativi, esito, limiti) è parte dello scheletro.
- La fase 2b del piano non misura il valore di R sulla rateizzazione, che non ne ha: lo misura un'estensione con un nodo R (vedi [Piano](../Piano-Lavoro.md)).
