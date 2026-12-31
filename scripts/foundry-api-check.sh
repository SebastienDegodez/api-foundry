#!/usr/bin/env bash
# Foundry keeps to the rules it gives the others: audits its own API contract with `foundry audit`, the security rules
# on, and counts its points for the agents and for the humans with `foundry score`. Fails when a gap is not the one
# tests/Resources/api/foundry-api-gaps.json tells: a wider one is corrected in the contract, a narrower one lowers its
# number there, so that nothing uses what was gained. With every number at 0, only 100 % passes.
# Usage: scripts/foundry-api-check.sh COMMAND...   (the command that runs foundry: a binary, or dotnet foundry.dll)
# Writes the report to $GITHUB_STEP_SUMMARY when it is set.
set -euo pipefail

(( $# > 0 )) || { echo "usage: $0 COMMAND..." >&2; exit 64; }
api="$(cd "$(dirname "$0")/.." && pwd)/tests/Resources/api"
gaps="$api/foundry-api-gaps.json"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

if ! jq -e 'keys == ["agentPointsMissing", "auditErrors", "auditWarnings", "humanPointsMissing"] and all(.[]; type == "number")' "$gaps" > /dev/null; then
  echo "::error::foundry-api-gaps.json must hold its four numbers"
  exit 1
fi

# 2 tells that the audit found an error: the gaps judge it. Any other code tells that there was no audit.
code=0
"$@" audit --lang=en --contract="$api/foundry-api.yaml" --team-space="$api/foundry" --sarif="$work/audit.sarif" > "$work/audit.txt" || code=$?
if (( code != 0 && code != 2 )); then
  cat "$work/audit.txt"
  echo "::error::foundry audit could not run (exit code $code)"
  exit 1
fi
if ! "$@" score --json "$api/foundry-api.yaml" > "$work/score.json" || ! "$@" score --lang=en "$api/foundry-api.yaml" > "$work/score.txt"; then
  echo "::error::foundry score could not run"
  exit 1
fi

found="$(jq --slurpfile audit "$work/audit.sarif" '
  def level($name): [$audit[0].runs[].results[] | select(.level == $name)] | length;
  { agentPointsMissing: (.agents.possible - .agents.earned), humanPointsMissing: (.humans.possible - .humans.earned),
    auditErrors: level("error"), auditWarnings: level("warning") }' "$work/score.json")"
table="$(jq -r --argjson found "$found" '
  to_entries[] | [.key, $found[.key], .value,
    (if $found[.key] > .value then "❌ wider" elif $found[.key] < .value then "❌ narrower: lower its number" else "✅" end)]
  | "| " + (map(tostring) | join(" | ")) + " |"' "$gaps")"

report() {
  echo "## The API of Foundry, by its own rules"
  echo
  jq -r '"Agents \(.agents.percent) %, humans \(.humans.percent) %. Target: 100 % and no finding."' "$work/score.json"
  echo
  echo "| Gap | Found | Allowed | |"
  echo "| --- | --- | --- | --- |"
  echo "$table"
  for part in audit score; do
    printf '\n<details><summary>foundry %s</summary>\n\n```text\n' "$part"
    cat "$work/$part.txt"
    printf '```\n\n</details>\n'
  done
}
report | tee -a "${GITHUB_STEP_SUMMARY:-/dev/null}"

if grep -q '❌' <<< "$table"; then
  echo "::error::The API of Foundry has other gaps than tests/Resources/api/foundry-api-gaps.json tells: correct the contract for a wider one (the report lists what to correct), lower the number of a narrower one."
  exit 1
fi
