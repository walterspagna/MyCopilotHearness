---
agent: NAI00-A-Orchestrator
description: "Mostra lo stato dell'harness: controlli di setup, dimensione dell'inventario della CodeBase, statistiche del catalogo, sessioni aperte."
---
**Non** avviare alcuna analisi. Riporta:
1. Controllo di setup F0 (agenti, skill e file della KnowledgeBase richiesti) — presente / mancante.
2. `CodeBase/`: numero di file `*.cs` e cartelle di primo livello.
3. Catalogo: numero di righe per stato (`verified`, `to_implement`, `doubtful`, `withdrawn`), ultimo ID usato (`Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.counter`).
4. Sessioni in `Processi/Analisi/WorkFile/`: id, stato, fase corrente, HITL in sospeso.
5. Ultime 5 voci di `Processi/Analisi/KnowledgeBase/NAI-HarnessChangeLog.md`.
Rispondi con tabelle compatte.
