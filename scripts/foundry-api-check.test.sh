#!/usr/bin/env bash
# Tests of foundry-api-check.sh, with a stand-in for the command line that answers as many gaps as a case asks.
# Usage: bash scripts/foundry-api-check.test.sh
set -euo pipefail
scripts="$(cd "$(dirname "$0")" && pwd)"
gaps="$scripts/../tests/Resources/api/foundry-api-gaps.json"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
failures=0

# Answers AGENTS and HUMANS points missing, ERRORS and WARNINGS findings; AUDIT_CODE replaces the exit code of the audit.
cat > "$work/foundry" <<'STUB'
#!/usr/bin/env bash
if [[ "$1" == score ]]; then
  [[ "$2" == --json ]] || { echo "score lines"; exit "${SCORE_CODE:-0}"; }
  jq -n --argjson a "$AGENTS" --argjson h "$HUMANS" \
    '{agents: {earned: (100 - $a), possible: 100, percent: 90}, humans: {earned: (100 - $h), possible: 100, percent: 90}}'
  exit "${SCORE_CODE:-0}"
fi
echo "audit lines"
for argument in "$@"; do
  case "$argument" in
    --team-space=*) [[ -f "${argument#*=}/.foundry/rules/audit.yaml" ]] || exit 64 ;;
    --sarif=*) sarif="${argument#*=}" ;;
  esac
done
[[ -z "${AUDIT_CODE:-}" ]] || exit "$AUDIT_CODE"
jq -n --argjson e "$ERRORS" --argjson w "$WARNINGS" \
  '{runs: [{results: ([range($e) | {level: "error"}] + [range($w) | {level: "warning"}])}]}' > "$sarif"
(( ERRORS == 0 )) || exit 2
STUB
chmod +x "$work/foundry"

allowed() { jq ".$1" "$gaps"; }
expect() {
  local name="$1" expected="$2" text="$3" actual=0; shift 3
  env AGENTS="$(allowed agentPointsMissing)" HUMANS="$(allowed humanPointsMissing)" ERRORS="$(allowed auditErrors)" \
    WARNINGS="$(allowed auditWarnings)" GITHUB_STEP_SUMMARY="$work/summary.md" "$@" \
    bash "$scripts/foundry-api-check.sh" "$work/foundry" > "$work/output.txt" 2>&1 || actual=$?
  if [[ "$actual" == "$expected" ]] && grep -qF -- "$text" "$work/output.txt"; then echo "ok: $name"; else
    echo "FAIL: $name (exit code $actual, expected $expected and « $text »)"; cat "$work/output.txt"; failures=$((failures + 1))
  fi
}

expect "the gaps allowed pass" 0 "Target: 100 %"
expect "one agent point less fails" 1 "| agentPointsMissing | $(( $(allowed agentPointsMissing) + 1 )) | $(allowed agentPointsMissing) | ❌ wider |" AGENTS=$(( $(allowed agentPointsMissing) + 1 ))
expect "one human point less fails" 1 "| humanPointsMissing | $(( $(allowed humanPointsMissing) + 1 )) | $(allowed humanPointsMissing) | ❌ wider |" HUMANS=$(( $(allowed humanPointsMissing) + 1 ))
expect "one audit error more fails" 1 "| auditErrors | $(( $(allowed auditErrors) + 1 )) | $(allowed auditErrors) | ❌ wider |" ERRORS=$(( $(allowed auditErrors) + 1 ))
expect "one audit warning more fails" 1 "| auditWarnings | $(( $(allowed auditWarnings) + 1 )) | $(allowed auditWarnings) | ❌ wider |" WARNINGS=$(( $(allowed auditWarnings) + 1 ))
# -1: narrower than any number allowed, 0 included.
expect "a gap closed passes and asks to lower its number" 0 "✅ narrower: lower its number" AGENTS=-1
expect "an audit that could not run fails" 1 "foundry audit could not run (exit code 1)" AUDIT_CODE=1
expect "refused rules fail" 1 "foundry audit could not run (exit code 64)" AUDIT_CODE=64
expect "a score that could not run fails" 1 "foundry score could not run" SCORE_CODE=1
if grep -q "audit lines" "$work/summary.md" && grep -q "score lines" "$work/summary.md"; then echo "ok: the summary holds both reports"; else
  echo "FAIL: the summary misses a report"; failures=$((failures + 1))
fi

(( failures == 0 )) || { echo "$failures case(s) failed"; exit 1; }
