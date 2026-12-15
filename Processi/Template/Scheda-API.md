# Scheda API – <titolo>

> Modello. Copiarlo in `Processi/Cataloghi/<dominio>/api/<id>.api.md`, con `<id>` uguale al campo `id`. Formato e regole: [formalismo](../Scheda-Capability.md) §10. La voce del catalogo che la cita (`api_card: <id>`) è `planned` per un'API nuova, `in-change` per una da cambiare.

## Perché serve

Quale capability la chiede, per fare cosa, e cosa manca oggi (una o due frasi per chi la realizzerà, senza gergo della capability).

```yaml api:card
id: <dominio>.<area>.<nome>
status: new                          # new | change
title: <cosa fa, in una riga>
requested_by:
  - { capability: <NomeCapability>, tool: <nome dello strumento nella scheda>, card: ../../../Schede/<Capability>/<Capability>.scheda.md }
purpose: <a cosa serve nel processo dell'operatore>
kind: read                           # read | write
# destructive: true                  # per una scrittura
# idempotency: <come si comporta con una chiamata ripetuta>   # per una scrittura
in:  { <campo>: <tipo> }
out: { <campo>: <tipo> }
errors: [ "<caso>: <risposta>" ]
identity: tenant e utente dal token validato; nessun parametro di identità
pii: <dati personali che porta e dove possono andare>
# change: { of: <id della voce del catalogo>, what: <cosa cambia> }   # per status change
examples: ../../../Schede/<Capability>/mock/<strumento>.mock.yaml       # i dati inventati del finto sono già esempi
acceptance:
  - <cosa deve valere perché la capability passi dal finto al vero>
open:
  - <domanda per chi la realizza>
```
