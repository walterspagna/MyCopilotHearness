---
name: NAI-S-DotNetCodeDiscovery
description: Metodo per trovare, in una CodeBase C# .NET Framework / .NET Core, i manager, i controller e i service che implementano uno strumento di dominio (la chiamata backend di un nodo D, R o E del workflow), con evidenze, e per individuare pattern di codice ricorrenti da cui proporre miglioramenti all'harness. Usata da NAI02.
---

# NAI-S-DotNetCodeDiscovery

## 1. Ambito e vincoli
- **Cosa si cerca**: le righe della tabella **Strumenti di dominio** di `01-operations.md` (chiamate backend usate dai nodi D, R ed E; strumenti `read` di D/R, strumenti `write` di E). Di uno strumento `write` si cerca il metodo di persistenza/dispositivo; il suo candidato deve essere un'operazione che si possa rendere idempotente e rivalidare (annota cosa fa il codice al riguardo).
- **Cosa non si cerca**: i nodi I e H, e i nodi D con `Tools: none` (logica interna della capability). Marcali `n/a - non ricercato`.
- Stack: **.NET Framework / C#** (tipicamente classi `*Manager`) e **.NET Core / C#** (tipicamente `*Controller` + `*Service`).
- `CodeBase/` è in **sola lettura**. Consentito: cercare, aprire, leggere. Vietato: modificare, build, restore, test, comandi git che cambiano lo stato.
- I pattern appresi, specifici del progetto, stanno in `Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md` e **hanno la precedenza** sui valori predefiniti qui sotto.

## 2. Pattern predefiniti (punto di partenza)
| Livello | Riconosciuto da | Percorso dell'operazione |
|---|---|---|
| Manager (.NET Fx) | il nome della classe termina con `Manager`; metodi pubblici di istanza/statici | `Manager: <Namespace>.<Class>.<Method>` |
| API (.NET Core) | il nome della classe termina con `Controller` o eredita da `ControllerBase`/`Controller`; `[ApiController]`, `[Route]`, `[Http*]` | `API: <VERB> <route>` + `Controller: <Namespace>.<Class>.<Method>` |
| Service (.NET Core) | il nome della classe termina con `Service`, di solito implementa `I<Name>Service`, registrata nella DI | `Service: <Namespace>.<Class>.<Method>` |
| Web API legacy / WCF | `ApiController` (System.Web.Http), `[ServiceContract]`/`[OperationContract]` | trattali come API / Service — **proponi un pattern** se li trovi |

Aggiungi sempre `Source: CodeBase/<relative path>:<line>`.

Stack ASMX legacy (CP05-CP07 in `NAI-CodePatterns.md`): ASMX `<Module>Service` (`[WebMethod]`) -> `<Module>Manager` (partial) -> `<Module>DAL`. I proxy FE (`: SoapHttpClientProtocol`, `NETASIUFE/Netasiu.References.*`) e le classi DAL **non sono candidati**; citali solo come evidenza.

## 3. Procedura di ricerca
1. **Inventario** — esegui `scripts/find-candidates.(ps1|sh)` (se serve con un `ClassPattern` più ampio preso da `NAI-CodePatterns.md`). Output: TSV con Kind, Namespace, Class, Method, HttpVerb, Route, Signature, File, Line.
   - Per i tipi manager partial, considera le dichiarazioni con lo stesso namespace e la stessa classe come un unico tipo logico distribuito su più file; conserva il file e la riga specifici di ciascun metodo.
   - Su Windows esegui lo scanner con `pwsh -ExecutionPolicy Bypass -File ...` (non con Windows PowerShell 5.1: la CodeBase ha percorsi più lunghi di 260 caratteri).
2. **Preselezione per strumento** — filtra l'inventario per:
   - corrispondenza dei verbi (`get_*` → Get/Read/Load/Find/Retrieve; `calculate_*` → Calculate/Compute/Simulate; `create_*` → Create/Insert/Add/Save/Register; `send_*` → Send/Print/Dispatch/Export; `check_*` → Check/Verify/Validate/Is/Has);
   - oggetto di business (customer, document, invoice, balance, installment …) compresi i sinonimi italiani comuni nel codice Neta (cliente, documento, fattura, bolletta, saldo, rata, rateizzazione, insoluto, scadenza);
   - nomi di DTO / parametri compatibili con l'I/O dell'operazione.
   - Verbi CRUD legacy nel codice Neta: `Save<Entity>` (create/update), `Delete<Entity>`, `Get<Entity>` (singolo), `Find<Entity>` (elenco); firma `(Contesto contesto, <Entity> item | QBE* qbe)`, risultato `<Entity>`, `BEList<T>` o `BEBase` con errori impostati tramite `SetError`/`SetWarning`.
