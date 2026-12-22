# MyCopilotHearness

Questa cartella è un harness Copilot personale, non un'applicazione.

- Modifica solo file di questa cartella; non toccare le altre cartelle del workspace.
- Ogni nuovo strumento ha prefisso `my-` e segue i modelli in `Templates/`.
- Qui non vanno regole di dominio, standard del framework o segreti. Unica eccezione: `Processi/` contiene note di design personali sugli agenti di processo (non standard NET@SAAS, non linee guida del team), da promuovere ai repository condivisi quando maturano.
- Prima di scrivere frontmatter, verifica la sintassi corrente nella documentazione ufficiale di VS Code.
- Non fare commit né push senza chiedere.
- **Due tipi di ritocco** (decisione del 18/12/2026): un ritocco **spot** su un punto preciso si fa direttamente sul codice e genera uno **scostamento dalla scheda**, che si annota nel documento del progetto (da riportare nella scheda alla prossima versione); un ritocco **generale** lo dice l'utente nella richiesta e deve valere per tutte le capability: si mette a fattor comune (regola in `Processi/Scheda-Capability.md` §3.2.2, piattaforma, skill dell'agente di sviluppo) e non si ripete in ogni scheda. Regole comuni finora: C1 (continuazione delle richieste di informazioni), C2 (cultura dell'utente: testi da chiavi it/en), C3 (passi della chat, `workflowSteps`) e C4 (seguito di una risposta: «E XYZ999?» riprende dalla richiesta precedente ciò che manca).
