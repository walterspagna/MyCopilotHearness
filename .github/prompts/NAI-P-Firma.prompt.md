---
description: "Firma una scheda di capability (solo l'analista): verifica il lint e, dopo la conferma esplicita, esegue scheda_lint.py --sign."
argument-hint: "Percorso della scheda, es. Processi/Schede/Rateizzazione/Rateizzazione.scheda.md"
tools: ['read', 'search', 'execute', 'vscode/askQuestions']
---
Sei al servizio dell'**analista**, che ha lanciato questo prompt per **firmare** la scheda `${input:scheda:Percorso della scheda (.scheda.md)}`. La firma significa: «chi conosce il processo approva la scheda come base per lo sviluppo». È l'unico caso in cui un agente può scrivere `signed_*`, e solo con la conferma esplicita qui sotto.

1. **Controllo**: dalla radice del repository esegui `python Processi/Strumenti/scheda_lint.py <scheda>` e leggi l'esito. Se `meta.status` è già `pronta` con firma valida, dillo e fermati.
2. **Prerequisiti** (se manca uno, **non proseguire** e dì quale): SCHEMA ok; nessun errore da L2 a L4 (R1–R17, R19–R22, R25–R29, R12, R15, R20); nessuna domanda `aperta` con `blocks: generazione` (R13); in `mock/` non c'è `OPEN-POINTS.md`. Gli unici errori ammessi sono R18 (firma mancante) e quelli di L6.
3. **Riepilogo per l'analista**: nome della capability, versione, livello dichiarato/raggiunto, numero di nodi per tipo, strumenti di dominio e loro stato (`existing`/`change`/`new`/`unknown`), domande `uso-reale` rimaste, scenari totali ed eseguibili.
4. **Conferma esplicita**: usa `vscode/askQuestions` e chiedi all'analista di scrivere **il proprio nome** come firmatario e di confermare («Firmo la scheda <Nome> versione <v>»). Senza una risposta affermativa esplicita **non firmare**. Non ricavare il nome da git, dall'utente di sistema o dalla cronologia.
5. **Firma**: `python Processi/Strumenti/scheda_lint.py <scheda> --sign "<Nome Cognome>"`. Poi rilancia il lint: deve dire «livello raggiunto: L5».
6. Riporta il risultato e il passo successivo: `/NAI-P-Handoff <scheda>`. Ricorda che ogni modifica successiva a blocchi, istruzioni o finti **invalida la firma**.

Rispondi in italiano, in modo breve.
