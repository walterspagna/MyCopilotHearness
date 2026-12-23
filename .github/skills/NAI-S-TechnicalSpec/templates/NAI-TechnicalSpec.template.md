# Specifica tecnica — <OPnnnn> `<tool_name>`

> Specifica supplementare di uno **strumento di dominio** (chiamata backend di un nodo D, R o E). È la fonte dell'`api_card` a cui fa riferimento la scheda della capability.

## 0. Metadati
| Campo | Valore |
|---|---|
| ID operazione | <OPnnnn> |
| Nome dello strumento | `<tool_name>` |
| Tipo di strumento | read \| write (distruttivo) |
| Tipo | Nuovo strumento \| Estensione di <OPnnnn> (`<percorso esistente>`) |
| Stato nel catalogo | to_implement |
| Stato dello strumento nella scheda | new \| change |
| Livello suggerito | Manager (.NET Fx) \| Controller + Service (.NET Core) |
| Requisito | <Slug> — <titolo> |
| Sessione | <SessionId> |
| Scheda della capability | <Processi/Schede/<Name>/<Name>.scheda.md> |
| Rapporto | <Processi/Analisi/Output/<Slug>/NAI-Report_…md> |
| Versione / data | 1.0 — <aaaa-mm-gg> |

## 1. Contesto del caso d'uso
**Requisito**
> <requisito alla lettera>

**Prompt di esempio dell'utente**
> "<prompt alla lettera>"

**Risposta attesa**
> "<risposta attesa alla lettera>"

**Contributo di questo strumento alla risposta**: <quale dato/decisione della risposta attesa fornisce questo strumento>.

**Attori / canale**: <…>  ·  **Precondizioni**: <…>

## 2. Posizione nel workflow
| Nodo/i chiamante/i | Nodo/i precedente/i | Nodo/i successivo/i | Ramo / condizione (esiti su cui il chiamante instrada) | H attorno |
|---|---|---|---|---|
| <D1 \| R1 \| E1 `node_name`> | <ID nome> | <ID nome> | <es. esito = Found / NotFound> | <es. H1 approval prima di E1> |

Dati ricevuti dai nodi precedenti: <campo ← nodo>.  Dati consumati dai nodi successivi: <campo → nodo>.

## 3. Descrizione funzionale
<Che cosa fa l'operazione, in termini di business, in 3–6 righe.>

**Regole di business**
- BR-1: <regola> (fonte: requisito \| HITL Q<n> \| codice <file:line>)
- BR-2: <…>

**Fuori ambito**: <…>

## 4. Contratto
### 4.1 Input
| Campo | Tipo | Obbligatorio | Validazione | Descrizione |
|---|---|---|---|---|
| <customerId> | string | sì | non vuoto | <…> |

### 4.2 Output
| Campo | Tipo | Sempre presente | Descrizione |
|---|---|---|---|
| <installments> | array<Installment> | sì | <…> |

### 4.3 Esposizione
- API (se .NET Core): `<VERB> <route>` — DTO di richiesta/risposta: `<Name>Request` / `<Name>Response`
- Manager (se .NET Fx): `<ReturnType> <Class>.<Method>(<params>)`

### 4.4 Esempio (derivato dal caso d'uso)
```json
// richiesta
{ }
// risposta
{ }
```

## 5. Scenari e criteri di accettazione
| ID | Scenario | Dato | Quando | Allora |
|---|---|---|---|---|
| AC-1 | Principale (dal prompt di esempio) | <…> | <…> | <… coerente con la risposta attesa> |
| AC-2 | Alternativo: <ramo> | <…> | <…> | <…> |
| AC-3 | Errore: <…> | <…> | <…> | <…> |

## 6. Gestione degli errori
| Codice | Condizione | Stato API / Eccezione | Messaggio per l'assistente |
|---|---|---|---|
| <ERR_NOT_FOUND> | <…> | 404 / <ExceptionType> | <…> |

## 7. Indicazioni di implementazione
- Progetto / cartella di destinazione: <…>
- Codice esistente più vicino da seguire: <operation path> — `CodeBase/<file>:<line>`
- Operazioni da riusare (catalogo): <OPxxxx `name` — percorso>
- Fonti dati: <tabelle / stored procedure / servizi esterni, se note — altrimenti DA VERIFICARE>
- Pseudocodice:
```text
1. validare l'input
2. …
```

## 8. Requisiti non funzionali
- Autorizzazione: <chi può chiamarla; dati limitati al cliente autenticato>
- Idempotenza: <per gli strumenti di scrittura: chiave / comportamento al nuovo tentativo; rivalidazione dello stato atteso; esiti Saved / Conflict / Rejected / Unknown>
- Identità: <da dove arrivano tenant e utente>
- Prestazioni: <volume atteso / timeout>
- Dati personali: <campi con PII; restrizioni sul logging>

## 9. Indicazioni di test
- Unitari: <casi associati agli AC-n>
- Integrazione: <…>
- Dati di prova: <…; il file del finto `mock/<tool>.mock.yaml` del pacchetto della capability contiene esempi inventati validi>

## 10. Punti aperti
| # | Punto | Stato | Chi può rispondere |
|---|---|---|---|
| 1 | <…> | DA VERIFICARE | <ruolo> |

## 11. Tracciabilità
- Requisito: `Processi/Analisi/WorkFile/<SessionId>/00-requirement.md`
- Nodi e strumenti: `01-operations.md` nodi <ID>, riga Strumenti di dominio <tool>
- Abbinamento: `03-matching.md` (esito <NO_MATCH|EXTENSION_PROPOSED>)
- Riferimenti HITL: <HITL-1 Q…, HITL-2 D…, HITL-3 riga …>
- Riga di catalogo: <OPnnnn>
- Scheda della capability: voce `tools`/`operations` `<tool>` (`api_card: <OPnnnn>`)
