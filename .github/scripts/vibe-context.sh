#!/usr/bin/env bash
# Schreibt den Kontext fuer das Vibe-Review nach stdout: Projektregeln, Festlegungen, verknuepfte Issues,
# PR-Beschreibung und bisherigen Review-Verlauf. Ohne ihn meldet Vibe in jeder Runde dieselben Punkte neu.
# Regeln und Skript kommen aus dem Basis-Branch: Ein PR kann sich seine Pruefregeln nicht selbst setzen.
# Im Verlauf stehen nur Vibe, Claude und der Repo-Besitzer, keine fremden Kommentare.
# Aufruf: vibe-context.sh <PR-Nummer>; braucht GH_TOKEN, REPO und BASE.
set -euo pipefail
pr="$1"
base="${BASE:-main}"
max_history="${VIBE_MAX_HISTORY:-60000}"   # Zeichen; das Aelteste faellt zuerst weg

section() { printf '\n===== %s =====\n' "$1"; }

for file in CLAUDE.md docs/festlegungen.md; do
  if git cat-file -e "origin/$base:$file" 2> /dev/null; then
    section "$file (Stand $base)"
    git show "origin/$base:$file"
  fi
done

pull=$(gh api "repos/$REPO/pulls/$pr")
body=$(jq -r '.body // ""' <<< "$pull")

# "Closes #12" usw. im Text oder Claudes Branch-Name (claude/issue-12-...), falls das Issue offen bleibt.
head=$(jq -r '.head.ref' <<< "$pull")
issues=$({ grep -oiE '(close[sd]?|fix(e[sd])?|resolve[sd]?):? +#[0-9]+' <<< "$body" || true
           grep -oE '^claude/issue-[0-9]+' <<< "$head" || true; } | { grep -oE '[0-9]+$' || true; } | sort -un)
for issue in $issues; do
  section "ISSUE #$issue"
  gh api "repos/$REPO/issues/$issue" --jq 'select(.author_association == "OWNER") | .title + "\n\n" + (.body // "")'
done

section "PR-BESCHREIBUNG"
jq -r '.title + "\n\n" + (.body // "")' <<< "$pull"

reviews=$(gh api --paginate "repos/$REPO/pulls/$pr/reviews?per_page=100" --jq '.[]')
comments=$(gh api --paginate "repos/$REPO/issues/$pr/comments?per_page=100" --jq '.[]')

# CI-Logs (zwischen ~~~) und die Meldungen der Notbremse helfen beim Review nicht und fallen weg.
history=$(printf '%s\n%s\n' "$reviews" "$comments" | jq -rs --argjson max "$max_history" '
  map(select(.body != null and .body != "")
    | {at: (.submitted_at // .created_at), login: .user.login, state: (.state // ""), body,
       owner: (.author_association == "OWNER")}
    | select(.owner or .login == "claude[bot]" or .login == "m4ddin-vibe-reviewer[bot]")
    | select(.body | test("^[0-9]+ Review-Runden erreicht") | not))
  | sort_by(.at)
  | map("--- " + (if .login == "claude[bot]" then "Claude" elif .owner then "Maddin" else "Vibe" end)
      + (if .state != "" then " (" + .state + ")" else "" end) + ", " + .at + "\n"
      + (.body | gsub("(?<nl>^|\n)~~~[\\s\\S]*?\n~~~"; .nl + "[CI-Log entfernt]")))
  | join("\n\n")
  | if length > $max then "[Aelterer Verlauf gekuerzt]\n" + .[-$max:] else . end')

section "BISHERIGER REVIEW-VERLAUF"
if [ -n "$history" ]; then
  printf '%s\n' "$history"
else
  echo "Noch keiner, das ist die erste Runde."
fi
