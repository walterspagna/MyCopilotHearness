# Cataloghi delle API per dominio

Un catalogo per dominio dati: le API del prodotto che le capability possono usare come strumenti di dominio, con firma, stato e provenienza. È condiviso tra le capability del dominio; la scheda di capability lo indica in `meta.domain_catalog` e ne cita le voci per id. Formato e regole: [formalismo](../Scheda-Capability.md) §10.

```
<dominio>/
├── catalogo.md          # blocco yaml catalogo:apis, una voce per API
└── api/<id>.api.md      # scheda di una API da fare (planned) o da cambiare (in-change), blocco yaml api:card
```

| Dominio | Catalogo | Voci |
|---|---|---|
| Credito | [credito/catalogo.md](credito/catalogo.md) | 8 (rateizzazione, riscontri di un documento, solleciti, promesse e piani dei soggetti, da specifica, non verificate) |

**Chi lo aggiorna.** L'agente di analisi lo legge per capire se uno strumento esiste già e scrive una scheda API per ogni strumento `change` o `new` (modello: [Template/Scheda-API.md](../Template/Scheda-API.md)); chi realizza o verifica un'API aggiorna la voce (`available`, poi `verified: true` dopo il confronto con l'endpoint reale).

**Controllo:** `python Processi\Strumenti\scheda_lint.py Processi\Cataloghi\<dominio>\catalogo.md` e, per una scheda API, `... api\<id>.api.md`.

**Da non confondere con il catalogo delle operazioni NAI.** `Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md` (harness di analisi NAI, vedi [Processi/Analisi/Readme.md](../Analisi/Readme.md)) elenca le operazioni **trovate nel codice** (`CodeBase/`, con evidenza `file:riga` e ciclo di vita `verified` / `to_implement` / `doubtful`); i cataloghi di questa cartella elencano le **API di prodotto per dominio** usate dalle schede come strumenti. Sono complementari e restano separati: nella scheda `tools[].api` è l'`OPnnnn` del catalogo NAI e `meta.domain_catalog` punta al catalogo del dominio.
