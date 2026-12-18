# Catalogo delle API – dominio credito

Le API del prodotto che le capability del dominio credito possono usare come strumenti di dominio ([formalismo](../../Scheda-Capability.md) §10). Una scheda di capability cita una voce per id (`tools[].api`); una API da fare o da cambiare ha la sua scheda in [api/](api/).

`verified: true` solo dopo il confronto della firma con l'endpoint reale: fino ad allora la voce viene da una specifica, e il lint non porta a L6 una scheda che la usa (R23).

## Stato al 15/12/2026

- Le quattro API della rateizzazione hanno la firma degli endpoint reali (specifiche del 01-02/12/2026, ADR 0012 di `Agents/CreditAgentRefactor`), ma in CreditAgentRefactor sono ancora realizzate con dati dimostrativi (`InstallmentPlanDemoApi`): per questo `verified: false`.
- Le operazioni di CreditAgentRefactor su soggetti, documenti, riscontri, solleciti eseguiti, promesse e piani (OP0009–OP0017) leggono dati dimostrativi senza una firma di endpoint reale: non sono nel catalogo. Si aggiungono quando il prodotto ne dà la specifica (domanda Q4 della [scheda di Gestione solleciti](../../Schede/GestioneSolleciti/GestioneSolleciti.scheda.md)).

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
```
