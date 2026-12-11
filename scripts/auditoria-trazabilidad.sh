#!/usr/bin/env bash
# =============================================================================
# SENSE — Auditoría de trazabilidad de los Pull Requests integrados
# RFC relacionado: RFC-018 · Reglas: CONTRIBUTING.md (RFC-009)
#
# Revisa cada PR integrado en develop, main y release/* y comprueba:
#   RFC     el título o la descripción citan una RFC (RFC-NNN)
#   ISSUE   la descripción enlaza un Issue (Closes/Fixes/Resolves/Refs #N o "Issue: ... #N")
#   RAMA    la rama sigue feature|fix|docs|release/SENSE-XX-descripcion o release/X.Y.Z
#
# Uso:
#   scripts/auditoria-trazabilidad.sh                  # obtiene los PR con gh (requiere gh auth login)
#   scripts/auditoria-trazabilidad.sh --tsv prs.tsv    # analiza un archivo ya descargado
#   scripts/auditoria-trazabilidad.sh --estricto       # termina con código 1 si algún PR no cita una RFC
#
# Formato del TSV (una línea por PR, separado por tabuladores):
#   numero  base  rama  autor  fecha_merge  tiene_rfc(si|no)  enlaza_issue(si|no)  titulo
# =============================================================================
set -euo pipefail

REPO="${SENSE_REPO:-rachelitab2/SENSE}"
TSV=""
ESTRICTO=0

while [ $# -gt 0 ]; do
  case "$1" in
    --tsv) TSV="${2:?Falta la ruta del archivo TSV}"; shift 2 ;;
    --estricto) ESTRICTO=1; shift ;;
    -h|--help) sed -n '2,19p' "$0"; exit 0 ;;
    *) echo "Opción desconocida: $1" >&2; exit 2 ;;
  esac
done

obtener_con_gh() {
  if ! command -v gh > /dev/null 2>&1; then
    echo "No se encontró gh. Instálalo o usa --tsv." >&2
    exit 2
  fi
  # Ramas que forman parte de una versión: develop, main y release/* (congelamiento, RFC-017)
  gh pr list --repo "$REPO" --state merged --limit 500 \
      --json number,baseRefName,headRefName,author,mergedAt,title,body \
      --jq '.[] | select(.baseRefName | test("^(develop|main|release/)")) | [
        .number,
        .baseRefName,
        .headRefName,
        .author.login,
        .mergedAt[0:10],
        (if ((.title + " " + (.body // "")) | test("RFC-[0-9]{3}")) then "si" else "no" end),
        (if ((.body // "") | test("(?i)(\\b(close[sd]?|fix(e[sd])?|resolve[sd]?|refs?)\\s+#[0-9]+|\\bissues?\\s*:[^\\n]*#[0-9]+)")) then "si" else "no" end),
        (.title | gsub("[\t\r\n]"; " "))
      ] | @tsv' | sort -n
}

if [ -n "$TSV" ]; then
  datos=$(cat "$TSV")
else
  datos=$(obtener_con_gh)
fi

if [ -z "$datos" ]; then
  echo "No hay Pull Requests integrados que auditar." >&2
  exit 2
fi

printf '%s\n' "$datos" | sort -t $'\t' -k1,1n | awk -F '\t' -v estricto="$ESTRICTO" -v repo="$REPO" '
  function marca(v) { return v == "si" ? "ok" : "FALTA" }
  BEGIN {
    printf "Auditoría de trazabilidad — %s\n\n", repo
    printf "%-5s %-14s %-6s %-6s %-6s %-11s %s\n", "PR", "Base", "RFC", "Issue", "Rama", "Integrado", "Título"
    printf "%-5s %-14s %-6s %-6s %-6s %-11s %s\n", "----", "-------------", "-----", "-----", "-----", "----------", "------"
  }
  {
    total++
    rama_ok = ($3 ~ /^(feature|fix|docs|release)\/SENSE-[0-9]+-/ || $3 ~ /^release\/[0-9]+\.[0-9]+\.[0-9]+$/)
    if ($6 != "si") { sin_rfc++; lista_rfc = lista_rfc " #" $1 }
    if ($7 != "si") { sin_issue++ }
    if (!rama_ok) { rama_mal++ }
    if ($2 == "main") { a_main++ }
    if ($2 ~ /^release\//) { a_release++ }
    titulo = length($8) > 70 ? substr($8, 1, 67) "..." : $8
    printf "#%-4s %-14s %-6s %-6s %-6s %-11s %s\n", $1, $2, marca($6), marca($7), (rama_ok ? "ok" : "FALTA"), $5, titulo
  }
  END {
    printf "\nResumen\n"
    printf "  PR integrados:                     %d (%d en main, %d en release/*)\n", total, a_main, a_release
    printf "  Citan una RFC:                     %d de %d\n", total - sin_rfc, total
    printf "  Enlazan un Issue:                  %d de %d\n", total - sin_issue, total
    printf "  Rama con la convención de RFC-009: %d de %d\n", total - rama_mal, total
    if (sin_rfc > 0) {
      printf "\nPR sin RFC:%s\n", lista_rfc
      printf "Cada uno debe justificarse en el informe de SCM o regularizarse con una RFC retroactiva.\n"
      if (estricto) exit 1
    }
  }
'
