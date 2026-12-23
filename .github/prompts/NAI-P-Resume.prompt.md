---
agent: NAI00-A-Orchestrator
description: "Riprendi una sessione NAI interrotta a partire dal suo state.json."
argument-hint: "<SessionId> (facoltativo)"
---
Riprendi la sessione NAI `${input:sessionId:SessionId, lascia vuoto per elencare le sessioni aperte}`.

1. Se non viene indicato un SessionId, elenca le cartelle in `Processi/Analisi/WorkFile/` il cui `state.json.status` non è `completed` (le più recenti per prime) e chiedi quale riprendere.
2. Leggi `state.json`, riporta lo stato delle fasi e le domande HITL in sospeso.
3. Riparti dalla prima fase non `done`. Non saltare mai HITL-3.
