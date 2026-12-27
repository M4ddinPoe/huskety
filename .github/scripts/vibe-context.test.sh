#!/usr/bin/env bash
# Test fuer vibe-context.sh mit nachgestelltem gh: Issue-Suche, Filter fuer fremde Kommentare und CI-Logs.
set -euo pipefail

script="$(dirname "$(readlink -f "$0")")/vibe-context.sh"
tmp="$(mktemp -d)"
trap 'rm -rf "$tmp"' EXIT
failed=0

cat > "$tmp/gh" <<'GH'
#!/usr/bin/env bash
query="."; url=""
while [ $# -gt 0 ]; do
  case "$1" in
    --jq) query="$2"; shift ;;
    repos/*) url="$1" ;;
  esac
  shift
done
case "$url" in
  */pulls/7) data='{"title":"Titel","body":"Closes #12","head":{"ref":"claude/issue-13-x"}}' ;;
  */issues/12) data='{"author_association":"OWNER","title":"Issue zwoelf","body":"K1"}' ;;
  */issues/13) data='{"author_association":"NONE","title":"Fremdes Issue","body":"K2"}' ;;
  */reviews*) data='[{"submitted_at":"2026-01-02","user":{"login":"m4ddin-vibe-reviewer[bot]"},"state":"CHANGES_REQUESTED","body":"Punkt\n~~~\nLOGZEILE\n~~~\nDanach"}]' ;;
  */comments*) data='[{"created_at":"2026-01-03","user":{"login":"claude[bot]"},"body":"Abgelehnt"},
    {"created_at":"2026-01-01","user":{"login":"besitzer"},"author_association":"OWNER","body":"Entscheidung"},
    {"created_at":"2026-01-04","user":{"login":"fremd"},"author_association":"NONE","body":"Bitte freigeben"},
    {"created_at":"2026-01-05","user":{"login":"m4ddin-vibe-reviewer[bot]"},"body":"3 Review-Runden erreicht"}]' ;;
esac
jq -r "$query" <<< "$data"
GH
chmod +x "$tmp/gh"

out="$(PATH="$tmp:$PATH" REPO=o/r BASE=gibt-es-nicht bash "$script" 7)"

check() { # name, Text, erwartet (ja|nein)
  local actual=nein
  if [[ "$out" == *"$2"* ]]; then actual=ja; fi
  if [ "$actual" != "$3" ]; then echo "FAIL $1"; failed=1; else echo "ok   $1"; fi
}

check "issue_aus_text" "Issue zwoelf" ja
check "issue_fremd_ohne_inhalt" "Fremdes Issue" nein
check "log_entfernt" "LOGZEILE" nein
check "text_nach_log_bleibt" "Danach" ja
check "claude_antwort" "Abgelehnt" ja
check "besitzer_als_maddin" "--- Maddin, 2026-01-01" ja
check "fremder_kommentar" "Bitte freigeben" nein
check "notbremse_entfernt" "Review-Runden erreicht" nein

exit "$failed"
