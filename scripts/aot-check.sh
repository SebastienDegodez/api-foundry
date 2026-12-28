#!/usr/bin/env bash
# Publishes every Native AOT entry point of the .NET solution and fails on the first
# trimming or AOT warning (IL2xxx, IL3xxx), so that no dependency breaks Native AOT unseen.
# Usage: scripts/aot-check.sh [output-dir]
# CI targets linux-x64 only; FOUNDRY_AOT_RID=osx-arm64 runs the same gate on a developer's Mac (objcopy is missing there
# for linux-x64), which validates nothing about linux-x64.
set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
out="${1:-$root/artifacts/aot}"
mkdir -p "$out"
out="$(cd "$out" && pwd)"
rid="${FOUNDRY_AOT_RID:-linux-x64}"
entry_points=(src/Foundry.Api/Foundry.Api.csproj src/Foundry.Cli/Foundry.Cli.csproj tests/Foundry.AotCheck/Foundry.AotCheck.csproj)

cd "$root"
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

# The Native AOT check must also run: the adapters and dependencies that the native runs of foundry below do not reach (the
# HTTP host's gRPC and JwtBearer, OpenAPI 3.1, the stores in SQLite and PostgreSQL) are exercised by its native binary.
echo "Running the Native AOT check"
"$out/Foundry.AotCheck/Foundry.AotCheck" "$root"

# The command line must also work as a native binary: foundry audit on the golden contracts (EP-015-S01) gives the very
# console report, SARIF report and exit code as the golden outputs (tests/Resources/cli/golden/audit).
echo "Running foundry audit on the golden contracts"
reference="$root/tests/Resources/cli/reference"
golden="$root/tests/Resources/cli/golden/audit"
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
LC_ALL= LANG=en_US.UTF-8 "$out/Foundry.Cli/foundry" audit --help | diff "$root/tests/Resources/cli/golden/cli/audit-help.en.txt" -
echo "Native foundry audit: golden console, SARIF and help identical"

# foundry score writes its document with a JSON serializer generated at build time.
"$out/Foundry.Cli/foundry" score "$root/tests/Resources/contract-score/claims-api-1.0.yaml" --json | grep -q '"schemaVersion":1,"agents":{"earned":'
echo "Native foundry score: its document is written"

# The commands of the Foundry instance (EP-015-S02) must work natively too: their help and a usage refusal match the golden
# files, and a Foundry instance nobody listens to is refused with exit code 1, through the native HTTP client.
echo "Running the Foundry instance commands"
cli="$out/Foundry.Cli/foundry"
for command in "review" "review accept" "traffic" "divergences" "workflows" "correction" "pr"; do
  golden_name="$(echo "$command" | tr ' ' '-')-help.en.txt"
  # shellcheck disable=SC2086
  LC_ALL= LANG=en_US.UTF-8 "$cli" $command --help | diff "$root/tests/Resources/cli/golden/cli/$golden_name" -
done
set +e
LC_ALL= LANG=en_US.UTF-8 "$cli" review accept --foundry-url http://127.0.0.1:9 --proposal p-1 --item 1 >/dev/null 2>&1
code=$?
set -e
[[ "$code" -eq 1 ]] || { echo "Unexpected exit code $code for an unreachable Foundry instance"; exit 1; }
echo "Native Foundry instance commands: help identical, unreachable instance refused"

# foundry call --json (FR-503) must write its document natively, by its generated serializer, also for a call that is not made.
set +e
document="$(LC_ALL= LANG=en_US.UTF-8 "$cli" call acme-payments refunds.create --json --foundry-url http://127.0.0.1:9 2>&1)"
code=$?
set -e
[[ "$code" -eq 3 && "$document" == '{"schemaVersion":1,"outcome":"unavailable","api":"acme-payments","operation":"refunds.create","target":"mock","status":null,"error":null,"refusal":{"reason":"FoundryUnreachable",'* ]] \
  || { echo "Unexpected document of foundry call --json (exit code $code): $document"; exit 1; }
echo "Native foundry call: JSON document written"

