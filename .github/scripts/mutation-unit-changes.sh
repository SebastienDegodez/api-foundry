#!/usr/bin/env bash
# Prepares the report of the unit run (mutation.yml) loaded from the `memory` branch for scripts/mutation/rescue.py:
# unzips it and lists in <folder>/changed.txt the paths changed between its commit and HEAD. Exit 1 (nothing to
# rescue) when there is no report, or when it is not of an earlier commit of this branch.
#
#   .github/scripts/mutation-unit-changes.sh <folder>
set -euo pipefail

folder="${1:?usage: .github/scripts/mutation-unit-changes.sh <folder>}"
if [[ ! -f "$folder/mutation-report.json.gz" ]] && [[ ! -f "$folder/mutation-report.json" ]]; then
  echo "No report of the unit run on memory: nothing to rescue."
  exit 1
fi
base="$(cat "$folder/sha.txt")"
if ! git merge-base --is-ancestor "$base" HEAD 2>/dev/null; then
  echo "The report of the unit run ($base) is not of an earlier commit: nothing to rescue."
  exit 1
fi
[[ ! -f "$folder/mutation-report.json.gz" ]] || gunzip -f "$folder/mutation-report.json.gz"
git diff --name-only --no-renames "$base" HEAD > "$folder/changed.txt" # a rename = deleted + added
