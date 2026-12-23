# Capability sheet — Rateizzazione

> Analysis-only draft. Not a signed, lint-verified deployment artifact.

```yaml scheda:meta
capability: Rateizzazione
agent: Rateizzazione
workflow_id: rateizzazione-assistita
workflow_version: 1
version: "0.1"
date: "2026-12-18"
status: bozza
level: L0
source: WorkFile/RateizzazioneAssistita_202612181609024474306/00-requirement.md
```

## 1. Goal and operator process
The back-office operator identifies a subject, selects unpaid installments, reviews any reduced selection, chooses terms, reviews or edits a non-persisted proposal, explicitly confirms the current valid proposal, and sees the actual saved result. Current screen: payment installments, filtered by subject and document keys; proposal and save are separate actions (HITL-1 Q2-Q9). The example in the requirement contains inconsistent principal figures; they are not fixtures (Q6/Q12).

## 2. Platform / capability boundary
Subject lookup OP0001 is verified as a Manager operation, not as a platform API. Selection lookup OP0021, configuration OP0022 and condition lookup OP0023 are doubtful. Complete proposal OP0019 and complete save OP0020 are not implemented; neither is an exposed verified API. Platform runtime, authentication, deployment identity and API catalog are TO VERIFY (O1/O2/O3). No domain_catalog is asserted.

```yaml scheda:descriptor
route: Rateizzazione
label: Rateizzazione
alias: Rateizzazione
scope_destination: rateizzazione
workflow_id: rateizzazione-assistita
offer: Assisted installment plan
purpose: Review and confirm an installment proposal before saving it
example_request: Ciao, devo rateizzare le fatture scadute di Rossi Costruzioni.
instruction_ids: [interpret_plan_edit]
```

## 3. Workflow graph
```mermaid
flowchart TD
 D1["Subject lookup S1-S2"] -->|"one"| D2["List installments S4"] --> H2["Select S5"] --> D3["S6 then S21 SCREEN then S11"] --> H3["Review selection S12"] -->|"accept nonempty"| H4["Initial inputs S14"] --> D4["S15 then S21 VALIDATE then S16"] -->|"valid initial"| D5["Conditions S17-S18"]
 D1 -->|"none or many"| H1["Choose subject S3"] -->|"chosen"| D2
 H1 -->|"correct query"| D1
 H3 -->|"correct or empty"| H2
 D4 -->|"invalid initial"| H4
 D5 -->|"one"| D6["S21 PROPOSE then S22"]
 D5 -->|"many"| H5["Choose condition S19"] --> D6
 D5 -->|"zero"| H6["Manual inputs S20"] --> D4
 D4 -->|"valid manual; no condition"| D6
 D4 -->|"invalid manual initial"| H6
 D4 -->|"invalid manual edit; restore"| H7["Review S23"]
 D6 -->|"invalid condition initial; new attempt"| H4
 D6 -->|"invalid manual initial"| H6
 D6 -->|"valid or restored last valid"| H7
 H7 -->|"edit"| I1["Interpret edit"] --> D7["S21 EDIT then S25"] -->|"valid; S22 checks result"| D6
 D7 -->|"incompatible count; no new S17"| H6
 D7 -->|"invalid; restore"| H7
 D6 -->|"invalid edit; restore"| H7
 H7 -->|"approve"| H8["Confirm S26"] -->|"approved"| E1["Save S27"] --> D8["S28 saved-only result or error"]
 D8 -->|"confirmed error and operator retry"| D2
 D8 -->|"saved"| SAVED["Saved recap"]
 D8 -->|"unknown; no new write"| PENDING["Await integration resolution"]
 D8 -->|"confirmed error; no retry"| FAILED["End"]
 H8 -->|"rejected"| CANCELLED["No write"]
 H7 -->|"cancel"| CANCELLED
```

