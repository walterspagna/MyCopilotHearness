---
name: NAI-S-SheetClosure
description: Metodo della fase F4b (chiusura della scheda) - porta la bozza di scheda di capability prodotta da NAI04 (livello L0, con "da verificare") a una scheda pronta per la firma dell'analista (lint L4 senza errori, nessuna domanda che blocca la generazione), chiudendo le lacune con l'analista invece di lasciarle all'agente di sviluppo. Usata da NAI04 in modalità chiusura e da NAI00.
---

# NAI-S-SheetClosure

**Perché esiste.** L'agente di sviluppo (`my-nai-development`, passo S0) rifiuta ogni scheda che non sia **L5** (firmata, in stato `pronta`, senza domande che bloccano la generazione). La bozza di F4 è per costruzione L0: nodi e contratti ci sono, ma mancano gli strumenti finti (`mock/`), gli scenari eseguibili, il blocco `steps`, i testi it/en e restano domande aperte. Senza questa fase la scheda arriva allo sviluppo incompleta e lo sviluppo si ferma. La chiusura è un'**intervista breve e mirata con l'analista**, guidata dal lint, che colma ogni lacuna **senza inventare nulla**.

Riferimenti normativi: formalismo `Processi/Scheda-Capability.md` (regole R1–R33, §5 scenari e finti, §3.2.2 regole comuni C1–C6), lint `Processi/Strumenti/scheda_lint.py`, schede di riferimento `Processi/Schede/Riscontri/` (sola lettura, senza H) e `Processi/Schede/GestioneSolleciti/` (con attese e scritture). In caso di conflitto vince il formalismo.

## 1. Criterio di uscita («pronta per la firma»)
Tutte le condizioni:
1. `meta.level: L4` dichiarato e `python Processi/Strumenti/scheda_lint.py <scheda>` termina con codice 0 (nessun errore da L2 a L4, SCHEMA ok);
2. nessuna domanda `aperta` con `blocks: generazione` (R13); l'unico errore ammesso a L5 è R18 (firma mancante);
3. ogni strumento di dominio ha il suo finto in `mock/` (R22) e non esiste più `mock/OPEN-POINTS.md`;
4. ogni esito di ogni nodo, ogni limite e ogni regola ha uno scenario eseguibile (R12, R15, R19, R20, R26, R29), `steps` è completo (R27) e la scheda dichiara e prova i comportamenti colloquiali della piattaforma (R30, R31, R32: testi `example_message` e `nothing_done`, fonti e provenienza dei nodi I, scenari `covers.conversation`);
5. le domande aperte rimaste sono solo `uso-reale` o `nessuno` e sono elencate nel rapporto.
Il livello **L5** non lo dichiara l'agente: lo ottiene la scheda con la firma dell'analista (`/NAI-P-Firma`). L6 (API vere nel catalogo) non è richiesto.

## 2. Che cosa si può colmare e come

| Tipo di lacuna | Esempi | Come si chiude |
|---|---|---|
| **Meccanica** | blocco `steps`; testi `it`/`en`; `asks_input: none`, `follow_up: none`; `meta.*_declared` (anche `conversation_declared`); `portal_contract`; `slots`; scadenza e tipo di conferma degli H se la piattaforma li fornisce (`meta.platform_defaults`); scenari per esiti già descritti; `test:` degli scenari; **regole comuni C5 e C6**: `texts.<lingua>.example_message` (dall'esempio dell'analista) e `nothing_done`, le `sources` dei nodi I (`message`, `history`, `history_table`) con il verificatore di provenienza, gli scenari `covers.conversation` (risposta non capita, testo che non conferma, risposta superata, attesa scaduta, riga di una tabella) | Si scrive direttamente, dal grafo e dagli esiti, **senza chiedere**; si elenca nel rapporto |
| **Dato dimostrativo** | valori dei finti e delle fixture (importi, date, codici soggetto, elenchi con 0/1/molti elementi) | Si ricavano dall'**esempio di interazione dell'analista** nel requisito, copiandone la forma e i valori; per i casi che l'esempio non copre si propone un dato **inventato e coerente** e si chiede conferma **una sola volta, in blocco** (domanda «dati dimostrativi»). Mai dati reali di clienti |
| **Regola, limite, valore o contratto di business non detto** | arrotondamento, ripartizione, tolleranze, permessi, testo di un errore, chi può confermare, cosa fare con un dato mancante, firma di un'API | **Domanda all'analista (HITL-S).** Mai un valore predefinito inventato; nel dubbio è di business |
| **Contratto dell'API vera** | quale endpoint, chi lo realizza, catalogo del dominio, scheda API | **Non blocca la generazione**: lo strumento resta con un finto (L5 lo ammette). Domanda `blocks: uso-reale`, con `status` dello strumento `unknown`/`new`/`change` |

Una lacuna **non** si chiude mai: togliendo la regola o lo scenario che la fa emergere; trasformando uno scenario in `executable: false` per far passare il lint (ammesso solo per comportamento di piattaforma o del modello, con `reason`); scrivendo un finto per «far tornare» il lint con dati che l'analista non ha approvato.

