#!/usr/bin/env bash
# Freezes the outputs of the Java CLI for the reference contracts of foundry-cli
# into docs/migration/golden/ (EP-009-S05), to replay them against the .NET later.
#
# Usage: scripts/migration/golden.sh [--no-build]
# Needs a Docker daemon: the instance commands (EP-015-S02) run against a Microcks that mocks a Foundry instance.
# Builds the CLI (heavy: serialised by /home/user/wt/heavy.lock when present),
# runs `generate` (files and zip) and `audit` on the reference contracts, the usage help of the commands ported to .NET
# and the commands that drive a Foundry instance, and normalises the output (no absolute path, ZIP reduced to entry
# names and sha256).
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
# A temporary directory is /private/var/... for what it writes on macOS: both spellings are the work directory.
# The directory of an instance case is the work directory of its command line.
normalise() { sed -e "s#\(/private\)\{0,1\}$WORK/instance-[A-Za-z0-9_-]*#<work>#g" -e "s#/private$WORK#<work>#g" -e "s#$WORK#<work>#g" -e "s#$ROOT#<repo>#g"; }

# Karim's team space: seed 4211, PR language fr
teamspace() {
  local dir="$1"
  mkdir -p "$dir/.foundry"
  cp "$ROOT/foundry-cli/src/test/resources/team-spaces/payments-team/.foundry/config.yaml" "$dir/.foundry/"
}

INSTANCE="$GOLDEN/cli/instance"
# The simulation of the Foundry instance and its command lines are sources, not outputs: kept across the run.
SIMULATION="$(mktemp -d)"
cp -R "$INSTANCE" "$SIMULATION/instance"
rm -rf "$GOLDEN/generate" "$GOLDEN/audit" "$GOLDEN/cli"
mkdir -p "$GOLDEN/generate" "$GOLDEN/audit" "$GOLDEN/cli"
mkdir -p "$INSTANCE"
cp -R "$SIMULATION/instance/cases.txt" "$SIMULATION/instance/foundry-instance.openapi.yaml" "$SIMULATION/instance/fixtures" "$INSTANCE/"
rm -rf "$SIMULATION"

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
# Usage help of the commands that drive a Foundry instance, in English and in French, and the refusals of a command
# that is missing its command or its options (stderr, with the usage). The root help is not frozen: it lists the
# commands of the Java command line, `generate` included, and the .NET one lists those it has.
help_of() { # <file stem> <language> <arguments...>
  local stem="$1" language="$2"
  shift 2
  JAVA_TOOL_OPTIONS="-Duser.language=$language -Duser.country=US" foundry "$@" > "$GOLDEN/cli/$stem.$language.txt" 2> /dev/null
}
refusal_of() { # <file stem> <arguments...>
  local stem="$1"
  shift
  set +e
  JAVA_TOOL_OPTIONS="-Duser.language=en -Duser.country=US" foundry "$@" > /dev/null 2> "$GOLDEN/cli/$stem.en.txt"
  set -e
}
for language in en fr; do
  help_of review-help "$language" review --help
  for command in list accept correct reject approve download describe preview; do
    help_of "review-$command-help" "$language" review "$command" --help
  done
  for command in traffic divergences workflows correction pr; do
    help_of "$command-help" "$language" "$command" --help
  done
done
refusal_of review-missing-command review
refusal_of review-correct-missing-options review correct --proposal p-1
refusal_of pr-missing-options pr
refusal_of workflows-missing-contract workflows
refusal_of review-accept-item-not-a-number review accept --proposal p-1 --item x

# The commands that drive a Foundry instance, against the Microcks that mocks it (the simulation of the instance, the
# command lines of cases.txt): standard output, error output, the files written and the exit code of each, as `<case>.txt`.
instance_cases() {
  local container="foundry-golden-microcks-$$"
  docker run -d --rm --name "$container" -p 127.0.0.1::8080 -e SERVICES_UPDATE_INTERVAL=- microcks/microcks-uber:1.16.0 > /dev/null
  trap 'docker stop "$container" > /dev/null 2>&1 || true; rm -rf "$WORK"' EXIT
  local port
  port="$(docker port "$container" 8080/tcp | head -1 | sed 's/.*://')"
  local waited=0
  until curl -sf "http://127.0.0.1:$port/api/health" > /dev/null; do
    if [ "$waited" -ge 120 ]; then
      echo "Microcks did not answer on port $port within 120 s (container $container)" >&2
      exit 1
    fi
    sleep 2
    waited=$((waited + 2))
  done
  curl -sf -X POST "http://127.0.0.1:$port/api/artifact/upload?mainArtifact=true" \
    -F "file=@$INSTANCE/foundry-instance.openapi.yaml" > /dev/null
  local url="http://127.0.0.1:$port/rest/Foundry+Instance+Simulation/1.0"
  local name language arguments
  while IFS='|' read -r name language arguments; do
    [[ -z "$name" || "$name" == \#* ]] && continue
    local run="$WORK/instance-$name"
    mkdir -p "$run"
    cp -R "$INSTANCE/fixtures/." "$run/"
    eval "set -- ${arguments//\{url\}/$url}"
    set +e
    (cd "$run" && LANG="${language}_US.UTF-8" JAVA_TOOL_OPTIONS="-Duser.language=$language -Duser.country=US" \
      foundry "$@") > "$run.out" 2> "$run.err"
    local code=$?
    set -e
    {
      echo "--- stdout"
      normalise < "$run.out"
      echo "--- stderr"
      normalise < "$run.err"
      echo "--- files"
      (cd "$run" && find . -type f | LC_ALL=C sort) | while read -r file; do
        case "$file" in
          ./capture.har | ./openapi.yaml | ./order.arazzo.yaml | ./body.md) ;;
          *) echo "== $file"; normalise < "$run/$file"; echo ;;
        esac
      done
      echo "--- exit code: $code"
    } > "$INSTANCE/$name.txt"
  done < "$INSTANCE/cases.txt"
  docker stop "$container" > /dev/null
  trap 'rm -rf "$WORK"' EXIT
}
instance_cases
echo "golden outputs written to $GOLDEN"