```yaml scheda:nodes
- {id: D1, type: D, title: Find subject, purpose: Search and distinguish zero one or many subjects S1-S2, tool: search_customer, outcomes: [One, None, Many, Error]}
- {id: H1, type: H, kind: choice, title: Identify subject, purpose: Correct search or choose a unique code S3, outcomes: [Chosen, Retry, Cancel]}
- {id: D2, type: D, title: List installments, purpose: Find subject installments with optional document filters S4, tool: search_subject_installments, outcomes: [Listed, Error]}
- {id: H2, type: H, kind: data, title: Select installments, purpose: Select document or installment keys and requested count S5, outcomes: [Selected, Cancel]}
- {id: D3, type: D, title: Screen selection, purpose: Expand each selection S6 then use S21 screen for ownership unpaid residual reconciliation excluded keys and principal before S11 routes empty mixed valid, tool: propose_installment_plan, outcomes: [Valid, Mixed, Empty, Error]}
- {id: H3, type: H, kind: choice, title: Review installments, purpose: Accept retained and excluded items or correct selection S12, outcomes: [Accept, Correct, Cancel]}
- {id: H4, type: H, kind: data, title: Initial inputs, purpose: Supply or correct count first date optional status and interest code S14, outcomes: [Provided, Cancel]}
- {id: D4, type: D, title: Validate inputs, purpose: Read subject configuration S15 on initial path then reuse it for S21 initial or manual validation and S16 routing before any lookup or proposal, outcomes: [InitialValid, ManualValid, InitialInvalid, ManualInvalid, EditManualInvalid, Error]}
- {id: D5, type: D, title: Find conditions, purpose: Lookup compatible conditions once per attempt S17 then route zero one many S18, tool: search_payment_conditions, outcomes: [Zero, One, Many, Error]}
- {id: H5, type: H, kind: choice, title: Choose condition, purpose: Choose among multiple compatible conditions S19, outcomes: [Selected, Cancel]}
- {id: H6, type: H, kind: data, title: Manual inputs, purpose: Obtain count frequency and first date S20 without repeating condition lookup, outcomes: [Provided, Cancel]}
- {id: D6, type: D, title: Propose and check, purpose: S21 propose for initial or manual terms or consume S21 edit result without a second call then S22 routes principal equality with interest separate, tool: propose_installment_plan, outcomes: [ValidInitial, ValidEdit, InvalidInitialCondition, InvalidInitialManual, InvalidEdit, Error]}
- {id: H7, type: H, kind: choice, title: Review proposal, purpose: Review current or last valid proposal S23, outcomes: [Approve, Edit, Cancel]}
- {id: I1, type: I, title: Interpret edit, purpose: Interpret operator requested plan changes before S21 edit without authorizing them, outcomes: [Parsed, Unclear]}
- {id: D7, type: D, title: Validate edited plan, purpose: S21 edit without persistence then S25 route valid manual or invalid retaining last valid proposal, tool: propose_installment_plan, outcomes: [Valid, Manual, Invalid, Error]}
- {id: H8, type: H, kind: approval, approval_tool: save_installment_plan, title: Approve current plan, purpose: Explicit approval bound to the displayed current proposal S26, outcomes: [Approved, Rejected]}
- {id: E1, type: E, tool: save_installment_plan, title: Save approved plan, purpose: Persist only after current approval S27, outcomes: [Saved, Conflict, Failed, Unknown]}
- {id: D8, type: D, title: Route save outcome, purpose: S28 present only authoritative saved result or block retry until unknown outcome resolved, outcomes: [Saved, End, Retry, Await]}
```