# foundry call --schema (P5.3) has its own generated serializer.
set +e
document="$(LC_ALL= LANG=en_US.UTF-8 "$cli" call acme-payments refunds.create --schema --foundry-url http://127.0.0.1:9 2>&1)"
code=$?
set -e
[[ "$code" -eq 3 && "$document" == '{"schemaVersion":1,"outcome":"unavailable","api":"acme-payments","operation":"refunds.create","version":null,'*'"refusal":{"reason":"FoundryUnreachable",'* ]] \
  || { echo "Unexpected document of foundry call --schema (exit code $code): $document"; exit 1; }
echo "Native foundry call --schema: JSON document written"

# foundry agent-doc (P5.4) reads the list of the operations first: without an instance it is refused and writes no file.
sheets="$(mktemp -d)"
set +e
refusal="$(cd "$sheets" && LC_ALL= LANG=en_US.UTF-8 "$cli" agent-doc acme-payments --foundry-url http://127.0.0.1:9 2>&1)"
code=$?
set -e
[[ "$code" -eq 3 && -n "$refusal" && -z "$(ls -A "$sheets")" ]] \
  || { echo "Unexpected refusal of foundry agent-doc (exit code $code): $refusal"; exit 1; }
echo "Native foundry agent-doc: refused without an instance, no file written"

# foundry apis --json and foundry call <api> --json (FR-501) have their own generated serializers.
set +e
document="$(LC_ALL= LANG=en_US.UTF-8 "$cli" apis --mine --json --foundry-url http://127.0.0.1:9 2>&1)"
code=$?
set -e
[[ "$code" -eq 1 && "$document" == '{"schemaVersion":1,"outcome":"unavailable","scope":"mine","readAt":null,"apis":null,"refusal":{"reason":"FoundryUnreachable",'* ]] \
  || { echo "Unexpected document of foundry apis --json (exit code $code): $document"; exit 1; }
set +e
document="$(LC_ALL= LANG=en_US.UTF-8 "$cli" call acme-payments --json --foundry-url http://127.0.0.1:9 2>&1)"
code=$?
set -e
[[ "$code" -eq 3 && "$document" == '{"schemaVersion":1,"outcome":"unavailable","api":"acme-payments","version":null,"groups":null,"refusal":{"reason":"FoundryUnreachable",'* ]] \
  || { echo "Unexpected document of foundry call <api> --json (exit code $code): $document"; exit 1; }
echo "Native foundry apis and list of operations: JSON documents written"

# foundry migrate --json (FR-505) has its own generated serializer; a folder without a typed client is refused with a document.
set +e
document="$(cd "$(mktemp -d)" && LC_ALL= LANG=en_US.UTF-8 "$cli" migrate acme-orders --to 3.0.0 --json --foundry-url http://127.0.0.1:9 2>&1)"
code=$?
set -e
[[ "$code" -eq 1 && "$document" == '{"schemaVersion":1,"outcome":"unavailable","api":"acme-orders","from":null,"to":"3.0.0","touchedCalls":null,"calls":null,"fixes":null,"applied":null,"toCheck":null,"unexplained":null,"alreadyFailing":null,"unread":null,"refusal":{"reason":"Client'* ]] \
  || { echo "Unexpected document of foundry migrate --json (exit code $code): $document"; exit 1; }
echo "Native foundry migrate: JSON document written"

