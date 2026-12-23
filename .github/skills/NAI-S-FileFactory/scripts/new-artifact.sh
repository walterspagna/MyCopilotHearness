#!/usr/bin/env bash
# Crea in modo atomico un artefatto NAI vuoto con nome univoco e ne stampa il percorso relativo.
# Uso: new-artifact.sh Report <Slug>
#      new-artifact.sh Spec <Slug> <OpId> <operation_name>
#      new-artifact.sh Capability <Slug> <CapabilityName> [update]
#        crea Processi/Schede/<Name>/ con una <Name>.scheda.md vuota più instructions/ e mock/; stampa il percorso della scheda
#        exit 5 (nulla viene toccato) se la cartella esiste già; con il 4° argomento "update" riusa invece il pacchetto esistente
set -euo pipefail
KIND="${1:-}"; SLUG="${2:-}"; OPID="${3:-}"; NAME="${4:-}"
[[ "$KIND" == "Report" || "$KIND" == "Spec" || "$KIND" == "Capability" ]] || { echo "Kind deve essere Report|Spec|Capability" >&2; exit 2; }
[[ "$SLUG" =~ ^[A-Za-z0-9]{1,40}$ ]] || { echo "Slug '$SLUG' non valido" >&2; exit 2; }
if [[ "$KIND" == "Spec" ]]; then
  [[ "$OPID" =~ ^OP[0-9]{4}$ ]] || { echo "OpId '$OPID' non valido" >&2; exit 2; }
  [[ "$NAME" =~ ^[a-z][a-z0-9_]{2,80}$ ]] || { echo "Name '$NAME' non valido" >&2; exit 2; }
fi
if [[ "$KIND" == "Capability" ]]; then
  UPDATE="$NAME"; NAME="$OPID"   # il terzo argomento è il nome della capability, il quarto è l'eventuale "update"
  [[ "$NAME" =~ ^[A-Za-z][A-Za-z0-9]{2,60}$ ]] || { echo "Name '$NAME' non valido (nome della capability in PascalCase)" >&2; exit 2; }
  # Il pacchetto vive dove lo legge l'agente di sviluppo: Processi/Schede/<Name>/ (nessun timestamp, la scheda porta con sé la propria versione)
  PKG="Processi/Schede/$NAME"
  if [[ -e "$PKG" ]]; then
    [[ "$UPDATE" == "update" ]] || { echo "La cartella della capability esiste già: $PKG (nulla è stato toccato). Chiedi all'utente: aggiornare sul posto (4° argomento 'update') o scegliere un altro nome." >&2; exit 5; }
    mkdir -p "$PKG/instructions" "$PKG/mock"; [[ -e "$PKG/$NAME.scheda.md" ]] || : > "$PKG/$NAME.scheda.md"
    echo "$PKG/$NAME.scheda.md"; exit 0
  fi
  [[ "$UPDATE" != "update" ]] || { echo "Cartella della capability non trovata: $PKG (update richiede un pacchetto esistente)" >&2; exit 5; }
  mkdir -p "Processi/Schede"
  if mkdir "$PKG" 2>/dev/null; then   # mkdir senza -p fallisce se esiste => creazione atomica create-new
    mkdir "$PKG/instructions" "$PKG/mock"
    : > "$PKG/$NAME.scheda.md"
    echo "$PKG/$NAME.scheda.md"; exit 0
  fi
  echo "La cartella della capability esiste già: $PKG" >&2; exit 5
fi
OUT="Processi/Analisi/Output/$SLUG"; mkdir -p "$OUT"
NS=$(date +%N); TS="$(date +%Y%m%d%H%M%S)${NS:0:7}"
if [[ "$KIND" == "Report" ]]; then STEM="NAI-Report_${SLUG}_${TS}"; else STEM="NAI-Spec_${OPID}_${NAME}_${TS}"; fi
FILE="$STEM.md"
set -o noclobber
for i in $(seq 1 99); do
  if { : > "$OUT/$FILE"; } 2>/dev/null; then echo "$OUT/$FILE"; exit 0; fi   # noclobber => create-new atomico
  FILE=$(printf '%s_%02d.md' "$STEM" "$i")
done
echo "Troppe collisioni" >&2; exit 4
