- Rispondi in italiano, in modo breve.
- Codice e commenti nuovi in inglese.
- Se qualcosa è ambiguo, chiedi prima di procedere.

# Harness NAI (analisi requisiti → scheda di capability → sviluppo)

Le regole seguenti si **aggiungono** a quelle personali sopra e valgono quando lavori con gli agenti `NAI00..NAI05`, i prompt `/NAI-P-*`, le skill `NAI-S-*` o sulle cartelle di `Processi/Analisi/` e `CodeBase/`. **In caso di conflitto prevalgono le regole personali** (risposte brevi in italiano, chiedere nei casi ambigui, nessun commit o push senza chiedere). Non cambiano il comportamento degli altri strumenti (`my-*`, NAS, EFO).

## 1. Scopo
L'harness NAI trasforma un **requisito funzionale** in:
1. un **grafo di workflow** con nodi di soli cinque tipi (§2.1) e gli **strumenti di dominio** (chiamate al backend) che usano;
2. l'abbinamento degli strumenti di dominio al **codice esistente** (Manager, Controller, Service C#) in `CodeBase/`;
3. un **Catalogo delle operazioni** aggiornato (`Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md`);
4. un **pacchetto di scheda di capability** (`<Nome>.scheda.md`, `instructions/`, `mock/`) scritto in `Processi/Schede/<Nome>/` secondo `Processi/Scheda-Capability.md`, **chiuso con l'analista fino a «pronta per la firma»** (fase F4b), più una **specifica supplementare** per ogni strumento di dominio nuovo o da modificare;
5. un **rapporto** con strumenti esistenti / non trovati / dubbi, il **workflow di chiamate** con i punti HITL e lo stato del lint della scheda.

Il flusso completo è: requisito → **analisi** (NAI00–NAI05, F0–F6) → scheda in `Processi/Schede/<Nome>/` → **firma dell'analista** (`/NAI-P-Firma`) → verifica del passaggio (`/NAI-P-Handoff`) → **sviluppo** (agente `My NAI Development`, che accetta solo schede L5). Ogni fase lascia un risultato verificabile; una scheda incompleta si ferma prima dello sviluppo, non dentro.

