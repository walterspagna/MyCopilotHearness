# Rapporto NAI in bozza - <Titolo del requisito>

> **BOZZA - pre-abbinamento, non definitivo.** Generato alla fine di F2 per supportare HITL-D, HITL-2 e HITL-3.
> Nessuna operazione è ancora classificata come esistente / non trovata / dubbia. Processi/Analisi/Input/Output sono **ipotizzati** da F1.

| Campo | Valore |
|---|---|
| Slug del requisito | <Slug> |
| Sessione | <SessionId> |
| Data | <aaaa-mm-gg> |
| Revisione della bozza | <n> (incrementata a ogni rigenerazione) |
| Fonti | 01-operations.md, 01-capability-context.md, 02-code-candidates.md, catalogo (sola lettura) |

## 1. Riepilogo provvisorio
| Nodi totali | I | R | D | H | E | Strumenti di dominio | candidate-high | candidate-low | no-candidate |
|---|---|---|---|---|---|---|---|---|---|
| <n> | <n> | <n> | <n> | <n> | <n> | <n> | <n> | <n> | <n> |

<2-4 righe: quadro generale, strumenti senza candidato, nodi con I/O debole.>

## 2. Requisito e ipotesi
- **Requisito**: <...>
- **Ipotesi (da F1)**: <elenco o "Nessuna">

## 3. Nodi del workflow (I/O ipotizzato)
I tipi di nodo sono solo I, R, D, H, E.
| Nodo | Nome | Tipo | Ingresso (ipotizzato) | Uscita (ipotizzata) | Esiti | Dipende da | Ipotesi |
|---|---|---|---|---|---|---|---|
| I1 | <snake_case> | I | <campo: tipo> | <campo: tipo> | <Esito, Esito> | start | <...> |

Tipi o campi sconosciuti: `DA VERIFICARE`.

## 4. Strumenti di dominio e candidati nel codice (provvisorio)
| Strumento | Natura | Usato da | Miglior candidato (percorso dell'operazione) | Sorgente | Confidenza | Indizio di catalogo (sola lettura) | Categoria |
|---|---|---|---|---|---|---|---|
| <tool_name> | read \| write | D1 | <Manager: Ns.Class.Method> | CodeBase/<file>:<riga> | high | <OPnnnn stato / none> | candidate-high |

Categoria: `candidate-high` / `candidate-low` / `no-candidate` / `n/a` (nodi I e H, nodi D con `Tools: none`: non cercati).
L'indizio di catalogo è un'osservazione, non un abbinamento: l'abbinamento lo esegue NAI03 in F3.

## 5. Workflow delle chiamate
### 5.1 Tabella
| Seq | Nodo | Nome | Tipo | Strumenti di dominio (categoria) | Precedente | Successivo | Esito / ramo | HITL |
|---|---|---|---|---|---|---|---|---|

### 5.2 Diagramma
```mermaid
flowchart TD
    START([Inizio])
```
Legenda: I interpretazione (AI) · R ragionamento (AI, sola lettura) · D deterministico (codice) · H human in the loop · E esecutivo (scrittura). Suffisso: nessuno = candidate-high · `?` = candidate-low · `NEW?` = no-candidate.

### 5.3 Controlli del grafo e del flusso dei dati
| Controllo | Risultato |
|---|---|
| Ogni esito ha un arco o uno stato finale | ok \| <nodo.esito mancante> |
| Ogni ciclo ha un limite o passa da un H | ok \| <…> |
| Ogni E segue un H di tipo `approval` che lo nomina | ok \| <…> |
| Nessun nodo R ha uno strumento di scrittura | ok \| <…> |
| Ogni ramo è scelto da un nodo D | ok \| <…> |

| Nodo | Campo di ingresso | Fornito da | Stato |
|---|---|---|---|
| D1 | customer_ref | I1.customer_ref | ok |
| R1 | <campo> | non derivabile | PUNTO APERTO |

## 6. Anteprima delle domande di F3
| # | Strumento / nodo | Motivo | Domanda attesa |
|---|---|---|---|
| 1 | <strumento> | candidato a bassa confidenza \| nessun candidato \| I/O incerto \| esito scoperto | <domanda chiusa> |

Nessuna -> scrivi «Nessuna».

## 7. Domande di HITL-D
Risposta: `OK` per passare a F3, oppure `change <nodo>: <cosa cambiare>` (dividere / unire / rinominare / cambiare tipo, I/O o flusso).
| # | Domanda | Opzioni | Predefinito proposto |
|---|---|---|---|