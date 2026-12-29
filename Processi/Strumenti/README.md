# Strumenti della scheda di capability

| File | Cosa fa |
|---|---|
| [scheda-capability.schema.json](scheda-capability.schema.json) | Schema JSON (draft 2020-12) dei blocchi strutturati della scheda (`yaml scheda:<nome>`), dei file finti (`$defs/mockFile`), delle voci del catalogo (`$defs/catalog`) e delle schede API (`$defs/apiCard`). Serve anche all'editor per il completamento |
| [scheda_lint.py](scheda_lint.py) | Lint: legge i blocchi e i file finti, li valida con lo schema e applica le regole di completezza; dice il livello raggiunto. Controlla anche un catalogo del dominio o una scheda API |
| [test_scheda_lint.py](test_scheda_lint.py) | Test del lint: rompono la scheda di riferimento (Gestione solleciti), un suo file finto o il catalogo in un punto e verificano che il lint lo trovi |

## Uso

```powershell
python Processi\Strumenti\scheda_lint.py Processi\Schede\GestioneSolleciti\GestioneSolleciti.scheda.md
python Processi\Strumenti\scheda_lint.py <file> --json      # per un agente o una pipeline
python Processi\Strumenti\scheda_lint.py <file> --sign "Nome Cognome"   # firma (solo se non ci sono violazioni fino a L5)
python Processi\Strumenti\scheda_lint.py <file> --export-scenarios <file.json>   # scenari eseguibili e strumenti finti per l'oracolo
python Processi\Strumenti\scheda_lint.py <file> --export-manual-guide <file.md>   # guida alla prova manuale (dati finti, esiti, scenari)
python Processi\Strumenti\scheda_lint.py Processi\Cataloghi\credito\catalogo.md   # catalogo del dominio (regole K)
python Processi\Strumenti\scheda_lint.py Processi\Cataloghi\credito\api\<id>.api.md   # scheda API (regole A)
python -m unittest Processi\Strumenti\test_scheda_lint.py   # test del lint
```

## Firma

Firmare vuol dire che chi conosce il processo approva la scheda come base per lo sviluppo. `--sign` scrive nel blocco `meta`: `status: pronta`, `signed_by`, `signed_at` (oggi), `signed_version` (la `version` della scheda) e `signed_hash`, un'**impronta del contenuto**. Rifiuta di firmare una scheda con violazioni fino a L5; le regole di L6 (uso reale) non servono per firmare.

L'impronta copre ciò che la generazione e l'oracolo leggono: tutti i blocchi strutturati (il blocco `meta` senza i campi di stato: `status`, `level`, `date` e quelli della firma), i file del pacchetto `instructions/` e i file finti di `mock/`. Le parti narrative in Markdown e il disegno Mermaid ne restano fuori.

La firma si rompe, e il lint torna a L4 chiedendo di rifirmare, quando:
- cambia un blocco strutturato (un nodo, un arco, una regola, uno scenario…);
- cambia un file di istruzioni o un file finto;
- cambia `version` senza una firma nuova.

Requisiti: Python 3.11+, `pyyaml`; `jsonschema` per il controllo dello schema (senza, lo salta con un avviso).

Uscita: una riga per regola con l'esito e, sotto, ogni violazione (`errore` o `avviso`) con la voce della scheda. Codice di uscita 0 se il livello dichiarato in `meta.level` è raggiunto, 1 se no, 2 se il file non si legge.

## Esportazione degli scenari

`--export-scenarios` scrive un JSON con `default_capabilities`, `platform_agents`, `test_hooks`, `mocks` (i file finti del pacchetto, per nome dello strumento) e gli scenari eseguibili, con le fixture già risolte: una risposta di modello diventa il testo finale (parametri sostituiti), una proposta del nodo R diventa l'oggetto completo. Gli scenari con `executable: false` restano fuori. È l'unico ingresso dell'oracolo: l'oracolo non legge la scheda né il Markdown.

## Guida alla prova manuale

