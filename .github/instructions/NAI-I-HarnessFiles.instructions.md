---
applyTo: ".github/**/NAI*,.github/skills/NAI-S-*/**"
description: "Regole per modificare i componenti dell'harness NAI (agenti, prompt, istruzioni, skill)."
---
- Ambito: solo i componenti NAI (file `NAI*` in `.github/` e `.github/skills/NAI-S-*/`). Gli strumenti personali `my-*` e gli altri repository del workspace seguono regole proprie.
- I file dell'harness cambiano solo dopo l'approvazione esplicita dell'utente (HITL-P) o su richiesta esplicita dell'utente in chat.
- Rispetta la nomenclatura: agenti `NAInn-A-<Name>.agent.md` (00 = orchestratore), prompt `NAI[nn]-P-<Name>.prompt.md`, istruzioni `NAI-I-<Name>.instructions.md`, skill `NAI-S-<Name>/SKILL.md` (+ `scripts/`, `templates/`).
- Mantieni gli script in coppia: `.ps1` (Windows, principale) e `.sh` (Linux/macOS) con lo stesso comportamento e lo stesso output.
- Dopo ogni modifica aggiungi una riga a `Processi/Analisi/KnowledgeBase/NAI-HarnessChangeLog.md`.
