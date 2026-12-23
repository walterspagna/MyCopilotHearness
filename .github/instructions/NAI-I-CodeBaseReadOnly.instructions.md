---
applyTo: "CodeBase/**"
description: "La CodeBase è in sola lettura per ogni agente NAI."
---
- Non creare, modificare, rinominare, spostare o eliminare mai file sotto `CodeBase/`.
- Non eseguire mai comandi di build, restore, test, format o git che modifichino l'albero di lavoro sotto `CodeBase/`.
- Lettura e ricerca sono consentite. Cita il codice come `CodeBase/<relative path>:<line>`.
- Se sembra necessaria una correzione nel codice, scrivila come nota nel rapporto — il codice lo modifica l'harness di sviluppo, non NAI.
