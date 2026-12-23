# Specifica tecnica — OP0019 `propose_installment_plan`

> Specifica supplementare di uno **strumento di dominio** (chiamata backend dei nodi D3, D4, D6, D7). È la fonte dell'`api_card` a cui fa riferimento la scheda della capability. Non è una scheda API del catalogo del dominio.

## 0. Metadati
| Campo | Valore |
|---|---|
| ID operazione | OP0019 (la riga storica del catalogo ha un contratto più stretto: vedi §10) |
| Nome dello strumento | `propose_installment_plan` |
| Tipo di strumento | read (non persiste mai nulla in nessuna modalità) |
| Tipo | Nuovo strumento: contratto completo di proposta (S21) |
| Stato nel catalogo | to_implement |
| Stato dello strumento nella scheda | unknown (domanda O2, `uso-reale`) |
| Livello suggerito | Controller + Service (.NET Core), come le altre API della capability |
| Requisito | RateizzazioneAssistita — Rateizzazione assistita di documenti non pagati |
| Sessione | RateizzazioneAssistita_202612181609024474306 |
| Scheda della capability | Processi/Schede/Rateizzazione/Rateizzazione.scheda.md (versione 0.2) |
| Rapporto | Processi/Analisi/Output/RateizzazioneAssistita/NAI-Report_RateizzazioneAssistita_*.md |
| Versione / data | 1.0 — 2026-12-23 |

## 1. Contesto del caso d'uso
**Requisito**: un operatore filtra per soggetto, seleziona documenti o rate, riceve una proposta di piano di rateizzazione, la modifica in linguaggio naturale, la conferma e vede il piano salvato (`00-requirement.md`).

**Prompt di esempio dell'utente**: «Rateizza tutte le rate del documento FATTURE/2026/40/0 in 5 rate».

**Risposta attesa**: «Ti propongo questo piano. Dammi l'ok per confermare o indicami le modifiche da apportare.» con rate, scadenze, date di inizio mora, giorni di tolleranza, stato di morosità e codice interesse dilatorio.

**Contributo di questo strumento alla risposta**: lo screening della selezione (rate idonee ed escluse, capitale selezionato), la validazione non persistente degli input, la proposta di piano e il ricalcolo di una modifica.

**Attori / canale**: operatore di back-office in chat. **Precondizioni**: soggetto identificato, rate non pagate elencate.

## 2. Posizione nel workflow
| Nodo/i chiamante/i | Nodo/i precedente/i | Nodo/i successivo/i | Ramo / condizione | H attorno |
|---|---|---|---|---|
| D3 (modalità `screen`) | H2 selezione | H3 revisione della selezione | Valid / Mixed / Empty / Error | H2 prima, H3 dopo |
| D4 (modalità `validate`) | H4 dati iniziali, H6 dati manuali | D5 condizioni, D6 proposta, H4/H6/H7 se non valido | InitialValid / ManualValid / InitialInvalid / ManualInvalid / EditManualInvalid | H4, H6 |
| D6 (modalità `propose`) | D5, H5, D4 | H7 revisione della proposta | ValidInitial / InvalidInitialCondition / InvalidInitialManual | H7 dopo |
| D7 (modalità `edit`) | I2 lettura della modifica | D6, H6, H7 | Valid / Manual / Invalid / Error | H7 attorno |

## 3. Descrizione funzionale
Un solo strumento con quattro modalità, tutte non persistenti. `screen` controlla che ogni rata selezionata appartenga al soggetto, sia non pagata e non riconciliata, restituisce le idonee, le escluse con il motivo e il capitale selezionato. `validate` controlla gli input (numero di rate, prima scadenza, frequenza, condizione, stato di morosità, codice interessi) e restituisce se sono validi e il problema. `propose` calcola la proposta con una condizione o con dati manuali. `edit` ricalcola la proposta con la modifica richiesta e indica se la modifica è valida, da rifare a mano (condizione incompatibile) o non valida.

**Regole di business**
- BR-1: sono idonee solo le rate del soggetto, non pagate e non riconciliate (HITL-1 Q2/Q4, HITL-D D8).
- BR-2: la somma degli importi delle rate è uguale al capitale selezionato; gli interessi dilatori sono separati e fuori da quel totale (Q6).
- BR-3: la modifica può cambiare numero, importi, scadenze, inizio mora, stato di morosità e codice interessi (Q7).
- BR-4: una modifica del numero incompatibile con la condizione scelta restituisce `edit_route: manual` (Q13).

**Fuori ambito**: politica numerica di ripartizione, arrotondamento, giorni di tolleranza e formula degli interessi: DA VERIFICARE (O3).

