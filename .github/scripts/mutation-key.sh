#!/usr/bin/env bash
# Prints a key of everything that decides the mutation result of a pull request: the code Stryker mutates, its tests, what
# they run and the tools, once merged into main and in main itself. A push that leaves the key as it was has nothing new to
# mutate. The texts of the screens (Resources/i18n) are not in it.
# Usage: bash .github/scripts/mutation-key.sh <commit of main>     (HEAD is the merge of the pull request into it;
#        ci-scripts.test.sh checks it)
set -euo pipefail

base="${1:?usage: mutation-key.sh <commit of main>}"
deciding=(src/Foundry.Domain src/Foundry.Application src/Foundry.SharedKernel.Events src/Foundry.Infrastructure
  src/Foundry.Analyzers src/Foundry.MigrationFixes tests/Foundry.UnitTest tests/Resources deploy/helm/foundry/schema
  Directory.Build.props Directory.Packages.props global.json .config/dotnet-tools.json scripts/mutation .github/workflows/mutation.yml)
files() {
  local commit="$1" name="$2"
  echo "files of the $name"
  git ls-tree -r "$commit" -- "${deciding[@]}" | sed '\|src/Foundry\.Infrastructure/Resources/i18n/|d'
}
content="$(files HEAD merge; files "$base" base)"
sha256sum <<< "$content" | cut -d' ' -f1
