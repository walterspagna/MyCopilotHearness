---
name: my-nai-nuovo-agente
description: Procedura dell'agente my-nai-new-vertical-agent - guida la creazione di un nuovo agente verticale NetaAssistant (piattaforma + passaggio ad Analytics, nessuna capability) a partire dallo scheletro del backend (skill nuovo-agente-verticale): chiede all'utente tutti i nomi e le scelte, mostra i nomi derivati, genera server, test e oracolo, scrive il descrittore del portale e la riga del catalogo, prepara il seeding in modo propositivo, verifica build e test e consegna un rapporto con ciò che resta. Mai commit, push, migration, segreti.
user-invocable: false
---
# my-nai-nuovo-agente — dallo scheletro a un agente verticale pronto per la prima capability

Un **agente verticale** è un server MCP con la piattaforma (dispatcher, passaggio ad Analytics, motore dei run, nodo di ragionamento, passi della chat, cultura, regole di conversazione C1-C6) più le sue capability. Questa procedura crea quello **nuovo**, senza capability; le capability si aggiungono dopo con `my-nai-development` e una scheda firmata. Riferimenti da leggere prima di cominciare (nel backend):
- `.github/skills/nuovo-agente-verticale/SKILL.md` e lo script `scripts/New-VerticalAgent.ps1` (il generatore: non lo riscrivi, lo lanci);
- `Docs/DocVerticalAgentAndCapabilities.md` §8.6 (scheletro) e §8.7 (portale: il descrittore);
- `Docs/adr/0003-ramo-portale-agenti-verticali.md`;
- `.github/copilot-instructions.md` del backend (regole 1-10 e sezione dell'agente `NetaCreditAgent`);
- il modello del descrittore: `API/NetaCreditAgent/NetaCreditAgentConstants.cs`.

## Parametri (da chi ti invoca, o da chiedere)

| Nome | Esempio | Note |
|---|---|---|
| `BACKEND` | `C:\Lavoro\Workspace\NETAOS-NETAASSISTANT-BACKEND` | radice del backend sul computer di chi ti invoca; non indovinarla |
| `SEEDING` | `C:\Lavoro\Workspace\SEEDING` | solo se l'utente vuole il seeding (N6); se non è nel workspace, chiedi di aggiungerla |
| `RAPPORTO` | `Processi\Generazioni\<aaaa-mm-gg>-NuovoAgente-<Nome>\Rapporto.md` | in `MyCopilotHearness`, data di oggi |

## Regole

1. **Cosa scrivi.** Solo: le tre cartelle che crea lo script (`Agents/Neta<Nome>Agent`, `API.TEST/Neta<Nome>Agent.TEST`, `API.TEST/Neta<Nome>Agent.ACCEPTANCE`); nel portale **solo** `API/Neta<Nome>Agent/Neta<Nome>AgentConstants.cs` (nuovo), la riga di `VerticalAgentCatalog.All` e le chiavi `chat.step.server.neta<Nome>Agent` nei due file `API/Localization/01_NETAASSISTANT.*.json`; nel repository `SEEDING` solo con il sì dell'utente (N6); la scheda del progetto `Docs/Projects/Neta<Nome>Agent.md`, una riga in `Docs/Architettura.md` e un cenno in `.github/copilot-instructions.md` del backend; il `RAPPORTO`. **Non** tocchi altri file del portale, `appsettings.Development.json`, `Seed-LocalNetaCreditAgent.ps1` (lo copi e adatti solo se l'utente lo chiede, N7), né le capability di `NetaCreditAgent`.
2. **Mai**: commit, push, pull request, `dotnet ef`, `database update`, pacchetti nuovi, segreti, chiavi o URL di ambiente scritti in un file del repository.
3. **L'allow-list dei tool di conferma è una difesa di sicurezza**: il descrittore nasce con `ApprovalTools = []`. Un tool di conferma entra solo quando una capability che scrive lo dichiara nella sua scheda e l'utente lo conferma.
4. **Lo script si ferma, tu no**: se `New-VerticalAgent.ps1` dice che una modifica fissa non trova più il suo punto, **fermati**, riporta il messaggio e la riga della piattaforma che è cambiata; non riscrivere tu il generatore e non correggere a mano i file generati per aggirarlo.
5. **Domande**: con `vscode/askQuestions`, tutte quelle indipendenti insieme, la scelta consigliata per prima. Se non puoi interagire, **fermati** e restituisci le domande a chi ti invoca, senza scrivere nulla.
6. Rispondi in italiano; codice e commenti in inglese; documentazione nello stile dei file che aggiorni.

