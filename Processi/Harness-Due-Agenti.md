# Due agenti per costruire le capability: analisi e sviluppo

Note di design (11/12/2026). Si appoggiano su [Principi](Principi.md), [Catalogo dei passi](Catalogo-Passi.md) e sul formalismo della [Scheda di capability](Scheda-Capability.md). Decisione in [ADR 0005](adr/0005-scheda-capability-e-due-agenti.md).

> **Stato di realizzazione.** `NAI_Development_Agent` è l'agente `my-nai-development` (skill `my-nai-sviluppo`). `NAI_Analysis_Agent` è realizzato dalla pipeline `NAI00..NAI05` (prompt `/NAI-P-Analyze`), integrata in questo repository: parte da un requisito funzionale, cerca nel codice (`CodeBase/`) le operazioni di backend che i nodi useranno, e scrive la scheda in `Schede/<Nome>/` e le specifiche delle API da fare. Documentazione: [Analisi/Readme.md](Analisi/Readme.md) e [Analisi/QuickGuide.md](Analisi/QuickGuide.md). La pipeline procede per requisito (fasi F0–F6 con tappe di conferma HITL) e non per l'intervista a livelli L0–L5 di §3.2, ma la fase di **chiusura F4b** ne riprende lo spirito: parte dalla bozza (L0), pone all'analista solo le domande che il lint mostra mancanti e porta la scheda a «pronta per la firma» (L4 senza errori); la firma (`/NAI-P-Firma`) la rende L5.

## 1. L'idea

Una **batteria di agenti verticali**. Ogni agente ha un dominio dati e sempre una capability di analisi dati (Analytics), più capability di processo che sostituiscono ciò che l'operatore oggi fa muovendosi tra più maschere del front-end. Per non scrivere ogni capability a mano servono:

| Agente | Compito | Prodotto |
|---|---|---|
| **NAI_Analysis_Agent** | Intervista un analista con un processo iterativo e perfeziona la scheda finché è completa e coerente | La **scheda di capability** (file strutturato, [formalismo](Scheda-Capability.md)) con gli **strumenti finti** del pacchetto, e una **scheda API** per ogni API da fare o da cambiare ([cataloghi](Cataloghi/README.md)) |
| **NAI_Development_Agent** | Legge la scheda e produce, a passi, una prima versione del codice, dei test e della documentazione | Un componente che compila, con i test degli scenari della scheda |

Il punto centrale è che **la scheda è l'unico contratto** tra i due: l'analisi non decide il codice, lo sviluppo non inventa requisiti.

## 2. È realizzabile?

Sì, a condizioni precise. Valutazione per i due agenti.

**Evidenza che c'è già.** NetaCredit è stato costruito a mano con la stessa sequenza che questi agenti dovrebbero seguire: scheda → contratti → esecutori → grafo → superficie MCP → aggancio al portale → test dagli scenari (S01–S25) → documentazione. Le parti ripetitive sono evidenti (contratti, esecutori standard, registrazione, test dei percorsi). Esiste quindi un **riferimento reale da cui generare e con cui confrontare**.

| | Analisi | Sviluppo |
|---|---|---|
| Realizzabilità | **Alta.** È un'intervista guidata con una lista di completezza controllabile da un programma | **Media.** Alta per la struttura, bassa per le regole di business e per i prompt |
| Perché | Il valore sta nella disciplina: nessun esito senza destinazione, nessun dato senza fonte, nessun E senza conferma | Si genera ciò che è meccanico e verificabile (compila, test verdi); ciò che è giudizio resta all'uomo |
| Rischio principale | Una scheda piena di «da chiarire» che sembra completa | Codice che compila ma nasconde regole di business inventate |
| Contromisura | Controllo automatico di completezza (lint) con esito per regola | Nessun passo senza build e test; regole di business solo da scheda, mai dedotte |

**Che cosa NON si deve aspettare.**
- Che il modello inventi le regole di business: devono stare nella scheda, e quelle non dette si segnalano.
- Che il codice generato sia pronto per la produzione: è una **prima versione** da rivedere, con revisione (`NAS-A-Revisore`) e collaudo come per ogni codice.
- Che i prompt dei nodi I e R siano buoni al primo colpo: le regole che contengono vengono dall'analisi e si valutano con un golden dataset; la cornice tecnica la scrive lo sviluppo.

## 3. Un processo a passi successivi

Sì, e conviene farlo così: ogni passo ha un **ingresso verificabile, un'uscita verificabile e un controllo dell'uomo**. Non si va avanti se il controllo non passa.

### 3.1 Livelli di maturità della scheda