```yaml scheda:edges
- {from: D1, to: D2, outcome: One}
- {from: D1, to: H1, outcome: None}
- {from: D1, to: H1, outcome: Many}
- {from: D1, to: END, outcome: Error, final: failed}
- {from: H1, to: D2, outcome: Chosen}
- {from: H1, to: D1, outcome: Retry}
- {from: H1, to: END, outcome: Cancel, final: cancelled}
- {from: D2, to: H2, outcome: Listed}
- {from: D2, to: END, outcome: Error, final: failed}
- {from: H2, to: END, outcome: Cancel, final: cancelled}
- {from: H2, to: D3, outcome: Selected}
- {from: D3, to: H3, outcome: Valid}
- {from: D3, to: H3, outcome: Mixed}
- {from: D3, to: H3, outcome: Empty}
- {from: D3, to: END, outcome: Error, final: failed}
- {from: H3, to: H4, outcome: Accept, condition: nonempty screened selection only}
- {from: H3, to: H2, outcome: Correct}
- {from: H3, to: END, outcome: Cancel, final: cancelled}
- {from: H4, to: END, outcome: Cancel, final: cancelled}
- {from: H4, to: D4, outcome: Provided, condition: S21 validate initial after S15}
- {from: D4, to: D5, outcome: InitialValid}
- {from: D4, to: D6, outcome: ManualValid, condition: S21 propose without condition or second S17}
- {from: D4, to: H4, outcome: InitialInvalid}
- {from: D4, to: H6, outcome: ManualInvalid, condition: initial manual correction}
- {from: D4, to: H7, outcome: EditManualInvalid, condition: restore last valid proposal}
- {from: D4, to: END, outcome: Error, final: failed}
- {from: D5, to: H6, outcome: Zero}
- {from: D5, to: D6, outcome: One, condition: sole condition selected automatically}
- {from: D5, to: H5, outcome: Many}
- {from: D5, to: END, outcome: Error, final: failed}
- {from: H5, to: D6, outcome: Selected}
- {from: H5, to: END, outcome: Cancel, final: cancelled}
- {from: H6, to: D4, outcome: Provided, condition: S21 validate manual inputs before proposal}
- {from: H6, to: END, outcome: Cancel, final: cancelled}
- {from: D6, to: H7, outcome: ValidInitial}
- {from: D6, to: H7, outcome: ValidEdit, condition: replace last valid only after S22 passes}
- {from: D6, to: H4, outcome: InvalidInitialCondition, condition: new attempt with corrected inputs and one condition lookup}
- {from: D6, to: H6, outcome: InvalidInitialManual, condition: correct manual inputs without another condition lookup}
- {from: D6, to: H7, outcome: InvalidEdit, condition: restore last valid proposal}
- {from: D6, to: END, outcome: Error, final: failed}
- {from: H7, to: H8, outcome: Approve}
- {from: H7, to: I1, outcome: Edit}
- {from: H7, to: END, outcome: Cancel, final: cancelled}
- {from: I1, to: D7, outcome: Parsed}
- {from: I1, to: H7, outcome: Unclear}
- {from: D7, to: D6, outcome: Valid, condition: S22 checks edited principal before replacing last valid}
- {from: D7, to: H6, outcome: Manual, condition: incompatible count retains last valid and skips second lookup}
- {from: D7, to: H7, outcome: Invalid, condition: restore last valid proposal}
- {from: D7, to: END, outcome: Error, final: failed}
- {from: H8, to: E1, outcome: Approved}
- {from: H8, to: END, outcome: Rejected, final: cancelled}
- {from: E1, to: D8, outcome: Saved}
- {from: E1, to: D8, outcome: Conflict}
- {from: E1, to: D8, outcome: Failed}
- {from: E1, to: D8, outcome: Unknown}
- {from: D8, to: END, outcome: Saved, final: saved}
- {from: D8, to: END, outcome: End, final: failed}
- {from: D8, to: D2, outcome: Retry, condition: operator requests new proposal after confirmed error and fresh S4 read}
- {from: D8, to: END, outcome: Await, final: pending}
```

```yaml scheda:finals
- {id: saved, wrote: "yes", state: completed, text: Display actual saved batch and installments only}
- {id: cancelled, wrote: "no", state: cancelled, text: Cancelled without saving}
- {id: failed, wrote: "no", state: failed, text: Confirmed error without automatic retry}
- {id: pending, wrote: maybe, state: failed, text: Outcome unresolved; block all further writes}
```

## 4. Graph review
The 22 surviving steps are S1-S6, S11-S12, S14-S23 and S25-S28. S6 expands/iterates the selection; S21 SCREEN groups former S7-S10 and S13 before S11/S12. S21 VALIDATE feeds S16 before S17 or manual calculation; S21 EDIT absorbs former S24; S28 composes the saved-only recap without former S29 as a call. S16, S22 and S25 only route deterministic S21 responses. Empty selection cannot reach H4. D8 Await is a blocked pending state: integration must establish the outcome before resuming S28; it is not permission for another write. The graph remains non-executable because input rules, lookups, bounds and outcome resolution lack verified contracts (O2-O7).

