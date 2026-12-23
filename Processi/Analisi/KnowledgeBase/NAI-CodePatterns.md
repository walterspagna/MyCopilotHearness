# NAI — Pattern di codice appresi

Convenzioni specifiche del progetto individuate in `CodeBase/` e **approvate dall'utente** (HITL-P).
Hanno la precedenza sui valori predefiniti di `.github/skills/NAI-S-DotNetCodeDiscovery/SKILL.md`.

Ultimo aggiornamento: 2026-10-22 · Approvato da: utente

## 1. Pattern di classe (usati per costruire `ClassPattern` per find-candidates)
| ID | Livello | Pattern (regex sul nome della classe / regola) | Formato del percorso operativo | Esempio | Approvato |
|---|---|---|---|---|---|
| CP01 | Manager (.NET Fx) | `Manager$` | `Manager: <Ns>.<Class>.<Method>` | — | predefinito |
| CP02 | API (.NET Core) | `Controller$` | `API: <VERB> <route>` | — | predefinito |
| CP03 | Service (.NET Core) | `Service$` | `Service: <Ns>.<Class>.<Method>` | — | predefinito |
| CP04 | Manager (.NET Fx) | Le dichiarazioni partial possono suddividere un unico tipo logico su più file; raggruppare per namespace e classe | `Manager: <Ns>.<Class>.<Method>` | `SchedulatoreManager` | HITL-P 2026-10-21 |
| CP05 | Service (.NET Fx ASMX) | `*.asmx.cs`, classe `: WebService, I<Module>Service`, metodi pubblici con `[WebMethod]` | `Service: <Ns>.<Class>.<Method>` (endpoint esposto) | `SiuWebServices.CreditoService.GetFornitoriPratiche` | HITL-P 2026-10-22 |
| CP06 | Proxy client (escluso) | classe `: SoapHttpClientProtocol` sotto `NETASIUFE/Netasiu.References.*`; duplica le firme `[WebMethod]` del BE | non è un candidato; citare solo come evidenza della chiamata dal FE | `NETA.SIU.References.CreditoService` | HITL-P 2026-10-22 |
| CP07 | DAL (.NET Fx) | `*DAL`, `internal partial`, `IDisposable`, aperto con `using (new <Module>DAL(false))` | non è un candidato; citare come la persistenza chiamata dal Manager | `CreditoDAL` | HITL-P 2026-10-22 |

`ClassPattern` corrente: `(Manager|Controller|Service)$`

## 2. Convenzioni di stratificazione
ASMX `<Module>Service` (`SiuWebServices.*`) -> `<Module>Manager` (`NETA.SIU.Managers`, partial, implementa `I<Module>Service`) -> `<Module>DAL` -> DB.
Preferire il metodo del **Manager** come percorso operativo e registrare il `[WebMethod]` ASMX come `Exposed by`. In questa CodeBase non esistono controller o route ASP.NET Core.

## 3. Convenzioni di denominazione (vocabolario di business)
| Termine nel codice | Significato | Verbo/oggetto dell'operazione |
|---|---|---|
| `Save<Entity>` | crea o aggiorna un'entità (chiamata unica) | create_* / update_* |
| `Delete<Entity>` | elimina un'entità | delete_* |
| `Get<Entity>` | legge una entità con filtro `QBE*` | get_* |
| `Find<Entity>` | legge un elenco (`BEList<T>`) con filtro `QBE*` | find_* / list_* |

Convenzione di firma: `(Contesto contesto, <Entity> item \| QBE* qbe)`; risultato `<Entity>`, `BEList<Entity>` o `BEBase`; errori e avvisi sono impostati sul risultato (`SetError` / `SetWarning`), non sollevati come eccezioni.

## 4. Cartelle / progetti per modulo
| Modulo | Cartella dei Manager | Cartella ASMX | Cartella proxy FE (esclusa) |
|---|---|---|---|
| Credito | NETASIUBE/Managers.Credito | NETASIUBE/SiuWebServices.Credito | NETASIUFE/Netasiu.References.Credito |
| ContrattoFornitura | NETASIUBE/Managers.ContrattoFornitura | NETASIUBE/SiuWebServices.ContrattoFornitura | NETASIUFE/Netasiu.References.ContrattoFornitura |
| SIUBase | NETASIUBE/Managers.SIUBase | NETASIUBE/SiuWebServices.SIUBase | NETASIUFE/Netasiu.References.SIUBase |
| BillingEmissione | NETASIUBE/Managers.BillingEmissione | NETASIUBE/SiuWebServices.BillingEmissione | NETASIUFE/Netasiu.References.BillingEmissione |
| CRM | NETASIUBE/Managers.CRM | NETASIUBE/SiuWebServices.CRM | NETASIUFE/Netasiu.References.Crm |
| Metering | NETASIUBE/Managers.Metering | NETASIUBE/SiuWebServices.METERING | NETASIUFE/Netasiu.References.Metering |

## 5. Esclusioni
- `bin/`, `obj/`, `Migrations/`, `*.Designer.cs`, `*.g.cs`, progetti di test (solo come evidenza).