| Livello | Contenuto | Controllo per passare |
|---|---|---|
| **L0 Idea** | Obiettivo, chi la usa, frequenza, input di partenza | Dichiarati e confermati dall'analista |
| **L1 Mappa** | I passi come li fa l'operatore oggi, con la maschera usata | L'analista riconosce il proprio lavoro |
| **L2 Grafo** | Nodi con il tipo D/I/R/H/E, archi ed esiti, stati finali | Lint del grafo: ogni esito ha una destinazione, ogni E ha prima un H di conferma, nessun nodo orfano |
| **L3 Contratti** | Per ogni nodo schema di ingresso e di uscita, strumenti con firma, limiti, fascicolo del caso | Lint dei contratti: tipi coerenti tra nodo e nodo, ogni dato ha una fonte |
| **L4 Regole e casi** | Controlli deterministici, permessi, dati personali, scenari per il collaudo | Almeno uno scenario per ogni esito e per ogni limite |
| **L5 Pronta per la generazione** | Nessun «da chiarire» che blocca la generazione; lint verde; revisione dell'analista. Gli strumenti possono essere finti | Firma dell'analista, versione e data |
| **L6 Pronta per l'uso reale** | Ogni strumento è un'API esistente del catalogo, verificata, con la stessa firma; nessuna domanda che blocca l'uso reale | Nuova versione e nuova firma (cambia lo stato degli strumenti) |

### 3.2 NAI_Analysis_Agent: passi dell'intervista

1. **Raccolta (L0).** Obiettivo, utenti, frequenza, durata, input. Domande una alla volta, con esempi.
2. **Giro delle maschere (L1).** L'analista descrive il lavoro maschera per maschera. L'agente costruisce la mappa e chiede cosa viene guardato, deciso e appuntato.
3. **Classificazione (L2).** Propone un tipo per ogni passo con il perché, e **chiede conferma dove ha un dubbio** (per esempio: «questo controllo è una regola fissa, quindi D, o serve un giudizio, quindi R?»). Per ogni H chiede il tipo di conferma (approvazione, scelta, testo, dati).
4. **Esiti (L2).** Per ogni nodo, ogni esito possibile e dove porta. Qui nascono gli stati finali e i giri massimi. **Per ogni stato finale chiede: «questo messaggio chiede dati all'operatore, che può rispondere anche con una parte sola?»** (regola comune C1). Se sì scrive `asks_input` (nodo I che legge la risposta e inizio del testo), gli `slots` del nodo I, una regola e uno scenario di continuazione; se no scrive `asks_input: none`. Una scheda nuova porta `meta.input_requests_declared: true` e il lint la rifiuta se un finale non lo dichiara. **Testi e passi (L3, regole comuni C2 e C3):** i testi per l'operatore si scrivono in italiano e in inglese (`texts` con un ramo per cultura) e per ogni nodo l'agente propone il passo che la chat mostra (codice, tipo, nome e nota di ogni esito, it/en) nel blocco `steps`, con i passi di attesa degli H; nei passi niente nomi, codici o testi del cliente. **Seguito di una risposta (regola comune C4):** per ogni risposta conclusa che non chiede dati chiede anche «l'operatore può seguirla con una richiesta breve («E XYZ999?», «E solo le promesse?»)?». Se sì scrive `follow_up` (nodo I che legge il seguito e inizio del testo), mette il finale tra i `descriptor.history_text` e scrive uno scenario di seguito a due turni; se no `follow_up: none`. Una scheda nuova porta `meta.follow_ups_declared: true` e il lint (R28, R29) la rifiuta se un finale non lo dichiara. Nel dubbio, `none` (nessun cambio di comportamento).
5. **Contratti (L3).** Per ogni dato che serve, da quale strumento di dominio viene. Cerca l'API nel catalogo del dominio e marca lo strumento `existing`, `change`, `new` o `unknown` (con una domanda aperta); propone firme e schemi e chiede ciò che manca. Per ogni strumento scrive il **finto** (`mock/`) con dati inventati ricavati dagli esempi dell'analista, e per ogni `change` o `new` la **scheda API** ([formalismo](Scheda-Capability.md) §5, §5.2, §10).
6. **Regole e limiti (L4).** Controlli deterministici, soglie, permessi per ruolo, dati personali, cosa può arrivare al modello. Qui l'agente costruisce il **registro delle regole di business**: per ognuna chiede se può essere violata senza danno e decide il tipo (guida, criterio, vincolo, scrittura) e il file `.md` del nodo I o R in cui scriverla. Le scrive l'agente di analisi con l'analista, non lo sviluppo.
7. **Scenari (L4).** Casi felici, limite ed errore, con dati inventati.
8. **Verifica (L5).** Esegue il lint, mostra le mancanze per regola, torna all'intervista sui punti aperti.

L'agente **non inventa mai un dato di business**: scrive «da chiarire» e lo porta nelle domande aperte. Ogni iterazione produce una nuova versione della scheda, con le domande fatte e le risposte (registro delle decisioni).

