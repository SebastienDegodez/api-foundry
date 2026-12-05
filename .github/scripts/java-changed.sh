#!/usr/bin/env bash
# Tells the CI whether the frozen Java/Quarkus code changed, so that its jobs
# (Maven build, mutation, kind, native image, CodeQL Java) are skipped otherwise.
# Writes java=true|false to $GITHUB_OUTPUT. Any doubt (no base, unknown event) => true.
# Usage: java-changed.sh <workflow file that also counts as a Java change>
set -euo pipefail

workflow="$1"
java_paths="^(foundry-[^/]+/|pom\.xml$|eclipse-formatter\.xml$|\.mvn/|mvnw|scripts/mutation\.sh$|\.github/scripts/java-changed\.sh$|${workflow//./\\.}$)"

answer() {
  echo "java=$1" >> "$GITHUB_OUTPUT"
  echo "Java changed: $1 ($2)"
  exit 0
}

case "${EVENT_NAME:-}" in
  pull_request) base="${BASE_SHA:-}" ;;
  push) base="${BEFORE_SHA:-}" ;;
  *) answer true "event ${EVENT_NAME:-unknown} runs everything" ;;
esac

if [[ -z "$base" || "$base" =~ ^0+$ ]] || ! git cat-file -e "${base}^{commit}" 2>/dev/null; then
  answer true "no base commit to compare with"
fi

changed="$(git diff --name-only "$base" HEAD)"
if grep -qE "$java_paths" <<< "$changed"; then
  answer true "$(grep -E "$java_paths" <<< "$changed" | head -5 | tr '\n' ' ')"
fi
answer false "no Java path in the diff"
