# Processi – agenti di processo per operatori di back-office

Note di **design personali** (non standard NET@SAAS, non linee guida del team) per studiare e realizzare agenti che aiutano gli operatori di back-office a eseguire un processo che oggi svolgono con le maschere dell'applicativo web. Quando un documento matura va promosso nei repository condivisi (`NETAOS-NETAASSISTANT-BACKEND`, harness NAS) e qui resta un rimando.

## Obiettivo

Un agente che accompagna l'operatore lungo la mappa di un processo: parte da un input (cliente, fornitura, documento), raccoglie informazioni con gli strumenti del prodotto (API), le appunta, propone una risposta o un'azione, chiede conferme e scelte in chat e, solo dopo la verifica dell'operatore, esegue un'azione dispositiva controllata. Il processo è un **workflow Microsoft Agent Framework (MAF)** con passi deterministici e passi guidati dall'AI.

## Idea in una riga

```
D (deterministico) → I (interpretazione) → R (ragionamento, sola lettura) → D (validazione) → H (operatore) → E (effetto)
```

Cinque tipi di passo; un processo usa solo quelli che gli servono (per esempio D → I → D → H → E, senza R). Il modello propone, il codice decide, l'operatore conferma, solo il codice scrive.

## Indice

| Documento | Contenuto |
|---|---|
| [Principi.md](Principi.md) | Regole che valgono per ogni processo |
| [Catalogo-Passi.md](Catalogo-Passi.md) | I cinque tipi di passo D, I, R, H, E con invarianti, ingressi, uscite e anti-pattern |
| [Architettura-Scheletro.md](Architettura-Scheletro.md) | Scheletro di riferimento, cosa manca al TestReasonAgent, struttura in due livelli |
| [Piano-Lavoro.md](Piano-Lavoro.md) | Fasi, criteri di uscita, domande aperte |
| [Template/Scheda-Processo.md](Template/Scheda-Processo.md) | Scheda da compilare con l'operatore per ogni processo nuovo |
| [Scheda-Capability.md](Scheda-Capability.md) | **Formalismo** della scheda strutturata (nodi, archi, contratti, regole di completezza) che i due agenti si scambiano |
| [Harness-Due-Agenti.md](Harness-Due-Agenti.md) | NAI_Analysis_Agent e NAI_Development_Agent: fattibilità, livelli di maturità, passi, prerequisiti |
| [Analisi/](Analisi/Readme.md) | Harness di analisi NAI (agenti `NAI00..NAI05`, prompt `/NAI-P-*`): dal requisito funzionale alla scheda di capability in `Schede/<Nome>/`, chiusa con l'analista fino a «pronta per la firma»; [guida rapida](Analisi/QuickGuide.md) e [domande di design](Analisi/NAI-DesignQA.md). Contiene anche `Input/`, `WorkFile/`, `Output/` e `KnowledgeBase/` dell'analisi. Catalogo delle operazioni trovate nel codice: `Analisi/KnowledgeBase/NAI-OperationCatalog.md` (diverso dai [Cataloghi/](Cataloghi/README.md) delle API di prodotto) |
| [Strumenti/](Strumenti/README.md) | Schema JSON e lint della scheda di capability (livelli L2-L6), del catalogo e delle schede API, con i test |
| [Schede/](Schede/GestioneSolleciti/GestioneSolleciti.scheda.md) | Schede di capability, una cartella per scheda (scheda, pacchetto `instructions/`, strumenti finti `mock/`): [Gestione solleciti di NetaCredit](Schede/GestioneSolleciti/GestioneSolleciti.scheda.md) (versione 0.8 in revisione, L4; la 0.7 era firmata a L5) |
| [Cataloghi/](Cataloghi/README.md) | Catalogo delle API per dominio e schede delle API da fare o da cambiare ([credito](Cataloghi/credito/catalogo.md)); modello in [Template/Scheda-API.md](Template/Scheda-API.md) |
| [adr/](adr/README.md) | Decisioni di design |

## Stato

Fase 0 (documenti). Nessun codice. Primo processo da scegliere (vedi Piano-Lavoro.md).

## Punti di partenza nel codice (repository NETAOS-NETAASSISTANT-BACKEND)

Percorsi relativi alla radice di quel repository; verificali prima di fare affidamento sul dettaglio, il codice evolve.

- Nodo di ragionamento attuale: `Agents/TestReasonAgent` (`Reasoning/ReasoningOrchestrator.cs`, `IReasoningDomain`, workspace degli appunti), scheda `Docs/Projects/TestReasonAgent.md`.
- Motore dei workflow che aspettano l'utente: `AI.Framework/Agents/AI.Framework.Agents.Workflows` (`HitlWorkflowRunner`, `HitlRunScope.TryBeginEffectAsync`, `ConfirmationGate`), scheda `Docs/Projects/AI-Framework-Agents-Workflows.md`.
- Precedente completo con scrittura su approvazione: rateizzazione assistita del credito in `Agents/CreditAgentRefactor` (workflow `rateizzazione`, tool `credit_create_installment_plan`).
- Domande a scelta: contratto `userChoice` (`Docs/Projects/NETAASSISTANT.API.md` §8.3).
- Tool e allow-list: `AI.Framework/Agents/AI.Framework.Agents.Tools`.
- Chiamate alle API on-premises: `AI.Framework/Mcp/AI.Framework.Mcp.OnPrem`.
