---
description: "Verifica che una scheda firmata sia pronta per l'agente di sviluppo (L5) e prepara i parametri per My NAI Development. Non genera codice."
argument-hint: "Percorso della cartella o del file della scheda, es. Processi/Schede/Rateizzazione"
tools: ['read', 'search', 'execute']
---
Verifica il **passaggio dall'analisi allo sviluppo** per la scheda `${input:scheda:Cartella della scheda o file .scheda.md}`. Non modifichi nulla.

1. Dalla radice del repository: `python Processi/Strumenti/scheda_lint.py <scheda.md>`. L'agente di sviluppo (passo S0) accetta solo «livello raggiunto: L5». Se non lo è, dì **perché** (per regola) e quale comando serve: `/NAI-P-Chiusura` se mancano finti, scenari o risposte dell'analista; `/NAI-P-Firma` se manca solo la firma (R18).
2. Controlla la cartella del pacchetto: `<Nome>.scheda.md`, `instructions/` con tutti i file citati da `descriptor.instruction_ids` e dai `node-details`, `mock/` con un finto per ogni strumento di dominio e **senza** `OPEN-POINTS.md`.
3. Se è pronta, scrivi il **blocco di parametri** per l'agente `My NAI Development` (vedi la skill `my-nai-sviluppo`, tabella «Parametri»), con i percorsi relativi alla radice del repository:
   - `SCHEDA`: cartella della scheda;
   - `RAPPORTO`: `Processi/Generazioni/<aaaa-mm-gg>-<Nome>/Rapporto.md` (data di oggi);
   - `MODALITA`: `con-codice` (uso normale) oppure `cieca` (misura quanto la scheda basta da sola);
   - `SERVER`, `TEST`, `ORACOLO`, `VIETATI`: da chiedere a chi lancia lo sviluppo (dipendono dalla cartella del backend sul suo computer; non indovinarli).
4. Chiudi con una riga: «Pronta per lo sviluppo» oppure «Non pronta: …».

Rispondi in italiano, in modo breve.
