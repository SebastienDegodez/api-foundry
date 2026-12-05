#!/usr/bin/env bash
# Freezes the outputs of the Java CLI for the reference contracts of foundry-cli
# into docs/migration/golden/ (EP-009-S05), to replay them against the .NET later.
#
# Usage: scripts/migration/golden.sh [--no-build]
# Builds the CLI (heavy: serialised by /home/user/wt/heavy.lock when present),
# runs `generate` (files and zip) and `audit` on the reference contracts (and the usage help of `audit`), and
# normalises the output (no absolute path, ZIP reduced to entry names and sha256).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
CLI_JAR="$ROOT/foundry-cli/target/foundry-cli.jar"
REFERENCE="$ROOT/foundry-cli/src/test/resources/reference"
GOLDEN="$ROOT/docs/migration/golden"
LOCK="${HEAVY_LOCK:-/home/user/wt/heavy.lock}"

if [[ "${1:-}" != "--no-build" ]]; then
  if [[ -e "$LOCK" ]]; then
    (cd "$ROOT" && flock "$LOCK" mvn -q -B -pl foundry-cli -am package -DskipTests)
  else
    (cd "$ROOT" && mvn -q -B -pl foundry-cli -am package -DskipTests)
  fi
fi

WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT
foundry() { java -jar "$CLI_JAR" "$@" 2> >(grep -v '^Picked up' >&2); }
normalise() { sed -e "s#$WORK#<work>#g" -e "s#$ROOT#<repo>#g"; }

# Karim's team space: seed 4211, PR language fr
teamspace() {
  local dir="$1"
  mkdir -p "$dir/.foundry"
  cp "$ROOT/foundry-cli/src/test/resources/team-spaces/payments-team/.foundry/config.yaml" "$dir/.foundry/"
}

rm -rf "$GOLDEN/generate" "$GOLDEN/audit" "$GOLDEN/cli"
mkdir -p "$GOLDEN/generate" "$GOLDEN/audit" "$GOLDEN/cli"

for dataset in order-api-1.0 login-api-1.0 order-api-1.0-secret order-api-implementation; do
  space="$WORK/$dataset/payments-team"
  teamspace "$space"
  target="$GOLDEN/generate/$dataset"
  mkdir -p "$target"
  set +e
  (cd "$space" && foundry generate --contract "$REFERENCE/$dataset/openapi.yaml" --output-directory out --language fr) \
    > "$WORK/$dataset.out" 2> "$WORK/$dataset.err"
  code=$?
  set -e
  { normalise < "$WORK/$dataset.out"; echo "exit code: $code"; } > "$target/report.fr.txt"
  if [[ -d "$space/out" ]]; then
    (cd "$space/out" && find . -type f | LC_ALL=C sort) | while read -r file; do
      mkdir -p "$target/files/$(dirname "$file")"
      cp "$space/out/$file" "$target/files/$file"
    done
  fi
done

# ZIP delivery of order-api-1.0: entry names and sha256 (the archive bytes carry timestamps)
space="$WORK/zip/payments-team"
teamspace "$space"
(cd "$space" && foundry generate --contract "$REFERENCE/order-api-1.0/openapi.yaml" --out zip \
  --output-directory out --language en) > /dev/null
python3 - "$space/out/order-api-1.0-examples.zip" > "$GOLDEN/generate/order-api-1.0/zip-entries.txt" <<'PY'
import hashlib, sys, zipfile
with zipfile.ZipFile(sys.argv[1]) as archive:
    for name in sorted(archive.namelist()):
        print(hashlib.sha256(archive.read(name)).hexdigest(), name)
PY

# Audit: console report, SARIF report and exit code (AuditCommandTest datasets)
audit() {
  local name="$1" file="$2" lang="$3"
  local space="$WORK/audit-$name"
  mkdir -p "$space"
  cp "$REFERENCE/$file" "$space/contract.yaml"
  set +e
  (cd "$space" && LANG="$lang" foundry audit --contract contract.yaml --sarif "$name.sarif") > "$space/out.txt" 2> /dev/null
  code=$?
  set -e
  { normalise < "$space/out.txt"; echo "exit code: $code"; } > "$GOLDEN/audit/$name.txt"
  [[ -f "$space/$name.sarif" ]] && cp "$space/$name.sarif" "$GOLDEN/audit/$name.sarif"
  return 0
}
audit order-api-1.3 order-api-1.3-audit/order-api.yaml en_US.UTF-8
audit payment-api-2.1 payment-api-2.1-audit/payment-api.yaml fr_FR.UTF-8

# Usage help of `foundry audit` in English and in French (the JVM's language), and the refusal of a missing --contract
# (stderr, with its usage): the .NET command line writes the same text (EP-015-S01).
for language in en fr; do
  JAVA_TOOL_OPTIONS="-Duser.language=$language -Duser.country=US" foundry audit --help \
    > "$GOLDEN/cli/audit-help.$language.txt" 2> /dev/null
done
set +e
JAVA_TOOL_OPTIONS="-Duser.language=en -Duser.country=US" foundry audit > /dev/null 2> "$GOLDEN/cli/audit-missing-contract.en.txt"
set -e
echo "golden outputs written to $GOLDEN"
