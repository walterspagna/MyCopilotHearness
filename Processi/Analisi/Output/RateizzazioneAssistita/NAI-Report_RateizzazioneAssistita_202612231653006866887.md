# Rapporto NAI — Rateizzazione assistita di documenti non pagati

| Campo | Valore |
|---|---|
| Slug del requisito | RateizzazioneAssistita |
| Sessione | RateizzazioneAssistita_202612181609024474306 |
| Data | 2026-12-23 |
| Istantanea della CodeBase | non registrata |
| Insieme di pattern | Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md (2026-10-22) |

## 1. Riepilogo
| Nodi totali | I | R | D | H | E | Strumenti di dominio | Esistenti | Non trovati (nuova specifica) | Estensioni (specifica) | Dubbi |
|---|---|---|---|---|---|---|---|---|---|---|
| 19 | 2 | 0 | 8 | 8 | 1 | 6 | 1 | 2 | 0 | 3 |

La scheda **Rateizzazione** (versione 0.2) è stata ricreata e chiusa con l'analista fino a **L4 senza errori**: resta la **firma** (`/NAI-P-Firma`) per portarla a L5 e passarla allo sviluppo. Il grafo approvato a 22 passi è mantenuto, con I1 (lettura della richiesta e delle risposte di testo) e I2 (lettura della modifica) aggiunti a HITL-S giro 1. Restano aperte solo domande `uso-reale` (identità dell'agente, API vere, politica di calcolo reale, idempotenza reale): non bloccano la generazione perché gli strumenti hanno i finti. Prossima azione: rivedere la scheda, firmare, `/NAI-P-Handoff`.

## 2. Requisito
- **Requisito**: un operatore filtra per soggetto, seleziona documenti/rate, riceve una proposta di piano di rateizzazione, la modifica in linguaggio naturale, la conferma e vede il piano salvato (codice lotto). Fuori perimetro: bollettini di pagamento e notifiche.
- **Esempio di prompt dell'utente**: «Ciao, devo rateizzare le fatture scadute di Rossi Costruzioni.» · «Rateizza tutte le rate del documento FATTURE/2026/40/0 in 5 rate»
- **Risposta attesa**: «Ti propongo questo piano. Dammi l'ok per confermare o indicami le modifiche da apportare.» con rate, scadenze, date di inizio mora, giorni di tolleranza, stato di morosità e codice interesse dilatorio; dopo l'ok, le rate prodotte con il codice lotto.

### 2.1 Chiarimenti (HITL-1) e ipotesi
| # | Domanda | Risposta | Impatto |
|---|---|---|---|
| Q1 | Etichetta e rotta di lavoro | `Rateizzazione`, solo per l'analisi; identità finale allo sviluppatore | O1 `uso-reale` |
| Q2-Q4 | Soggetto, selezione e idoneità | codice soggetto da ottenere; appartenenza, non pagata, non riconciliata; selezione mista ridotta e rivista | D1-D3, H1-H3, regola B1 |
| Q5 | Condizioni di pagamento | una sola ricerca; 1 automatica, più → scelta, 0 → dati manuali | D5, H5, H6 |
| Q6 | Capitale | le rate sommano al capitale selezionato; interessi separati | regola B2 |
| Q7-Q8 | Modifiche e conferma | modifiche di numero, importi, date, stato, codice interessi; conferma esplicita prima dell'unica scrittura | H7, I2, H8, E1 |
| Q9-Q10 | Risultato e casi | codice lotto, totale, dettaglio rate; esiti principale, selezione non valida, conflitto | D8, finali |
| Q11-Q13, D1-D9 | HITL-D | percorsi di correzione, dati manuali, esito sconosciuto, API future complete | grafo a 22 passi |
| HITL-S giro 1 | 7 domande di chiusura (23/12/2026) | grafo mantenuto + I1/I2; 305,00 = 5 × 61,00; 10 modifiche, 30 minuti; prima scadenza solo senza condizione; selezione per documento o rata; esiti del salvataggio; testi scritti dall'analisi | §5 della scheda |