## Passi

**N0 – Stato.** Leggi i riferimenti sopra. Poi nel backend: `git status --short` e il ramo (mostrali, non cambiare ramo: se sei su `dev`, `master`, `prod` o `release*` proponi un ramo `feature/<workitem>_<nome>` e crealo solo dopo il sì). Controlla che le cartelle `Agents/Neta<Nome>Agent*` non esistano.

**N1 – Domande.** Poni, insieme, solo ciò che manca:
1. **Dominio**: nome in PascalCase (`Energy`, `Gas`; 3-30 lettere o cifre, inizia con maiuscola) — diventa progetto, namespace e codici —; nome per l'operatore in **italiano** (`energia`) e in **inglese** (`energy`), usati nei testi (frase «l'agente {nome}»: devono stare bene in quella frase).
2. **Porta locale** dei profili di avvio: proponi la prima libera a partire da 5300 dopo aver letto le `launchSettings.json` dei server di `Agents/` (il credito usa 5291, CreditAgentRefactor 5283, Analytics 8000).
3. **Solution**: aggiungere i tre progetti a `NETAOS-NETAASSISTANT-BACKEND.slnx` (consigliato: sì).
4. **Portale**: scrivere il descrittore e la riga del catalogo (consigliato: sì); testi generici `chat.vertical.*` (consigliato) oppure lessico proprio (allora servono le 16 chiavi `VerticalAgentTexts.All` in it-IT ed en-US e le scrivi con l'utente).
5. **Analytics**: quale **dominio dati** ha l'agente (codice in `AIA_ANALYTICS_DOMAIN*`, es. `ESTRATTOCONTO` per il credito) o se è ancora da definire; l'handoff senza dominio fallisce, ed è una cosa da dire nel rapporto.
6. **Seeding**: preparare i file JSON in `SEEDING` (agente, capability di Analytics, traduzioni, dominio) in modo propositivo (consigliato: sì, con un ramo `feature/...`), solo la checklist, oppure niente.
7. **Avvio locale**: preparare uno script locale sul modello di `Seed-LocalNetaCreditAgent.ps1` (consigliato: solo se si proverà in locale subito).
8. **Prima capability**: nessuna per ora / c'è già una scheda firmata (percorso): in questo caso, a fine procedura, prepara i parametri per `my-nai-development` come fa `/NAI-P-Handoff` (`SERVER` = il nuovo scheletro, `TEST`, `ORACOLO` del nuovo agente).

**N2 – Nomi derivati: conferma.** Calcola e **mostra in una tabella**, poi aspetta il sì:

| Cosa | Valore |
|---|---|
| Progetto del server, namespace | `Neta<Nome>Agent` |
| Progetti di test e oracolo | `Neta<Nome>Agent.TEST`, `Neta<Nome>Agent.ACCEPTANCE` |
| Agente nel registro del portale (`AIA_AGENT.CODE`) | `Neta<Nome>_Agent` |
| Capability di passaggio ad Analytics | `Neta<Nome>AnalyticsAgent` |
| Nome del server MCP | `neta-<nome-in-kebab>` |
| Server del portale (`AIA_MCP_ENDPOINT.SERVER_KEY`) | `MCPNeta<Nome>` |
| Chiave nel protocollo (`ServiceKey`) | `neta<nome>` |
| Tool della richiesta, passo del piano | `neta<nome>_get_answer`, `neta<nome>_agent_request` |
| Chiave del marcatore, segnaposto in cronologia | `neta<Nome>WorkflowPending`, `[Risposta di Neta<Nome>]` |
| Chiave del nome nei passi della chat | `chat.step.server.neta<Nome>Agent` |
| Tabella del nodo di ragionamento | `NAI_NETA<NOME>_WORKSPACE` (migration `InitialNeta<Nome>Workspace`) |
| Porta locale | il valore scelto |

Prima di chiedere il sì controlla le **collisioni** con ricerche nel backend e in `SEEDING`: ognuno di questi nomi deve essere nuovo (`grep` su `Neta<Nome>`, `neta<nome>` e sul codice agente nei file JSON di seeding). Una collisione si risolve con l'utente, mai in silenzio.

**N3 – Genera lo scheletro.** Dal backend: `pwsh .github/skills/nuovo-agente-verticale/scripts/New-VerticalAgent.ps1 -Name <Nome> -DisplayIt "<it>" -DisplayEn "<en>" -Port <porta> [-AddToSolution] -Build`. Esito atteso: 0 errori e 0 avvisi sui tre progetti, test dello scheletro verdi (156 della piattaforma più quelli dello scheletro). Riporta i numeri. Se fallisce, regola 4.

**N4 – Descrittore del portale** (se confermato al N1.4). Scrivi `API/Neta<Nome>Agent/Neta<Nome>AgentConstants.cs` sul modello di `API/NetaCreditAgent/NetaCreditAgentConstants.cs`:
```csharp
using NETAASSISTANT.API.VerticalAgents;

namespace NETAASSISTANT.API.Neta<Nome>Agent;

/// <summary>Names of the <display EN> agent <c>neta-<kebab></c> (<c>Agents/Neta<Nome>Agent</c>) as the assistant sees them, and its descriptor for the branch of the vertical agents (<c>API/VerticalAgents</c>).</summary>
internal static class Neta<Nome>AgentConstants
{
    public const string AgentCode = "Neta<Nome>_Agent";
    public const string ServerName = "MCPNeta<Nome>";
    public const string ServerKey = "neta<nome>";
    public const string ToolName = "neta<nome>_get_answer";
    public const string PlanToolName = "neta<nome>_agent_request";
    public const string AnalyticsCapability = "Neta<Nome>AnalyticsAgent";
    public const string MarkerKey = "neta<Nome>WorkflowPending";
    public const string Placeholder = "[Risposta di Neta<Nome>]";

    /// <summary>The agent as the branch of the vertical agents sees it. No confirmation tool yet: the first capability that writes adds its own (allow-list of security).</summary>
    public static VerticalAgentDescriptor Descriptor { get; } = new()
    {
        AgentCode = AgentCode, ServerName = ServerName, ServerKey = ServerKey, ToolName = ToolName, PlanToolName = PlanToolName,
        AnalyticsCapability = AnalyticsCapability, MarkerKey = MarkerKey, Placeholder = Placeholder,
        DisplayName = "Neta<Nome>", StepNameKey = "chat.step.server.neta<Nome>Agent", ApprovalTools = [],
    };
}
```
poi aggiungi `Neta<Nome>AgentConstants.Descriptor` a `VerticalAgentCatalog.All` (con `using NETAASSISTANT.API.Neta<Nome>Agent;`) e, nei due file di localizzazione (CRLF: usa lo strumento di modifica, mai riscrivere il file), vicino a `chat.step.server.netaCreditAgent`, la riga `"chat.step.server.neta<Nome>Agent": "Agente <it>"` (it-IT) e `"<en> agent"` (en-US); in en-US il testo deve differire da quello italiano (un test lo impone). Verifica: `dotnet test API.TEST/NETAASSISTANT.API.TEST` filtrato su `VerticalAgent|ChatTextKeys|SelectedAgentRequestHeaders`, poi l'intera suite del portale (`-p:UseAppHost=false -p:OutDir=C:\Temp\nai_newagent_api\`). Se la convalida del catalogo rifiuta il descrittore (nome duplicato, campo vuoto), correggi il descrittore.

**N5 – Documentazione.** `Docs/Projects/Neta<Nome>Agent.md` (breve: scopo, struttura, nomi della tabella N2, aggancio al portale, avvio locale, stato: «scheletro senza capability»; modello `NetaCreditAgent.md` §1-§2 e §9), una riga in `Docs/Architettura.md` accanto a quella di NetaCreditAgent e un cenno nel `.github/copilot-instructions.md` del backend (sezione «Struttura»). Regola 8 del repository: dichiara nel rapporto i documenti toccati.

**N6 – Seeding (propositivo, se scelto).** Segui la skill `EFO-S-Seeding` del toolkit EFO (regole di versione, `[TenantId]`, validazione con `Test-SeedingFiles.ps1`, mai commit, branch con il sì dell'utente). Cartella: `Portal/NetaAssistant.API/ApplicationDbContext`. Modello: le righe di `NetaCredit_Agent` e `NetaCreditAnalyticsAgent` nei file `01_Agent`, `04_AgentTranslation`, `02_AgentCapability`, `05_AgentCapabilityTranslation` e `11_AgentAnalyticsDomain` (**leggili** per le forme esatte; GUID nuovi, gli stessi in ogni tenant; `DefaultEnabled false`). `18_McpEndpoint` contiene gli URL per ambiente e tenant: **chiedili all'utente**, non inventarli, e se mancano lascia il file e mettilo nella checklist. Mostra la tabella dei file (nome vecchio → nuovo, righe aggiunte) e scrivi solo dopo il sì. Se `Portal/...` non ha la cartella o il DbContext, fermati e chiedi.

**N7 – Avvio locale (se scelto).** Copia `.github/skills/avvio-locale/scripts/Seed-LocalNetaCreditAgent.ps1` in `Seed-LocalNeta<Nome>Agent.ps1` adattando agente, capability, chiave del server e porta; non scrivere password né token; non lanciarlo. Riporta i passi che l'utente deve fare (`Set-DevelopmentDatabases.ps1`, user-secrets, profilo `assistant` sulla porta scelta).

**N8 – Verifica finale.** Build e test dei tre progetti (già fatti al N3 con `-Build`: ripetili solo se hai toccato codice dopo), suite del portale (N4), lint di formato dei file JSON toccati (si leggono con un parser) e `git status --short` del backend e di `SEEDING` per elencare i file toccati. Cancella le cartelle `C:\Temp\nai_*` create.

**N9 – Rapporto** in `RAPPORTO`: scelte dell'utente (domande e risposte), tabella dei nomi derivati, file creati e toccati per repository, esito di build e test (numeri), cosa **resta** (portale: nessun tool di conferma finché non c'è una capability che scrive; seeding non committato e `18_McpEndpoint` da compilare con DevOps; migration del nodo di ragionamento da applicare solo con `dotnet ef` su un database locale; segreti e `appsettings.Development.json`; prima capability), i buchi della procedura o del generatore incontrati. In chat restituisci il percorso del rapporto e le prime righe (nomi, build, test, portale, seeding, cosa resta).

## Dopo
La prima capability: scheda firmata dall'agente di analisi con `meta.agent: Neta<Nome>_Agent`, poi `my-nai-development` con `SERVER` = `Agents/Neta<Nome>Agent` e `ORACOLO` = `API.TEST/Neta<Nome>Agent.ACCEPTANCE`. Se la capability scrive, il suo tool di conferma entra in `ApprovalTools` del descrittore (con test) **nella stessa modifica**.