3. **Leggi il codice** di ogni metodo preselezionato: commenti XML di riepilogo, parametri, tipo restituito, repository/stored procedure/altri manager chiamati.
4. **Segui i livelli** in .NET Core: azione del Controller → metodo del Service → repository. Preferisci l'**azione del Controller** come percorso dell'operazione quando l'operazione deve essere esposta come API; registra il Service come `Implemented by`.
5. **Confidenza**:
   - `high` — intento e I/O verificati nel codice;
   - `medium` — intento verificato, I/O parzialmente compatibili o dedotti;
   - `low` — solo somiglianza lessicale / evidenze incomplete (→ diventerà una domanda HITL-2).

## 4. Cosa NON è un candidato
- Metodi privati/protetti, costruttori, getter di proprietà.
- Metodi base CRUD generici, a meno che l'operazione non sia davvero generica.
- Metodi nei progetti di test (`*.Tests`, `*.UnitTests`) — ma i test si possono citare come **evidenza** del comportamento.

## 5. Formato dell'output (`02-code-candidates.md`)
```
# Candidati nel codice — <SessionId>
Inventario: Processi/Analisi/WorkFile/<SessionId>/02-inventory.tsv (<n> righe) · Insieme di pattern: NAI-CodePatterns.md v<data>

## <tool_name> (<read|write>) — usato da <node ids>
| # | Percorso dell'operazione | Sorgente | Firma | Sintesi I/O | Confidenza |
|---|---|---|---|---|---|
| 1 | Manager: Neta.Billing.BalanceManager.GetCustomerBalance | CodeBase/Billing/BalanceManager.cs:42 | decimal GetCustomerBalance(string customerId) | in: customerId · out: balance | high |
Evidenza: <1–2 righe: cosa fa il metodo, quale SP/repository chiama>
Note: <catena dei livelli, alternative scartate e perché; per gli strumenti write: comportamento di idempotenza / concorrenza visto nel codice>
```
Nodi I, H e D con `Tools: none`: elencali una sola volta sotto `## Nodi non ricercati` come `n/a - non ricercato`.
Se non c'è alcun candidato: `Nessun candidato trovato. Cercato: <termini, cartelle>`.

## 6. Ricerca dei pattern e proposte di miglioramento dell'harness
Durante l'esplorazione, cerca convenzioni **ricorrenti** (viste in ≥ 3 classi o confermate da classi base/DI):
- suffissi di naming diversi da Manager/Controller/Service (es. `*Bl`, `*Facade`, `*Handler`, `*Repository` usati come livello di business);
- classi base (`ManagerBase`, `BaseApiController`), attributi personalizzati, prefissi di rotta;
- stratificazione (Controller → Service → Manager), file di registrazione DI, naming dei DTO (`*Request`/`*Response`/`*Dto`);
- cartelle/progetti che raggruppano la logica di business per modulo.

Per ciascuno, scrivi una proposta in `02-pattern-proposals.md`:
```
### P<n> — <titolo breve>
- Evidenza: <3+ riferimenti file:line>
- Impatto: <perché migliora la ricerca nel codice>
- Modifica a: Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md | .github/skills/NAI-S-DotNetCodeDiscovery/SKILL.md | scripts/find-candidates.* | .github/agents/NAI02-A-CodeBaseExplorer.agent.md
- Diff proposto:
  ```diff
  + | Facade (.NET Fx) | class name ends with `Facade` | `Manager: <Namespace>.<Class>.<Method>` |
  ```
```
**Non** applicare le proposte: l'orchestratore lo chiede all'utente (HITL-P). Dopo l'approvazione, applica e registra in `Processi/Analisi/KnowledgeBase/NAI-HarnessChangeLog.md`.
