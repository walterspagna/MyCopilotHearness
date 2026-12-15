---
name: my-nai-sviluppo
description: Procedura dell'agente di sviluppo NAI (bozza v0) - genera il codice di una capability di un agente verticale NetaAssistant a partire SOLO dalla sua scheda di capability firmata (formalismo Processi/Scheda-Capability.md), dentro un server che ha già la piattaforma (aggancio Capabilities/CapabilityContracts.cs). Scrive la cartella Capabilities/<Nome>/, i test unitari con copertura, esegue l'oracolo dei test di accettazione e scrive un rapporto. Da usare con l'agente my-nai-development.
user-invocable: false
---
# my-nai-sviluppo — dalla scheda al codice della capability

Tutto ciò che la capability deve fare è nella **scheda**: grafo, contratti, strumenti, fascicolo, testi, regole, istruzioni, scenari. Il codice lo scrivi tu; il comportamento lo decide la scheda. Se la scheda non basta per decidere, **non inventare**: scegli l'interpretazione più prudente, scrivila nel rapporto come «buco della scheda» e vai avanti.

## Parametri (dati da chi ti invoca)

| Nome | Esempio |
|---|---|
| `SCHEDA` | `C:\Lavoro\MyCopilotHearness\Processi\Schede\GestioneSolleciti` (cartella: `*.scheda.md` + `instructions/`) |
| `SERVER` | `C:\Lavoro\Workspace\NETAOS-NETAASSISTANT-BACKEND\Agents\NetaCreditAgent.Gen` (piattaforma senza capability) |
| `TEST` | `C:\Lavoro\Workspace\NETAOS-NETAASSISTANT-BACKEND\API.TEST\NetaCreditAgent.Gen.TEST` (da creare) |
| `ORACOLO` | `C:\Lavoro\Workspace\NETAOS-NETAASSISTANT-BACKEND\API.TEST\NetaCreditAgent.ACCEPTANCE` (con `-p:OracleTarget=Gen`) |
| `RAPPORTO` | `C:\Lavoro\MyCopilotHearness\Processi\Generazioni\<aaaa-mm-gg>-<Nome>\Rapporto.md` |

## Regole

