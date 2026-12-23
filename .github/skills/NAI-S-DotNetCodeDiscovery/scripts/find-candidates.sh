#!/usr/bin/env bash
# Elenca le operazioni candidate in CodeBase/ (classi che corrispondono a un pattern di nome e relativi metodi pubblici).
# Uso: bash find-candidates.sh <out.tsv> [classRegex] [codeBaseDir]
#   classRegex predefinita: (Manager|Controller|Service)$   (estendila con i pattern di Processi/Analisi/KnowledgeBase/NAI-CodePatterns.md)
# Colonne TSV dell'output: Kind  Namespace  Class  Method  HttpVerb  Route  Signature  File  Line
# Sola lettura: non modifica mai CodeBase.
set -euo pipefail
OUT="${1:?file di output obbligatorio}"
CLASS_RE="${2:-(Manager|Controller|Service)\$}"
CB="${3:-CodeBase}"
[[ -d "$CB" ]] || { echo "Cartella CodeBase non trovata: $CB" >&2; exit 2; }
mkdir -p "$(dirname "$OUT")"
printf 'Kind\tNamespace\tClass\tMethod\tHttpVerb\tRoute\tSignature\tFile\tLine\n' > "$OUT"

find "$CB" -type f -name '*.cs' \
  ! -path '*/bin/*' ! -path '*/obj/*' ! -path '*/Migrations/*' ! -name '*.Designer.cs' ! -name '*.g.cs' -print0 |
while IFS= read -r -d '' f; do
  awk -v FILE="$f" -v CRE="$CLASS_RE" -F'\n' '
    function kind(c){ if (c ~ /Controller$/) return "API"; if (c ~ /Manager$/) return "Manager"; if (c ~ /Service$/) return "Service"; return "Other" }
    function attrval(s,   m){ if (match(s, /\("[^"]*"/)) { m=substr(s,RSTART+2,RLENGTH-3); return m } return "" }
    function trim(s){ gsub(/^[ \t]+|[ \t]+$/,"",s); gsub(/\t/," ",s); return s }
    BEGIN{ ns=""; cls=""; croute=""; verb=""; mroute=""; pendRoute="" }
    {
      line=$0
      if (line ~ /^[ \t]*\/\//) next
      if (match(line, /^[ \t]*namespace[ \t]+[A-Za-z0-9_.]+/)) { s=substr(line,RSTART,RLENGTH); sub(/^[ \t]*namespace[ \t]+/,"",s); ns=s; next }
      if (line ~ /^[ \t]*\[Route\(/ ) { pendRoute=attrval(line) }
      if (match(line, /\[Http(Get|Post|Put|Delete|Patch)/)) { v=substr(line,RSTART+5,RLENGTH-5); verb=toupper(v); mroute=attrval(substr(line,RSTART)) ; next }
      if (match(line, /(^|[ \t])(class|interface)[ \t]+[A-Za-z0-9_]+/)) {
        s=substr(line,RSTART,RLENGTH); sub(/.*(class|interface)[ \t]+/,"",s)
        if (line ~ /interface[ \t]/) { cls=""; pendRoute=""; next }
        cls=s; croute=pendRoute; pendRoute=""; verb=""; mroute=""; next
      }
      if (cls != "" && cls ~ CRE && match(line, /^[ \t]*public[ \t]+[^=;]*[ \t]+[A-Za-z0-9_]+[ \t]*(<[^>]*>)?[ \t]*\(/)) {
        if (line ~ /[ \t](class|interface|struct|record|enum)[ \t]/) next
        sig=trim(line); m=sig; sub(/[ \t]*(<[^>]*>)?[ \t]*\(.*/,"",m); n=split(m,parts,/[ \t]+/); meth=parts[n]
        if (meth == cls) { verb=""; mroute=""; next }   # costruttore
        r=mroute; if (croute != "") r = (r=="" ? croute : croute "/" r)
        gsub(/\[controller\]/, tolower(substr(cls,1,length(cls)-10)), r)
        printf "%s\t%s\t%s\t%s\t%s\t%s\t%s\t%s\t%d\n", kind(cls), ns, cls, meth, verb, r, substr(sig,1,200), FILE, NR
        verb=""; mroute=""
      }
    }' "$f" >> "$OUT"
done
echo "Candidati: $(( $(wc -l < "$OUT") - 1 )) -> $OUT"
