#!/usr/bin/env bash
# Prints the id of the pull request run of a workflow that already passed on exactly the same files, or nothing.
# A green run leaves an artifact named after what it tested, its mark:
# - ci.yml, ci-ok-<git tree>: a squash merge gives main the same tree when main did not move meanwhile, and main then has
#   nothing new to build or test;
# - mutation.yml, mutation-ok-<key> (mutation-key.sh): the next push of a pull request may change nothing Stryker mutates.
# Any doubt (no artifact, another workflow, a fork, a run that is not green, GitHub not answering) prints nothing, and
# everything runs.
# Usage: bash .github/scripts/tested-run.sh <mark> <workflow file>     (GH_TOKEN; GH_REPO or a clone; ci-scripts.test.sh checks it)
set -euo pipefail

mark="${1:?usage: tested-run.sh <mark> <workflow file>}"
workflow="${2:?usage: tested-run.sh <mark> <workflow file>}"
runs="$(gh api "repos/{owner}/{repo}/actions/artifacts?name=$mark&per_page=100" --jq '
  .artifacts[] | select(.expired | not) | .workflow_run
  | select(.head_repository_id == .repository_id) | .id')" || exit 0
for run in $runs; do
  verdict="$(gh api "repos/{owner}/{repo}/actions/runs/$run" --jq '[.path, .event, .conclusion] | join(" ")')" || continue
  if [[ "$verdict" == ".github/workflows/$workflow pull_request success" ]]; then
    echo "$run"
    exit 0
  fi
done
