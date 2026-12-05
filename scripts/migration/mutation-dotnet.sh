#!/usr/bin/env bash
# Mutation testing of the .NET core with Stryker.NET (Microsoft Testing Platform runner, preview), run at the end of
# each migration epic. Mutates Foundry.Domain AND Foundry.Application against Foundry.UnitTest and gives ONE combined
# score, failing under 90 % (the threshold of the Java gate). It also reports the share of killed mutants that a
# Gherkin scenario kills: behaviour is meant to be proven by the scenarios first.
# Usage: scripts/migration/mutation-dotnet.sh [threshold]
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
threshold="${1:-90}"
# Stryker.NET is pinned in dotnet/.config/dotnet-tools.json: a global install of another version maps no test to its
# mutants under the MTP runner and reports a wrong, very low score.
(cd "$root/dotnet" && dotnet tool restore >/dev/null)
echo "Stryker.NET $(cd "$root/dotnet" && dotnet tool list --local | awk '$1 == "dotnet-stryker" {print $2}') (pinned)"
cd "$root/dotnet/tests/Foundry.UnitTest"
reports=()
for project in Foundry.Domain.csproj Foundry.Application.csproj; do
  out="StrykerOutput/${project%.csproj}"
  rm -rf "$out"
  dotnet tool run dotnet-stryker --test-runner mtp --project "$project" --output "$out" --reporter cleartext --reporter json --reporter html
  report="$(find "$out" -name mutation-report.json | head -1)"
  [ -n "$report" ] && reports+=("$report")
done
python3 "$root/scripts/migration/mutation_summary.py" --threshold "$threshold" "${reports[@]}"
