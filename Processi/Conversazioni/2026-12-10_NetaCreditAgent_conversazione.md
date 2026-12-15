# Conversazione di sviluppo – NetaCreditAgent (agente verticale di laboratorio)

> Esportazione ragionata della chat del 7–10/12/2026 tra Walter Spagna e l'assistente (agente NAS-A-Sviluppo). Non è la trascrizione parola per parola: la prima parte (progettazione dei processi, T01–T08) è riassunta da un checkpoint; la seconda (T09–T12, seeding e domande di approfondimento) riporta domande e risposte nell'ordine in cui sono state fatte. Nessun segreto o dato reale.
> Repository: `NETAOS-NETAASSISTANT-BACKEND` (ramo `feature/testWalterAgent`), `SEEDING` (ramo `feature/72799_netacredit_agent`), harness `MyCopilotHearness` e sessione NAS `SES_2026-12-07_170142_neta-credit-agent-gestione-solleciti`. US 72799, Task ADO 76532 (A1 server) e 76533 (A2 portale).

---

## 1. Obiettivo e idea di partenza
Sostituire (in parte) il front-end web con cui gli operatori di back office seguono un processo a passi: partono da un input (cliente, fornitura, documento), recuperano informazioni con le API del prodotto, prendono appunti, e alla fine, dopo verifica, danno una risposta o eseguono un'azione dispositiva. L'agente deve muoversi su un **workflow MAF** con passi deterministici e passi intelligenti, dialogare con l'operatore (conferme e scelte) e produrre un risultato controllato.

Per sostenerlo è stato creato un harness in `MyCopilotHearness/Processi` (principi, catalogo dei passi, scheletro architetturale, piano di lavoro, ADR 0001–0004, schede di processo) e un primo caso reale inventato: **gestione solleciti** di un cliente scaduto.

## 2. I cinque tipi di passo
| Tipo | Significato |
|---|---|
| **D** | deterministico (codice) |
| **I** | interpretazione: una chiamata al modello, senza tool, output tipizzato verificato dal codice |
| **R** | ragionamento: ciclo limitato con tool di sola lettura, piano e appunti |
| **H** | attesa dell'operatore (human in the loop) |
| **E** | effetto: scrittura idempotente |

Il workflow `gestione-solleciti` v1 è: D, I, R, D, H, E.

## 3. Decisioni principali prese nella conversazione
- **Agente verticale** `NetaCredit_Agent`, scelto dalla combo del front-end: il dispatcher del portale è bypassato (come `Reason_Agent`).
- **Dispatcher interno** minimo: capability dei solleciti, passaggio ad Analytics (`handoff`), «other» e dubbio come **testo** (non pulsanti, per ora).
- **Analytics come strumento dell'agente**: l'operatore interroga un dominio dati (`ESTRATTOCONTO`), la tabella finisce nella cronologia condivisa, poi «sollecita il terzo». Il passo I legge la tabella (le colonne possono cambiare nome) e il codice accetta il cliente solo se il codice sta nella riga nominata. Se manca un dato, risposta del tipo «per questa funzionalità serve anche il codice soggetto».
- **Stato dei workflow**: una sola tabella per tutti (`NAI_WORKFLOW_RUN`/`NAI_WORKFLOW_CHECKPOINT`), il `WorkflowId` li distingue.
- **Appunti e piani in una sola tabella** (`NAI_NETACREDIT_WORKSPACE`), condivisione selettiva tra nodi R con `Publishes`/`ImportedNotes` (ADR 0004). La «riga di titolo per appunto» è rimandata alla promozione in libreria.
- **Consumo token**: ogni POST restituisce `consumption[]` con una voce per ogni step che ha speso token (nome, modello/deployment, alias del profilo, input, output, cached); il portale lo salva prima di rispondere al front-end.
- **Testi dell'operatore solo in italiano** (come la rateizzazione).
- **Aggancio al portale: opzione B** (ramo separato `API/NetaCreditAgent`, Credit intatto). Capability di handoff **nuova e selettiva**: `NetaCreditAnalyticsAgent` (abilitata per tenant, spenta di default), distinta da `CreditAnalyticsAgent`.