# foundry generate (EP-015) must run natively too: the pipeline on the reference Order API 1.0 prints its coverage report and
# writes the checked examples file (exit code 0), and a secret copied from the contract fails the checks (exit code 2) and
# writes nothing. This is the whole generation: the OpenAPI reader, the algorithms, the YAML writer and the schema checks.
echo "Running foundry generate on the reference contracts"
team="$work/generate/payments-team"
mkdir -p "$team/.foundry"
cp "$root/tests/Resources/cli/team-spaces/payments-team/.foundry/config.yaml" "$team/.foundry/config.yaml"
(cd "$team" && LANG=en_US.UTF-8 "$cli" generate --contract "$reference/order-api-1.0/openapi.yaml" --output-directory build > "$work/generate/out.txt")
grep -qF "6/6 operations with a nominal, 3/6 with an error" "$work/generate/out.txt" || { cat "$work/generate/out.txt"; echo "Unexpected coverage report"; exit 1; }
grep -q "kind: APIExamples" "$team/build/examples/order-api-1.0.examples.yaml" || { echo "No examples file written"; exit 1; }
grep -q "kind: APIMetadata" "$team/build/examples/order-api-1.0.metadata.yaml" || { echo "No metadata file written"; exit 1; }
set +e
(cd "$team" && LANG=en_US.UTF-8 "$cli" generate --contract "$reference/order-api-1.0-secret/openapi.yaml" --output-directory refused >/dev/null 2>&1)
code=$?
set -e
[[ "$code" -eq 2 ]] || { echo "Unexpected exit code $code for a secret in the examples"; exit 1; }
[[ ! -e "$team/refused" ]] || { echo "Files written despite a failed check"; exit 1; }
(cd "$team" && LANG=en_US.UTF-8 "$cli" generate --contract "$reference/order-api-1.0/openapi.yaml" --out zip --output-directory archive >/dev/null)
[[ -s "$team/archive/order-api-1.0-examples.zip" ]] || { echo "No archive written by --out zip"; exit 1; }
# --merge-into (#624, #626): the new examples and dispatchers are added to the API's files, the APIMetadata file beside the
# examples file, and the report for a machine names it; a second run finds nothing new for either file (exit code 3).
api="$team/apis/order-api"
(cd "$team" && LANG=en_US.UTF-8 "$cli" generate --contract "$reference/order-api-1.0/openapi.yaml" --merge-into "$api/order-api.examples.yaml" --report-json "$work/generate/report.json" >/dev/null)
grep -q "kind: APIMetadata" "$api/order-api.metadata.yaml" || { echo "No metadata file merged into"; exit 1; }
grep -qF "\"metadataInto\": \"$api/order-api.metadata.yaml\"" "$work/generate/report.json" || { cat "$work/generate/report.json"; echo "No metadata file in the report"; exit 1; }
set +e
(cd "$team" && LANG=en_US.UTF-8 "$cli" generate --contract "$reference/order-api-1.0/openapi.yaml" --merge-into "$api/order-api.examples.yaml" >/dev/null)
code=$?
set -e
[[ "$code" -eq 3 ]] || { echo "Unexpected exit code $code when nothing is new"; exit 1; }
echo "Native foundry generate: coverage report, examples and metadata files, merge and failed check as the tests"

# foundry client generate carries Kiota (EP-004-S14): without any kiota in the PATH, the native binary writes the client of a
# contract file in each language, whole and for one operation: the files of the same command run by the .NET runtime, which
# KiotaLibraryTests compares with those of the official binary.
echo "Running foundry client generate without Kiota installed"
dotnet build "$root/src/Foundry.Cli" -c Debug --nologo -v quiet
clients() {
  local folder="$1" language; shift
  for language in csharp java python typescript go php ruby dart; do
    for operations in all one; do
      local place="$folder/$operations" options=()
      [[ "$operations" == all ]] || options=(--ops refunds.create)
      mkdir -p "$place"
      cp "$root/tests/Resources/reference/kiota-client/acme-payments-2.3.0.yaml" "$place/acme-payments.yaml"
      echo "module github.com/acme/checkout" > "$place/go.mod"
      (cd "$place" && LANG=en_US.UTF-8 "$@" client generate --contract acme-payments.yaml --lang "$language" "${options[@]}" > "$folder/out.txt") \
        || { cat "$folder/out.txt"; exit 1; }
    done
  done
}
clients "$work/client-native" env PATH=/nowhere "$cli"
clients "$work/client-runtime" dotnet "$root/src/Foundry.Cli/bin/Debug/net10.0/foundry.dll"
[[ "$(find "$work/client-native" -name kiota-lock.json | wc -l)" -eq 16 ]] || { echo "Expected 16 clients"; exit 1; }
diff -r "$work/client-native" "$work/client-runtime" || { echo "The native binary writes another client"; exit 1; }
echo "Native foundry client generate: the clients of every language as the .NET runtime writes them"
