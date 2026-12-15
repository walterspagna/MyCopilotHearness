# Architettura dello scheletro

Scheletro di riferimento: un host con un workflow MAF che combina i cinque tipi di passo (D, I, R, H, E) su dati dimostrativi, da copiare per ogni processo nuovo. Decisione di struttura in [adr/0001](adr/0001-quattro-tipi-di-passo.md).

## Struttura in due livelli

| Livello | Contenuto | Dove (repository NETAOS-NETAASSISTANT-BACKEND) |
|---|---|---|
| **Libreria** | Nodo R generico (ciclo, budget, traccia, piano, verifica), contratto di output tipizzato, executor MAF del nodo R, fascicolo del caso | Oggi in `Agents/TestReasonAgent/Reasoning/`; a prova riuscita promosso in `AI.Framework/Agents/` |
| **Scheletro di processo** | Host MCP/API con un workflow D → R → D → H → E su dati dimostrativi, istruzioni dei passi, test e golden dataset | Nuovo progetto in `Agents/`, accanto a TestReasonAgent (nome da decidere) |

Decisione presa e modificata dall'[ADR 0003](adr/0003-scheletro-netacreditagent.md): lo scheletro è il nuovo agente verticale **`NetaCreditAgent`** (non un progetto «accanto a TestReasonAgent»); il nodo R si copia da `TestReasonAgent/Reasoning/` e si promuove in `AI.Framework` solo dopo la prova. Nessuna libreria esistente viene modificata durante la prova.

## Cinque tipi di passo

