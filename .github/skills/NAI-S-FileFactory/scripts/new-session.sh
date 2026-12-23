#!/usr/bin/env bash
# Crea una nuova sessione NAI. Uso: bash .github/skills/NAI-S-FileFactory/scripts/new-session.sh <Slug>
set -euo pipefail
SLUG="${1:-}"
[[ "$SLUG" =~ ^[A-Za-z0-9]{1,40}$ ]] || { echo "Slug '$SLUG' non valido (atteso ^[A-Za-z0-9]{1,40}\$)" >&2; exit 2; }
TEMPLATE=".github/skills/NAI-S-FileFactory/templates/state.template.json"
[[ -f "$TEMPLATE" ]] || { echo "Esegui dalla radice dell'harness: modello non trovato ($TEMPLATE)" >&2; exit 3; }

mkdir -p Processi/Analisi/WorkFile "Processi/Analisi/Output/$SLUG"
NS=$(date +%N); TS="$(date +%Y%m%d%H%M%S)${NS:0:7}"
BASE="${SLUG}_${TS}"; ID="$BASE"
for i in $(seq 1 99); do
  if mkdir "Processi/Analisi/WorkFile/$ID" 2>/dev/null; then break; fi   # mkdir è atomico
  [[ $i -eq 99 ]] && { echo "Troppe collisioni" >&2; exit 4; }
  ID=$(printf '%s_%02d' "$BASE" "$i")
done
CREATED=$(date +%Y-%m-%dT%H:%M:%S%z)
sed -e "s/__SESSION_ID__/$ID/" -e "s/__SLUG__/$SLUG/" -e "s/__CREATED_AT__/$CREATED/" "$TEMPLATE" > "Processi/Analisi/WorkFile/$ID/state.json"
echo "SessionId=$ID"
echo "StateFile=Processi/Analisi/WorkFile/$ID/state.json"
echo "OutputDir=Processi/Analisi/Output/$SLUG"