## 5. Modeling decisions
D groups deterministic lookups, checks and decisions; I1 interprets a natural-language edit only; H nodes obtain data and explicit approval; E1 alone writes. S21 SCREEN precedes selection review, S21 VALIDATE precedes S17 or manual proposal, and S21 PROPOSE/EDIT never writes. A valid proposal cannot be inferred from I1. Selection review precedes proposal and approval is bound to the currently displayed version (Q2/Q8/D7). Search conditions at most once per attempt (Q5/Q13); cycle bounds remain unresolved (O6).

## 6. Data schemas
```yaml scheda:schemas
Subject: {subject_code: string, subject_name: string}
SelectedItem: {document_key: string, installment_key: string, residual_amount: decimal, due_date: date}
ScreenResult: {eligible_installments: array, excluded_installment_keys: array, selected_principal: decimal}
ValidationResult: {inputs_valid: boolean, validation_context: 'initial/manual_initial/manual_edit', issue: 'optional string'}
Proposal: {installments: 'array of amount/date/delinquency start/status', principal_total: decimal, interest_code: 'optional string', principal_valid: boolean, edit_route: 'optional valid/manual/invalid'}
Saved: {outcome: 'saved/conflict/failed/unknown', batch_code: string, principal_total: decimal, saved_installments: 'array of amount/date/delinquency start/status/late interest'}
```

## 7. Node contracts
```yaml scheda:node-details
D1: {input: operator subject query, output: candidate subjects or lookup error, tools: [search_customer]}
H1: {input: zero or ambiguous candidates, output: unique subject code or corrected query}
D2: {input: subject code and optional document filters, output: available installment keys and dates or lookup error, tools: [search_subject_installments]}
H2: {input: available installments, output: selected document and installment keys plus requested count}
D3: {input: subject code and expanded selected keys, output: S21 screen eligible excluded selected principal and S11 empty mixed valid route, tools: [propose_installment_plan], rules: [B1]}
H3: {input: screened retained and excluded installments, output: accepted nonempty selection or corrected keys, rules: [B1]}
H4: {input: accepted selection and optional correction issue, output: requested count first due date optional delinquency status and interest code}
D4: {input: subject scoped S15 configuration and initial or manual inputs with validation context, output: S21 inputs_valid issue and S16 initial or manual route, tools: [get_interest_code_configuration, propose_installment_plan], rules: [B3]}
D5: {input: subject code and validated initial count, output: S17 compatible conditions and S18 zero one many, tools: [search_payment_conditions]}
H5: {input: multiple compatible conditions, output: chosen condition code}
H6: {input: count first date and correction issue or incompatible edit, output: manual count frequency and first date without catalog condition, rules: [B3]}
D6: {input: reviewed eligible items selected principal validated terms and optional compatible condition or already returned S21 edited result, output: S21 principal_valid issue and S22 correction route with last valid preservation; edit uses already returned result without second call, tools: [propose_installment_plan], rules: [B2, B3]}
H7: {input: current or restored last valid proposal and separate interest, output: edit approve or cancel}
I1: {input: operator edit and last valid proposal, output: structured requested edits only, model_output: structured edit or unclear, instructions: instructions/interpret_plan_edit.instructions.md, attempts: 1, verifier: [D7 submits edits to S21 and D6 routes S22 before replacing last valid], output_contract: Never assert validity or apply a write, rules: [B3]}
D7: {input: requested edit last valid proposal and condition, output: S21 edit_route valid manual invalid with edited proposal or issue then S25 route, tools: [propose_installment_plan], rules: [B2, B3]}
H8: {input: exact displayed proposal with subject retained installments and full inputs, output: approval for this version only, rules: [B4]}
E1: {input: approved version and current selection, output: saved conflict failed or unknown, tools: [save_installment_plan], revalidate: [current approval matches displayed proposal, subject and selection current], idempotency: TO VERIFY; never automatically retry, rules: [B4, B5]}
D8: {input: S27 authoritative outcome and saved data if confirmed, output: S28 saved-only recap confirmed error or blocked pending result, rules: [B5]}
```

