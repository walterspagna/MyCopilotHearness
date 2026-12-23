---
name: NAI-S-FileFactory
description: Generazione deterministica di ID di sessione, timestamp e nomi dei file di artefatto per l'harness NAI. Da usare ogni volta che si deve creare un file di sessione, di rapporto o di specifica.
---

# NAI-S-FileFactory

Il modello **non** scrive mai a mano timestamp o ID. Questi script creano i file in modo atomico e ne restituiscono il percorso.

## 1. Regola del timestamp
- Formato: `yyyyMMddHHmmssfffffff` (ora locale, precisione di 100 ns su Windows; bash usa i nanosecondi troncati a 7 cifre).
- Collisione: se il nome di destinazione esiste, aggiungi `_01`, `_02` … `_99`. La creazione usa un'apertura esclusiva «create-new», quindi due chiamate concorrenti non possono ottenere lo stesso file.

## 2. Script
| Script | Uso | Stampa |
|---|---|---|
| `scripts/new-session.ps1` | `pwsh -File new-session.ps1 -Slug <Slug>` | `SessionId=<Slug>_<ts>` |
| `scripts/new-session.sh` | `bash new-session.sh <Slug>` | uguale |
| `scripts/new-artifact.ps1` | `-Kind Report -Slug <Slug>` · `-Kind Spec -Slug <Slug> -OpId OP0001 -Name get_customer_balance` · `-Kind Capability -Slug <Slug> -Name <CapabilityName> [-Update]` | percorso relativo del file creato (vuoto); per `Capability` il percorso della `<Name>.scheda.md` vuota in `Processi/Schede/<Name>/` (nella sua cartella vengono create anche `instructions/` e `mock/`); codice di uscita 5 e nulla viene toccato se quella cartella esiste già (`-Update` la riusa) |
| `scripts/new-artifact.sh` | `Report <Slug>` · `Spec <Slug> <OpId> <name>` · `Capability <Slug> <CapabilityName> [update]` | uguale |

Tutti gli script vanno eseguiti dalla **radice dell'harness** (la radice di `MyCopilotHearness`, dove si trovano `.github/`, `Processi/Analisi/KnowledgeBase/`, `Processi/Analisi/Output/`, `Processi/Analisi/WorkFile/`, `CodeBase/` e `Processi/`). Su Windows esegui i `.ps1` con `pwsh -ExecutionPolicy Bypass -File ...` (i file non sono firmati).

## 3. Nomi prodotti
| Artefatto | Schema | Esempio |
|---|---|---|
| Cartella di sessione | `Processi/Analisi/WorkFile/<Slug>_<ts>/` | `Processi/Analisi/WorkFile/InstallmentPlan_202610211035121234567/` |
| Rapporto | `Processi/Analisi/Output/<Slug>/NAI-Report_<Slug>_<ts>.md` | `Processi/Analisi/Output/InstallmentPlan/NAI-Report_InstallmentPlan_202610211045011234567.md` |
| Specifica | `Processi/Analisi/Output/<Slug>/NAI-Spec_<OpId>_<name>_<ts>.md` | `Processi/Analisi/Output/InstallmentPlan/NAI-Spec_OP0007_calculate_installment_plan_202610211046224567890.md` |
| Pacchetto della capability | `Processi/Schede/<Name>/<Name>.scheda.md` + `instructions/` + `mock/` (nessun timestamp: la scheda porta con sé la propria `meta.version`; git conserva la cronologia) | `Processi/Schede/InstallmentPlan/InstallmentPlan.scheda.md` |

## 4. Validazione
- `Slug`: `^[A-Za-z0-9]{1,40}$` (PascalCase consigliato).
- `OpId`: `^OP[0-9]{4}$`.
- `Name` (Spec): `^[a-z][a-z0-9_]{2,80}$`; `Name` (Capability, PascalCase, uguale a `meta.capability`): `^[A-Za-z][A-Za-z0-9]{2,60}$`.
Gli script terminano con codice ≠ 0 e un messaggio chiaro se l'input non è valido.

## 5. Stato della sessione
`new-session` copia `templates/state.template.json` in `Processi/Analisi/WorkFile/<SessionId>/state.json`, compilando `sessionId`, `slug`, `createdAt`.
Gli agenti aggiornano `state.json` con modifiche che lo mantengono JSON valido.
