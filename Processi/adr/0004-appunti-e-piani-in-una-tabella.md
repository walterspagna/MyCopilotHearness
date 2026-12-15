# ADR 0004 – Una tabella per appunti e piani, condivisione dichiarata (pubblica e importa)

- Stato: accettata
- Data: 09/12/2026
- Integra: [0003](0003-scheletro-netacreditagent.md) (sostituisce la parte sulle «tabelle dedicate» `NAI_<AGENTE>_NOTE` e `NAI_<AGENTE>_PLAN`)

## Contesto

Il nodo R ha bisogno di appunti (testo libero del modello) e di un piano (documento scritto dal codice). Più agenti verticali e più nodi R per capability useranno lo stesso meccanismo. Si voleva sapere se bastasse una tabella sola e come fare condividere gli appunti tra nodi senza far crescere i token: ogni appunto elencato nel prompt costa token a ogni passo del ciclo, e il testo letto con `note_read` resta nel contesto fino alla fine.

## Decisione

1. **Una tabella** per appunti e piani, `NAI_NETACREDIT_WORKSPACE` oggi (nome generico `NAI_AGENT_WORKSPACE` dopo la promozione in `AI.Framework`), con le colonne: tenant, utente, `SCOPE_TYPE` (`conversation` o `run`), `SCOPE_KEY`, `AGENT`, `NODE`, `KIND` (`note` o `plan`), `NAME`, `CONTENT` (testo, mai `jsonb`), dimensione, `READ_ONLY`, `PUBLISHED`, `SOURCE_NODE`, date e scadenza. Chiave unica su (tenant, utente, scope, agente, nodo, tipo, nome). I tool `note_*` toccano solo `KIND='note'` del proprio nodo: il piano non è raggiungibile dal modello.
2. **Un nodo vede i suoi appunti e nient'altro.** Un appunto di un altro nodo arriva solo come **copia di sola lettura**, fatta dal codice prima dell'avvio del nodo, se vale entrambe:
   - lo scrittore dichiara nella definizione del nodo i nomi che **pubblica** (`Publishes`); il flag `PUBLISHED` lo imposta il codice quando l'appunto è scritto, mai il modello;
   - il lettore dichiara nella sua definizione quali coppie (nodo, nome) **importa** (`ImportedNotes`, al massimo 10), eventualmente con un altro nome per la copia.
3. La copia è un'istantanea (si rifà a ogni avvio del nodo), è marcata `READ_ONLY` con `SOURCE_NODE`, non sovrascrive mai un appunto del lettore, conta nelle quote del lettore e non si può scrivere, aggiungere né cancellare dal modello. Lo stesso agente, la stessa conversazione, lo stesso utente e lo stesso tenant: nient'altro è importabile, e «non pubblicato» e «inesistente» non si distinguono.
4. **Controllo dei token**: nel prompt compaiono al massimo `MaxNotesInPrompt` (10) appunti, prima gli importati e poi i più recenti, con il conteggio degli altri; il contenuto non entra mai da solo nel prompt; la lettura resta troncata e il budget del nodo è un limite duro.
5. **Tra agenti** (capability diverse, agenti diversi) il passaggio lo scrive il codice del processo, non il modello; non esiste un livello condiviso in cui scrive chiunque. La memoria per utente di lunga durata è esclusa (privacy).
6. **Dove vive**: la tabella è di NetaCreditAgent finché c'è un solo agente (migration `InitialNetaCreditWorkspace`, mai applicata). La promozione in `AI.Framework` (le API sono congelate dall'ADR-NAS-0009) la porterà in una libreria condivisa con lo stesso schema, rinominando la tabella; gli appunti scadono dopo 24 ore e non c'è nulla da migrare. Il TestReasonAgent non cambia (ha `NAI_REASON_NOTE`) e si allinea alla promozione.

## Alternative scartate

- **Pool condiviso (flag `SHARED` sullo scrittore)**: ogni nodo vede tutto il pool, anche i nuovi senza che nessuno lo decida; l'elenco nel prompt cresce con i nodi. Ritirato.
- **Solo import dichiarato dal lettore, senza pubblicazione**: lo scrittore non può proteggere gli appunti di lavoro. Si tiene la pubblicazione.
- **Lettura diretta degli appunti altrui con un parametro del tool**: il modello potrebbe nominare un proprietario. Esclusa.

## Conseguenze

- Una sola migration e una sola pulizia dei record scaduti; più agenti convivono con `AGENT` nella chiave.
- Il processo documenta, per ogni nodo R, cosa pubblica e cosa importa (nella scheda del processo).
- Con un solo nodo R, come oggi, nessuna dichiarazione è usata e il comportamento non cambia.

## Rimandato alla promozione in libreria

Una **riga di titolo** per ogni appunto (parametro `title` di `note_write` e `note_append`, colonna `TITLE`, mostrata nell'elenco del prompt) permetterebbe al modello di decidere senza leggere, e quindi di risparmiare token con molti appunti. Con un solo nodo R il guadagno è marginale: si fa con la promozione in `AI.Framework`, dove lo schema si cambia comunque una volta sola (decisione di Walter, 09/12/2026).
