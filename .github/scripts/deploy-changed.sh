#!/usr/bin/env bash
# Tells the CI whether what the "Install on kind" job deploys changed: the .NET host and its projects, its image and
# chart (dotnet/deploy/), the kind script, the compose sample files it reuses (realm, contracts, team spaces, tokens,
# smoke test) or the workflow itself. Writes deploy=true|false to $GITHUB_OUTPUT. Any doubt (no base, unknown event) => true.
# Usage: deploy-changed.sh <workflow file that also counts as a change>
set -euo pipefail

workflow="$1"
deploy_paths="^(dotnet/(src|deploy)/|dotnet/Directory\.(Build|Packages)\.props$|global\.json$|samples/kind/|samples/docker-compose/(smoke\.sh$|keycloak/|contracts/|microcks/|team-spaces/|traffic/)|foundry-app/src/main/resources/i18n/|foundry-cli/src/main/resources/i18n/|foundry-infrastructure/src/main/resources/schema/|\.github/scripts/deploy-changed\.sh$|${workflow//./\\.}$)"

answer() {
  echo "deploy=$1" >> "$GITHUB_OUTPUT"
  echo "Deployment changed: $1 ($2)"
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
if grep -qE "$deploy_paths" <<< "$changed"; then
  answer true "$(grep -E "$deploy_paths" <<< "$changed" | head -5 | tr '\n' ' ')"
fi
answer false "no deployed path in the diff"