1. **Generazione alla cieca.** Puoi leggere solo:
   - la cartella `SCHEDA`, il formalismo `Processi/Scheda-Capability.md` e lo strumento `Processi/Strumenti/` (lint);
   - la piattaforma in `SERVER` (tutto tranne quello che scrivi tu);
   - `AI.Framework/**` e i documenti `Docs/Projects/AI-Framework-*.md`, `Docs/MCP-Linee-Guida.md`, `Docs/Framework-Standard.md`;
   - come esempio d'uso del motore dei workflow con attese dell'operatore, `Agents/CreditAgentRefactor/**` (un'altra capability, un altro processo);
   - il file degli scenari esportati e l'output dell'oracolo (sono l'analisi, non il codice).

   **Non leggere mai**: `Agents/NetaCreditAgent/**` (la versione scritta a mano), `API.TEST/NetaCreditAgent.TEST/**`, `API/NetaCreditAgent/**`, `API/Services/PartialChatService.*NetaCredit*`, `API.TEST/NETAASSISTANT.API.TEST/NetaCreditAgent/**`, `Docs/Projects/NetaCreditAgent.md`, `Processi/Conversazioni/**`, `Processi/Generazioni/**` di altre generazioni, nessuna cartella `bin`/`obj` fuori da quelle che crei. **Nessun comando `git`** (né `status`, né `log`, `show`, `diff`): anche i nomi dei file mostrati sono informazione sulla versione a mano. Le ricerche (`grep`, `glob`) sempre limitate a percorsi ammessi, mai sull'intero repository. Il nome di un tipo che non sta nella scheda e coincide con quello della versione a mano è il segno di una copia: la prova non vale.
2. **Dove scrivi.** Solo in `SERVER/Capabilities/<Nome>/` (con `<Nome>` dalla scheda, es. `GestioneSolleciti`), in `TEST/` e in `RAPPORTO`. Non toccare file della piattaforma: se pensi di doverlo fare, è un buco della piattaforma da scrivere nel rapporto. Unica eccezione: nessuna. Mai commit, push, migration, `database update`, pacchetti nuovi.
3. **Build e test fuori da `bin`.** Compila sempre con `-p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_<cosa>\` e cancella le cartelle alla fine.
4. **Standard.** Codice e commenti in inglese; testi per l'operatore come scritti nella scheda (italiano). Regole del repository (`.github/copilot-instructions.md`), linee guida MCP: identità solo da `ICallerContext`, nessun segreto, log strutturati senza testo dell'operatore o dati del cliente, nessun nuovo stato in memoria.
5. **Tentativi.** Al massimo **3 giri** di correzione guidati dall'oracolo (passo S8). Non scrivere codice che riconosce uno scenario (un `if` sul testo di un messaggio di prova, un caso speciale per un codice cliente): segui la scheda.

## Passi

**S0 – Controllo della scheda.** `python C:\Lavoro\MyCopilotHearness\Processi\Strumenti\scheda_lint.py <scheda.md>`: deve dire «livello raggiunto: L5». Altrimenti fermati e riportalo.

**S1 – Lettura.** Leggi per intero il formalismo e la scheda (tutti i blocchi `yaml scheda:*` e il testo), i file di `instructions/`. Poi la piattaforma: `Capabilities/CapabilityContracts.cs` (descrittore, `INetaCreditCapability`, `INetaCreditCapabilityModule`), `Services/` (dispatcher, gestore del turno, `NetaCreditResults`), `Steps/` (consumi e resoconto dei passi), `Reasoning/` (nodo R: `ReasoningNodeSpec`, `IReasoningNodeRunner`, contratto di uscita), `Domain/` (fonte dati: strumenti di lettura, `IReminderStore` o equivalente), `Contracts/` (`NetaCreditToolResult`), `Conversations/`, `Mcp/`, `Configuration/`, `appsettings.json` e `Configuration/agents.json` (le sezioni e le voci della capability ci sono già: usale, non aggiungerne), `Program.cs`, `DependencyInjection.cs`. Il motore: `AI.Framework/Agents/AI.Framework.Agents.Workflows` e `Docs/Projects/AI-Framework-Agents-Workflows.md`.

**S2 – Piano.** Scrivi nel rapporto la tabella *nodo della scheda → file e tipo C#* e *blocco della scheda → dove finisce* (schemi → record, testi → classe dei testi, regole `constraint` → controllo nel nodo D indicato, strumenti → tool MCP o fonte esistente, strumenti di dominio (`status`, file `mock/`) → lo strumento finto della piattaforma dietro l'interfaccia dello strumento: la capability non scrive dati finti né punti di controllo per i test, fascicolo → stato del run, `test-hooks` → cosa c'è già nella piattaforma). Indica come ogni esito di ogni nodo diventa un arco del workflow.

**S3 – Contratti.** Record dei messaggi tra i nodi, enum degli esiti, stato del run (fascicolo), contratto dell'uscita del nodo R e del suo parser, contratti delle uscite dei nodi I con il loro verificatore del codice, testi. Build.

**S4 – Nodi.** Un executor per nodo, con il tipo della scheda (D, I, R, H, E). Per I e R copia i file di `instructions/` **così come sono** in `Capabilities/<Nome>/Instructions/` (il progetto li incorpora già con il glob `Capabilities\*\Instructions\*.instructions.md`; il nome del file è l'id che carichi con `IInstructionStore`). Per ogni regola `constraint` realizza il controllo nel nodo indicato da `where.constraint`. Il nodo E scrive solo con chiave di idempotenza e rivalidazione, come dice `node-details`. Build.

**S5 – Grafo.** Workflow con id e versione della scheda (`meta`), porte H con id fissi, archi con le condizioni degli esiti, limiti e giri massimi, ripiego. Una porta e un executor non possono avere lo stesso id (il motore rifiuta il grafo): dai al lettore della risposta di un H un id suo. Build.

**S6 – Aggancio e superficie MCP.** Il modulo (`INetaCreditCapabilityModule`, costruttore senza parametri) con il descrittore preso **dal blocco `descriptor`** della scheda, i servizi (anche il motore dei run con i limiti di `platform_defaults`, come dice il §2 della scheda) e i tool MCP della capability (il tool di conferma di ogni H `approval`, con annotazione distruttiva e descrizione nello stile delle linee guida); la capability (`INetaCreditCapability`: avvio e risposta al run in attesa, risultato del tool con il resoconto dei passi come allegato del tipo `StepsReport.AttachmentType`, come chiede `test-hooks.portal_contract`). Stato del run e codice d'errore di ogni stato finale vengono da `finals` (`state`, `error_code`, `outcome`), quelli degli esiti del motore da `texts.engine`. Build.

**S7 – Test unitari.** Crea `TEST` (net10.0, xUnit 2.9.3, FluentAssertions 7.2.0, Moq 4.20.72, coverlet.collector 6.0.4, Microsoft.AspNetCore.Mvc.Testing 10.0.13, Microsoft.EntityFrameworkCore.Sqlite 10.0.13; `ProjectReference` a `SERVER/NetaCreditAgent.csproj`, ad `AI.Framework/Mcp/AI.Framework.Mcp.Contracts`, `AI.Framework/Mcp/AI.Framework.Mcp.Hosting` e `API.TEST/AI.Framework.Conversations.TestSupport`; il server dà già `InternalsVisibleTo` a `NetaCreditAgent.Gen.TEST`). Test di ogni esito di ogni nodo, dei verificatori, dei testi, del parser della proposta, del grafo con modelli finti e del tool di conferma. Copertura:
```powershell
dotnet test <TEST>\NetaCreditAgent.Gen.TEST.csproj -p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_test\ --collect:"XPlat Code Coverage" --results-directory C:\Temp\nai_gen_cov
python C:\Lavoro\MyCopilotHearness\.github\skills\my-nai-sviluppo\coverage_by_folder.py C:\Temp\nai_gen_cov Capabilities/<Nome> 80
```

**S8 – Oracolo.** Riesporta gli scenari solo se il file manca (non modificarlo mai a mano). Poi:
```powershell
dotnet build <ORACOLO>\NetaCreditAgent.ACCEPTANCE.csproj -p:OracleTarget=Gen -p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_oracle\
dotnet test C:\Temp\nai_gen_oracle\NetaCreditAgent.ACCEPTANCE.dll
```
Per ogni scenario che fallisce, leggi l'attesa nella scheda e correggi il codice (fino a 3 giri). Classifica ogni fallimento rimasto: **errore di generazione** (la scheda lo diceva) o **buco della scheda** (informazione mancante o ambigua: cita la voce della scheda).

**S9 – Rapporto** (`RAPPORTO`, in italiano):
1. esito: build (errori e avvisi), test unitari (quanti, verdi), copertura della cartella, oracolo (verdi su totale), giri usati;
2. il piano di S2 e i file scritti, con le righe;
3. i buchi della scheda e della piattaforma, ognuno con la voce della scheda e la scelta prudente fatta;
4. i file letti, per percorso (prova della generazione alla cieca);
5. cosa servirebbe per arrivare al verde, se non ci sei arrivato.