## 4. Cosa è stato realizzato (stato al 10/12/2026)
| Task | Contenuto | Esito |
|---|---|---|
| T01–T08 | host, dispatcher, passo I, nodo R, DB, dati dimostrativi, workflow, nodo E con idempotenza | chiusi |
| T09 | contratto di risposta, turno delegato, tool MCP `netacredit_get_answer` e `credit_register_reminder`, localizzazione, snapshot | chiuso |
| T11 | scenari S01–S25 (21 percorsi dell'operatore con portale simulato + test del motore) | chiuso |
| T10 | portale: `API/NetaCreditAgent/*`, `PartialChatService.DelegatedNetaCredit.cs`, `PartialChatService.NetaCreditHandoff.cs`, 8 righe di aggancio; seeding SEEDING scritto e validato (non committato); prova in locale con Gradio **da fare** | codice e test fatti |
| T12 | scheda `Docs/Projects/NetaCreditAgent.md`, README, Architettura, Gap Analysis (punti 15, 16, 17), Configurazione, `NETAASSISTANT.API.md` §8.5, `copilot-instructions.md`, `Collaudo/Collaudo.md` | fatto |
| Dopo T12 | annullamento dei run in attesa dello stesso workflow prima di una nuova creazione | fatto, 3 test |

Test: server NetaCredit **599**, portale **2854** (21 ignorati), tutti verdi. Build del portale a 0 errori. Non fatti: prova in locale con Gradio, golden su modello reale, revisione `NAS-A-Revisore`, `Riepilogo.md`, pubblicazione della sessione (manca `gh`).

---

## 5. Domande e risposte (parte finale della conversazione)

### 5.1 Perché lo script locale e il seeding del pod
**Domanda.** Perché `Seed-LocalNetaCreditAgent.ps1`? Non poteva farlo il seeding del pod sul DB locale? Lanciando lo script a mano ci sono problemi quando poi parte il pod?

**Risposta.** Il registro degli agent deve arrivare dal seeding che l'API applica all'avvio, dopo le migration. Lo script era copiato da quello del Reason, che non ha file in SEEDING. Lasciato così avrebbe creato due problemi: traduzioni con Id diversi (indice unico `(EntityId, LanguageCode)`, il pod non partiva) e cancellazione delle righe non presenti nei file (tabelle in sincronizzazione completa). Lo script è stato riscritto per scrivere solo ciò che il seeding non copre: abilitazione di agent e capability per il tenant di prova e riga `MCPNetaCredit` di `AIA_MCP_ENDPOINT`; si rifiuta di girare se l'agent non c'è.

### 5.2 Documentazione: livelli e «i 5 agenti»
**Domanda.** Quali sono i 5 agenti citati? Sono Analytics, RAG, ReasonAgent, CreditAgentRefactor, NetaCreditAgent?

**Risposta.** No: erano i **5 agenti interni a modello** di NetaCreditAgent (`netacredit-scope`, `-solleciti-intake`, `-solleciti-correction`, `-reasoner`, `-reason-verifier`). I livelli dell'harness sono: scheda del componente (`Docs/Projects`), scheda del server MCP, scheda agente (un agente a modello dentro un server), scheda workflow. La scheda unica scritta ha 9 sezioni; lo standard `NAS-S-Documentazione` prevede file separati (server-card, agent-card, workflow-card) che **non** sono stati scritti. La scheda in input per l'harness di sviluppo sarà un lavoro separato.

### 5.3 Marcatore e più workflow in attesa
**Domanda.** Il nuovo marcatore permette due pending su due workflow, anche in contemporanea, cambiando agente verticale?

**Risposta.** No, non in contemporanea. Credit e NetaCredit hanno marcatori con chiavi diverse, ma cambiando agente il portale rilascia il marcatore di quello che si lascia: il «Conferma» della vecchia proposta è rifiutato. Il run resta sul server fino alla scadenza (60 minuti); tornando e scrivendo un testo, riprende e rimostra la proposta con una richiesta nuova. `FindPendingAsync` cerca per proprietario e conversazione, senza distinguere il workflow: restituisce il run in attesa più recente. Annotato come **punto 17** della gap analysis (marcatore per agente, nessun rilascio, ricerca per workflow).

### 5.4 Le azioni sulla proposta
**Domanda.** Spiegare «Conferma», `reject`/`channel-*` e le scelte a pulsanti.

**Risposta.** Il front-end manda un click strutturato (`runId`, `requestId`, `proposalVersion`, `actionId`); il portale lo confronta con il marcatore che ha salvato. «Conferma»: controlli su run/richiesta/versione/scadenza, allow-list del portale, tool dichiarato **distruttivo** dal server (letto dall'elenco dei tool), poi chiamata a `credit_register_reminder` con soli tre identificativi. `reject` e `channel-email|phone|letter`: non scrivono; passano se coincidono col marcatore e vanno al server come testo dell'id, letto senza modello. Scelte a pulsanti: gli id devono essere tra le opzioni offerte. La conferma non arriva mai da un testo.

### 5.5 Le due capability Analytics
**Domanda.** Con `NetaCreditAnalyticsAgent` ho due capability censite diverse, per abilitazione selettiva (attiva per un utente, disattiva nell'altro agente)?

**Risposta.** Sì, ma per **tenant**, non per utente. Le capability sono righe legate a un agent (uniche per `(agent, codice)`); l'abilitazione è in `AIA_TENANT_AGENT_CAPABILITY` per `(tenant, capability)`. Con due righe un tenant può avere l'analisi dati attiva su un agent e spenta sull'altro. Il registro non prevede un controllo per singolo utente.

### 5.6 Seeding preparato
Ramo `feature/72799_netacredit_agent` in SEEDING, cinque file in nuova versione (`01_Agent_v03`, `02_AgentCapability_v07`, `04_AgentTranslation_v02`, `05_AgentCapabilityTranslation_v06`, `11_AgentAnalyticsDomain_v03`): agent e capability con `DefaultEnabled` false, traduzioni ITA/ENG, associazione al dominio `ESTRATTOCONTO`. Validati con `Test-SeedingFiles.ps1` (0 errori, 0 avvisi), rename in staging, nessun commit né push. Messaggio di commit proposto: «User Story 72799: NetaCredit_Agent (laboratorio) nel registro degli agent».

### 5.7 Sequenza per provare in locale
1. Stack locale con `/avvio-locale`, opzione 2 Podman (database e `netaai_tenant`; le tabelle `NAI_*` le crea il server al primo avvio con `NetaAI:Conversations:Migrations:ApplyOnStartup = true`).
2. Migration del workspace a mano su un database `localhost` (`NAI_NETACREDIT_DESIGN_CONNECTION`, `dotnet ef database update`); il server non la applica da solo.
3. `Test-LocalAgentSeeding.ps1 -Action Prepare` (copia i file di SEEDING nel `bin` dell'API) **prima** di F5.
4. Server NetaCredit sulla 5291 avviato dall'utente (non è in `Start-LocalStack`), con user-secrets: `ConnectionStrings:NetaAIConversations`, `AzureOpenAI`, `NetaAI:PortalToken`, `Delegation:ExpectedTenantId`, `NetaAI:Conversations:Enabled = true`.
5. Analytics locale per la catena completa: `Start-LocalStack.ps1 -Services Analytics` e `Seed-LocalMcpEndpoints.ps1 -Servers Analytics` (non tocca `MCPNetaCredit`).
6. API con F5 (migration e seeding).
7. `Seed-LocalNetaCreditAgent.ps1` **dopo** il primo F5.
8. Attendere ~30 s (cache) o riavviare, SetCookie in Gradio, scegliere «Crediti (laboratorio)», seguire `Collaudo/Collaudo.md`.

### 5.8 Sequenza di chiamate di una capability con workflow
**Domanda.** C'è un metodo `run` che innesca il workflow e un `resume` che riparte dallo stato?

**Risposta.** Sì, con precisazioni. **Avvio:** il portale chiama `netacredit_get_answer`; il runner del turno delegato apre il sotto-turno e legge il run in attesa; senza run valido decide il dispatcher, poi `SollecitiAgent.StartAsync` → `HitlWorkflowRunner.StartAsync`; il workflow arriva alla porta di approvazione e si sospende (run e checkpoint nel DB del tenant). **Ripresa:** testo o click non-conferma vanno ancora a `netacredit_get_answer` (l'handler trova il run in attesa e chiama `DecideAsync`/`AnswerAsync` → `ResumeAsync`/`ResumeChoiceAsync`); «Conferma» è un **altro tool**, `credit_register_reminder` → `SollecitoConfirmation.ConfirmAsync` → `ResumeAsync`. Ogni ripresa carica il run del proprietario, controlla stato, scadenza, `requestId` e versione, lo «reclama» con scrittura atomica (secondo clic → `not-pending`), ripristina il checkpoint e prosegue fino alla prossima attesa o alla fine. I metodi di ripresa sono tre (`ResumeAsync`, `ResumeChoiceAsync`, `CancelAsync`), scelti dalla porta della richiesta.

### 5.9 Il dispatcher interno con un run in attesa
**Domanda.** Se `netacredit_get_answer` è l'ingresso e il primo passo ricostruisce lo stato, il dispatcher interno non lavora più?

**Risposta.** Esatto, per un run valido: se il run in attesa è del workflow `gestione-solleciti`, non scaduto e con proprietario noto, il messaggio va diretto alla porta su cui è sospeso; dispatcher e classificatore non partono. Dopo l'instradamento possono lavorare modelli (interpretazione della correzione o della scelta), ma non il dispatcher. Il dispatcher torna se il run è finito/annullato/scaduto, se è di un altro workflow o se il proprietario non è noto. Limite: finché c'è una proposta in attesa, anche «Analisi dati: …» va al run (opzione futura: controllo deterministico della capability esplicita con `ExplicitCapabilityVerifier`, non implementata).

### 5.10 Più capability e più workflow nello stesso agente
**Risposta.** Il modello è giusto: il record del run porta `WorkflowId`, quindi basterebbe una mappa `WorkflowId → servizio di ripresa` nell'handler (oggi fissa su `gestione-solleciti`). Con due run in attesa insieme un click è univoco (porta `runId`), un testo libero no; `FindPendingAsync` vede solo il più recente. Strade: A) un solo run in attesa per conversazione (chiedere se annullare/sospendere), B) più run in attesa con marcatore per run e disambiguazione. Per l'uso reale conviene partire dalla A.

### 5.11 Cambio di agente verticale durante una sospensione
**Risposta.** Ogni server delegato legge il run in attesa (se i server condividono il database NAI del tenant) ma lo prende **solo se il `WorkflowId` è suo** (`CreditDispatcher` accetta `rateizzazione` e `credit-routing`; NetaCredit `gestione-solleciti`; il Reason non registra lo store). Il run non va perso: resta in attesa fino alla scadenza, ma non è raggiungibile da un altro agente. Ritornando, è ancora lì solo se è il più recente e non scaduto.

### 5.12 La sequenza agente 1 → agente 2 → agente 1
**Risposta.** Confermata: run 1 (workflow 1) in attesa; sull'agente 2 parte il run 2; tornando sull'agente 1 il più recente è il run 2 (non riconosciuto) e il dispatcher può avviare un **nuovo** run 3. Run 1 e run 2 restano orfani fino alla scadenza. Caso peggiore: finito il run 3, `FindPendingAsync` restituisce il run 1 ancora in attesa e un testo qualsiasi riprende la vecchia proposta (i pulsanti no: il marcatore è del run 3).

### 5.13 Annullamento dei run in attesa (implementato)
In `SollecitiAgent.StartAsync`, prima di avviare un nuovo run, si cancellano i run in attesa dello stesso workflow, proprietario e conversazione (`CancelSupersededRunsAsync`, fino a 5, nessun modello). Test: il vecchio run è annullato e non riemerge; run di altro proprietario/conversazione/workflow non toccati; un run scaduto è chiuso. **Limite:** lo store non ha ricerca per workflow, quindi un run nascosto dietro quello di un altro workflow non è raggiunto (scenario a due agenti): serve una modifica al framework (punto 17).

### 5.14 Chi chiama `credit_register_reminder`
**Risposta.** Lo chiama il **portale** quando l'operatore preme «Conferma»: non il modello, non il dispatcher e non l'handler di `netacredit_get_answer`. `SollecitoConfirmation` legge il run per `runId` e proprietario del token e lo riprende. È un tool MCP separato perché server e portale sono processi diversi, e per dichiararlo distruttivo con un controllo dedicato. I tool di `MCPNetaCredit` non sono offerti al modello (`ModelToolServers` non include NetaCredit né il server del Credit).

### 5.15 Più tool distruttivi
**Risposta.** Con il disegno attuale: `netacredit_get_answer` per tutto l'agente più **un tool distruttivo per ogni azione dispositiva**. Il portale chiama il tool indicato in `approvalTool` della richiesta, solo se in allow-list (`NetaCreditApprovalTools`) e dichiarato distruttivo. Alternativa: un tool generico `workflow_confirm`, che perde la distinzione di effetto (descrizione, annotazioni, consenso).

### 5.16 Workflow con più passi distruttivi
**Risposta.** Un tool corrisponde a un **punto di conferma** (passo H), non a un passo distruttivo. Una conferma seguita da più scritture → un tool; due conferme con significato diverso → due tool; stesso significato in punti diversi → stesso tool (il `requestId` distingue). **Limite del motore:** una scrittura per run (`TryBeginEffectAsync`, chiave `(run, versione)`), con un solo caso di seconda scrittura (`TryBeginFollowUpEffectAsync`, usato dalla rateizzazione, max due chiamate); più scritture indipendenti richiedono una modifica del motore. I tool in più non costano token (non sono esposti al modello); il costo è di manutenzione (allow-list, descrizione localizzata, snapshot).

### 5.17 Ogni stato HITL ha un tool?
**Risposta.** No: solo gli stati di **approvazione**. La richiesta `pending` porta `kind = approval`, gli identificativi, le azioni, `approvalTool` e `approvalTitle`; il portale salva marcatore e nome del tool, il front-end disegna i pulsanti e al click su «Conferma» il portale (dopo i controlli) chiama il tool con un client MCP col token dell'utente. Le altre azioni dell'approvazione, le scelte a opzioni e il testo libero passano da `netacredit_get_answer` con l'id come testo.

### 5.18 Quando si decide se una conferma HITL è un'azione distruttiva
**Domanda.** In fase di analisi, quando si stabilisce di mettere uno stato HITL, bisogna definire se la conferma va gestita come azione distruttiva (e quindi con un nuovo tool) oppure no?

**Risposta.** Sì, è una decisione di analisi da prendere per ogni passo H e da annotare nella scheda del workflow, perché cambia codice, portale e contratto MCP. La domanda da farsi è che cosa l'operatore sta confermando:
1. **Autorizza un effetto dispositivo** (scrive, invia, registra, crea): è un'**approvazione**. Serve un tool distruttivo dedicato (o uno già esistente se il significato è lo stesso), nell'allow-list del portale, con descrizione localizzata e riga nello snapshot MCP; la conferma arriva solo da un pulsante.
2. **Sceglie solo come proseguire** (riga di una tabella, canale, «riprova con meno lavoro»): è una **scelta** (`userChoice`); nessun tool nuovo, si riprende da `netacredit_get_answer` con gli id delle opzioni.
3. **Corregge o integra l'input**: è **testo libero**, che torna al passo I e viene rivalidato; nessun tool nuovo.

Regola pratica: un tool distruttivo serve a ogni punto in cui l'operatore autorizza un effetto, non a ogni attesa.

Altre decisioni da prendere nella stessa analisi per un'approvazione: significato (stesso tool di un'altra approvazione o effetto diverso), numero di effetti dopo la conferma (il motore oggi gestisce bene una scrittura per run), rivalidazione del passo E subito prima di scrivere e significato di un conflitto (`Conflict`, `Rejected`, `Unknown`), azioni alternative (annulla, cambio canale) e correzioni ammesse, scadenza e comportamento alla scadenza.

**Dove registrarlo.** Per l'agente che aiuterà a produrre la scheda per l'harness, la decisione deve essere un campo esplicito per ogni passo H (tipo di conferma: approvazione, scelta o testo; effetto che autorizza; tool; rivalidazione). Oggi la scheda del processo (`Solleciti-cliente-inventato.md`) ha la tabella dei passi ma non questo campo: è da aggiungere al catalogo dei passi e al template della scheda, quando si affronterà la scheda in input.

---

## 6. Punti aperti
- **Prova in locale con Gradio** (la fa Walter): sequenza al §5.7 e scenari in `Collaudo/Collaudo.md`.
- **Seeding SEEDING**: scritto e validato ma **non committato**; serve commit, PR e riavvio dei pod dopo il merge.
- **Gap analysis**: punto 15 (nodo R duplicato), 16 (ramo del portale duplicato), 17 (più workflow in attesa, ricerca per workflow).
- **Documentazione separata**: server-card, 5 agent-card e workflow-card secondo `NAS-S-Documentazione` (non scritte); scheda in input per l'harness di sviluppo (da discutere), con il campo «tipo di conferma» per ogni passo H (§5.18).
- **Controllo della capability esplicita** prima di consegnare il testo al run in attesa (proposto, non implementato).
- **Motore workflow**: più scritture per run e ricerca del run per workflow (modifiche al framework, congelato in questa sessione).
- Revisione con `NAS-A-Revisore`, `Revisione.md` e `Riepilogo.md`; pubblicazione della sessione dell'harness (richiede `gh`); stato ADO dei Task 76532/76533 e descrizione di 76532 (nomi delle vecchie due tabelle).
- Testi solo in italiano; fonte clienti e store dei solleciti in memoria (un solo pod); deroga dati personali verso il modello per le tabelle di Analytics (`PiiMode`, gap 20).
