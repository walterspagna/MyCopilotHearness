# Rapporto NAI — <Titolo del requisito>

| Campo | Valore |
|---|---|
| Slug del requisito | <Slug> |
| Sessione | <SessionId> |
| Data | <aaaa-mm-gg> |
| Istantanea della CodeBase | <branch/commit se noto, altrimenti "non registrata"> |
| Insieme di pattern | Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md (<ultimo aggiornamento>) |

## 1. Riepilogo
| Nodi totali | I | R | D | H | E | Strumenti di dominio | Esistenti | Non trovati (nuova specifica) | Estensioni (specifica) | Dubbi |
|---|---|---|---|---|---|---|---|---|---|---|
| <n> | <n> | <n> | <n> | <n> | <n> | <n> | <n> | <n> | <n> | <n> |

<3–5 righe: fattibilità, lacune principali, prossima azione consigliata.>

## 2. Requisito
- **Requisito**: <…>
- **Esempio di prompt dell'utente**: "<…>"
- **Risposta attesa**: "<…>"

### 2.1 Chiarimenti (HITL-1) e ipotesi
| # | Domanda | Risposta | Impatto |
|---|---|---|---|

## 3. Nodi del workflow
I tipi di nodo sono solo I, R, D, H, E.
<Copia della riga di flusso e un elenco compatto: Nodo · nome · tipo · esiti · strumenti di dominio.>

## 4. Strumenti di dominio esistenti
| Nodo/i | ID di catalogo | Strumento | Percorso dell'operazione | Sorgente | Confidenza | HITL-3 |
|---|---|---|---|---|---|---|

## 5. Strumenti di dominio non trovati (da implementare)
| Nodo/i | ID di catalogo | Strumento | Natura | Livello suggerito | Specifica tecnica |
|---|---|---|---|---|---|
| <ID> | <OPnnnn> | <nome> | new \| extension of <OPxxxx> | <…> | [NAI-Spec_…md](./NAI-Spec_…md) |

## 6. Strumenti di dominio dubbi
| Nodo/i | ID di catalogo | Strumento | Candidati valutati | Domande poste (HITL-2) | Perché ancora irrisolto | Prossima azione suggerita |
|---|---|---|---|---|---|---|

## 7. Workflow delle chiamate
### 7.1 Tabella
| Seq | Nodo | Nome | Tipo | Strumenti di dominio (ID · categoria) | Precedente | Successivo | Esito / ramo | HITL |
|---|---|---|---|---|---|---|---|---|

### 7.2 Diagramma
```mermaid
flowchart TD
    START([Inizio])
```
Legenda: I interpretazione (AI) · R ragionamento (AI, sola lettura) · D deterministico (codice) · H human in the loop · E esecutivo (scrittura). Suffisso sugli strumenti: nessuno = existing · `NEW` = da implementare · `EXT` = estensione · `?` = dubbio.

## 8. Modifiche al catalogo
| ID | Azione | Stato | Note |
|---|---|---|---|

## 9. Proposte di miglioramento dell'harness (HITL-P)
| # | Proposta | Decisione | File modificati |
|---|---|---|---|

## 10. Backlog tecnico
| Tipo | Nome | Descrizione | Rif. |
|---|---|---|---|
| new tool \| tool extension \| capability package review \| catalog validation \| functional review | <…> | <…> | <specifica / nodo> |

## 11. Registro di HITL-D e HITL-3
HITL-D (revisione della bozza): <OK | n/a> · revisione della bozza: <n> · modifiche richieste: <elenco o "Nessuna">
Approvato da: <utente> · il: <data e ora> · note: <…>

## 12. Pacchetto della capability e validazione
| Voce | Valore |
|---|---|
| Pacchetto | `Processi/Schede/<Name>/` — `<Name>.scheda.md`, `instructions/` (<n> file), `mock/` (<n> file, strumenti senza finto: <elenco o "Nessuno">) |
| Nodi per tipo | I: <n> · R: <n> · D: <n> · H: <n> · E: <n> |
| Strumenti di dominio nella scheda | existing: <n> · change: <n> · new: <n> · unknown: <n> |
| Comando di lint | `<comando>` |
| Livello dichiarato / livello raggiunto | <L0> / <Ln> · SCHEMA: <ok \| n errori> |
| Riscontri non di avviso (per regola) | <R12 …, R13 …, R18 …, R22 …, R23 …, R24 … oppure "Nessuno"> |
| Domande aperte che bloccano la generazione / l'uso reale | <id oppure "Nessuna"> |
| Chiusura (F4b) | giri: <n> · domande HITL-S poste / risposte: <n> / <n> · lacune chiuse senza chiedere (meccaniche, dati dimostrativi): <n> · stato: <pronta per la firma \| non pronta: cosa manca e chi deve rispondere> |
| Firma | nessuna — firma solo l'analista (`/NAI-P-Firma`, `--sign`); un codice di uscita 0 del lint non è un giudizio di prontezza |