Il flusso di riferimento e i tipi sono nel [Catalogo](Catalogo-Passi.md): D, I, R, H, E ([ADR 0002](adr/0002-tipo-di-passo-i-e-fonti-non-fidate.md)). Lo scheletro include il **contratto del passo I** (ingresso con fonti etichettate come dato, schema dell'output, verificatore, tentativi, esito, limiti) oltre al nodo R.

## Persistenza del nodo R (appunti e piani)

Decisione: [ADR 0004](adr/0004-appunti-e-piani-in-una-tabella.md), che sostituisce le tabelle per agente.

- **Una tabella** per appunti e piani (`NAI_NETACREDIT_WORKSPACE` oggi, nome generico dopo la promozione in `AI.Framework`) nel database NAI del tenant, con migration propria e storico proprio (`NAI_NETACREDIT_MIGRATION_HISTORY`). Colonne: tenant, utente, `SCOPE_TYPE`/`SCOPE_KEY` (conversazione per gli appunti, run per il piano), `AGENT`, `NODE`, `KIND` (`note` o `plan`), `NAME`, `CONTENT` (`text`, mai `jsonb`), `READ_ONLY`, `PUBLISHED`, `SOURCE_NODE`, scadenza.
- **Visibilità dichiarata**: un nodo vede i suoi appunti. Gli appunti di un altro nodo arrivano solo come copia di sola lettura se lo scrittore li **pubblica** (`Publishes`) e il lettore li **importa** (`ImportedNotes`, al massimo 10); la copia la fa il codice all'avvio del nodo. Il piano non è mai raggiungibile dai tool degli appunti.
- **Token**: nel prompt al massimo 10 appunti (prima gli importati e i più recenti), mai il contenuto; ogni appunto elencato costa token a ogni passo.
- **Promozione in `AI.Framework`** (API congelate dall'ADR-NAS-0009): la tabella passa alla libreria con lo stesso schema; gli appunti scadono dopo 24 ore e non c'è nulla da migrare.
- **Piani**: la riga `KIND='plan'` ha una riga per (tenant, utente, run, nodo), il piano serializzato come testo JSON, aggiornata a ogni modifica; solo titoli e brevi esiti.

## Innesco da una tabella di Analytics

Analytics è per l'agente uno **strumento di interrogazione in linguaggio naturale** del dominio dati associato (per NetaCreditAgent `ESTRATTOCONTO`): lo esegue il portale su `handoff` del server, e il risultato finisce nella cronologia condivisa. Quel risultato può innescare **qualunque capability** dell'agente (oggi una, in futuro più).
- Ogni capability **dichiara i dati d'innesco** che le servono (etichetta e sinonimi della colonna, o valore scritto nel messaggio).
- Un passo **D** dopo la comprensione (I) controlla che ci siano; se manca un dato il run si chiude con un testo composto dal codice («per questa funzionalità serve anche il codice soggetto»), perché l'utente corregga la query e riprovi. Niente modello di ragionamento e niente porta H.
- Il lettore della tabella è generico: legge solo la **struttura** (intestazioni e righe). Il **significato delle colonne lo interpreta il passo I** (una query in linguaggio naturale può cambiarne nome, ordine e lingua); il modello indica quale intestazione e quale riga, il **valore lo legge il codice dalla cella** e lo controlla (formato, cliente esistente): il principio 14, applicato alle colonne.
- Scenari: quelli con innesco da tabella della [scheda di Gestione solleciti](Schede/GestioneSolleciti/GestioneSolleciti.scheda.md) §16 (la scheda inventata della fase 0c, da cui venivano, è stata eliminata il 14/12/2026: superata dalla scheda ricavata dal codice).

## Flusso di riferimento

```
D  carica l'input e verifica i prerequisiti
R  obiettivo del passo + tool in sola lettura → proposta tipizzata + fatti con provenienza
D  valida schema, valori ammessi, invarianti; ricalcola le cifre dalle fonti
H  l'operatore conferma / sceglie / corregge  (correzione → torna a R, con massimo di giri)
E  azione dispositiva idempotente, sulla proposta approvata, tramite API del prodotto
D  esito tipizzato → risposta finale all'operatore
```

Esiti instradati dal grafo: `Verified=false`, limite raggiunto, rifiuto dell'operatore, conflitto o rifiuto in E.

## Cosa manca oggi al TestReasonAgent per fare da nodo R

Dalla lettura di `ReasoningOrchestrator`, `IReasoningDomain`, workspace e contratti (da riverificare al momento della sessione):

1. **Output tipizzato.** Oggi il risultato è `ReasonToolResult.Message`, testo libero. Serve un contratto di output dichiarato dal nodo (schema JSON), letto con `LlmJsonParser`, validato dal codice e controllato anche dal verificatore.
2. **Passaggio di consegne senza gli appunti.** Gli appunti scadono dopo 24 ore. Ciò che serve ai passi successivi deve stare nell'output del nodo e nel checkpoint del workflow (fascicolo del caso). Gli appunti restano il blocco note del nodo; un altro nodo R li legge solo se lo scrittore li pubblica e il lettore li importa ([ADR 0004](adr/0004-appunti-e-piani-in-una-tabella.md)): il passaggio dei dati di processo non passa da lì.
3. **Superficie pubblica.** `ReasoningOrchestrator`, `IReasoningDomain` e il workspace sono `internal` e dentro l'host. Serve una facciata (obiettivo, dominio, contratto di output, limiti, namespace del workspace) e un executor MAF sopra.
4. **Limiti e dominio per nodo.** Oggi sono globali (`ReasoningLoopOptions`) e il dominio è uno per host.
5. **Esito instradabile.** `Verified`, `LimitReached` e `StopReason` devono poter diventare rami del grafo.
6. **Avanzamento.** Il nodo è un superstep lungo (fino a circa 120 s) senza streaming del ragionamento; il checkpoint MAF si scrive a fine superstep, quindi un pod che muore a metà fa ripartire il nodo da capo (accettabile: sola lettura, costa token).

## Cosa esiste già e si riusa

- Motore HITL su checkpoint persistenti e conferma legata alla proposta (`Agents.Workflows`).
- Effetto con `HitlRunScope.TryBeginEffectAsync`; pattern di scrittura su «Approva» della rateizzazione.
- `userChoice` per le scelte; interpretazione del testo libero su una richiesta in attesa (`ChoiceNeedsInterpretation` del motore).
- Allow-list dei tool e pipeline (`Agents.Tools`); identità dal contesto.
- Client delle API on-premises tramite APIM (`Mcp.OnPrem`), con l'utente dal token.

## Cosa manca del tutto

- Un formato di definizione del processo (dalla scheda al grafo): all'inizio il grafo si scrive in codice a mano, seguendo la scheda.
- Il fascicolo del caso tipizzato con provenienza.
- La chat con intenti sui punti di attesa e le domande laterali in sola lettura.
- Un audit di chi ha confermato quale versione.

## Rischi

- Logica presente solo nelle maschere e non nelle API.
- Casi che durano giorni: il fascicolo può essere obsoleto; rivalidare prima dell'effetto.
- Permessi: le chiamate devono usare quelli dell'operatore.
- Prompt injection e dati personali: vedi [Principi.md](Principi.md), punti 9 e 10.
- Il controllo delle cifre del ReasonAgent non copre numeri sotto 100 senza decimali né gli anni: per tutto ciò che è dispositivo si ricalcola dalle fonti.