## 8. Domain tools and API status
No domain catalog or API card is available. `unknown` means a logical tool only, not a deployed API; see O2-O5. Supplementary OP0019/OP0020 specs are not domain api:cards. All tool mocks are blocked by missing verified source behavior (O7).
```yaml scheda:tools
tools:
- {name: search_customer, kind: read, in: {subject_query: string}, out: {subjects: array}, status: unknown, open: O2}
- {name: search_subject_installments, kind: read, in: {subject_code: string, document_keys: object}, out: {installments: array}, status: unknown, open: O3}
- {name: get_interest_code_configuration, kind: read, in: {subject_code: string}, out: {allowed: boolean, defaults: object}, status: unknown, open: O3}
- {name: search_payment_conditions, kind: read, in: {subject_code: string, count: integer}, out: {conditions: array}, status: unknown, open: O3}
- {name: propose_installment_plan, kind: read, in: {mode: 'screen/validate/propose/edit', subject_code: string, selected_keys: array, terms: object, last_valid_proposal: object}, out: {eligible: array, excluded: array, selected_principal: decimal, inputs_valid: boolean, principal_valid: boolean, edit_route: string, proposal: object}, status: unknown, open: O4}
- {name: save_installment_plan, kind: write, destructive: true, in: {subject_code: string, eligible_installments: array, approved_proposal: object, approval: object}, out: {outcome: 'saved/conflict/failed/unknown', batch_code: string, principal_total: decimal, saved_installments: array}, status: unknown, open: O5}
operations: []
```

## 9. Casefile
```yaml scheda:casefile
- {field: subject_code, type: string, written_by: H1, source: operator after D1 or unique D1 match, read_by: [D2, D3, D4, D5, E1], revalidate: true}
- {field: eligible_installments, type: array, written_by: D3, source: S21 screen after H2 selection, read_by: [H3, D4, D6, H8, E1], revalidate: true}
- {field: selected_principal, type: decimal, written_by: D3, source: S21 screened current unpaid residuals excluding interest, read_by: [D6, D7, H8, E1], revalidate: true}
- {field: last_valid_proposal, type: object, written_by: D6, source: S21 propose or edit only after S22 valid, read_by: [H7, D7, H8, E1], revalidate: true}
- {field: approved_version, type: object, written_by: H8, source: operator confirmation of displayed version, read_by: [E1], revalidate: true}
- {field: saved_result, type: object, written_by: E1, source: authoritative future save API, read_by: [D8], revalidate: false}
```

## 10. Limits
Turn, time, selection-size, retry and pending expiry limits: TO VERIFY with platform/business owner (O6). No numerical defaults are asserted.

## 11. Operator-facing texts
```yaml scheda:texts
ask_subject: Please provide or confirm the subject code.
review_selection: Review the retained installments and excluded items before continuing.
review_proposal: Review this proposal; confirm, edit or cancel.
confirm_save: Confirm saving this exact proposal with the selected installments and all inputs.
unknown_save: The save outcome is not confirmed. Another save is blocked until it is resolved.
```

## 12. Business rules
```yaml scheda:rules
- {id: B1, text: S21 screen retains only owned unpaid unreconciled installments and mixed selections require review, kind: [constraint], where: {constraint: D3}, source: HITL-1 Q2/Q4 and HITL-D D8, violated_in: [S3]}
- {id: B2, text: S21 proposal and edit installment sum equals selected principal with interest separate before S22 accepts it, kind: [constraint], where: {constraint: D6}, source: HITL-1 Q6 and HITL-D Q11, violated_in: [S5]}
- {id: B3, text: S21 validates inputs before lookup or manual calculation and invalid edits restore last valid proposal while incompatible condition switches to validated manual terms without another search, kind: [constraint], where: {constraint: D7}, source: HITL-D D3/D4/Q13, violated_in: [S6]}
- {id: B4, text: Only an explicit confirmation of the displayed current valid proposal permits one write, kind: [write], where: {write: E1}, source: HITL-1 Q8 and HITL-D D7}
- {id: B5, text: Unknown save outcomes block another write; S28 shows only authoritative S27 saved data on success, kind: [constraint], where: {constraint: D8}, source: HITL-D D5/D6, violated_in: [S8]}
```

