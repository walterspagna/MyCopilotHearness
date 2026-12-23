---
agent: NAI03-A-CatalogMatcher
description: "Rivedi il Catalogo delle operazioni: ricontrolla le voci to_implement e doubtful rispetto alla CodeBase attuale."
---
Rivedi `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` **senza** un requisito:
1. Per ogni voce `to_implement`, cerca nella CodeBase (inventario + lettura) — se ora è implementata, proponi `verified` con il percorso dell'operazione e la sorgente.
2. Per ogni voce `doubtful`, proponi `verified`, `to_implement` o `withdrawn` con motivazione.
3. Controlla le convenzioni di naming e i possibili duplicati (stesso intento, nomi diversi).
4. Presenta le proposte come tabella in stile HITL-3 e attendi la mia approvazione prima di modificare il catalogo. Gli ID non vengono mai rinumerati.
