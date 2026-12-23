#!/usr/bin/env bash
# Runs one part of the .NET tests; ci.yml runs each part in its own job, side by side.
#   unit          Foundry.UnitTest
#   containers    Foundry.IntegrationTest, the namespaces listed below: most of their tests share one Microcks, so they run
#                 one after the other
#   cli           Foundry.IntegrationTest, the commands of the CLI (its migrations alone take about 3 minutes)
#   others        every other test of Foundry.IntegrationTest, so a new namespace is never left out
# The proofs of Kiota are in no part: the job kiota-proof runs them.
# Usage: bash .github/scripts/test-part.sh <part> [options of dotnet test]     (after a Release build of the solution)
set -euo pipefail

part="${1:?usage: test-part.sh unit|containers|cli|others [options of dotnet test]}"
shift
containers=(Containers Forges StateStorage)
cli=(Cli)

# filter <option> <namespace>...: the option once per namespace, its sub-namespaces included.
filter() {
  local option="$1" namespace; shift
  for namespace in "$@"; do filters+=("$option" "Foundry.IntegrationTest.$namespace*"); done
}

project=Foundry.IntegrationTest
filters=(--filter-not-trait "Category=KiotaProof" --filter-not-trait "Category=KiotaHostileProof")
case "$part" in
  unit) project=Foundry.UnitTest filters=() ;;
  containers) filter --filter-namespace "${containers[@]}" ;;
  cli) filter --filter-namespace "${cli[@]}" ;;
  others) filter --filter-not-namespace "${containers[@]}" "${cli[@]}" ;;
  *) echo "unknown part: $part" >&2; exit 2 ;;
esac
dotnet test --project "tests/$project" --configuration Release --no-build "${filters[@]}" "$@"
