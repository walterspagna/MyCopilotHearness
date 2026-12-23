---
name: NAI-S-CatalogManagement
description: Regole per abbinare gli strumenti di dominio (chiamate backend dei nodi D/R/E) al Catalogo delle operazioni NAI e ai candidati nel codice (MATCH, MATCH_PARTIAL, EXTENSION_PROPOSED, NO_MATCH), per preparare la verifica HITL-3 e per aggiornare il catalogo in sicurezza. Usata da NAI03.
---

# NAI-S-CatalogManagement

## 1. Fonti
- Catalogo: `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` (colonne della tabella: ID · Nome · Descrizione di business · Tipo · Percorso · Input · Output · Stato · Fonte · Specifica · Ultimo aggiornamento). Una riga del catalogo = uno **strumento di dominio** (chiamata backend di un nodo D, R o E).
- Candidati nel codice: `Processi/Analisi/WorkFile/<SessionId>/02-code-candidates.md`.
- Nodi del workflow e strumenti di dominio: `Processi/Analisi/WorkFile/<SessionId>/01-operations.md` (la tabella *Domain tools* è l'unità di abbinamento).

## 2. Semantica degli stati
| Stato | Riusabile come esistente | Significato |
|---|---|---|
| `verified` | **sì** | implementata nel codice, confermata a HITL-3 |
| `to_implement` | no | specifica prodotta, non ancora nel codice |
| `doubtful` | no | non confermata |
| `withdrawn` | no | scartata; l'ID non viene mai riusato |

Se un'operazione si sovrappone a una voce `to_implement` / `doubtful`, **riusa quell'ID** (nessun duplicato) e cita la sovrapposizione nella motivazione.
Se una voce `to_implement` viene ora trovata nel codice, proponi di portarla a `verified` (HITL-3).

## 3. Checklist di abbinamento (in ordine)
1. **Intento semantico** — stesso scopo di business? La somiglianza lessicale non basta (`check_outstanding` ≠ `check_available_balance`).
2. **Compatibilità degli input** — input dell'operazione ⊆ input del candidato (o ricavabili dai passi precedenti).
3. **Compatibilità dell'output** — l'output del candidato contiene almeno ciò che serve ai passi successivi.

## 4. Esiti e categoria del rapporto
| Esito | Regola | Categoria del rapporto | Stato nel catalogo dopo HITL-3 | `status` dello strumento nella scheda |
|---|---|---|---|---|
| `MATCH` | stesso intento + I/O compatibili (voce di catalogo `verified` o codice ad alta confidenza) | **Esistente** | `verified` (nuova riga se trovato solo nel codice) | `existing` (+ `api: <OPnnnn>`) |
| `MATCH_PARTIAL` | stesso intento, I/O non pienamente compatibili | domanda HITL-2 → si risolve in un altro esito; se irrisolto **Dubbio** | `doubtful` | `unknown` (+ domanda `open`) |
| `EXTENSION_PROPOSED` | un'operazione esistente lo copre aggiungendo **un** input facoltativo **o un** campo di output (regola anti-duplicazione) | **Non trovato** (specifica di estensione) | la riga esistente resta `verified`; nota «estensione in sospeso: <specifica>» in Business description | `change` (+ `api`, `api_card`, `gap`) |
| `NO_MATCH` | nulla copre l'intento | **Non trovato** (nuova specifica) | `to_implement` | `new` (+ `api_card`, `gap`) |

I nodi non vengono mai catalogati: i nodi I e H, e i nodi D con `Tools: none`, hanno esito `n/a` (mostrato solo nel workflow). Un nodo che usa più strumenti mostra un esito per ciascuno strumento.

## 5. HITL-2 e HITL-3
**HITL-2** (solo se serve) — una domanda per ogni voce incerta:
```
### D<n> — Strumento <tool_name> (usato da <node ids>)
- Candidati: 1) <path> (<source>) 2) <path>
- Dubbio: <cosa non è chiaro: intento / campo di output mancante / livello>
- Domanda: <domanda chiusa> — Opzioni: 1 / 2 / nessuno / altro
```
**HITL-3** (sempre) — in `03-matching.md`:
```
## HITL-3 — Verifica dei metodi individuati
| # | Strumento | Usato da | Esito | ID catalogo | Stato nella scheda | Percorso dell'operazione | Sorgente | Confidenza |
|---|---|---|---|---|---|---|---|---|
| 1 | get_customer_outstanding_balance | D1 | MATCH | OP0003 | existing | Manager: Neta.Billing.BalanceManager.GetOutstanding | CodeBase/…:42 | alta |
| 2 | create_installment_plan | E1 | NO_MATCH | (nuovo) | new | — | — | — |
Rispondi per ogni riga: OK · KO <motivo/metodo corretto> · DOUBTFUL — oppure "HITL-3 approved" per accettare tutto.
```
Registra le risposte in `state.json.hitl[]` e imposta `phases.HITL3.status = "approved"` con `approvedAt`.

## 6. Procedura di aggiornamento del catalogo (solo dopo l'approvazione di HITL-3)
1. Conta le nuove righe necessarie; riserva gli ID con `scripts/next-operation-id.(ps1|sh) [count]` — non calcolare mai gli ID a mano.
2. Aggiungi le righe in fondo alla tabella (non riordinare le righe esistenti). Compila:
   - *Tipo*: `manager` | `api` | `service` | `n/a` (per `to_implement`, il livello suggerito);
   - *Percorso*: percorso dell'operazione (vuoto per `to_implement`);
   - *Fonte*: `CodeBase/<file>:<line>` oppure `requirement:<Slug>`;
   - *Specifica*: compilata da NAI04;
   - *Ultimo aggiornamento*: `aaaa-mm-gg <SessionId>`.
3. Modifica le righe esistenti solo per cambiare lo stato / aggiungere il collegamento alla specifica / annotare un'estensione — non rinominare né rinumerare mai.
4. Registra ogni modifica in `state.json.catalogChanges[]` (`{id, action: added|status_changed|extension_noted, from, to}`).
5. Rimuovi un `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.lock` obsoleto solo se nessuno script è in esecuzione.

## 7. Output `03-matching.md`
```
# Abbinamento — <SessionId>
## Risultati
### Strumento: <tool_name> (<read|write>) — usato da <node ids>
- Esito: MATCH | MATCH_PARTIAL | EXTENSION_PROPOSED | NO_MATCH
- Riferimento al catalogo: <OPnnnn> | new | <OPnnnn da estendere>
- Stato nella scheda: existing | change | new | unknown
- Percorso dell'operazione: <path> · Source: <file:line>
- Motivazione: <una frase>
### Nodi senza strumento catalogato
- <ID> <name> (I | H | D interno): n/a
## Domande HITL-2 (se presenti)
## Tabella HITL-3
## Modifiche al catalogo applicate (dopo l'approvazione)
```