## 4. Contratto
### 4.1 Input
| Campo | Tipo | Obbligatorio | Validazione | Descrizione |
|---|---|---|---|---|
| mode | `screen` \| `validate` \| `propose` \| `edit` | sì | valori ammessi | modalità |
| subject_code | string | sì | non vuoto | soggetto |
| installment_keys | [string] | sì | non vuoto | rate selezionate (espanse dal codice) |
| installment_count | integer | sì | maggiore di zero | numero di rate richiesto (per `edit`, il nuovo numero) |
| first_due_date | date \| null | no | data valida | prima scadenza (solo senza condizione) |
| frequency_days | integer \| null | no | maggiore di zero | frequenza (solo con dati manuali) |
| condition_code | string \| null | no | codice noto | condizione scelta |
| interest_code | string \| null | no | permesso dal soggetto | codice interessi dilatori |
| delinquency_status | string \| null | no | valore ammesso | stato di morosità |
| edit | object \| null | no | solo per `edit` | modifica letta da I2 |

### 4.2 Output
| Campo | Tipo | Sempre presente | Descrizione |
|---|---|---|---|
| eligible / excluded | array \| null | solo `screen` | rate idonee; rate escluse con motivo |
| selected_principal | decimal \| null | `screen`, `propose`, `edit` | capitale selezionato |
| inputs_valid / issue | boolean \| null, string \| null | `validate` | validità e problema |
| principal_valid | boolean \| null | `propose`, `edit` | le rate sommano al capitale |
| edit_route | `valid` \| `manual` \| `invalid` \| null | `edit` | esito della modifica |
| proposal | object \| null | `propose`, `edit` | rate (importo, scadenza, inizio mora, stato, interessi dilatori), totale, giorni di tolleranza, stato, codice interesse |

### 4.3 Esposizione
- API (.NET Core): `POST /Credit/InstallmentPlan/Propose` — DTO `ProposeInstallmentPlanRequest` / `ProposeInstallmentPlanResponse` (nome indicativo, DA VERIFICARE).

### 4.4 Esempio
Gli esempi validi sono nel finto `mock/propose_installment_plan.mock.yaml` del pacchetto (ROSSI01: 5 rate da 61,00 su 305,00; modifica a 4 rate da 76,25).

## 5. Scenari e criteri di accettazione
| ID | Scenario | Dato | Quando | Allora |
|---|---|---|---|---|
| AC-1 | Principale | ROSSI01, 5 rate | `screen`, `validate`, `propose` | 305,00 selezionati, input validi, 5 rate da 61,00 |
| AC-2 | Selezione ridotta | MISTO01 | `screen` | una idonea (280,00) e una esclusa «già riconciliata» |
| AC-3 | Nessuna idonea | VUOTO01 | `screen` | elenco idonee vuoto, capitale 0,00 |
| AC-4 | Non quadra | UNICO01, 8 rate | `propose` | `principal_valid: false` |
| AC-5 | Modifica valida / non valida / incompatibile | ROSSI01, 4 / 9 / 3 rate | `edit` | `valid` / `invalid` / `manual` |

## 6. Gestione degli errori
| Codice | Condizione | Stato API / Eccezione | Messaggio per l'assistente |
|---|---|---|---|
| timeout | la fonte non risponde | `TimeoutException` | l'esito del nodo è Error (stato finale LookupFailed) |

## 7. Indicazioni di implementazione
- Codice esistente più vicino: nessun metodo completo (OP0005 `calculate_installment_plan` è un calcolo che include gli interessi nel totale: contratto diverso); abbinamento in `03-matching.md`.
- Fonti dati: DA VERIFICARE (O2).

## 8. Requisiti non funzionali
- Autorizzazione: dati limitati al tenant e all'utente del contesto; nessun parametro di identità nel contratto.
- Idempotenza: non applicabile (sola lettura).
- Dati personali: codici soggetto e rate; nessun dato del cliente nei log.

## 9. Indicazioni di test
- Gli scenari S01, S11-S13, S15, S19-S22 della scheda sono i test di accettazione; i dati inventati sono nel finto del pacchetto.

## 10. Punti aperti
| # | Punto | Stato | Chi può rispondere |
|---|---|---|---|
| 1 | Politica di ripartizione, arrotondamento, date e interessi | DA VERIFICARE | responsabile delle regole di business |
| 2 | Firma reale dell'API e relazione con la riga storica OP0019 del catalogo (contratto più stretto) | DA VERIFICARE | responsabile integrazione/sviluppo |

## 11. Tracciabilità
- Requisito: `Processi/Analisi/WorkFile/RateizzazioneAssistita_202612181609024474306/00-requirement.md`
- Nodi e strumenti: nodi D3, D4, D6, D7 della scheda, voce `operations` `propose_installment_plan`
- Abbinamento: `03-matching.md` (esito NO_MATCH per il contratto completo S21)
- Riferimenti HITL: HITL-3 revisione 4 (S21 non trovato), HITL-S giro 1
- Scheda della capability: `operations` `propose_installment_plan` (`open: O2`)
