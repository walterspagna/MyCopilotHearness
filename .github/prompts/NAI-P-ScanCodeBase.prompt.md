---
agent: NAI02-A-CodeBaseExplorer
description: "Inventaria la CodeBase e proponi nuovi pattern di codice, senza analizzare un requisito."
---
Esegui solo la parte di **inventario e ricerca dei pattern** di NAI02:
1. Crea una sessione con slug `CodeBaseScan` usando lo script FileFactory.
2. Esegui `find-candidates` verso `Processi/Analisi/WorkFile/<SessionId>/02-inventory.tsv`.
3. Riassumi: classi per tipo (Manager/API/Service/Other), namespace principali, controller con le rotte.
4. Cerca pattern ricorrenti non ancora presenti in `Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md` e scrivi `02-pattern-proposals.md`.
5. Presenta le proposte e chiedimi: `apply all` / `apply <numbers>` / `skip`. Applica solo ciò che approvo e registralo in `Processi/Analisi/KnowledgeBase/NAI-HarnessChangeLog.md`.
