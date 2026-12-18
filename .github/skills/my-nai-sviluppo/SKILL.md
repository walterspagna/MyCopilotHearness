---
name: my-nai-sviluppo
description: Procedura dell'agente di sviluppo NAI (bozza v0) - genera il codice di una capability di un agente verticale NetaAssistant a partire dalla sua scheda di capability firmata (formalismo Processi/Scheda-Capability.md), dentro un server che ha già la piattaforma (aggancio Capabilities/CapabilityContracts.cs), alla cieca oppure con la possibilità di leggere le altre capability già presenti (scelta dell'utente all'avvio). Scrive la cartella Capabilities/<Nome>/, i test unitari con copertura, esegue l'oracolo dei test di accettazione e scrive un rapporto. Da usare con l'agente my-nai-development.
user-invocable: false
---
# my-nai-sviluppo — dalla scheda al codice della capability

Tutto ciò che la capability deve fare è nella **scheda**: grafo, contratti, strumenti, fascicolo, testi, regole, istruzioni, scenari. Il codice lo scrivi tu; il comportamento lo decide la scheda. Se la scheda non basta per decidere, **non inventare in silenzio**: come procedere dipende dalla modalità (S-1) e dal tipo di buco (regola 6). In ogni caso il buco finisce nel rapporto.

## Parametri (dati da chi ti invoca)

