#!/usr/bin/env bash
# Saves a report of the API mutation run (mutation-api.yml) as the report of main on the `memory` branch, in
# mutation-api/: the report gzipped, its summary against WARN, the commit it is of (GITHUB_SHA), what it mutates
# (target.txt), the day and the commit of the last complete run (complete.txt, now with COMPLETE=true) and, when given, the survivors
# of the unit run that the API tests killed (rescued.json, read by mutation.yml).
#
#   .github/scripts/mutation-api-save.sh <report.json> [rescued.json]
set -euo pipefail

report="${1:?usage: .github/scripts/mutation-api-save.sh <report.json> [rescued.json]}"
rescued="${2:-}"
memory=StrykerOutput/memory
mkdir -p "$memory"
gzip -c "$report" > "$memory/mutation-report.json.gz"
python3 scripts/mutation/summary.py --threshold "$WARN" --label "$LABEL" "$report" > "$memory/summary.txt" || true
echo "$GITHUB_SHA" > "$memory/sha.txt"
echo api > "$memory/target.txt"
if [[ "${COMPLETE:-false}" == true ]]; then
  echo "$(date -u +%F) $GITHUB_SHA" > "$memory/complete.txt"
elif [[ -f StrykerOutput/main/complete.txt ]]; then
  cp StrykerOutput/main/complete.txt "$memory/complete.txt"
fi
if [[ -n "$rescued" ]] && [[ -f "$rescued" ]]; then cp "$rescued" "$memory/rescued.json"; fi
bash scripts/mutation/memory.sh save "$memory" "$GITHUB_SHA" mutation-api
