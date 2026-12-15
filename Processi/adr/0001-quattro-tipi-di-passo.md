# ADR 0001 – Quattro tipi di passo (D, R, H, E) e scheletro accanto a TestReasonAgent

- Stato: accettata, integrata da [0002](0002-tipo-di-passo-i-e-fonti-non-fidate.md) (i tipi di passo diventano cinque con **I**, interpretazione)
- Data: 07/12/2026

## Contesto

Gli operatori di back-office seguono una mappa di passi: raccolgono informazioni con le API del prodotto, le appuntano, verificano e, a volte, eseguono un'azione dispositiva. Si vuole un agente che li aiuti in chat, con parti libere guidate dall'AI e parti controllate nel codice. Esistono già il nodo di ragionamento (TestReasonAgent) e il motore dei workflow con attesa dell'utente (`AI.Framework.Agents.Workflows`).

## Decisione

1. Il processo è un workflow MAF i cui nodi sono di quattro tipi: **D** (deterministico), **R** (ragionamento in sola lettura), **H** (umano) ed **E** (effetto). Regole in [Principi](../Principi.md) e [Catalogo-Passi](../Catalogo-Passi.md).
2. La sequenza dei passi è nel grafo (codice), non in un prompt; il modello non decide i passi e non scrive mai.
3. Il nodo R produce un output tipizzato validato dal codice; il passaggio di consegne usa l'output e il fascicolo del caso nel checkpoint, non gli appunti.
4. Un effetto parte solo da una proposta approvata (versione confermata), tramite API o servizi del prodotto, idempotente e rivalidato.
5. Lo scheletro nasce **accanto a TestReasonAgent** come progetto in `Agents/`; `Reasoning/` si promuove in `AI.Framework` solo a prova riuscita.
6. Il codice vive nel repository NETAOS-NETAASSISTANT-BACKEND; in MyCopilotHearness restano design, schede e, più avanti, gli agenti dell'harness.

## Conseguenze

- Il TestReasonAgent va esteso (output tipizzato, limiti per nodo, esito instradabile) prima di fare da nodo; durante la prova nessuna libreria esistente cambia.
- Serve un fascicolo del caso con provenienza e un audit delle conferme.
- Ogni processo parte da una scheda compilata con un operatore, e da una fase in ombra prima di un effetto.

## Alternative scartate

- **Un unico agente che segue il processo da prompt**: il modello potrebbe saltare verifiche e comporre parametri di effetti; non controllabile.
- **Chiamare `reason_get_answer` come tool MCP da un passo del workflow**: restituisce testo libero, senza output tipizzato né controllo dei limiti per nodo; resta una possibilità solo per il caso tra server diversi.
- **Creare subito la libreria `AI.Framework.Agents.*`**: promuove un'astrazione prima della prova.