## 3. Come classificare `blocks` di una domanda aperta
- `generazione`: **senza la risposta lo sviluppo deve decidere un comportamento che l'operatore vede** (esito, testo, limite, regola, ordine di un controllo, campo di una firma di dominio che i finti devono riprodurre). Va chiusa prima della firma.
- `uso-reale`: la risposta serve solo per collegare l'API vera (proprietario dell'API, endpoint, catalogo, autorizzazioni di prodotto, ambienti). Con i finti la capability si genera e si collauda.
- `nessuno`: informativa.
Un errore frequente della bozza è marcare tutto `generazione`: in chiusura riclassifica ogni domanda con questo criterio e annota il motivo.

## 4. Il ciclo di chiusura (un giro = un'iterazione della scheda)
1. **Lint.** `python Processi/Strumenti/scheda_lint.py <scheda> --json`; raggruppa gli errori per regola.
2. **Piano di chiusura** (`Processi/Analisi/WorkFile/<SessionId>/04-closure-plan.md`, tabella): errore del lint → che cosa manca → tipo di lacuna (§2) → chi risponde → azione. Scrivi in italiano.
3. **Chiudi da solo** tutte le lacune meccaniche e i dati dimostrativi ricavabili dall'esempio; riesegui il lint.
4. **Raccogli le domande** per le lacune rimaste (business e dati dimostrativi non coperti). Ogni domanda: voce della scheda interessata, che cosa dicono il requisito e l'esempio, che cosa manca, **opzioni con un esempio** («se arriva X succede Y»), la **consigliata** marcata, e `Altro`. Massimo 8 domande per giro, raggruppate per nodo/strumento, chiuse quando possibile.
5. **Fermati (HITL-S)**: presenta le domande all'analista tutte insieme, numerate, e attendi. Imposta `phases.F4b.status = "waiting_user"`.
6. **Applica le risposte**: aggiorna blocchi e file; per ogni domanda chiusa metti nella voce di `open` `status: chiusa` e `answer: "<risposta>"`; registra domanda e risposta in `state.json.hitl[]` (tipo `HITL-S`) e nella tabella decisioni (§5 della scheda, «Decisioni di modellazione»). Se la risposta **cambia il grafo** (nuovo nodo, esito, H) aggiorna prima `01-operations.md` (NAI01) e poi la scheda; se introduce uno **strumento di dominio nuovo** rifai la ricerca (NAI02) e la classificazione (NAI03) solo per quelle righe e ripeti HITL-3 per esse.
7. **Incrementa `meta.version`** (0.1 → 0.2 …) a ogni giro in cui hai applicato risposte; aggiorna `date`.
8. **Ripeti da 1** finché il criterio di §1 è soddisfatto; al massimo **3 giri** di domande: se restano lacune, dichiara nel rapporto che la scheda **non è pronta** e perché (elenco con chi deve rispondere).
9. **Chiusura**: porta `meta.level` a `L4` solo se il lint a L4 termina con 0; scrivi in §18 della scheda comando, livello dichiarato e raggiunto, esito SCHEMA, elenco di ogni risultato non di avviso per regola (deve contenere solo R18 e voci L6) e le domande `uso-reale` rimaste. **Non firmare, non scrivere `status: pronta`, non scrivere `signed_*`**.

## 5. Linee guida per le parti più frequenti
- **Finti (`mock/`)**: uno per strumento di dominio (non `provided_by: capability`); chiavi di ricerca e risposte coerenti con la firma `in`/`out`; casi 0/1/molti dove la firma lo prevede; per le scritture `success`, `checks`, `effects`, idempotenza per chiave. Il comportamento dello strumento vero non si deduce: ciò che la firma non dice (es. quale errore dà una chiave inesistente) è una domanda di business.
- **Scenari**: uno per ogni esito di ogni nodo (R12), per ogni ciclo al limite, per ogni regola `constraint` che viola il vincolo (R20), uno di continuazione (C1) se un finale chiede dati, uno di seguito (C4) se dichiarato, **e quelli colloquiali (C5, C6, R32)**: risposta non capita in un H, testo su una conferma, seconda conferma della stessa richiesta, attesa scaduta, riga di una tabella dell'analisi indicata a parole (con `setup: { history_table }`). Solo il vocabolario del formalismo §5.1. I valori attesi vengono dall'esempio o dalle risposte dell'analista, mai dal codice esistente.
- **Nodi H**: tipo di conferma (`approval`, `choice`, `text`, `data`, `wait`), scadenza (`expiry` o `meta.platform_defaults.pending_expiry_minutes`), cosa mostra, correzioni massime.
- **Testi**: ogni testo per l'operatore in `it` e `en` con le stesse chiavi; i prefissi di `asks_input` iniziano un testo; mai dati del cliente nei passi della chat.
- **Dopo la firma** ogni modifica la invalida: la chiusura lavora solo su schede non firmate. Se la scheda è già firmata (`signed_*`), chiedi all'analista se aprire una nuova versione (versione + 1, stato `in revisione`).

## 6. Rapporto di chiusura (in `04-closure-report.md` e nel rapporto finale)
Tabella degli errori del lint prima/dopo, domande poste e risposte, lacune chiuse senza domanda (meccaniche e dimostrative, con la fonte), domande `uso-reale` rimaste, livello raggiunto, e i **comandi successivi** per l'analista: `/NAI-P-Firma <scheda>` e poi `/NAI-P-Handoff <scheda>`.
