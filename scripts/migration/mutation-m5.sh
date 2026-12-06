#!/usr/bin/env bash
# Mutation testing of the EP-014 (M5) file adapters with Stryker.NET: Foundry.Infrastructure mutated against
# Foundry.UnitTest, limited to the adapters M5 wrote (stores, team folder, readers). Composition files (*Services.cs),
# the host routes (Foundry.Api, proven by Foundry.IntegrationTest and the kind smoke test) and Pending placeholders are
# left out. Long run (5 874 tests to map): run it on a large machine.
# Usage: scripts/migration/mutation-m5.sh [output directory]
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
out="${1:-$root/dotnet/tests/Foundry.UnitTest/StrykerOutput/m5}"
mkdir -p "$out" && out="$(cd "$out" && pwd)"   # absolute, on macOS too (no GNU realpath -m)
(cd "$root/dotnet" && dotnet tool restore >/dev/null)
files=(
  Stores/StoreFiles.cs Stores/JsonLinesJournal.cs
  Proposal/FileContractChangeJournal.cs Proposal/FileDecisionJournal.cs
  Design/FilePathDecisionJournal.cs Design/FileDivergenceDecisionJournal.cs ContractAudits/FileContractAudits.cs
  TeamContext/DeclarationFiles.cs TeamContext/FileSystemTeamAuditRules.cs TeamContext/FileSystemTeamFolder.cs
  TeamContext/FileSystemTeamLinks.cs TeamContext/FileSystemTeamMappings.cs TeamContext/FileSystemTeamSetups.cs
  TeamContext/FileSystemTeamTransitions.cs TeamContext/TeamSpaceFolders.cs TeamContext/TeamYaml.cs
  Checks/YamlDocument.cs Yaml/CoreSchemaScalar.cs Design/GherkinScenarioReader.cs Design/YamlArazzoReader.cs Design/OpenApiWorkflowContracts.cs
)
mutate=()
for f in "${files[@]}"; do mutate+=(--mutate "**/Foundry.Infrastructure/$f"); done
cd "$root/dotnet/tests/Foundry.UnitTest"
# Only a former Stryker output is emptied: any other non-empty folder is refused.
if [ -n "$(ls -A "$out")" ] && [ -z "$(find "$out" -maxdepth 3 -name mutation-report.json -print -quit)" ]; then
  echo "refused: $out is not empty and holds no Stryker report" >&2; exit 1
fi
find "$out" -mindepth 1 -delete
dotnet tool run dotnet-stryker --test-runner mtp --project Foundry.Infrastructure.csproj --output "$out" \
  --reporter cleartext --reporter json --reporter html "${mutate[@]}"
python3 "$root/scripts/migration/mutation_summary.py" --threshold 90 --label "M5 file adapters (Foundry.Infrastructure)" "$(find "$out" -name mutation-report.json | head -1)"
