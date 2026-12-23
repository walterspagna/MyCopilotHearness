# Specifica tecnica — OP0020 `save_installment_plan`

> Specifica supplementare di uno **strumento di dominio** (scrittura del nodo E1, tramite il tool di conferma `confirm_save_installment_plan`). È la fonte dell'`api_card` a cui fa riferimento la scheda. Non è una scheda API del catalogo del dominio.

## 0. Metadati
| Campo | Valore |
|---|---|
| ID operazione | OP0020 (la riga storica del catalogo ha un contratto più stretto: vedi §10) |
| Nome dello strumento | `save_installment_plan` |
| Tipo di strumento | write (distruttivo) |
| Tipo | Nuovo strumento: contratto completo di salvataggio (S27) |
| Stato nel catalogo | to_implement |
| Stato dello strumento nella scheda | unknown (domanda O2/O4, `uso-reale`) |
| Livello suggerito | Controller + Service (.NET Core) |
| Requisito | RateizzazioneAssistita — Rateizzazione assistita di documenti non pagati |
| Sessione | RateizzazioneAssistita_202612181609024474306 |
| Scheda della capability | Processi/Schede/Rateizzazione/Rateizzazione.scheda.md (versione 0.2) |
| Rapporto | Processi/Analisi/Output/RateizzazioneAssistita/NAI-Report_RateizzazioneAssistita_*.md |
| Versione / data | 1.0 — 2026-12-23 |

## 1. Contesto del caso d'uso
**Requisito**: dopo la conferma esplicita dell'operatore, salvare il piano e mostrare codice lotto, totale e, per ogni rata salvata, importo, data di scadenza, data di inizio mora, stato di morosità e interessi dilatori (Q9).

**Prompt di esempio dell'utente**: «ok» (conferma del piano proposto).

**Risposta attesa**: «Procedo con la rateizzazione. Prodotte le rate: importo | data scadenza | data inizio mora | stato morosità | interessi dilatori».

**Contributo di questo strumento alla risposta**: l'unica scrittura e i dati salvati autorevoli mostrati dopo il salvataggio.

**Attori / canale**: operatore di back-office. **Precondizioni**: H8 approvato per la proposta mostrata.

## 2. Posizione nel workflow
| Nodo/i chiamante/i | Nodo/i precedente/i | Nodo/i successivo/i | Ramo / condizione | H attorno |
|---|---|---|---|---|
| E1 `confirm_save_installment_plan` | H8 approvazione | D8 esito del salvataggio | Saved / Conflict / Failed / Unknown | H8 approval prima di E1 |

## 3. Descrizione funzionale
Salva una sola volta il piano approvato per il soggetto, con le rate selezionate, e restituisce l'esito e i dati salvati.

**Regole di business**
- BR-1: si scrive solo dopo la conferma esplicita della proposta corrente mostrata (HITL-1 Q8, D7).
- BR-2: mai un nuovo tentativo automatico; dopo un errore un nuovo tentativo è una nuova richiesta con nuova proposta e nuova conferma.
- BR-3: un esito sconosciuto blocca una seconda scrittura nel run (D5).
- BR-4: si mostrano solo i dati salvati restituiti dall'API (D6); gli interessi dilatori sono separati dal capitale.

**Fuori ambito**: invio dei bollettini di pagamento e notifiche.

## 4. Contratto
### 4.1 Input
| Campo | Tipo | Obbligatorio | Validazione | Descrizione |
|---|---|---|---|---|
| subject_code | string | sì | non vuoto | soggetto |
| installment_keys | [string] | sì | non vuoto | rate selezionate idonee |
| approved_proposal | object | sì | uguale a quella mostrata | proposta approvata |
| approval_id | string | sì | non vuoto | identificatore dell'approvazione, chiave di idempotenza |

### 4.2 Output
| Campo | Tipo | Sempre presente | Descrizione |
|---|---|---|---|
| outcome | `Saved` \| `Conflict` \| `Failed` | sì | esito; una scadenza della chiamata è Unknown (eccezione, non una risposta) |
| batch_code | string \| null | con Saved | codice lotto |
| principal_total | decimal \| null | con Saved | capitale totale salvato |
| saved_installments | array \| null | con Saved | rate salvate: importo, scadenza, inizio mora, stato di morosità, interessi dilatori |

### 4.3 Esposizione
- API (.NET Core): `POST /Credit/InstallmentPlan/Save` — nome indicativo, DA VERIFICARE.

### 4.4 Esempio
Vedi il finto `mock/save_installment_plan.mock.yaml`: lotto con 5 rate da 61,00.

## 5. Scenari e criteri di accettazione
| ID | Scenario | Dato | Quando | Allora |
|---|---|---|---|---|
| AC-1 | Principale | ROSSI01, piano approvato | salvataggio | `Saved`, lotto e 5 rate |
| AC-2 | Conflitto | dati cambiati | salvataggio | `Conflict`, nessuna scrittura |
| AC-3 | Errore | errore confermato | salvataggio | `Failed`, nessuna scrittura |
| AC-4 | Esito sconosciuto | scadenza della chiamata | salvataggio | eccezione, nessuna seconda scrittura |

## 6. Gestione degli errori
| Codice | Condizione | Stato API / Eccezione | Messaggio per l'assistente |
|---|---|---|---|
| conflict | i dati sono cambiati dopo la proposta | risposta `Conflict` | stato finale SaveConflict |
| failed | errore confermato | risposta `Failed` | stato finale SaveFailed |
| timeout | la chiamata scade | `TimeoutException` | stato finale SaveOutcomeUnknown |

## 7. Indicazioni di implementazione
- Codice esistente più vicino: le API di database esistenti offrono optimistic locking ma non sono un'API completa di salvataggio del piano (D6); `RateizzazioneCL` non è una soluzione completa.
- Fonti dati: DA VERIFICARE (O2).

## 8. Requisiti non funzionali
- Autorizzazione: tenant e utente dal contesto; nessun parametro di identità.
- Idempotenza: chiave `run+approval_id`; la scadenza della chiamata non si ripete; rivalidazione della selezione prima di scrivere; meccanismo reale DA VERIFICARE (O4).
- Dati personali: codice soggetto, importi e date; mai nei log.

## 9. Indicazioni di test
- Gli scenari S01, S23-S26 della scheda sono i test di accettazione.

## 10. Punti aperti
| # | Punto | Stato | Chi può rispondere |
|---|---|---|---|
| 1 | Idempotenza reale, risoluzione di un esito sconosciuto, mappatura degli errori | DA VERIFICARE | responsabile integrazione/sviluppo |
| 2 | Relazione con la riga storica OP0020 del catalogo (contratto più stretto) | DA VERIFICARE | responsabile integrazione/sviluppo |

## 11. Tracciabilità
- Requisito: `Processi/Analisi/WorkFile/RateizzazioneAssistita_202612181609024474306/00-requirement.md`
- Nodi e strumenti: nodi H8, E1, D8 della scheda, voce `operations` `save_installment_plan`
- Abbinamento: `03-matching.md` (esito NO_MATCH per il contratto completo S27)
- Riferimenti HITL: HITL-3 revisione 4 (S27 non trovato), HITL-S giro 1
- Scheda della capability: `operations` `save_installment_plan` (`open: O2`)
