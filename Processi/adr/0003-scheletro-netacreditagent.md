# ADR 0003 – Lo scheletro è il progetto NetaCreditAgent

- Stato: accettata (la parte sulle tabelle dedicate per appunti e piani è sostituita dall'[ADR 0004](0004-appunti-e-piani-in-una-tabella.md))
- Data: 07/12/2026
- Integra: [0001](0001-quattro-tipi-di-passo.md), [0002](0002-tipo-di-passo-i-e-fonti-non-fidate.md)

## Decisione

1. Lo scheletro non è un secondo progetto «accanto a TestReasonAgent» ma un nuovo agente verticale **`NetaCreditAgent`** (`Agents/NetaCreditAgent` nel repository NETAOS-NETAASSISTANT-BACKEND, sul ramo `feature/testWalterAgent`, vedi la modifica in fondo), di laboratorio, affianco a `CreditAgentRefactor` (che resta l'agente crediti attivo e non cambia).
2. Dispatcher interno **minimo**: catalogo delle capability per richiesta, scelta esplicita, livello 1 (`analytics` o `credit`) con `handoff` ad Analytics (dominio fisso `ESTRATTOCONTO`, eseguito dal portale); niente router di secondo livello né workflow di routing finché c'è una sola capability.
3. Prima capability: `CreditGestioneSollecitiAgent`, dalla scheda del processo inventato della fase 0c (eliminata il 14/12/2026: oggi fa fede la [scheda di Gestione solleciti](../Schede/GestioneSolleciti/GestioneSolleciti.scheda.md), ricavata dal codice e firmata). Si innesca anche da una tabella di Analytics tramite il contesto condiviso (passo I, codice soggetto nella stessa riga).
4. Il nodo R si **copia** da `TestReasonAgent/Reasoning/` (stesso ramo) con output tipizzato, limiti per nodo ed esito instradabile; appunti e piani di esecuzione in tabelle dedicate nel database del tenant; il TestReasonAgent resta intatto; promozione in `AI.Framework` dopo la prova.
5. Dati dimostrativi con codici soggetto in stile Analytics; effetto E su uno store finto.
6. Chat come la rateizzazione assistita: motore HITL, `userChoice`, approvazione strutturata, testi composti dal codice.
7. Aggancio al portale come per `Reason_Agent`: ramo di prova, righe minime, senza pipeline.

## Conseguenze

- Il TestReasonAgent diventa il riferimento da cui si copia il nodo R, non il progetto dello scheletro.
- Esiste una duplicazione temporanea del ciclo di ragionamento, da chiudere con la promozione in libreria.
- Il lavoro è tracciato nella sessione `SES_2026-12-07_170142_neta-credit-agent-gestione-solleciti` dell'harness NAS (User Story 72799).

## Modifica del 07/12/2026 (stesso giorno)

Il codice non sta su un ramo nuovo `feature/NetaCreditAgent` da `dev`, ma sul ramo già in uso **`feature/testWalterAgent`**, che contiene il TestReasonAgent. Appunti e piani di esecuzione del nodo R si registrano in tabelle dedicate (non `NAI_REASON_NOTE`).