## 2. Lingua
- Risposte in chat: italiano, brevi (regola personale sopra).
- **Tutti gli artefatti NAI sono scritti in italiano**: rapporti, specifiche, catalogo, pattern, registro modifiche, file di sessione (`WorkFile`), file dell'harness (agenti, skill, prompt, instruction, modelli), scheda di capability e suoi file `instructions/`. Restano in inglese solo: identificatori e chiavi (nomi di nodo e di strumento in `snake_case`, esiti, chiavi YAML, `OPnnnn`), percorsi e comandi, codice C# e i suoi commenti, e il **ramo `en`** dei testi per l'operatore della scheda (regola comune C2: ogni testo per l'operatore è dichiarato in `it` e in `en`).
- I dati dimostrativi dei finti sono inventati e coerenti con l'esempio dell'analista (mai dati reali di clienti).
- Nomi di nodi e strumenti: `snake_case`, verbo + oggetto, indipendenti dal dominio (es. `get_customer_balance`, non `get_march_gas_bill`).

### 2.1 Tipi di nodo del workflow (gli unici)
| Tipo | Nome | Ruolo |
|---|---|---|
| **I** | Interpretazione (AI) | capisce che cosa vuole l'operatore dal messaggio o dalla cronologia; restituisce dati strutturati; include il suo verificatore nel codice |
| **R** | Ragionamento (AI) | raccoglie informazioni in **sola lettura** seguendo le regole del dominio, valuta e propone una soluzione motivata |
| **D** | Deterministico (codice) | verifica/calcola/instrada (regex, chiamata API in sola lettura); **ogni ramo lo sceglie un D** |
| **H** | Human in the loop | si ferma per chiedere all'operatore conferma, integrazione o scelta (`approval` / `choice` / `text` / `data` / `wait`) |
| **E** | Esecutivo | foglia: compie l'azione dispositiva (scrittura via API, email); sempre dopo un H `approval` |
`function_call`, `decision`, `loop` e `human_in_the_loop` **non** sono tipi di nodo (i cicli sono archi con un limite). Dettagli: `.github/skills/NAI-S-RequirementDecomposition/SKILL.md` §0. Id dei nodi: `I1`, `R1`, `D1`, `H1`, `E1`, …

## 3. Contratto delle cartelle
Tutti i percorsi sono relativi alla radice di `MyCopilotHearness`; gli script dell'harness si lanciano da lì.
| Cartella | Gli agenti possono | Note |
|---|---|---|
| `.github/` (componenti NAI) | leggere; modificare **solo** dopo approvazione esplicita (§7) | componenti `NAI*` |
| `CodeBase/` | **solo lettura** | mai modificare né lanciare build/git che cambiano lo stato; non versionata (copia locale dei repository del codice) |
| `Processi/Analisi/KnowledgeBase/` | leggere/scrivere secondo le regole del catalogo | conoscenza consolidata, versionata |
| `Processi/Analisi/Input/` | **solo lettura** | materiale dell'utente (requisiti `NAI-Req_<Slug>.md`), non versionato |
| `Processi/Analisi/Output/<Slug>/` | scrivere | rapporti e specifiche, versionati |
| `Processi/Analisi/WorkFile/<SessionId>/` | leggere/scrivere | stato di sessione e file intermedi, non versionati |
| `Processi/Schede/<Nome>/` | scrivere **solo NAI04**, solo un pacchetto nuovo o, per la chiusura (F4b), un pacchetto della propria sessione (una cartella esistente di un'altra sessione → chiedere) | pacchetti di capability, versionati; letti da `My NAI Development` |
| `Processi/` (tutto il resto) | **solo lettura** | formalismo `Scheda-Capability.md`, lint e schema in `Strumenti/`, cataloghi API in `Cataloghi/`, ADR: fonte unica, curata dall'analista |
| `Processi/Generazioni/` | **non toccare** | rapporti e codice dell'agente di sviluppo |

## 4. Identificatori deterministici
Mai inventare timestamp, id di sessione o id di operazione. Generali sempre con gli script dell'harness:
- `NAI-S-FileFactory/scripts/new-session.(ps1|sh)` → id di sessione e cartelle
- `NAI-S-FileFactory/scripts/new-artifact.(ps1|sh)` → nomi con timestamp di rapporti e specifiche (suffisso `_NN` in caso di collisione) e cartella del pacchetto `Processi/Schede/<Nome>/` (codice di uscita 5 se esiste già)
- `NAI-S-CatalogManagement/scripts/next-operation-id.(ps1|sh)` → prossimo `OPnnnn` (mai riusato; non lanciarlo «per provare»: consuma un numero)

Su Windows usa la versione `.ps1` (`pwsh -ExecutionPolicy Bypass -File ...`); su Linux/macOS la `.sh`.

## 5. Regole sulle evidenze
- Mai dire che uno strumento di dominio esiste se non è nel catalogo con stato `verified` **o** non hai letto il suo codice in `CodeBase/` e puoi citare `file:riga`.
- Ogni riferimento al codice usa il formato **percorso operativo**:
  - `Manager: <Namespace>.<Classe>.<Metodo>`
  - `API: <VERBO> <route>` (+ `Controller: <Namespace>.<Classe>.<Metodo>`)
  - `Service: <Namespace>.<Classe>.<Metodo>`
  - sempre seguito da `Source: CodeBase/<percorso relativo>:<riga>`
- Nel dubbio classifica come **dubbio** (`doubtful`), mai come esistente.
- Non aggiungere passi di sistema (log, audit, notifiche) se il requisito non li chiede.
- Non superare i confini del requisito.
- **Mai inventare** regole di business, limiti, valori, contratti di API: o sono nel requisito/nelle risposte dell'analista/nel codice, o si chiedono. Fanno eccezione i **dati dimostrativi** dei finti, ricavati dall'esempio dell'analista.
- Mai firmare una scheda né portarla a `pronta` o scrivere `signed_*`: lo fa solo l'analista, tramite il prompt `/NAI-P-Firma` che lancia lui con conferma esplicita. Un codice di uscita 0 del lint non è un giudizio di prontezza.

## 6. Human in the loop (fermate obbligatorie)
Il flusso deve fermarsi e attendere l'utente a:
- **HITL-1** chiarimento del requisito (se incompleto o ambiguo);
- **HITL-2** domande sulle operazioni dubbie;
- **HITL-3** verifica dei metodi individuati (obbligatoria, prima di NAI04);
- **HITL-P** approvazione delle modifiche all'harness proposte dopo la ricerca di pattern;
- **HITL-D** revisione della bozza del rapporto (`Processi/Analisi/WorkFile/<SessionId>/02-draft-report.md`) prodotta a fine F2, prima di F3 (`OK` / `change <passo>: ...`);
- **HITL-S** domande di chiusura della scheda (fase F4b): lacune di business e dati dimostrativi da far confermare all'analista, massimo 8 per giro e 3 giri.
Registra ogni domanda e risposta in `Processi/Analisi/WorkFile/<SessionId>/state.json` e nel rapporto finale.

## 7. Auto-miglioramento dell'harness
Quando NAI02 scopre pattern ricorrenti nel codice (nomi di manager/controller/service, classi base, convenzioni di routing, registrazioni DI) non ancora descritti in
`.github/skills/NAI-S-DotNetCodeDiscovery/SKILL.md` o `Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md`, deve **proporre** la modifica (in forma di diff) all'utente.
Applicala solo dopo approvazione esplicita (HITL-P) e registrala in `Processi/Analisi/KnowledgeBase/NAI-HarnessChangeLog.md`.

## 8. Fonti autorevoli
- Agenti: `.github/agents/NAI*.agent.md`
- Metodi: `.github/skills/NAI-S-*/SKILL.md`
- Catalogo delle operazioni trovate nel codice: `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` (fonte unica per le operazioni note). Il catalogo delle API di prodotto per dominio usate dalle schede è un altro: `Processi/Cataloghi/<dominio>/catalogo.md`.
- Pattern del codice: `Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md`
- Formalismo, lint e schema della scheda: `Processi/Scheda-Capability.md`, `Processi/Strumenti/`
- Documentazione NAI: `Processi/Analisi/Readme.md`, `Processi/Analisi/QuickGuide.md`
Se manca un file necessario, fermati e indica esattamente quale.
