# ADR 0005 – Scheda di capability strutturata e due agenti (analisi e sviluppo)

- Stato: proposta
- Data: 11/12/2026
- Integra: [0001](0001-quattro-tipi-di-passo.md), [0002](0002-tipo-di-passo-i-e-fonti-non-fidate.md)

## Contesto

Si vuole una batteria di agenti verticali, ciascuno con più capability che sostituiscono ciò che l'operatore fa oggi muovendosi tra le maschere del front-end. Scrivere ogni capability a mano è lento e il metodo è ormai chiaro dal caso NetaCredit (scheda → contratti → esecutori → grafo → MCP → portale → test → documenti). La scheda in forma libera non basta: un programma non può controllarla e un agente di sviluppo non può leggerla in modo affidabile.

## Decisione

1. La **scheda di capability** è un file strutturato ([formalismo](../Scheda-Capability.md)): parti narrative in Markdown e blocchi YAML etichettati per nodi, archi, fascicolo, strumenti, testi, regole e scenari, validati da uno schema e da regole di completezza (il lint).
2. Due agenti con un solo contratto, la scheda:
   - **NAI_Analysis_Agent**: intervista un analista a passi e porta la scheda da L0 a L5, senza mai inventare dati di business («da chiarire» nelle domande aperte). **Raccoglie e scrive le regole di business**, nel registro della scheda e nei file `.md` dei nodi I e R;
   - **NAI_Development_Agent**: parte da una scheda L5 e genera a passi il codice, i test e i documenti, con build, test e un punto di controllo a ogni passo. **Non definisce regole di business**: copia i `.md` dell'analisi, scrive la cornice tecnica e realizza nei nodi D i vincoli che la scheda dichiara.
3. **Ciò che si può fare con uno strumento deterministico non lo fa il modello**: lint, validazione degli schemi, generazione dei tipi dagli schemi, registrazione e snapshot.
4. **Prima si generalizza, poi si genera**: l'agente di sviluppo parte solo dopo che sono chiusi i gap sul ramo portale generalizzato (16) e sulla promozione del nodo R (15); altrimenti moltiplicherebbe le copie.
5. Il codice generato è una **prima versione**: revisione e collaudo come per il codice scritto a mano. Banco di prova: rigenerare NetaCredit dalla sua scheda e confrontare.

## Alternative scartate

- **Un solo agente che intervista e scrive il codice**: manca il punto di controllo tra «cosa» e «come», e una scheda mai firmata non è un contratto.
- **Scheda in testo libero**: non controllabile; gli errori emergono in sviluppo, tardi.
- **Codice prima, documentazione dopo**: ripete la situazione in cui il significato dei passi sta solo nel codice.
- **Un nuovo tipo di nodo per ogni caso**: i cinque tipi reggono; le esigenze nuove (dati, attesa, cicli, composizione) sono varianti di H o costrutti sopra i nodi, da aggiungere al primo caso che le richiede.

## Conseguenze

- La scheda diventa il documento più importante: va versionata, rivista e firmata.
- Va scritto uno schema JSON della scheda e un lint; senza, il processo a livelli non si può controllare.
- Servono tre flussi reali di prova, diversi tra loro, per verificare che i cinque tipi e il formalismo reggano.
- Restano aperti i limiti del motore (più scritture in un run, attese lunghe) e le istruzioni per tenant (gap 17 e 18 del repository).
