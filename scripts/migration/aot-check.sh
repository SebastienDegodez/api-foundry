#!/usr/bin/env bash
# Publishes every Native AOT entry point and the dependency spike of the .NET solution and fails on the first
# trimming or AOT warning (IL2xxx, IL3xxx), then runs the dependency spike binary, so that no dependency breaks Native AOT unseen.
# Usage: scripts/migration/aot-check.sh [output-dir]
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
out="${1:-$root/dotnet/artifacts/aot}"
entry_points=(src/Foundry.Host/Foundry.Host.csproj src/Foundry.Cli/Foundry.Cli.csproj spikes/AotDependencies/AotDependencies.csproj)

cd "$root/dotnet"
for project in "${entry_points[@]}"; do
  name="$(basename "$project" .csproj)"
  log="$(mktemp)"
  echo "Publishing $name with Native AOT"
  if ! dotnet publish "$project" -c Release -r linux-x64 -o "$out/$name" \
      -p:TreatWarningsAsErrors=true -p:IlcTreatWarningsAsErrors=true >"$log" 2>&1; then
    grep -E "warning|error" "$log" || tail -n 30 "$log"
    exit 1
  fi
  if grep -qE "(warning|error) IL[23][0-9]{3}" "$log"; then
    grep -E "IL[23][0-9]{3}" "$log"
    exit 1
  fi
  rm -f "$log"
done
echo "Native AOT: no trimming or AOT warning"

# The dependency spike must also run: every risky dependency is exercised by the Native AOT binary.
echo "Running the AotDependencies spike"
"$out/AotDependencies/AotDependencies" "$root"
