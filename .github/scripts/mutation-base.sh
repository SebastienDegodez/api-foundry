#!/usr/bin/env bash
# Merges a pull request into the commit of the report of main, when that report is ahead of the merge being tested.
# A run started again keeps the merge commit of its first attempt, while the report follows main. Of a later commit than
# the base, it would not be usable: every test on nearly every mutant, cut at the time limit. Any other report, usable or
# not, changes nothing.
# Usage: bash .github/scripts/mutation-base.sh <commit of the report>     (HEAD is the merge of the pull request into main;
#        ci-scripts.test.sh checks it)
set -euo pipefail

tested="${1:-}"
base="$(git rev-parse HEAD^1)"
if [[ -z "$tested" || "$tested" == "$base" ]] || ! git merge-base --is-ancestor "$base" "$tested" 2> /dev/null; then
  exit 0
fi
change="$(git rev-parse HEAD^2)"
git checkout --quiet --detach "$tested"
if ! git -c user.name=ci -c user.email=ci@localhost merge --quiet --no-ff --no-edit "$change"; then
  echo "::error title=Mutation::Main moved and conflicts with this pull request: merge main into its branch."
  exit 1
fi
echo "Main moved since this merge was made: the pull request is now merged into $tested, the commit of the report."
