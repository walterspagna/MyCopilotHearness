# Catalogo delle API – dominio credito

Le API del prodotto che le capability del dominio credito possono usare come strumenti di dominio ([formalismo](../../Scheda-Capability.md) §10). Una scheda di capability cita una voce per id (`tools[].api`); una API da fare o da cambiare ha la sua scheda in [api/](api/).

`verified: true` solo dopo il confronto della firma con l'endpoint reale: fino ad allora la voce viene da una specifica, e il lint non porta a L6 una scheda che la usa (R23).

## Stato al 21/12/2026

- Le quattro API della rateizzazione hanno la firma degli endpoint reali (specifiche del 01-02/12/2026, ADR 0012 di `Agents/CreditAgentRefactor`), ma in CreditAgentRefactor sono ancora realizzate con dati dimostrativi (`InstallmentPlanDemoApi`): per questo `verified: false`.
- I riscontri di un documento (OP0009) e le ricerche sui soggetti (solleciti eseguiti, promesse di pagamento, piani di rientro: OP0010, OP0014, OP0015) hanno la firma degli endpoint reali, già realizzati in CreditAgentRefactor con `AI.Framework.Mcp.OnPrem` (ADR 0014 e 0015), ma non sono ancora confrontati con l'endpoint reale: `verified: false`. Le promesse e i piani sono due voci della stessa API, che ha un flag per categoria.
- Le altre operazioni di CreditAgentRefactor (documenti, condizioni, strumenti di lettura di Gestione solleciti) leggono dati dimostrativi senza una firma di endpoint reale: non sono nel catalogo. Si aggiungono quando il prodotto ne dà la specifica (domanda Q4 della [scheda di Gestione solleciti](../../Schede/GestioneSolleciti/GestioneSolleciti.scheda.md)).

