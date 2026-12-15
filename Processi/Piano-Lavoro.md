# Piano di lavoro

## Fasi

| Fase | Contenuto | Uscita |
|---|---|---|
| **0 – Documenti** (fatta) | Principi, catalogo D/I/R/H/E, scheda di processo, architettura dello scheletro, ADR 0001 e 0002 | Questi documenti |
| **0b – Scheda retroattiva** (fatta, bozza 1) | Scheda della rateizzazione assistita ricavata da codice e schede esistenti, per tarare template e catalogo; criteri di confronto decisi qui, prima di vedere i risultati | Tipo I nel catalogo. La scheda retroattiva (vecchio formato, workflow versione 4) è stata eliminata il 14/12/2026: si rifarà nel nuovo formalismo dal codice aggiornato del CreditAgentRefactor |
| **0c – Processo inventato** (fatta; la bozza 2 è stata eliminata il 14/12/2026, superata dalla [scheda di Gestione solleciti](Schede/GestioneSolleciti/GestioneSolleciti.scheda.md) ricavata dal codice) | Scheda e scenari di un processo dimostrativo che esercita i casi difficili (correzione con massimo di giri, limite raggiunto e ripiego, conflitto di concorrenza, ripetizione dell'effetto, rifiuto della fonte) e include almeno un passo I e un passo R | Scheda e scenari S01–S22 |
| **2 – Scheletro** | Workflow D → I → R → D → H → E sul processo inventato, accanto a TestReasonAgent; contratto del passo I; modifiche al nodo R (output tipizzato, fascicolo, limiti per nodo, esito instradabile) | Scheletro che gira in locale con test e golden dataset |
| **2b – Rateizzazione sullo scheletro** | **Passo A**: stessa mappa e stessi passi (D, I, H, E) sullo scheletro, in un componente e una capability separati; l'originale resta il riferimento di parità; confronto sui criteri della scheda retroattiva. **Passo B**, solo se A regge: estensione con un nodo R che propone i termini dallo storico dei pagamenti, misurata a parte. Poi si decide se sostituire | Rapporto di confronto |
| **1 – Primo processo reale** | Scelta del processo, scheda compilata **con un operatore reale** (intervista), casi reali per il golden dataset | Scheda validata dall'operatore |
| **3 – Ombra e valutazione** | Sul processo reale: l'agente propone, l'operatore lavora come sempre; confronto delle uscite; misura di correttezza, tempi, tasso di correzione | Rapporto e decisione di passare ad azioni dispositive |
| **4 – Generalizzazione** | Promozione del nodo R e del contratto I in `AI.Framework`; agenti dell'harness (process-designer: intervista → scheda; scheda → scheletro MAF; valutazione) | Libreria e strumenti riusabili |
| **5 – Scheda strutturata e due agenti** (in corso) | Fatto il 14/12/2026: [scheda di Gestione solleciti](Schede/GestioneSolleciti/GestioneSolleciti.scheda.md) a L4 nel nuovo formalismo (grafo, contratti, regole, 38 scenari con test), [schema JSON e lint](Strumenti/README.md) con i loro test; firmata (0.4). Passo 1, fatto il 14/12/2026: scenari **eseguibili** (39, di cui 37 eseguibili dall'oracolo) con punti di controllo e fixture, regola R19 ed esportazione `--export-scenarios`; versione 0.5 firmata. Passo 2, fatto il 14/12/2026: oracolo `API.TEST/NetaCreditAgent.ACCEPTANCE`; la controprova ha trovato buchi negli scenari, chiusi con la versione 0.6 (S04b, S07b, S10 più stretto, regola R20): 39 scenari eseguibili verdi, i tre difetti introdotti ora tutti presi. Passo 3, fatto il 15/12/2026: refactoring piattaforma/capability del codice scritto a mano, a comportamento invariato (614 test unitari e 40 di accettazione verdi), e copia per sottrazione `Agents/NetaCreditAgent.Gen` (compila senza capability, l'oracolo vi fallisce i 39 scenari). Passo 4, fatto il 15/12/2026: agente `my-nai-development` con la skill `my-nai-sviluppo` (bozza v0), primo giro di generazione alla cieca su `Agents/NetaCreditAgent.Gen`: build pulita, 115 test unitari, copertura 98,4%, oracolo 40/40 con un solo giro di correzione; 17 buchi della scheda e 4 della piattaforma nel [rapporto](Generazioni/2026-12-15-GestioneSolleciti/Rapporto.md). Da fare: adeguare il codice al formalismo degli strumenti di dominio (fatto nell'harness il 15/12/2026: stato dell'API vera, strumenti finti `mock/` nel pacchetto, passo `mock` degli scenari, livello L6 uso reale, [catalogo del credito](Cataloghi/credito/catalogo.md) e schede API; scheda di Gestione solleciti 0.8 da rifirmare): strumento finto generico nella piattaforma di NetaCredit (Hand e Gen) al posto della fonte dimostrativa, oracolo che comanda i finti, nuova esportazione degli scenari; poi scheda ricavata da una capability di sola lettura di CreditAgentRefactor e sua generazione in NetaCreditAgent, poi Rateizzazione; decidere quali buchi della seconda generazione (15/12/2026, scheda 0.7 firmata: oracolo 40/40 al primo tentativo, 152 test, copertura 97,4%, [confronto](Generazioni/Confronto-2026-12-15-GestioneSolleciti.md)) chiudere nella scheda e quali nella piattaforma; NAI_Analysis_Agent v0; prova di mappatura su tre flussi reali; schede del CreditAgent (Rateizzazione, Riscontri, Soggetti, SituazioneContabile). NAI_Development_Agent «vero» dopo i gap 15 e 16. Vedi [Harness-Due-Agenti](Harness-Due-Agenti.md) e [ADR 0005](adr/0005-scheda-capability-e-due-agenti.md) | Agenti nell'harness NAS, scheda firmata per ogni nuova capability |

Gli agenti dell'harness (fase 4) si costruiscono dopo il primo caso: servono quelli che il lavoro reale mostra necessari. Se lo scheletro non regge i casi difficili della fase 0c, la fase 2b non parte. La fase 1 (processo reale con un operatore) non è disponibile ora (decisione 07/12/2026): si fa dopo lo scheletro, quando c'è un operatore.

## Criterio per scegliere il primo processo

Frequente, mappa chiara, per lo più di lettura, API già disponibili, **una sola** azione dispositiva alla fine, operatore disponibile a compilare la scheda. Candidati da valutare: un altro processo di credito o di fornitura. La rateizzazione assistita non è il «primo processo reale»: è il banco di prova del metodo (fasi 0b e 2b).

## Come si esegue la fase 2

È un caso lungo dell'harness NAS (nuovo componente `AI.Framework`): parte con la sessione (`NAS-S-Sessione`), una User Story di Azure DevOps con Acceptance Criteria, piano a task e revisione. Il codice sta nel repository NETAOS-NETAASSISTANT-BACKEND, con test in `API.TEST` e documentazione aggiornata (regola 8 del repository). Questa cartella resta il posto per design e schede.

## Domande aperte

| # | Domanda | Stato |
|---|---|---|
| 1 | Quale processo reale è il primo (fase 1)? Serve un operatore: oggi non disponibile | Aperta |
| 2 | Nome del progetto scheletro in `Agents/` | Aperta |
| 3 | Dove vivono run e fascicolo: tabelle `NAI_*` del database del tenant (come i run del motore HITL) o tabella dedicata? | Aperta |
| 4 | Il processo può durare più giorni? Che scadenza ha l'attesa dell'operatore? | Dipende dal processo |
| 5 | Token passthrough verso le API del prodotto: disponibile per le API del primo caso? | Da verificare |
| 6 | `PiiMode` del primo processo e identificativi opachi | Dipende dal processo |
| 7 | Front-end: quali contratti (`userChoice`, `workflowPending`, allegati) bastano per il primo caso? | Da verificare |