### 3.3 NAI_Development_Agent: passi di sviluppo

Ogni passo si chiude con **build e test** della parte generata e un **punto di controllo** dello sviluppatore.

| Passo | Cosa produce | Verificato da |
|---|---|---|
| **S0 Scheda** | Rifiuta la scheda se non è almeno L5 | Lint della scheda (strumento, non modello) |
| **S1 Contratti** | Tipi tipizzati per messaggi, esiti, fascicolo, risultato del tool | Build; i tipi corrispondono agli schemi |
| **S2 Fonti** | Interfacce delle fonti dati dei nodi D e E, con una realizzazione dimostrativa e una vuota per l'API reale | Build; test sul dimostrativo |
| **S3 Nodi** | Un esecutore per nodo; per I e R copia i file `.md` di dominio e criteri **così come li ha scritti l'analisi** e scrive solo la cornice tecnica (istruzione generica del ragionatore, contratto del JSON, collegamento agli strumenti). Per ogni regola `constraint` realizza il controllo nel nodo D | Build; test di ogni esito del nodo; test di ogni regola dal suo scenario |
| **S4 Grafo** | Workflow con id, porte e versione; ripiego e giri massimi | Test del grafo con modelli finti |
| **S5 Superficie MCP** | Tool di lettura e di scrittura, con l'annotazione distruttiva per le conferme; istantanea del contratto | Test di contratto e snapshot |
| **S6 Portale** | Aggancio del ramo portale (allow-list, marcatore, capability) | Test del portale |
| **S7 Scenari** | Un test per ogni scenario della scheda | Tutti verdi |
| **S8 Documenti e avvio locale** | Schede del componente, seeding, script locali | Revisione |

Il confronto più utile è il **giro di prova**: far generare a partire dalla scheda di NetaCredit e confrontare il risultato con il codice scritto a mano, differenza per differenza.

**Dove scrive l'agente di sviluppo (15/12/2026).** NetaCredit è diviso in piattaforma e capability. L'agente scrive solo nella cartella `Capabilities/<Nome>/` di un server che ha già la piattaforma, e implementa l'aggancio di `Capabilities/CapabilityContracts.cs`:
- un `INetaCreditCapabilityModule`, con il descrittore (rotta, etichetta, destinazione del classificatore, id del workflow, testi, istruzioni), i servizi e i tool MCP della capability. Il server lo trova da solo all'avvio;
- un `INetaCreditCapability`, che avvia il run e risponde al run in attesa;
- le interfacce dei punti di controllo dichiarati in `test-hooks`, se la capability porta una fonte dimostrativa.

La fonte dei dati (oggi dimostrativa, domani le API del prodotto) c'è già e non si genera. Il banco di prova è lo **scheletro** di un agente verticale: la piattaforma senza capability, che si genera con la skill `nuovo-agente-verticale` del backend (script `New-VerticalAgent.ps1`, sempre dalla piattaforma attuale di `Agents/NetaCreditAgent`: non invecchia come la vecchia copia `Agents/NetaCreditAgent.Gen`, eliminata il 29/12/2026) e il cui oracolo (`API.TEST/Neta<Nome>Agent.ACCEPTANCE`) non ha ancora scenari. Il passo S2 si riduce quindi a usare le fonti esistenti, e S6 (portale) non serve finché la capability è dello stesso agente.

## 4. Cosa serve prima (prerequisiti)

Sono i punti aperti che oggi costringerebbero l'agente di sviluppo a copiare codice invece di usare una libreria.

| Prerequisito | Perché blocca | Dove è tracciato |
|---|---|---|
| Ramo del portale generalizzato con un descrittore del server delegato | Oggi ogni agente copia ~1000 righe e le allow-list; la generazione moltiplicherebbe la copia | Gap 16 |
| Promozione del nodo R in `AI.Framework` | Ogni agente avrebbe la sua copia del ciclo di ragionamento | Gap 15 |
| Più scritture in un run (e annullamento) | La maggior parte dei compiti di back-office scrive in più passi | Gap 17 (e nota nel framework) |
| Istruzioni sostituibili per tenant | La scheda parla di «skill personalizzabili» | Gap 18 |
| Adattatori verso le API reali del prodotto | Senza, il codice generato lavora solo sui dati dimostrativi | Da definire per il primo caso |

Il primo prerequisito è il più importante: **prima si generalizza, poi si genera**.

## 5. Cosa è automatico e cosa no

| Automatico (strumento deterministico) | Con il modello | Sempre dell'uomo |
|---|---|---|
| Lint della scheda, validazione degli schemi | Intervista, proposta di classificazione, bozza delle firme | **Regole di business**: le raccoglie l'agente di analisi con l'analista e le scrive nel registro e nei `.md` dei nodi I e R; lo sviluppo non ne scrive |
| Generazione dei tipi dagli schemi | Prima versione di esecutori, test, documentazione | Scelta dei permessi e dei dati personali |
| Registrazione, snapshot, aggancio portale | Cornice tecnica dei prompt (non le regole) | Revisione e collaudo, firma della scheda |