```yaml catalogo:apis
- id: credito.installment-plan.search-payments
  title: Pagamenti dei documenti di un soggetto, con ciò che li esclude da un piano
  kind: read
  status: available
  verified: false
  endpoint: "POST /Credit/InstallmentPlan/SearchPayments"
  system: credito on-premises tramite APIM
  in:
    subjectCode: string
    documents: [ { section: string, year: integer, number: integer, progressiveInstallments: "[integer] | null" } ]
  out:
    subjectId: string                 # tecnico: mai all'operatore né al modello
    unpaidTotal: decimal
    arrearsStatus: "string | null"
    arrearsStatusCode: "string | null"
    payments: [ { paymentId: string, document: string, unpaidAmount: decimal, discardMessages: [string] } ]
  errors: [ "rifiuto della fonte: risposta fallita", "timeout o connessione interrotta: eccezione" ]
  identity: tenant dal token validato; nessun parametro di identità
  pii: codice soggetto e riferimenti dei documenti; i messaggi di scarto vanno all'operatore, mai al modello
  evidence: "ADR 0012 di CreditAgentRefactor; ICreditPlanReadApi.SearchPaymentsAsync, InstallmentPlanApiModels.cs"
  used_by: [ { capability: "CreditRateizzazioneAgent (CreditAgentRefactor)", tool: SearchPayments } ]

- id: credito.payment-condition.search
  title: Condizioni di pagamento per un numero di rate
  kind: read
  status: available
  verified: false
  endpoint: "POST /Credit/PaymentCondition/Search"
  system: credito on-premises tramite APIM
  in: { installmentCount: integer }
  out:
    - { paymentConditionId: "string | null", paymentConditionCode: "string | null", paymentConditionDescription: "string | null", dilationInterestId: "string | null", dilationInterestCode: "string | null", toleranceDays: integer, installmentCount: integer, rules: "string | null" }
  errors: [ "nessuna condizione: rifiuto con NotFound", "timeout o connessione interrotta: eccezione" ]
  identity: tenant dal token validato; nessun parametro di identità
  pii: nessuno
  evidence: "ADR 0012 di CreditAgentRefactor; ICreditPlanReadApi.SearchPaymentConditionsAsync"
  used_by: [ { capability: "CreditRateizzazioneAgent (CreditAgentRefactor)", tool: PaymentConditionSearch } ]

- id: credito.installment-plan.propose-plan
  title: Proposta di un piano di rateizzazione, senza salvarlo
  kind: read
  status: available
  verified: false
  endpoint: "POST /Credit/InstallmentPlan/ProposePlan"
  system: credito on-premises tramite APIM
  in:
    payments: "[ pagamento come lo dà search-payments ]"
    arrearsStatus: "string | null"
    arrearsStatusCode: "string | null"
    installmentCount: integer
    frequencyDays: integer
    firstDueDate: date
    holidayPolicy: string
    paymentCondition: "condizione come la dà payment-condition.search | null"
  out:
    outcome: "Proposed | Rejected"
    rejectionSignal: "NoUnpaidAmount | InsufficientAmountForInstallmentCount | null"
    unpaidTotal: "decimal | null"
    proposedInstallments: "[ { dueDate: date, arrearsStartDate: date, amount: decimal } ] | null"
    toleranceDays: "integer | null"
    arrearsStatus: "string | null"
    arrearsStatusCode: "string | null"
    dilationInterestCode: "string | null"
    noDilationInterest: "boolean | null"
  errors: [ "un rifiuto arriva con HTTP 200 e outcome Rejected", "timeout o connessione interrotta: eccezione" ]
  identity: tenant dal token validato; nessun parametro di identità
  pii: importi e date del piano; contesto e metadati della risposta solo al passo che modifica il piano (ADR 0012)
  evidence: "ADR 0012 di CreditAgentRefactor; ICreditPlanReadApi.ProposePlanAsync"
  used_by: [ { capability: "CreditRateizzazioneAgent (CreditAgentRefactor)", tool: ProposePlan } ]

- id: credito.installment-plan.save-plan
  title: Salvataggio di un piano di rateizzazione (unica scrittura)
  kind: write
  destructive: true
  status: available
  verified: false
  endpoint: "POST /Credit/InstallmentPlan/SavePlan"
  system: credito on-premises tramite APIM
  in:
    subjectCode: string
    paymentIds: [string]
    installments: [ { dueDate: date, arrearsStartDate: date, amount: decimal, arrearsStatusCode: "string | null" } ]
    dilationInterestCode: "string | null"
    endDate: "date | null"
    lotId: "string | null"            # lotto esistente da riusare (dopo una domanda della fonte)
    confirmQuestion: boolean          # vero solo dopo il sì dell'operatore a una domanda della fonte
  out:
    outcome: "Saved | LotCreatedPlanFailed | LotCreatedPlanRequiresAttention | ExistingLotPlanFailed | ExistingLotPlanRequiresAttention | PlanFailedLotNotCreated"
    lot: "{ id, code, description, processId, workflowTog, warningMessage } | null"
    messageType: "Info | Warning | Error | null"
    messageCode: "string | null"
    message: "string | null"
    question: "string | null"         # domanda della fonte: richiede una seconda approvazione
  errors: [ "rifiuto senza lotto: risposta fallita", "timeout o connessione interrotta: esito sconosciuto" ]
  idempotency: "la fonte non riconosce una chiamata ripetuta: l'idempotenza sta nel workflow (ADR 0010); mai ripetuta, nemmeno dopo un timeout, salvo la conferma di una domanda sullo stesso lotto"
  identity: tenant dal token validato; nessun parametro di identità
  pii: codice soggetto, importi e date; messaggi e domanda della fonte all'operatore, mai al modello né ai log
  evidence: "ADR 0010 e 0012 di CreditAgentRefactor; ICreditPlanSaveApi.SavePlanAsync"
  used_by: [ { capability: "CreditRateizzazioneAgent (CreditAgentRefactor)", tool: SavePlan } ]

- id: credito.payment-check.search
  title: Riscontri di pagamento di un documento
  kind: read
  status: available
  verified: false
  endpoint: "POST Credit/PaymentCheck/Search"
  system: credito on-premises tramite APIM (WebApi.NETAAssistant)
  # Firma di dominio (dopo l'adattatore): l'API vera riceve SectionalCode, DocumentYear, DocumentNumber nel corpo e risponde con la busta {Message, Data:{_context, item[], _metadata}}.
  # L'adattatore: il sezionale in maiuscolo; Data.item vuoto = Found con elenco vuoto; ogni errore, risposta senza elenco o con una riga nulla = Unavailable;
  # la chiave Document si divide su «/» in 7 parti (altrimenti tutte le parti del pagamento restano null); la data si legge solo in ISO 8601, altrimenti null.
  in: { sectionalCode: string, documentYear: integer, documentNumber: integer }
  out: { status: "Found|Unavailable", items: "[riscontro] | null" }
  errors: [ "token, rete, 4xx, Message di tipo Error, risposta senza elenco: Unavailable", "5xx che dura: il framework ripete la chiamata per 20-40 s, il tempo della capability scade prima (workflow-timeout)" ]
  identity: utente e tenant dal token validato (AI.Framework.Mcp.OnPrem); nessun parametro di identità
  pii: nessuno (il numero di un documento è un identificativo, non un dato personale); il corpo non porta dati del cliente e l'URL è fisso
  evidence: "ADR 0009 e 0014 di CreditAgentRefactor; OnPremReconciliationService; specifica SPEC-credit-riscontri-documento (Task 74317, 74318)"
  used_by: [ { capability: "CreditRiscontriAgent", tool: reconciliation_source.find } ]

- id: credito.reminded-subjects.search
  title: Soggetti con almeno un sollecito eseguito, storico compreso (fino a 10 codici in una chiamata)
  kind: read
  status: available
  verified: false
  endpoint: "POST Credit/FindRemindedSubjects/Search"
  system: credito on-premises tramite APIM (WebApi.NETAAssistant)
  # Firma di dominio (dopo l'adattatore): l'API vera riceve i codici distinti nel corpo e risponde con la busta {Message, Data:{item[]}}, un elemento per codice e nello stesso ordine
  # ({Subject: "codice" oppure "codice - nominativo", IsReminded, Note}). L'adattatore associa gli elementi ai codici per posizione e controlla che ognuno cominci con il suo codice;
  # IsReminded falso con una nota = codice che la fonte non conosce (exists falso); nominativo assente = descrizione uguale al codice; 404 («Nessun dato trovato», CRD_0054) = NothingFound,
  # non un errore; ogni altro errore, risposta senza elenco, con un numero di elementi diverso dai codici o con un flag mancante = Unavailable.
  in: { subjectCodes: "[string], da 1 a 10 codici distinti, nell'ordine della prima occorrenza" }
  out: { status: "Found|Unavailable|NothingFound", items: "[ { subjectCode: string, exists: boolean, reminded: boolean, description: string|null, note: string|null } ] | null" }
  errors: [ "token, rete, 400, 401, 403, 409, 5xx, risposta vuota o senza lista: Unavailable", "più di 10 codici distinti: la fonte rifiuta e non dà risultati parziali (il limite della capability è 10)", "409 e 5xx che durano: il framework ripete la chiamata per 20-40 s, il tempo della capability scade prima (workflow-timeout)" ]
  identity: utente e tenant dal token validato (AI.Framework.Mcp.OnPrem); nessun parametro di identità
  pii: i codici dei soggetti viaggiano solo nel corpo e non finiscono nei log; il nominativo e la nota tornano all'operatore, mai al modello
  evidence: "ADR 0015 di CreditAgentRefactor; OnPremSubjectReminderService; specifica OP0010 (Task 76828)"
  used_by: [ { capability: "CreditSoggettiAgent", tool: subject_reminders.find } ]

- id: credito.promises-plans.search-promises
  title: Presenza di promesse di pagamento per un elenco di soggetti (fino a 10 codici, un solo flag per chiamata)
  kind: read
  status: available
  verified: false
  endpoint: "POST Credit/FindPromisesInstallmentsplans/Search"
  system: credito on-premises tramite APIM (WebApi.NETAAssistant)
  # Firma di dominio (dopo l'adattatore): il corpo porta i codici distinti e SearchPromises vero (SearchInstallmentPlans falso); la risposta ha un elemento per codice e nello stesso ordine
  # ({Subject, HasPromise, Note}). HasPromise null = soggetto che la fonte non conosce (exists falso, con la nota della fonte). Una promessa scaduta conta comunque (includesExpired vero):
  # per un soggetto che esiste la nota può dirlo. 404 = nessun soggetto conosciuto: NothingFound. L'adattatore controlla posizione e prefisso del codice come per i solleciti.
  in: { subjectCodes: "[string], da 1 a 10 codici distinti, nell'ordine della prima occorrenza" }
  out: { status: "Found|Unavailable|NothingFound", includesExpired: boolean, items: "[ { subjectCode: string, exists: boolean, hasRecord: boolean, note: string|null } ] | null" }
  errors: [ "token, rete, 400, 401, 403, 409, 5xx, risposta vuota o senza lista, numero di elementi diverso dai codici: Unavailable", "409 e 5xx che durano: il framework ripete la chiamata, il tempo della capability scade prima (workflow-timeout)" ]
  identity: utente e tenant dal token validato (AI.Framework.Mcp.OnPrem); nessun parametro di identità
  pii: i codici dei soggetti viaggiano solo nel corpo e non finiscono nei log; le note tornano all'operatore, mai al modello
  evidence: "ADR 0015 di CreditAgentRefactor; OnPremSubjectPaymentPromiseService, OnPremSubjectPlanSearch; specifica OP0014 (Task 76828)"
  used_by: [ { capability: "CreditSoggettiAgent", tool: subject_payment_promises.find } ]

- id: credito.promises-plans.search-plans
  title: Presenza di piani di rientro attivi (stato DEF) per un elenco di soggetti (fino a 10 codici, un solo flag per chiamata)
  kind: read
  status: available
  verified: false
  endpoint: "POST Credit/FindPromisesInstallmentsplans/Search"
  system: credito on-premises tramite APIM (WebApi.NETAAssistant)
  # Stessa API delle promesse con SearchInstallmentPlans vero (SearchPromises falso): HasActiveInstallmentPlan null = soggetto sconosciuto. Un piano è attivo se ha stato DEF.
  # Per un soggetto che esiste la nota non si legge. Il flag includesExpired non si applica ai piani (falso).
  in: { subjectCodes: "[string], da 1 a 10 codici distinti, nell'ordine della prima occorrenza" }
  out: { status: "Found|Unavailable|NothingFound", items: "[ { subjectCode: string, exists: boolean, hasRecord: boolean, note: string|null } ] | null" }
  errors: [ "come credito.promises-plans.search-promises" ]
  identity: utente e tenant dal token validato (AI.Framework.Mcp.OnPrem); nessun parametro di identità
  pii: come credito.promises-plans.search-promises
  evidence: "ADR 0015 di CreditAgentRefactor; OnPremSubjectRepaymentPlanService, OnPremSubjectPlanSearch; specifica OP0015 (Task 76828)"
  used_by: [ { capability: "CreditSoggettiAgent", tool: subject_repayment_plans.find } ]
```
