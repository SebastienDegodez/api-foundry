#!/usr/bin/env bash
# Publishes every Native AOT entry point of the .NET solution and fails on the first
# trimming or AOT warning (IL2xxx, IL3xxx), so that no dependency breaks Native AOT unseen.
# Usage: scripts/migration/aot-check.sh [output-dir]
# CI targets linux-x64 only; FOUNDRY_AOT_RID=osx-arm64 runs the same gate on a developer's Mac (objcopy is missing there
# for linux-x64), which validates nothing about linux-x64.
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
out="${1:-$root/dotnet/artifacts/aot}"
mkdir -p "$out"
out="$(cd "$out" && pwd)"
rid="${FOUNDRY_AOT_RID:-linux-x64}"
entry_points=(src/Foundry.Api/Foundry.Api.csproj src/Foundry.Cli/Foundry.Cli.csproj spikes/AotDependencies/AotDependencies.csproj)

cd "$root/dotnet"
for project in "${entry_points[@]}"; do
  name="$(basename "$project" .csproj)"
  log="$(mktemp)"
  echo "Publishing $name with Native AOT"
  if ! dotnet publish "$project" -c Release -r "$rid" -o "$out/$name" \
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

# The command line must also work as a native binary: foundry audit on the golden contracts (EP-015-S01) gives the very
# console report, SARIF report and exit code of the Java command line (docs/migration/golden/audit).
echo "Running foundry audit on the golden contracts"
reference="$root/foundry-cli/src/test/resources/reference"
golden="$root/docs/migration/golden/audit"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
audit() {
  local name="$1" contract="$2" lang="$3"
  mkdir -p "$work/$name"
  cp "$reference/$contract" "$work/$name/contract.yaml"
  set +e
  (cd "$work/$name" && LANG="$lang" "$out/Foundry.Cli/foundry" audit --contract contract.yaml --sarif "$name.sarif" > out.txt)
  local code=$?
  set -e
  echo "exit code: $code" >> "$work/$name/out.txt"
  diff "$golden/$name.txt" "$work/$name/out.txt"
  diff "$golden/$name.sarif" "$work/$name/$name.sarif"
}
audit order-api-1.3 order-api-1.3-audit/order-api.yaml en_US.UTF-8
audit payment-api-2.1 payment-api-2.1-audit/payment-api.yaml fr_FR.UTF-8
LC_ALL= LANG=en_US.UTF-8 "$out/Foundry.Cli/foundry" audit --help | diff "$root/docs/migration/golden/cli/audit-help.en.txt" -
echo "Native foundry audit: golden console, SARIF and help identical"
