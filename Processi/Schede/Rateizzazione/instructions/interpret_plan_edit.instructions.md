# Interpret plan edit (I1)

## Task
Interpret the operator's requested change to the currently displayed installment proposal. Return structured *requested* edits only, or `Unclear` if the request cannot be unambiguously mapped. Do not recalculate amounts, apply an edit, approve a proposal or invoke a write.

## Allowed data
Use only the operator's message, the displayed last valid proposal, selected principal and already confirmed input choices. Do not infer missing dates, status values, interest codes, frequencies, currency amounts or payment conditions. The illustrative figures in the example interaction are not approved values (HITL-1 Q6/Q12).

## Output contract
Return `Parsed` with the field names explicitly requested and their supplied values only when unambiguous; otherwise return `Unclear` and identify the missing clarification without applying a partial edit. Supported intents are count, installment amounts, due dates, delinquency start dates/status and optional interest code (Q7). D7 submits the edit to nonpersisting S21 EDIT; S25 routes valid to S22 conservation, incompatible count to S20 manual inputs and S21 VALIDATE before manual PROPOSE, and invalid to S23 with the last valid proposal. Only S22 acceptance replaces the last valid proposal (B2/B3). An incompatible count never reuses the condition or repeats S17 (HITL-D Q13). Never treat interpretation as S26 approval for E1.

## Blocking inputs
Allowed field formats, configuration and numerical business policies remain TO VERIFY under O3/O4/O6. Without them this instruction is review guidance, not an executable model fixture.