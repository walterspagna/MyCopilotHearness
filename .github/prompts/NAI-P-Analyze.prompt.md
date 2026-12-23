---
agent: NAI00-A-Orchestrator
description: "Avvia una nuova analisi NAI per un requisito funzionale (file in Processi/Analisi/Input/ o testo incollato): dal requisito alla scheda di capability pronta per la firma."
argument-hint: "Processi/Analisi/Input/NAI-Req_<Slug>.md  oppure incolla il requisito"
---
Avvia una **nuova** sessione NAI seguendo `.github/agents/NAI00-A-Orchestrator.agent.md`.

Sorgente del requisito: ${input:requirement:Percorso in Processi/Analisi/Input/ o testo del requisito}

Esegui F0 → F5 con tutti i gate, **compresa la chiusura della scheda (F4b)** che porta la scheda a «pronta per la firma». Fermati a ogni HITL (HITL-1, HITL-2, HITL-P, **HITL-D revisione della bozza del report prima di F3**, **HITL-3 obbligatorio**, **HITL-S domande di chiusura**) e attendi le mie risposte.
Scrivi tutti gli artefatti in italiano e rispondimi in italiano. Non firmare la scheda: la firma è mia (`/NAI-P-Firma`).
