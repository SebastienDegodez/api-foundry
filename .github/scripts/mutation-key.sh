#!/usr/bin/env bash
# Prints a key of everything that decides the mutation result of a pull request: the code Stryker mutates, its tests and
# the tools, once merged into main and in main itself. A push that leaves the key as it was has nothing new to mutate.
# Foundry.Infrastructure and the texts of the screens are not in it: no mutant is there, and the unit tests run on every push.
# Usage: bash .github/scripts/mutation-key.sh <commit of main>     (HEAD is the merge of the pull request into it;
#        ci-scripts.test.sh checks it)
set -euo pipefail

base="${1:?usage: mutation-key.sh <commit of main>}"
deciding=(src/Foundry.Domain src/Foundry.Application src/Foundry.SharedKernel.Events tests/Foundry.UnitTest tests/Resources
  Directory.Build.props Directory.Packages.props global.json .config/dotnet-tools.json
  scripts/mutation .github/workflows/mutation.yml)
trees="$(git ls-tree HEAD -- "${deciding[@]}"; echo "into"; git ls-tree "$base" -- "${deciding[@]}")"
sha256sum <<< "$trees" | cut -d' ' -f1
