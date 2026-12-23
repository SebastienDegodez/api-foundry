#!/usr/bin/env bash
# Prints the id of the pull request run of ci.yml that already passed on exactly the files of a commit, or nothing.
# "CI ok" of a pull request leaves an artifact named after the git tree it tested (ci-ok-<tree>). A squash merge gives main
# the same tree when main did not move meanwhile: main then has nothing new to build or test.
# Any doubt (no artifact, another workflow, a fork, a run that is not green, GitHub not answering) prints nothing, and
# main runs everything its push changed.
# Usage: bash .github/scripts/tested-run.sh <tree>     (GH_TOKEN; GH_REPO or a clone; tested-run.test.sh checks it)
set -euo pipefail

tree="${1:?usage: tested-run.sh <tree>}"
runs="$(gh api "repos/{owner}/{repo}/actions/artifacts?name=ci-ok-$tree&per_page=100" --jq '
  .artifacts[] | select(.expired | not) | .workflow_run
  | select(.head_repository_id == .repository_id) | .id')" || exit 0
for run in $runs; do
  verdict="$(gh api "repos/{owner}/{repo}/actions/runs/$run" --jq '[.path, .event, .conclusion] | join(" ")')" || continue
  if [[ "$verdict" == ".github/workflows/ci.yml pull_request success" ]]; then
    echo "$run"
    exit 0
  fi
done