## 3. Nodi del workflow
I tipi di nodo sono solo I, R, D, H, E.
Flusso: START → I1 → D1 → (H1) → D2 → H2 → D3 → H3 → H4 → D4 → D5 → (H5 | H6) → D6 → H7 ⇄ (I2 → D7 → D6) → H8 → E1 → D8 → finali.

| Nodo | Nome | Tipo | Esiti | Strumento di dominio |
|---|---|---|---|---|
| I1 | Lettura della richiesta | I | Ready, NeedsInput, OutOfScope, Unclear | — |
| D1 | Ricerca del soggetto | D | One, None, Many, Error | search_customer |
| H1 | Scelta del soggetto | H choice | Chosen, Retry, Cancel | — |
| D2 | Elenco delle rate | D | Listed, Error | search_subject_installments |
| H2 | Selezione delle rate | H text | Selected, Cancel | — |
| D3 | Controllo della selezione | D | Valid, Mixed, Empty, Error | propose_installment_plan (screen) |
| H3 | Revisione della selezione | H choice | Accept, Correct, Cancel | — |
| H4 | Dati iniziali | H text | Provided, Cancel | — |
| D4 | Validazione degli input | D | InitialValid, ManualValid, InitialInvalid, ManualInvalid, EditManualInvalid, Error | get_interest_code_configuration, propose_installment_plan (validate) |
| D5 | Condizioni di pagamento | D | Zero, One, Many, Error | search_payment_conditions |
| H5 | Scelta della condizione | H choice | Selected, Cancel | — |
| H6 | Dati manuali | H text | Provided, Cancel | — |
| D6 | Proposta e controllo | D | ValidInitial, ValidEdit, InvalidInitialCondition, InvalidInitialManual, InvalidEdit, Error | propose_installment_plan (propose) |
| H7 | Revisione della proposta | H choice | Approve, Edit, Cancel | — |
| I2 | Lettura della modifica | I | Parsed, Unclear | — |
| D7 | Validazione della modifica | D | Valid, Manual, Invalid, Error | propose_installment_plan (edit) |
| H8 | Conferma del piano | H approval | Approved, Rejected | confirm_save_installment_plan |
| E1 | Salvataggio del piano | E | Saved, Conflict, Failed, Unknown | save_installment_plan |
| D8 | Esito del salvataggio | D | Saved, Conflict, Failed, Unknown | — |

