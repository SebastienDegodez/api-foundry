#!/usr/bin/env bash
# Tests of foundry-api-check.sh, with a stand-in for the command line that answers as many gaps as a case asks.
# Usage: bash scripts/foundry-api-check.test.sh
set -euo pipefail
scripts="$(cd "$(dirname "$0")" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
# The check, its rules and its gaps, in a folder of their own: the cases change the gaps.
mkdir -p "$work/scripts" "$work/tests/Resources"
cp "$scripts/foundry-api-check.sh" "$work/scripts/"
cp -r "$scripts/../tests/Resources/api" "$work/tests/Resources/"
gaps="$work/tests/Resources/api/foundry-api-gaps.json"
failures=0

# Answers AGENTS and HUMANS points missing, ERRORS and WARNINGS findings; AUDIT_CODE, JSON_CODE and LINES_CODE replace the
# exit code of the audit and of the two scores. It refuses any other command than the ones the check has to run.
cat > "$work/foundry" <<'STUB'
#!/usr/bin/env bash
api="$(dirname "$0")/tests/Resources/api"
case "$*" in
  "score --json $api/foundry-api.yaml")
    jq -n --argjson a "$AGENTS" --argjson h "$HUMANS" \
      '{agents: {earned: (100 - $a), possible: 100, percent: 90}, humans: {earned: (100 - $h), possible: 100, percent: 90}}'
    exit "${JSON_CODE:-0}" ;;
  "score --lang=en $api/foundry-api.yaml") echo "score lines"; exit "${LINES_CODE:-0}" ;;
  "audit --lang=en --contract=$api/foundry-api.yaml --team-space=$api/foundry --sarif="*) echo "audit lines" ;;
  *) echo "unexpected: $*" >&2; exit 64 ;;
esac
[[ -z "${AUDIT_CODE:-}" ]] || exit "$AUDIT_CODE"
jq -n --argjson e "$ERRORS" --argjson w "$WARNINGS" \
  '{runs: [{results: ([range($e) | {level: "error"}] + [range($w) | {level: "warning"}])}]}' > "${*##*--sarif=}"
(( ERRORS == 0 )) || exit 2
STUB
chmod +x "$work/foundry"

told() { echo "{\"agentPointsMissing\": $1, \"humanPointsMissing\": $2, \"auditErrors\": $3, \"auditWarnings\": $4}" > "$gaps"; }
expect() {
  local name="$1" expected="$2" text="$3" actual=0; shift 3
  env AGENTS=12 HUMANS=2 ERRORS=4 WARNINGS=48 GITHUB_STEP_SUMMARY="$work/summary.md" "$@" \
    bash "$work/scripts/foundry-api-check.sh" "$work/foundry" > "$work/output.txt" 2>&1 || actual=$?
  if [[ "$actual" == "$expected" ]] && grep -qF -- "$text" "$work/output.txt"; then echo "ok: $name"; else
    echo "FAIL: $name (exit code $actual, expected $expected and « $text »)"; cat "$work/output.txt"; failures=$((failures + 1))
  fi
}

told 12 2 4 48
expect "the gaps told pass" 0 "Target: 100 %"
expect "one agent point less fails" 1 "| agentPointsMissing | 13 | 12 | ❌ wider |" AGENTS=13
expect "one human point less fails" 1 "| humanPointsMissing | 3 | 2 | ❌ wider |" HUMANS=3
expect "one audit error more fails" 1 "| auditErrors | 5 | 4 | ❌ wider |" ERRORS=5
expect "one audit warning more fails" 1 "| auditWarnings | 49 | 48 | ❌ wider |" WARNINGS=49
expect "a gap closed asks to lower its number" 1 "| auditWarnings | 47 | 48 | ❌ narrower: lower its number |" WARNINGS=47
expect "an audit that could not run fails, with what it said" 1 "audit lines" AUDIT_CODE=1
expect "refused rules fail" 1 "foundry audit could not run (exit code 64)" AUDIT_CODE=64
expect "points that could not be counted fail" 1 "foundry score could not run" JSON_CODE=1
expect "points that could not be told fail" 1 "foundry score could not run" LINES_CODE=1
told 0 0 0 0
expect "100 % passes" 0 "| auditErrors | 0 | 0 | ✅ |" AGENTS=0 HUMANS=0 ERRORS=0 WARNINGS=0
expect "at 100 %, one finding fails" 1 "| auditWarnings | 1 | 0 | ❌ wider |" AGENTS=0 HUMANS=0 ERRORS=0 WARNINGS=1
for wrong in '{}' '' '{"agentPointsMissing": 12, "humanPointsMissing": 2, "auditError": 4, "auditWarnings": 48}' \
  '{"agentPointsMissing": "12", "humanPointsMissing": 2, "auditErrors": 4, "auditWarnings": 48}'; do
  echo "$wrong" > "$gaps"
  expect "gaps told as « $wrong » fail" 1 "must hold its four numbers"
done
code=0; bash "$work/scripts/foundry-api-check.sh" 2> /dev/null || code=$?
if (( code == 64 )); then echo "ok: no command is a usage error"; else echo "FAIL: no command answers $code"; failures=$((failures + 1)); fi
if grep -q "audit lines" "$work/summary.md" && grep -q "score lines" "$work/summary.md"; then echo "ok: the summary holds both reports"; else
  echo "FAIL: the summary misses a report"; failures=$((failures + 1))
fi

(( failures == 0 )) || { echo "$failures case(s) failed"; exit 1; }
