#!/usr/bin/env bash
# Riserva i prossimi ID di operazione OPnnnn. Gli ID non vengono mai riusati.
# Uso: bash next-operation-id.sh [count]   (esegui dalla radice dell'harness)
set -euo pipefail
COUNT="${1:-1}"; [[ "$COUNT" =~ ^[0-9]+$ && "$COUNT" -ge 1 ]] || { echo "count deve essere >=1" >&2; exit 2; }
CAT="Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.md"; CNT="Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.counter"; LOCK="Processi/Analisi/KnowledgeBase/NAI-OperationCatalog.lock"
[[ -f "$CAT" ]] || { echo "Catalogo non trovato: $CAT (esegui dalla radice dell'harness)" >&2; exit 3; }
for i in $(seq 1 50); do
  if ( set -o noclobber; echo $$ > "$LOCK" ) 2>/dev/null; then break; fi
  [[ $i -eq 50 ]] && { echo "Catalogo bloccato ($LOCK). Rimuovilo se è obsoleto." >&2; exit 4; }
  sleep 0.2
done
trap 'rm -f "$LOCK"' EXIT
LAST=$(cat "$CNT" 2>/dev/null || echo 0); LAST=$((10#${LAST//[^0-9]/}+0))
MAXCAT=$(grep -oE '\|[ ]*OP[0-9]{4}[ ]*\|' "$CAT" | grep -oE '[0-9]{4}' | sort -n | tail -1 || true)
MAXCAT=$((10#${MAXCAT:-0}))
(( MAXCAT > LAST )) && LAST=$MAXCAT
for _ in $(seq 1 "$COUNT"); do LAST=$((LAST+1)); printf 'OP%04d\n' "$LAST"; done
echo "$LAST" > "$CNT"
