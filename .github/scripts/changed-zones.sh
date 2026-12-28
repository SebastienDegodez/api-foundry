#!/usr/bin/env bash
# Tells the CI which zones of the repository a push or a pull request changed, so that each job runs only when what it
# checks changed. Writes one `<zone>=true|false` line per zone to $GITHUB_OUTPUT (or stdout without it):
#   dotnet  - the .NET solution, its tests and the files they read, the chart's SQLite schema and API Foundry MCP (its
#             image, its configuration and the front of the sample, which the tests of Mcp/ run) among them (build,
#             tests, Native AOT)
#   webui   - the React web UI and its scripts, the back-end dictionaries i18n-sync.test.mjs compares, and the page and
#             context of reference the parity test of an operation reads, and the policy of the web page the journeys
#             run under (type-check, unit tests, build, Playwright)
#   deploy  - what the "Install on kind" job deploys: the .NET host, its image and chart, the kind and compose samples
#   mcp     - the API Foundry MCP image (deploy/mcp) and what it copies: the logo and the license
#   kiota   - the proofs of Kiota in .NET, Python and Java (EP-004-S03, S09, S20, S22): the version pinned, the generation of
#             clients, the reference contract order-api-1.3 and its verified examples, the hostile contract of the
#             generation, the proofs themselves; the .NET model of the SDK repositories (EP-007) and the contracts its proof
#             initialises, the .NET and package versions the model pins (global.json, Directory.Packages.props), the SHA-256
#             of the Kiota binaries the image carries
#   clients - the clients in the other languages of Kiota, which the command line writes with the library it carries: all
#             that kiota holds, that library, the texts of the command and what the tests run it with
#   actions - the workflows and their scripts
# A change of the CI itself (workflows, scripts) turns every zone on. Any doubt (no base, unknown event) => every zone on.
# Usage: changed-zones.sh            (EVENT_NAME, BASE_SHA, BEFORE_SHA from the workflow)
#        changed-zones.sh FILE...    (classifies the given paths: used by changed-zones.test.sh)
set -euo pipefail

declare -A patterns=(
  [dotnet]='^(src/|tests/|schemas/|deploy/helm/foundry/schema/|Foundry[^/]*\.slnx$|Directory\.(Build|Packages)\.props$|global\.json$|\.editorconfig$|\.config/|stryker-config(\.[a-z]+)?\.json$|scripts/[^/]*\.sh$|scripts/mutation/|deploy/mcp/|docs/brand/lockup-light\.svg$|LICENSE$|samples/docker-compose/mcp/nginx\.conf$)'
  [webui]='^(webui/|scripts/[^/]*\.mjs$|src/.*/(Resources/[^/]*\.resx|i18n/[^/]+\.(properties|json))$|tests/Resources/reference/(operation-context|web-page)/)'
  [deploy]='^(src/|deploy/(Dockerfile|helm/)|schemas/|\.config/(dotnet-tools\.json|kiota-binaries\.sha256)$|Directory\.(Build|Packages)\.props$|\.editorconfig$|global\.json$|samples/kind/|samples/docker-compose/(smoke\.sh$|keycloak/|contracts/|microcks/|team-spaces/|traffic/))'
  [mcp]='^(deploy/mcp/|docs/brand/lockup-light\.svg$|LICENSE$)'
  [kiota]='^(\.config/(dotnet-tools\.json|kiota-binaries\.sha256)$|Directory\.Packages\.props$|global\.json$|src/Foundry\.(Domain|Application|Infrastructure)/ClientGeneration/|src/Foundry\.Infrastructure/Resources/(kiota|sdk)/|src/Foundry\.Cli/ClientGenerateCommand\.cs$|tests/Resources/reference/(order-api-1\.3|kiota-proof|kiota-client)/|tests/Resources/openapi/hostile/codegen/|tests/Foundry\.IntegrationTest/ClientGeneration/)'
  [actions]='^\.github/'
)
patterns[clients]="${patterns[kiota]}|^(src/Foundry\.Cli/KiotaLibrary\.cs\$|src/Foundry\.Infrastructure/Resources/i18n/cli-messages[^/]*\$|tests/Foundry\.IntegrationTest/Cli/CliRun\.cs\$)"

zones=(dotnet webui deploy mcp kiota clients actions)
ci_itself='^\.github/(workflows/|scripts/)'

output="${GITHUB_OUTPUT:-/dev/stdout}"

answer_all() {
  echo "Every zone on: $1"
  for zone in "${zones[@]}"; do echo "$zone=true" >> "$output"; done
  exit 0
}

classify() {
  local changed="$1"
  if grep -qE "$ci_itself" <<< "$changed"; then
    answer_all "the CI changed ($(grep -E "$ci_itself" <<< "$changed" | head -3 | tr '\n' ' '))"
  fi
  for zone in "${zones[@]}"; do
    if grep -qE "${patterns[$zone]}" <<< "$changed"; then
      echo "$zone: true ($(grep -E "${patterns[$zone]}" <<< "$changed" | head -3 | tr '\n' ' '))"
      echo "$zone=true" >> "$output"
    else
      echo "$zone: false"
      echo "$zone=false" >> "$output"
    fi
  done
}

if (( $# > 0 )); then
  classify "$(printf '%s\n' "$@")"
  exit 0
fi

case "${EVENT_NAME:-}" in
  pull_request) base="${BASE_SHA:-}" ;;
  push) base="${BEFORE_SHA:-}" ;;
  *) answer_all "event ${EVENT_NAME:-unknown} runs everything" ;;
esac

if [[ -z "$base" || "$base" =~ ^0+$ ]] || ! git cat-file -e "${base}^{commit}" 2>/dev/null; then
  answer_all "no base commit to compare with"
fi

classify "$(git diff --name-only "$base" HEAD)"