## 13. Instruction package
`instructions/interpret_plan_edit.instructions.md` governs I1 and B2/B3; it is an interpretation contract, never a business calculator. No R node is declared.

## 14. Open questions
```yaml scheda:open
- {id: O1, status: aperta, blocks: uso-reale, question: Developer to confirm final deployed agent route data domain and platform context; Rateizzazione is analysis-only Q1.}
- {id: O2, status: aperta, blocks: generazione, question: Integration owner to provide a real domain catalog and exposed subject lookup API contract; OP0001 is only a verified Manager.}
- {id: O3, status: aperta, blocks: generazione, question: Integration owner to resolve doubtful OP0021-OP0023 lookup mappings condition compatibility and source behavior.}
- {id: O4, status: aperta, blocks: generazione, question: Business and integration owners to specify complete OP0019 eligibility allocation rounding dates interest permissions and proposal API card without invented defaults.}
- {id: O5, status: aperta, blocks: generazione, question: Integration owner to specify OP0020 saved-result API card approval binding concurrency idempotency and resolution of unknown writes.}
- {id: O6, status: aperta, blocks: generazione, question: Business and platform owners to approve numerical fixtures allowed values error wording and limits including retry budgets.}
- {id: O7, status: aperta, blocks: generazione, question: Integration and acceptance owners to provide verified tool responses keys missing behavior and approved values before declarative mocks can be authoritative.}
- {id: O8, status: aperta, blocks: generazione, question: NAI03 to reconcile historically narrower doubtful OP0019/OP0020 catalog rows with the two full S21/S27 specs and their empty Spec columns; OP0005 interest-inclusive total_cost remains distinct; grouped S7-S10/S13/S24/S29 and routing S16/S22 are not separate calls in approved revision 4.}
```

## 15. Demonstration data
`mock/OPEN-POINTS.md` names each blocked tool. No executable domain mock can be populated: no authoritative responses, source mapping, missing behavior, write idempotency or approved fixtures (O3-O7). No illustrative example amount is promoted into a fixture.

## 16. Acceptance scenarios
```yaml scheda:test-hooks
platform_doubles: {}
```

```yaml scheda:fixtures
models: {}
```

