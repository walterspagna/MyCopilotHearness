# Domain mock blockers

No authoritative `*.mock.yaml` can be asserted for the six declared logical tools yet. A mock must specify request keys, `missing` behavior, approved responses linked to scenarios and (for save) idempotency/effects. None of those contracts is established by the current screen narrative or partial Manager candidates.

| Tool | Blocking sheet question | Needed before creating a declarative mock |
|---|---|---|
| `search_customer` | O2, O7 | Exposed API mapping, query keys, response and no-match behavior |
| `search_subject_installments` | O3, O7 | Document filters, selection keys, current residual/due-date source |
| `get_interest_code_configuration` | O3, O7 | Subject-scoped permission/defaults and missing-configuration behavior |
| `search_payment_conditions` | O3, O7 | Compatibility predicate, response and zero/one/many cases |
| `propose_installment_plan` | O4, O6, O7, O8 | Mode-specific SCREEN ownership/unpaid/reconciliation and exclusions before S12; VALIDATE initial and manual status before S16/S17 or manual calculation; PROPOSE principal-only allocation and interest separately; EDIT condition compatibility, last-valid restoration and S25 routes; approved values and errors for each mode |
| `save_installment_plan` | O5, O6, O7, O8 | S26-bound effect boundary, authoritative S27 batch/principal/saved installments and separate interest for S28, conflicts/failed/unknown resolution, no second write while unknown and idempotency mechanism |

This document is a blocker ledger, not a simulator. No illustrative source amounts or defaults are promoted to executable test responses. R22 remains unresolved for all six tools; real domain catalog and api:cards remain absent (R11 readiness blocker), and the historically narrower doubtful OP0019/OP0020 rows cannot be treated as full S21/S27 contracts. The two supplementary specs are not api:cards or mock data.