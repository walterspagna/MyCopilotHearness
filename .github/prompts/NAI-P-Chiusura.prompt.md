---
agent: NAI04-A-SpecWriter
description: "Chiude una scheda di capability già bozzata (fase F4b): lint, piano di chiusura e domande all'analista, fino alla scheda pronta per la firma."
argument-hint: "<SessionId> oppure percorso della scheda in Processi/Schede/<Nome>/"
---
Esegui la **chiusura** (fase F4b, modalità chiusura di NAI04) della scheda `${input:scheda:SessionId o percorso della scheda, es. Processi/Schede/Rateizzazione}` seguendo `.github/skills/NAI-S-SheetClosure/SKILL.md`.

1. Se ti do un SessionId, leggi `Processi/Analisi/WorkFile/<SessionId>/state.json` e individua la scheda in `Processi/Schede/<Nome>/`; se ti do un percorso, cerca la sessione con `slug` corrispondente.
2. Esegui il lint, scrivi il piano di chiusura, chiudi da solo le lacune meccaniche e i dati dimostrativi ricavabili dall'esempio, poi **fermati con le domande per l'analista (HITL-S)**, numerate e raggruppate (massimo 8).
3. Applica le mie risposte, rilancia il lint e ripeti (massimo 3 giri).
4. Non firmare: a fine lavoro indicami i comandi `/NAI-P-Firma` e `/NAI-P-Handoff`.

Scrivi tutti gli artefatti in italiano e rispondimi in italiano.
