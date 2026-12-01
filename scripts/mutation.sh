#!/usr/bin/env bash
# Mutation testing of the core (foundry-domain + foundry-application).
#
# Usage:
#   scripts/mutation.sh               full run on the core, with local PIT history
#   scripts/mutation.sh --since REF   differential run: only the core classes
#                                     changed between REF and HEAD are mutated
#                                     (e.g. --since origin/main)
set -euo pipefail

cd "$(dirname "$0")/.."

# Never leave a previous report for a reader to mistake for this run.
rm -rf target/pit-reports

core_sources=(foundry-domain/src/main/java foundry-application/src/main/java)

since=
while [[ $# -gt 0 ]]; do
  case "$1" in
    --since)
      since=${2:?--since needs a git reference}
      shift 2
      ;;
    *)
      echo "Unknown argument: $1" >&2
      exit 2
      ;;
  esac
done

if [[ -n "$since" ]]; then
  base=$(git merge-base "$since" HEAD)
  # Added, copied, modified or renamed production classes of the core.
  mapfile -t changed < <(
    git diff --name-only --diff-filter=ACMR "$base" HEAD -- "${core_sources[@]}" |
      grep '\.java$' || true
  )

  if [[ ${#changed[@]} -eq 0 ]]; then
    echo "No core class changed since $since: mutation testing skipped."
    exit 0
  fi

  targets=()
  for file in "${changed[@]}"; do
    class=${file#*/src/main/java/}
    class=${class%.java}
    class=${class//\//.}
    # The class itself and its nested classes, nothing else.
    targets+=("$class" "$class\$*")
  done
  target_classes=$(IFS=,; echo "${targets[*]}")

  echo "Mutating ${#changed[@]} core class(es) changed since $since:"
  printf '  - %s\n' "${changed[@]}"

  # An interface or a record without logic yields no mutant: not a failure.
  mvn -B -q -pl foundry-application -am test-compile org.pitest:pitest-maven:mutationCoverage \
    -DtargetClasses="$target_classes" \
    -DfailWhenNoMutations=false
  exit 0
fi

fingerprint=foundry-application/target/pit-history-inputs.sha
inputs_hash=$(
  {
    for pom in pom.xml foundry-domain/pom.xml foundry-application/pom.xml; do
      printf '%s\0' "$pom"
      git hash-object -- "$pom" || exit 1
    done
    find foundry-domain/src/test foundry-application/src/test \
      -type f -path '*/resources/*' -print0 |
      LC_ALL=C sort -z |
      while IFS= read -r -d '' resource; do
        printf '%s\0' "$resource"
        git hash-object -- "$resource" || exit 1
      done
  } | git hash-object --stdin
)

# PIT hashes Java tests, but not the resources read by their runners.
previous_hash=
if [[ -f "$fingerprint" ]]; then
  previous_hash=$(cat "$fingerprint")
fi
if [[ "$previous_hash" != "$inputs_hash" ]]; then
  rm -f foundry-application/target/pit-history.bin
fi

if mvn -B -q -pl foundry-application -am test-compile org.pitest:pitest-maven:mutationCoverage; then
  printf '%s\n' "$inputs_hash" > "$fingerprint"
else
  result=$?
  rm -f foundry-application/target/pit-history.bin foundry-application/target/pit-history-inputs.sha
  exit "$result"
fi
