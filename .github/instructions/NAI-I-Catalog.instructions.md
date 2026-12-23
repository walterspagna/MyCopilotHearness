---
applyTo: "Processi/Analisi/KnowledgeBase/NAI-*"
description: "Regole per modificare la KnowledgeBase NAI (catalogo, pattern, registro delle modifiche)."
---
- `NAI-OperationCatalog.md`: solo aggiunta in coda per le nuove righe; le righe esistenti possono cambiare solo *Stato*, *Specifica*, *Ultimo aggiornamento* e una nota di estensione. Non rinumerare/rinominare/eliminare mai le righe.
- I nuovi ID derivano solo da `.github/skills/NAI-S-CatalogManagement/scripts/next-operation-id.*`. Non modificare mai a mano `NAI-OperationCatalog.counter`.
- Gli aggiornamenti del catalogo avvengono solo dopo l'approvazione HITL-3 (o l'approvazione esplicita in `/NAI-P-CatalogReview`).
- `NAI-CodePatterns.md` e `NAI-HarnessChangeLog.md` cambiano solo dopo l'approvazione HITL-P.
- Italiano, tabelle Markdown, una riga per riga, nessun a capo dentro le celle (usa `<br>` se serve).