Una regola che deve valere sempre sta in **due posti**: la guida nel `.md` del nodo R (perché il modello proponga bene) e il vincolo in un nodo D (perché il codice rifiuti una proposta sbagliata). Dettaglio nel [formalismo](Scheda-Capability.md) §7.

Regola: **ciò che si può ottenere con uno strumento deterministico non lo fa il modello** (stesso principio dei processi: il modello propone, il codice decide).

### 5.1 Due livelli di test (14/12/2026)

| | Test di accettazione | Unit test |
|---|---|---|
| Da dove vengono | gli **scenari della scheda**, scritti dall'analisi e firmati con lei | l'agente di sviluppo (o lo sviluppatore) |
| Cosa provano | che il codice faccia ciò che l'analista si aspetta, guardato da fuori (tool MCP, modelli simulati) | che ogni classe funzioni; misurano la **coverage** |
| Chi li esegue | l'**oracolo**: un esecutore generico che legge gli scenari dalla scheda | `dotnet test` del progetto di test |

Servono entrambi. Gli unit test scritti da chi scrive il codice confermano ciò che ha capito, anche quando ha capito male; gli scenari firmati sono un controllo **indipendente**, il punto in cui le attese dell'analista incontrano lo sviluppo. Per questo gli scenari della scheda devono essere **eseguibili** (passi e attese strutturati) e l'agente di analisi li scrive con l'analista. Nel banco di prova su NetaCredit l'oracolo serve anche a confrontare la versione generata con quella scritta a mano.

**La controprova** si fa prima di fidarsi dell'oracolo: si introduce di proposito un difetto nel codice, si controlla che almeno uno scenario fallisca e poi si ripristina il codice. Un difetto che nessuno scenario prende indica un **buco negli scenari**. Si chiude nella scheda, con un nuovo scenario o con un'attesa più stretta, e la scheda si firma di nuovo. La prima controprova (14/12/2026, oracolo di NetaCredit) ha trovato due buchi:
- una regola di tipo `constraint` (B1, in D3) provata solo da uno scenario in cui il nodo R propone già la cosa giusta, così il vincolo del codice non viene mai esercitato;
- un'attesa (S10) controllata solo dopo che lo stato finale è diventato lo stesso con o senza il difetto.

Il primo difetto lo prendevano gli unit test, il secondo no. Rivedendo le regole è emerso un terzo vincolo mai violato da uno scenario (B9, codice inventato dal modello). La versione 0.6 della scheda li ha chiusi tutti, e alla nuova prova l'oracolo e gli unit test prendono tutti e tre i difetti introdotti. Lezione per l'agente di analisi, ora controllata dal lint (R20, campo `violated_in`): ogni vincolo va provato da uno scenario in cui il nodo R, o il modello di un nodo I, propone **la cosa vietata**, e le attese vanno controllate subito dopo il passo in cui il difetto si vedrebbe.## 6. Dove vivono

- Qui, in `MyCopilotHearness`, durante la fase di studio: formalismo, schede, agenti in bozza.
- Quando maturano, i due agenti vanno nell'harness NAS come agenti e skill (`NAS-A-*`, `NAS-S-*`), con il formalismo nei riferimenti. Nomi di lavoro: `NAI_Analysis_Agent` e `NAI_Development_Agent`.

## 7. Domande aperte

| # | Domanda | Stato |
|---|---|---|
| 1 | Il formato fisico della scheda: file unico (Markdown con blocchi YAML) o due file (narrativo e strutturato)? Proposta nel [formalismo](Scheda-Capability.md) §1 | Da decidere |
| 2 | Chi compila: analista di prodotto, sviluppatore o operatore con l'analista? Cambia il linguaggio delle domande | Aperta |
| 3 | La scheda parte da una User Story di Azure DevOps o la genera? | Aperta |
| 4 | Come si versiona e si approva la scheda (repository, revisione, firma)? | Aperta |
| 5 | Dove prende le specifiche delle API del prodotto l'agente di analisi (OpenAPI, Swagger, documenti)? | Deciso il 15/12/2026: dal **catalogo del dominio** ([Cataloghi](Cataloghi/README.md)), riempito a mano o da OpenAPI e aggiornato dalle schede; ciò che manca diventa una scheda API. La capability si genera comunque, sugli strumenti finti |
| 6 | Quale sviluppo reale fa da banco di prova dopo NetaCredit: tre flussi diversi (consultazione, modifica con form lungo, operazione su più elementi)? | Da scegliere |