`--export-manual-guide` scrive in Markdown la guida per chi prova la capability a mano (Gradio e portale) con i dati finti: come si sceglie la capability (descrittore), i dati dei finti (chiavi e risposte), la sezione «Dati dimostrativi» della scheda copiata com'è, gli esiti possibili con il loro testo, e una riga per scenario con ciò che l'operatore scrive o clicca, ciò che il test fa rispondere al modello e al nodo R, l'esito atteso e **come si può provare**: «a mano» (con la nota che l'esito vale se il modello vero legge come quello del test), «non a mano» (il test comanda il finto o l'orologio, o simula una risposta non valida del modello), «solo modello vero o test automatici» (`executable: false`). Non usa nessun modello: è un'esportazione, come le altre, e il file generato non si modifica a mano. Le parti comuni a tutte le capability (limiti dell'ambiente, instradamento, dove guardare) stanno nel documento del progetto che usa la guida (`Docs/NetaCreditAgent-ProvaManuale.md` nel repository del backend).

## Regole e livelli

| Livello | Regole |
|---|---|
| L2 Grafo | SCHEMA, R1 nodi completi, R2 ogni esito ha un arco, R3 cicli con limite o con un H, R4 E dopo un H `approval` con lo stesso tool, R10 stati finali con testo, R14 H con tipo e scadenza, R16 esiti non booleani, R17 riferimenti esistenti |
| L3 Contratti | R5 tool di E distruttivo e di R in sola lettura, R6 idempotenza e rivalidazione di E, R7 verificatore, tentativi e contratto di I, R8 limiti e contratto di R, R9 fascicolo con fonte e lettore, R11 strumenti con firma, stato dell'API vera e riferimento (catalogo, scheda API o domanda aperta), R21 descrittore per l'aggancio alla piattaforma, R22 ogni strumento di dominio ha il suo finto in `mock/`, coerente con la firma (anche la lettura per elenco di chiavi: `each`, `whole`, `omit`, `common`, formalismo §5.2), R25 ogni finale che chiede dati dichiara `asks_input` (nodo I, prefissi dei testi) e il nodo I i suoi `slots` (regola comune C1); con `meta.input_requests_declared: true` (schede nuove) ogni finale dichiara `asks_input` o `asks_input: none`, R27 ogni nodo ha il suo passo per la chat nel blocco `steps` (codice, tipo, nomi e note it/en) e ogni H il suo passo di attesa (regola comune C3), R28 ogni risposta conclusa che non chiede dati dichiara `follow_up` (nodo I, prefissi, testo nella cronologia) oppure `follow_up: none` con `meta.follow_ups_declared: true`, R29 (L4) ogni risposta che si può seguire ha uno scenario `covers.follow_up` eseguibile con due turni (regola comune C4), R30 la capability dà i testi suoi delle conversazioni (`texts.<lingua>.example_message`, `nothing_done`) e usa solo avvisi noti (regola comune C5), R31 ogni nodo I dichiara le fonti `message` e `history_table` e un verificatore di provenienza (`…-not-in-message`, `…-not-in-sources`; regola comune C6), R32 (L4) gli scenari provano i comportamenti colloquiali con `covers.conversation` (risposta non capita, testo che non conferma, risposta superata, attesa scaduta, riga di una tabella dell'analisi); R30-R32 sono errori con `meta.conversation_declared: true` (schede nuove), avvisi per le schede nate prima, R33 `meta.agent` è il codice di un agente del portale (`<Nome>_Agent`), non il nome della capability né il segnaposto `Vertical_Agent` del modello |
| L4 Regole e casi | R12 ogni esito ha uno scenario, R15 ogni regola di business ha tipo, posizione, fonte e scenario, R19 scenari eseguibili (vocabolario del [formalismo](../Scheda-Capability.md) §5.1, passo `mock` e attesa `writes` sugli strumenti finti) o non eseguibili con un motivo, R20 ogni vincolo ha scenari che lo violano (`violated_in`), R26 ogni finale che chiede dati ha uno scenario di continuazione (`covers.continuation`) eseguibile con almeno due turni dell'operatore |
| L5 Pronta per la generazione | R13 nessuna domanda aperta che blocca la generazione, R18 scheda firmata, in stato `pronta`, con versione e impronta uguali a quelle firmate |
| L6 Pronta per l'uso reale | R23 ogni strumento di dominio è `existing` e ha nel catalogo una voce `available` e `verified` con lo stesso tipo e gli stessi campi, R24 nessuna domanda aperta che blocca l'uso reale |

Catalogo del dominio: K1 forma delle voci, K2 id unici e scheda API per ogni voce `in-change` o `planned`. Scheda API: A1 forma, A2 id uguale al nome del file e voce del catalogo che la cita (`planned` per `new`, `in-change` per `change`), A3 le schede di capability di `requested_by` esistono e il loro strumento cita la scheda API; il file di `examples` esiste.

Un livello è raggiunto quando le sue regole e quelle dei livelli sotto non hanno errori. Gli avvisi non bloccano (per esempio uno scenario senza test, un ciclo con giri massimi ma senza destinazione al limite).

## Cosa il lint non controlla

- Che le regole di business siano **giuste**: controlla che siano scritte, posizionate e provate, non il loro contenuto.
- Che i testi e le istruzioni siano chiari: è il lavoro della revisione dell'analista.
- La coerenza tra gli schemi dei dati e gli ingressi/uscite dei nodi oltre al nome (prossimo passo, quando gli schemi saranno JSON Schema veri).
