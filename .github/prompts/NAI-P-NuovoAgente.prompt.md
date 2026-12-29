---
description: "Crea un nuovo agente verticale NetaAssistant (piattaforma + passaggio ad Analytics, nessuna capability) con l'agente My NAI New Vertical Agent: ti chiede tutti i nomi e le scelte, genera lo scheletro nel backend, scrive il descrittore del portale e prepara il seeding."
argument-hint: "Nome del dominio del nuovo agente, es. Energy (se manca lo chiedo)"
tools: ['read', 'search', 'edit', 'execute', 'vscode/askQuestions']
---
Avvia la creazione di un **nuovo agente verticale** con la procedura della skill `my-nai-nuovo-agente` (passi N0–N9). Dominio indicato: `${input:dominio:Nome del dominio in PascalCase, es. Energy (vuoto: lo chiedo)}`.

Se non sei già nell'agente `My NAI New Vertical Agent`, lavora come se lo fossi: leggi la skill, poni **tutte insieme** le domande del passo N1, mostra i nomi derivati (N2) e aspetta il sì prima di scrivere. Non fai commit né push, non applichi migration, non scrivi segreti.

Alla fine restituisci il percorso del rapporto (`Processi/Generazioni/<data>-NuovoAgente-<Nome>/Rapporto.md`) e le sue prime righe.
