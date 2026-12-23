#!/usr/bin/env bash
# Keeps a coverage report as the one of main (memory branch), for the pushes that do not touch its zone.
# The runs of two close pushes do not end in order: a report is not kept over the one of a later commit.
# Usage: bash .github/scripts/keep-coverage.sh <report> <coverage-dotnet|coverage-webui>     (on main only; GH_TOKEN,
#        GITHUB_SHA; ci-scripts.test.sh checks it)
set -euo pipefail

report="${1:?usage: keep-coverage.sh <report> <name>}"
name="${2:?usage: keep-coverage.sh <report> <name>}"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
memory="${MEMORY_SCRIPT:-scripts/mutation/memory.sh}"

bash "$memory" load "$work/kept" "$name"
kept="$(cat "$work/kept/sha.txt" 2> /dev/null || true)"
if [[ -n "$kept" ]]; then
  position="$(gh api "repos/{owner}/{repo}/compare/$kept...$GITHUB_SHA" --jq .status || echo unknown)"
  if [[ "$position" == behind ]]; then
    echo "$name: main already has the report of a later commit ($kept)."
    exit 0
  fi
fi
mkdir "$work/new"
gzip -c "$report" > "$work/new/$(basename "$report").gz"
echo "$GITHUB_SHA" > "$work/new/sha.txt"
bash "$memory" save "$work/new" "$GITHUB_SHA" "$name"