## 4. Strumenti di dominio esistenti
| Nodo/i | ID di catalogo | Strumento | Percorso dell'operazione | Sorgente | Confidenza | HITL-3 |
|---|---|---|---|---|---|---|
| D1 | OP0001 | search_customer | Manager verificato (non è un'API esposta) | vedi `03-matching.md` | media | OK (rev. 4) |

## 5. Strumenti di dominio non trovati (da implementare)
| Nodo/i | ID di catalogo | Strumento | Natura | Livello suggerito | Specifica tecnica |
|---|---|---|---|---|---|
| D3, D4, D6, D7 | OP0019 | propose_installment_plan | new (contratto completo S21, quattro modalità) | Controller + Service | [NAI-Spec_OP0019_propose_installment_plan_202612231652590412696.md](./NAI-Spec_OP0019_propose_installment_plan_202612231652590412696.md) |
| E1 | OP0020 | save_installment_plan | new (contratto completo S27) | Controller + Service | [NAI-Spec_OP0020_save_installment_plan_202612231652598582508.md](./NAI-Spec_OP0020_save_installment_plan_202612231652598582508.md) |

## 6. Strumenti di dominio dubbi
| Nodo/i | ID di catalogo | Strumento | Candidati valutati | Domande poste (HITL-2) | Perché ancora irrisolto | Prossima azione suggerita |
|---|---|---|---|---|---|---|
| D2 | OP0021 | search_subject_installments | candidati parziali (vedi `02-code-candidates.md`) | HITL-3 rev. 4 | mappatura di fonte e campi da confermare | O2: catalogo del dominio e firme reali |
| D4 | OP0022 | get_interest_code_configuration | candidati parziali | HITL-3 rev. 4 | permesso e valori predefiniti per soggetto | O2, O3 |
| D5 | OP0023 | search_payment_conditions | candidati parziali | HITL-3 rev. 4 | criterio di compatibilità con il numero di rate | O2, O3 |

## 7. Workflow delle chiamate
### 7.1 Tabella
Vedi §3 (nodi, esiti e strumenti) e `Processi/Schede/Rateizzazione/Rateizzazione.scheda.md` §3.3 per gli archi.

### 7.2 Diagramma
Il diagramma completo è nel §3.1 della scheda; il flusso lineare è riassunto in §3.

```mermaid
flowchart TD
    START([Inizio]) --> I1 --> D1 --> D2 --> H2 --> D3 --> H3 --> H4 --> D4 --> D5 --> D6 --> H7 --> H8 --> E1 --> D8 --> FINE([Fine])
```
Legenda: I interpretazione (AI) · D deterministico (codice) · H human in the loop · E esecutivo (scrittura).

## 8. Modifiche al catalogo
| ID | Azione | Stato | Note |
|---|---|---|---|
| — | nessuna | — | le righe storiche OP0019/OP0020 hanno un contratto più stretto dei due contratti completi: riconciliazione rimandata (O2); OP0027 era l'ultimo id e il contatore resta a 27 |

## 9. Proposte di miglioramento dell'harness (HITL-P)
| # | Proposta | Decisione | File modificati |
|---|---|---|---|
| 1 | Aggiungere la fase F4b di chiusura, i prompt `/NAI-P-Chiusura`, `/NAI-P-Firma`, `/NAI-P-Handoff` e la skill `NAI-S-SheetClosure` | applicata su richiesta dell'utente (23/12/2026) | vedi `NAI-HarnessChangeLog.md` |

## 10. Backlog tecnico
| Tipo | Nome | Descrizione | Rif. |
|---|---|---|---|
| new tool | propose_installment_plan | contratto completo con quattro modalità | NAI-Spec_OP0019 |
| new tool | save_installment_plan | contratto completo con idempotenza e esito sconosciuto | NAI-Spec_OP0020 |
| catalog validation | OP0021-OP0023 | confermare fonte e campi, poi catalogare | O2 |
| functional review | politica di calcolo reale | ripartizione, arrotondamento, date, interessi | O3 |
| capability package review | golden dataset di I1 e I2 | valutare la lettura su modello reale | O5 |

## 11. Registro di HITL-D e HITL-3
HITL-D (revisione della bozza): OK · revisione della bozza: 4 · modifiche richieste: percorsi di correzione e dati manuali (Q11-Q13)
Approvato da: utente · il: 18/12/2026 18:17 · note: HITL-3 a sei righe approvato il 18/12/2026 18:21 (1 esistente, 3 dubbi, 2 contratti completi non trovati)

## 12. Pacchetto della capability e validazione
| Voce | Valore |
|---|---|
| Pacchetto | `Processi/Schede/Rateizzazione/` — `Rateizzazione.scheda.md`, `instructions/` (2 file), `mock/` (6 file, strumenti senza finto: Nessuno) |
| Nodi per tipo | I: 2 · R: 0 · D: 8 · H: 8 · E: 1 |
| Strumenti di dominio nella scheda | existing: 0 · change: 0 · new: 0 · unknown: 6 (più il tool di conferma della capability) |
| Comando di lint | `python Processi/Strumenti/scheda_lint.py Processi/Schede/Rateizzazione/Rateizzazione.scheda.md` |
| Livello dichiarato / livello raggiunto | L4 / L4 · SCHEMA: ok |
| Riscontri non di avviso (per regola) | R18 (scheda non firmata); L6: R23 (sei strumenti `unknown`), R24 (O1-O4 `uso-reale`) |
| Domande aperte che bloccano la generazione / l'uso reale | nessuna / O1, O2, O3, O4 |
| Chiusura (F4b) | giri: 1 · domande HITL-S poste / risposte: 7 / 7 · lacune chiuse senza chiedere (meccaniche, dati dimostrativi): `steps`, testi it/en, `asks_input`/`follow_up`, 29 scenari, 6 finti, istruzioni di I1 e I2, regole B1-B7, casefile, limiti · stato: pronta per la firma |
| Firma | nessuna — firma solo l'analista (`/NAI-P-Firma`, `--sign`); un codice di uscita 0 del lint non è un giudizio di prontezza |