| Nome | Esempio |
|---|---|
| `MODALITA` | `cieca` o `con-codice` (opzionale: se manca la chiedi all'utente, passo S-1) |
| `SCHEDA` | `C:\Lavoro\MyCopilotHearness\Processi\Schede\GestioneSolleciti` (cartella: `*.scheda.md` + `instructions/`) |
| `SERVER` | `C:\Lavoro\Workspace\NETAOS-NETAASSISTANT-BACKEND\Agents\NetaCreditAgent` (piattaforma con le altre capability) oppure `...\NetaCreditAgent.Gen` (piattaforma senza capability, archivio dei primi giri) |
| `TEST` | `C:\Lavoro\Workspace\NETAOS-NETAASSISTANT-BACKEND\API.TEST\NetaCreditAgent.TEST` (progetto di test del `SERVER`; se non esiste, da creare) |
| `ORACOLO` | `C:\Lavoro\Workspace\NETAOS-NETAASSISTANT-BACKEND\API.TEST\NetaCreditAgent.ACCEPTANCE` (con `-p:OracleTarget=Hand` per `NetaCreditAgent`, `Gen` per `NetaCreditAgent.Gen`) |
| `VIETATI` | (opzionale) percorsi che esistono già in un altro progetto e che non devi leggere in nessuna modalità: per una capability già realizzata in `Agents/CreditAgentRefactor` (es. Riscontri) i file di quella capability, elencati da chi ti invoca |
| `RAPPORTO` | `C:\Lavoro\MyCopilotHearness\Processi\Generazioni\<aaaa-mm-gg>-<Nome>\Rapporto.md` |
| `GUIDA` | (solo `con-codice`, capability nuova) `C:\Lavoro\Workspace\NETAOS-NETAASSISTANT-BACKEND\Docs\NetaCreditAgent-ProvaManuale\<Nome>.md`: guida alla prova manuale, generata dalla scheda (passo S8b) |

## Regole

1. **Cosa puoi leggere.** Dipende dalla modalità. In **entrambe** puoi leggere:
   - la cartella `SCHEDA`, il formalismo `Processi/Scheda-Capability.md` e lo strumento `Processi/Strumenti/` (lint);
   - la piattaforma in `SERVER` (tutto tranne quello che scrivi tu);
   - `AI.Framework/**` e i documenti `Docs/Projects/AI-Framework-*.md`, `Docs/MCP-Linee-Guida.md`, `Docs/Framework-Standard.md`;
   - come esempio d'uso del motore dei workflow con attese dell'operatore, `Agents/CreditAgentRefactor/**` (un'altra capability, un altro processo);
   - il file degli scenari esportati e l'output dell'oracolo (sono l'analisi, non il codice).

   Quando `VIETATI` è valorizzato, `Agents/CreditAgentRefactor/**` si può leggere **tranne** quei percorsi (e i loro test, documenti, ADR e istruzioni): sono la versione a mano della capability che generi. Se non sei sicuro che un file ne faccia parte, non leggerlo. Se `SERVER` contiene già una cartella `Capabilities/<Nome>` della capability che stai generando, è la versione da rigenerare: non leggerla in nessuna modalità.

   **Modalità `cieca`** (misura quanto la scheda basta da sola). **Non leggere mai**: `Agents/NetaCreditAgent/**` (la versione scritta a mano), `API.TEST/NetaCreditAgent.TEST/**`, `API/NetaCreditAgent/**`, `API/Services/PartialChatService.*NetaCredit*`, `API.TEST/NETAASSISTANT.API.TEST/NetaCreditAgent/**`, `Docs/Projects/NetaCreditAgent.md`, `Processi/Conversazioni/**`, `Processi/Generazioni/**` di altre generazioni, nessuna cartella `bin`/`obj` fuori da quelle che crei; se `SERVER` contiene altre capability, nemmeno le loro cartelle `Capabilities/*` né i loro test. **Nessun comando `git`** (né `status`, né `log`, `show`, `diff`): anche i nomi dei file mostrati sono informazione sulla versione a mano. Le ricerche (`grep`, `glob`) sempre limitate a percorsi ammessi, mai sull'intero repository. Il nome di un tipo che non sta nella scheda e coincide con quello della versione a mano è il segno di una copia: la prova non vale.

   **Modalità `con-codice`** (uso normale: aggiungere una capability a quelle esistenti). In più puoi leggere le **altre capability** di `SERVER` (`Capabilities/*` tranne la tua), i loro test in `TEST`, `Docs/Projects/NetaCreditAgent.md` e i file di aggancio della piattaforma. Valgono comunque i `VIETATI`, il divieto di leggere la capability che stai rigenerando e il divieto di `bin`/`obj` non tuoi. Puoi usare `git status` e `git diff` **solo in lettura** per elencare, nel rapporto, i file della piattaforma toccati; mai `log`/`show` per vedere versioni a mano di ciò che generi.
2. **Dove scrivi.** Solo in `SERVER/Capabilities/<Nome>/` (con `<Nome>` dalla scheda, es. `GestioneSolleciti`), in `TEST/` (per una capability nuova, in `TEST/Capabilities/<Nome>/`; il `.csproj` solo se serve) e in `RAPPORTO`; in `con-codice` anche nel file `GUIDA`, scritto **solo** dallo strumento del passo S8b (mai a mano). Non toccare altri file della piattaforma: se pensi di doverlo fare, è un buco della piattaforma da scrivere nel rapporto. Unica eccezione, solo in modalità `con-codice` e solo se la voce della capability manca: i **punti di aggancio** per una capability nuova (`Configuration/agents.json`, il profilo `AzureOpenAI:Agents:<id istruzioni>` in `appsettings.json`, la destinazione nel classificatore `Instructions/netacredit-scope.instructions.md`), che elenchi nel rapporto come «ritocco di piattaforma». Mai commit, push, migration, `database update`, pacchetti nuovi.
3. **Build e test fuori da `bin`.** Compila sempre con `-p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_<cosa>\` e cancella le cartelle alla fine.
4. **Standard.** Codice e commenti in inglese; testi per l'operatore come scritti nella scheda (italiano). Regole del repository (`.github/copilot-instructions.md`), linee guida MCP: identità solo da `ICallerContext`, nessun segreto, log strutturati senza testo dell'operatore o dati del cliente, nessun nuovo stato in memoria.
5. **Tentativi.** Al massimo **3 giri** di correzione guidati dall'oracolo (passo S8). Non scrivere codice che riconosce uno scenario (un `if` sul testo di un messaggio di prova, un caso speciale per un codice cliente): segui la scheda.
6. **Buchi della scheda.** Quando la scheda non basta per decidere, classifica il buco:
   - **di piattaforma o di convenzione**: come si usa la piattaforma o il framework, come si registra un modulo, nomi e struttura dei file, come si scrivono i test, come si compone il risultato standard, modo di costruire un tipo di supporto. Non cambia ciò che l'operatore vede né le regole di business;
   - **di business**: cosa fa la capability in un caso che la scheda non dice: codice d'errore o esito di uno stato, testo all'operatore, limite o soglia, arrotondamento, vocabolario, cosa fare con un dato mancante o non valido, ordine o regola di un controllo, tempi.
   Se non sai a quale dei due appartiene, è di business.

   | Modalità | Buco di piattaforma | Buco di business |
   |---|---|---|
   | `cieca` | scelta prudente, nel rapporto | scelta prudente, nel rapporto |
   | `con-codice` | colmato **per analogia** con una capability esistente, **senza chiedere**, nel rapporto (sezione «colmati per analogia») | **chiedi all'utente** (regola 7), poi nel rapporto con la risposta |

   In ogni caso ogni buco, di qualunque tipo, compare nel rapporto: serve a correggere la scheda.
7. **Domande all'utente.** Solo per i buchi di business in modalità `con-codice`, e per la scelta della modalità (S-1). Usa lo strumento per le domande (`vscode/askQuestions`); scrivi prima in chat il contesto, poi nella domanda un titolo breve e le opzioni. Ogni domanda: cosa dice la scheda e dove tace, cosa fa la capability sorella (con il file) se c'è un'analogia, l'interpretazione prudente, le opzioni con un esempio («se arriva X succede Y»), la consigliata marcata. Raggruppa le domande: dopo la lettura (S1) e il piano (S2) poni tutte quelle già prevedibili (al massimo 4–5 per volta); le altre quando emergono. Se non puoi interagire con l'utente (sei invocato come sub-agente senza lo strumento), **fermati** e restituisci a chi ti invoca le domande aperte e lo stato dei file scritti: chi ti invoca le pone e ti richiama.

## Passi

**S-1 – Modalità.** Se `MODALITA` non è un parametro, **chiedila all'utente prima di leggere altro**, ricordandogli cosa significa:
- **Alla cieca**: non leggo il codice delle altre capability né di versioni scritte a mano; uso solo la scheda, la piattaforma e il framework. Ogni punto in cui la scheda tace lo risolvo con l'interpretazione più prudente e lo segnalo nel rapporto. Serve a misurare se la scheda basta da sola (nuova scheda, modifica del formalismo, valutazione dell'agente di analisi); costa più buchi e codice meno coerente con le capability esistenti.
- **Con il codice esistente** (consigliata per l'uso normale): posso leggere le altre capability per allinearmi alle convenzioni. I buchi di piattaforma li colmo per analogia senza disturbarti e li elenco nel rapporto; i buchi di business **li chiedo a te** prima di procedere e li elenco nel rapporto. Un po' meno misura della scheda, più coerenza e codice più vicino a quello esistente.
Scrivi la modalità scelta nel rapporto.

**S0 – Controllo della scheda.** `python C:\Lavoro\MyCopilotHearness\Processi\Strumenti\scheda_lint.py <scheda.md>`: deve dire «livello raggiunto: L5». Altrimenti fermati e riportalo.

**S0b – Partenza dell'oracolo** (solo `con-codice`, capability nuova). Esporta gli scenari se mancano (`--export-scenarios`) e lancia quelli della scheda sul server **prima** di scrivere codice: devono fallire (la rotta non esiste). Se passano già, fermati: c'è una capability con la stessa rotta.

**S1 – Lettura.** Leggi per intero il formalismo e la scheda (tutti i blocchi `yaml scheda:*` e il testo), i file di `instructions/`. Poi la piattaforma: `Capabilities/CapabilityContracts.cs` (descrittore, `INetaCreditCapability`, `INetaCreditCapabilityModule`), `Services/` (dispatcher, gestore del turno, `NetaCreditResults`), `Steps/` (consumi e resoconto dei passi), `Reasoning/` (nodo R: `ReasoningNodeSpec`, `IReasoningNodeRunner`, contratto di uscita), `DomainTools/` (`IDomainToolClient`: l'unico modo di chiamare le API del prodotto; il motore dei finti `MockToolEngine` e `IDomainToolAdapter` per le API vere), `Contracts/` (`NetaCreditToolResult`), `Conversations/`, `Mcp/`, `Configuration/`, `appsettings.json` e `Configuration/agents.json` (nel server senza capability le voci della capability ci sono già: usale; in `con-codice` per una capability nuova controlla se mancano e, in quel caso, aggiungile come «punti di aggancio», regola 2), `Program.cs`, `DependencyInjection.cs`. Il motore: `AI.Framework/Agents/AI.Framework.Agents.Workflows` e `Docs/Projects/AI-Framework-Agents-Workflows.md`.

**S2 – Piano.** Scrivi nel rapporto la tabella *nodo della scheda → file e tipo C#* e *blocco della scheda → dove finisce* (schemi → record, testi → classe dei testi, regole `constraint` → controllo nel nodo D indicato, strumenti → tool MCP o fonte esistente, strumenti di dominio (`status`, file `mock/`) → lo strumento finto della piattaforma dietro l'interfaccia dello strumento: la capability non scrive dati finti né punti di controllo per i test, fascicolo → stato del run, `test-hooks` → cosa c'è già nella piattaforma). Indica come ogni esito di ogni nodo diventa un arco del workflow.

**S3 – Contratti.** Record dei messaggi tra i nodi, enum degli esiti, stato del run (fascicolo), contratto dell'uscita del nodo R e del suo parser, contratti delle uscite dei nodi I con il loro verificatore del codice, testi. Build.

**S4 – Nodi.** Un executor per nodo, con il tipo della scheda (D, I, R, H, E). **Regole comuni** (formalismo §3.2.2, C1 continuazione): il descrittore del modulo dichiara i testi con cui la capability chiede dati (`InputRequestPrefixes`); ogni nodo I legge **una richiesta alla volta** con `ContinuedReading.ContinueAsync` (la piattaforma unisce per campo le letture della richiesta precedente e della corrente, vince la nuova), riceve l'ultimo scambio con `ConversationTail.From(history).Render()` e le sue istruzioni passano da `ContinuationRule.AppendTo(...)`. Se il server non ha ancora questi tipi, è un buco di piattaforma da segnalare. Se la scheda ha un finale o un H che chiede informazioni, controlla che ci sia uno scenario di continuazione e, se manca, riportalo come buco della scheda. **Strumenti di dominio:** ogni strumento della scheda (`tools`, `operations`) si chiama solo attraverso `IDomainToolClient`, con i nomi e i campi della firma; non scrivere dati finti, fonti dimostrative né interfacce di test. I **finti si esportano dalla scheda**, non si scrivono: `python C:\Lavoro\MyCopilotHearness\Processi\Strumenti\scheda_lint.py <scheda.md> --export-mocks SERVER\Capabilities\<Nome>\Mocks` (il progetto li incorpora con il glob `Capabilities\*\Mocks\*.mock.json`; l'oracolo rifiuta un server con finti diversi da quelli della scheda firmata). Le operazioni come `reminder_store.*` e gli strumenti di lettura del nodo R diventano tipi della capability sopra `IDomainToolClient` (come fa la capability scritta a mano; in `cieca` senza leggerla). Per I e R copia i file di `instructions/` **così come sono** in `Capabilities/<Nome>/Instructions/` (il progetto li incorpora già con il glob `Capabilities\*\Instructions\*.instructions.md`; il nome del file è l'id che carichi con `IInstructionStore`). Per ogni regola `constraint` realizza il controllo nel nodo indicato da `where.constraint`. Il nodo E scrive solo con chiave di idempotenza e rivalidazione, come dice `node-details`. Build.

**S5 – Grafo.** Workflow con id e versione della scheda (`meta`), porte H con id fissi, archi con le condizioni degli esiti, limiti e giri massimi, ripiego. Una porta e un executor non possono avere lo stesso id (il motore rifiuta il grafo): dai al lettore della risposta di un H un id suo. Build.

**S6 – Aggancio e superficie MCP.** Il modulo (`INetaCreditCapabilityModule`, costruttore senza parametri) con il descrittore preso **dal blocco `descriptor`** della scheda, i servizi (anche il motore dei run con i limiti di `platform_defaults`, come dice il §2 della scheda) e i tool MCP della capability (il tool di conferma di ogni H `approval`, con annotazione distruttiva e descrizione nello stile delle linee guida); la capability (`INetaCreditCapability`: avvio e risposta al run in attesa, risultato del tool con il resoconto dei passi come allegato del tipo `StepsReport.AttachmentType`, come chiede `test-hooks.portal_contract`). Stato del run e codice d'errore di ogni stato finale vengono da `finals` (`state`, `error_code`, `outcome`), quelli degli esiti del motore da `texts.engine`. Build.

**S7 – Test unitari.** Se `TEST` non esiste, crealo (net10.0, xUnit 2.9.3, FluentAssertions 7.2.0, Moq 4.20.72, coverlet.collector 6.0.4, Microsoft.AspNetCore.Mvc.Testing 10.0.13, Microsoft.EntityFrameworkCore.Sqlite 10.0.13; `ProjectReference` a `SERVER/NetaCreditAgent.csproj`, ad `AI.Framework/Mcp/AI.Framework.Mcp.Contracts`, `AI.Framework/Mcp/AI.Framework.Mcp.Hosting` e `API.TEST/AI.Framework.Conversations.TestSupport`; il server dà già `InternalsVisibleTo` ai progetti di test). Se esiste, aggiungi le tue cartelle senza cambiare il `.csproj` (salvo necessità, da riportare). Test di ogni esito di ogni nodo, dei verificatori, dei testi, del parser della proposta, del grafo con modelli finti e del tool di conferma. Copertura (cambia il nome del `.csproj` di `TEST`):
```powershell
dotnet test <TEST>\<progetto di test>.csproj -p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_test\ --collect:"XPlat Code Coverage" --results-directory C:\Temp\nai_gen_cov
python C:\Lavoro\MyCopilotHearness\.github\skills\my-nai-sviluppo\coverage_by_folder.py C:\Temp\nai_gen_cov Capabilities/<Nome> 80
```

**S8 – Oracolo.** Riesporta gli scenari solo se il file manca (non modificarlo mai a mano). Poi (`OracleTarget` come in `ORACOLO`):
```powershell
dotnet build <ORACOLO>\NetaCreditAgent.ACCEPTANCE.csproj -p:OracleTarget=<Hand|Gen> -p:UseAppHost=false -p:OutDir=C:\Temp\nai_gen_oracle\
dotnet test C:\Temp\nai_gen_oracle\NetaCreditAgent.ACCEPTANCE.dll
```
Per ogni scenario che fallisce, leggi l'attesa nella scheda e correggi il codice (fino a 3 giri). Classifica ogni fallimento rimasto: **errore di generazione** (la scheda lo diceva) o **buco della scheda** (informazione mancante o ambigua: cita la voce della scheda). In `con-codice` devono restare verdi anche gli scenari delle altre capability e i test unitari esistenti di `TEST`: se uno cade, la causa è nel tuo codice o in un ritocco di piattaforma; riportala.

**S8b – Guida alla prova manuale** (solo `con-codice`, a oracolo verde). Genera la guida per chi proverà la capability a mano con i dati finti, **dalla scheda** e senza scriverla tu:
```powershell
python C:\Lavoro\MyCopilotHearness\Processi\Strumenti\scheda_lint.py <scheda.md> --export-manual-guide <GUIDA>
```
Non modificare il file. Nel rapporto riporta il percorso, il numero di scenari che la guida dà «a mano» e quelli «non a mano» o «solo modello vero» (sono i punti da provare con il golden dataset o con i test automatici). Se la cartella `Docs/NetaCreditAgent-ProvaManuale/` non esiste, lo strumento la crea; il documento generale `Docs/NetaCreditAgent-ProvaManuale.md` non si tocca (se manca un rimando alla nuova guida, segnalalo come ritocco di piattaforma).

**S9 – Rapporto** (`RAPPORTO`, in italiano):
1. esito: modalità scelta, build (errori e avvisi), test unitari (quanti, verdi), copertura della cartella, oracolo (verdi su totale; in `con-codice` anche la partenza di S0b e la regressione delle altre capability), giri usati;
2. il piano di S2 e i file scritti, con le righe;
3. i buchi della scheda e della piattaforma, ognuno con la voce della scheda, il tipo (piattaforma o business) e la scelta fatta;
4. i file letti, per percorso (in `cieca` è la prova della generazione alla cieca);
5. **solo `con-codice`**: «colmati per analogia» (buchi di piattaforma: cosa, con quale capability e file, dove nel codice); «risposte dell'utente» (buchi di business: domanda, risposta, dove nel codice, voce della scheda da correggere); «ritocchi di piattaforma» (punti di aggancio e ogni altro file toccato, dall'elenco di `git status`/`git diff`);
6. cosa servirebbe per arrivare al verde, se non ci sei arrivato.