```yaml scheda:scenarios
- {id: S1, title: Valid owned selection and saved result, covers: {outcomes: [D1.One, D2.Listed, H2.Selected, D3.Valid, H3.Accept, H4.Provided, D4.InitialValid, D5.One, D6.ValidInitial, H7.Approve, H8.Approved, E1.Saved, D8.Saved], rules: [B1, B2, B4, B5]}, test: S21 screen and validate precede S17; only S27 saved batch principal and installment fields appear after confirmation at S28, executable: false, reason: Approved numerical fixtures and APIs missing O4-O7}
- {id: S2, title: Mixed selection review, covers: {outcomes: [D3.Mixed, H3.Accept], rules: [B1]}, test: S21 screen retains only eligible items and shows excluded items before terms, executable: false, reason: Authoritative eligibility source missing O4}
- {id: S3, title: No eligible items and correction, covers: {outcomes: [D3.Empty, H3.Correct], rules: [B1]}, test: Correct selection at S5 and rescreen at S21 without proceeding to S14 on empty items, executable: false, reason: Eligibility and fixture mapping missing O4/O7}
- {id: S4, title: Condition branches, covers: {outcomes: [D5.Zero, D5.One, D5.Many, H5.Selected, H6.Provided, D4.ManualValid, D6.ValidInitial]}, test: Zero collects and validates manual parameters without a second S17; one is automatic and many requires operator choice, executable: false, reason: Compatibility criteria and mocks missing O3/O7}
- {id: S5, title: Invalid initial principal counterexamples, covers: {outcomes: [D6.InvalidInitialCondition, D6.InvalidInitialManual], rules: [B2]}, test: S22 rejects unequal sum; condition correction returns S14 for a new attempt while manual correction returns S20 without repeat lookup, executable: false, reason: Approved numbers missing O6}
- {id: S6, title: Invalid edit and incompatible condition counterexamples, covers: {outcomes: [H7.Edit, I1.Parsed, I1.Unclear, D7.Valid, D7.Invalid, D7.Manual, D6.ValidEdit, D6.InvalidEdit, D4.EditManualInvalid], rules: [B2, B3]}, test: S21 edit then S25 and S22 accept only valid changes; incompatible count collects validated manual terms; invalid change restores last valid proposal, executable: false, reason: Edit policy and condition compatibility missing O3/O4}
- {id: S7, title: Cancel and reject confirmation, covers: {outcomes: [H7.Cancel, H8.Rejected], rules: [B4]}, test: Neither path calls S27, executable: false, reason: Platform approval and write doubles missing O2/O7}
- {id: S8, title: Unknown save outcome counterexample, covers: {outcomes: [E1.Unknown, D8.Await], rules: [B5]}, test: Block another write until integration establishes saved or confirmed error and then resume S28 using authoritative result, executable: false, reason: Outcome resolution and idempotency missing O5/O7}
- {id: S9, title: Confirmed conflict and operator-requested retry, covers: {outcomes: [E1.Conflict, D8.Retry], rules: [B4, B5]}, test: Fresh S4 read then new proposal and explicit S26 confirmation before any second save, executable: false, reason: Concurrency mapping missing O5}
- {id: S10, title: No subject found then corrected or disambiguated, covers: {outcomes: [D1.None, D1.Many, H1.Retry, H1.Chosen, D1.One]}, test: Ask for corrected subject query or chosen subject code then continue only with unambiguous code, executable: false, reason: Subject tool mock missing O2/O7}
- {id: S11, title: Lookup validation and proposal errors, covers: {outcomes: [D1.Error, D2.Error, D3.Error, D4.Error, D4.InitialInvalid, D4.ManualInvalid, D5.Error, D6.Error, D7.Error]}, test: Block on source errors; S21 invalid initial input returns S14 and invalid manual input returns S20 before proposal, executable: false, reason: Source errors validation policy and missing behavior missing O2-O7}
- {id: S12, title: Cancellation at every input and review gate, covers: {outcomes: [H1.Cancel, H2.Cancel, H3.Cancel, H4.Cancel, H5.Cancel, H6.Cancel, H7.Cancel]}, test: Stop without a write on operator cancellation at every gate, executable: false, reason: Platform human confirmation and expiry contract missing O1/O6}
- {id: S13, title: Confirmed failed save and no operator retry, covers: {outcomes: [E1.Failed, D8.End]}, test: Show confirmed error and end without another write, executable: false, reason: Save API error mapping and write-effect test double missing O5/O7}
```

## 17. Coverage
Logical branches including initial/manual validation, invalid edit, saved result, retry and unknown outcome are represented in S1-S13; none is executable until O2-O7 are resolved. No executable missing-information continuation can be claimed until an approved subject-lookup double and concrete follow-up input exist (common rule C1). Error and no-result branches and exact operator wording need acceptance-owner fixtures.

## 18. Traceability and validation
WorkFile/RateizzazioneAssistita_202612181609024474306/00-requirement.md; 01-operations.md revision 4 surviving S1-S6/S11-S12/S14-S23/S25-S28; 02-draft-report.md HITL-D revision 4; 03-matching.md approved six-row HITL-3. OP0001 verified Manager only; OP0021-OP0023 doubtful; OP0005 to_implement with different interest-inclusive output; OP0019 and OP0020 historically narrower doubtful catalog rows with empty Spec columns, not full S21/S27 APIs. The two supplementary specs describe only the future complete contracts and cannot be linked to those rows until NAI03 reconciles their contracts (O8).

Lint of this populated draft: declared L0, reached L1, 13 warnings (R19 S1-S13 non-executable) and 33 non-warning findings; SCHEMA 0. Non-warning findings: R13 O2-O8 (7 blocking questions); R14 H1-H8 (8 pending expiries TO VERIFY); R18 meta (1 unsigned draft); R20 B1/B2/B3/B5 (4 counterexamples not executable); R22 six tools (6 missing authoritative mocks); R23 six tools (6 unknown real API bindings); R24 O1 (1 missing deployment identity). No R11/API card claim is made: the required domain catalog/cards do not exist. A lint exit code of 0 is not an L5 readiness verdict; no signature or L5/L6 assertion.
