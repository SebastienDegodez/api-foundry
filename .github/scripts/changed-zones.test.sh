#!/usr/bin/env bash
# Test of changed-zones.sh: each case gives changed paths and the zones expected on (the others must be off).
# Usage: bash .github/scripts/changed-zones.test.sh
set -euo pipefail
script="$(dirname "$0")/changed-zones.sh"
failures=0

expect() {
  local expected="$1"; shift
  local actual
  actual="$(GITHUB_OUTPUT=/dev/stdout bash "$script" "$@" | { grep -E '^[a-z]+=true$' || true; } | cut -d= -f1 | sort | paste -sd ' ' -)"
  if [[ "$actual" != "$expected" ]]; then
    echo "FAIL: $* => [$actual], expected [$expected]"; failures=$((failures + 1))
  else
    echo "ok: $* => [$actual]"
  fi
}

expect "webui" webui/src/overview/ui/Overview.tsx
expect "webui" scripts/i18n-sync.mjs
expect "deploy dotnet" src/Foundry.Api/Program.cs
expect "dotnet" tests/Foundry.UnitTest/Features/x.feature
expect "dotnet" tests/Resources/api/served-operations.txt
expect "dotnet webui" tests/Resources/reference/operation-context/refunds-create.fr.md
expect "dotnet webui" tests/Resources/reference/web-page/content-security-policy.txt
expect "dotnet" scripts/aot-check.sh
expect "dotnet" scripts/mutation/merge.py
expect "dotnet" stryker-config.api.json
expect "deploy dotnet webui" src/Foundry.Infrastructure/Resources/i18n/messages.properties
expect "deploy" deploy/helm/foundry/values.yaml
expect "deploy dotnet" schemas/generate-report.v1.json
expect "deploy dotnet" deploy/helm/foundry/schema/sqlite/schema.sql
expect "deploy" deploy/helm/chart.test.sh
expect "deploy" samples/kind/install.sh
expect "deploy" deploy/Dockerfile
expect "dotnet mcp" deploy/mcp/Dockerfile deploy/mcp/templates/base.html
expect "dotnet mcp" deploy/mcp/configuration/api-foundry-mcp.json
expect "dotnet" samples/docker-compose/mcp/nginx.conf
expect "dotnet mcp" docs/brand/lockup-light.svg LICENSE
expect "clients deploy dotnet kiota" .config/dotnet-tools.json
expect "clients deploy dotnet kiota" src/Foundry.Infrastructure/ClientGeneration/KiotaOnPath.cs
expect "clients deploy dotnet" src/Foundry.Cli/KiotaLibrary.cs
expect "clients dotnet" tests/Foundry.IntegrationTest/Cli/CliRun.cs
expect "clients deploy dotnet webui" src/Foundry.Infrastructure/Resources/i18n/cli-messages_fr.properties
expect "clients dotnet kiota" tests/Resources/reference/order-api-1.3/order-api-1.3.yaml tests/Resources/reference/kiota-proof/order-api-1.3.examples.yaml
expect "clients dotnet kiota" tests/Foundry.IntegrationTest/ClientGeneration/KiotaProofTests.cs
expect "clients dotnet kiota" tests/Foundry.IntegrationTest/ClientGeneration/PythonKiotaProof.cs tests/Foundry.IntegrationTest/ClientGeneration/JavaKiotaProof.cs
expect "clients deploy dotnet kiota" src/Foundry.Infrastructure/Resources/kiota/python.json src/Foundry.Infrastructure/Resources/kiota/java.json
expect "clients deploy dotnet kiota" src/Foundry.Infrastructure/Resources/sdk/dotnet/ci.yml
expect "clients dotnet kiota" tests/Resources/reference/kiota-client/acme-payments-2.3.0.yaml
expect "clients deploy dotnet kiota" Directory.Packages.props
expect "clients deploy dotnet kiota" global.json
expect "clients deploy dotnet kiota" .config/kiota-binaries.sha256
expect "clients dotnet kiota" tests/Resources/openapi/hostile/codegen/hostile-api.yaml
expect "clients dotnet kiota" tests/Foundry.IntegrationTest/ClientGeneration/KiotaHostileProofTests.cs
expect "dotnet" tests/Resources/openapi/hostile/A.yaml
expect "dotnet" tests/Resources/reference/order-api-1.3-microcks/order-api-1.3.yaml
expect "" README.md docs/architecture/solution.md docs/architecture/pitfalls.md
expect "actions clients deploy dotnet kiota mcp webui" .github/workflows/ci.yml
expect "actions clients deploy dotnet kiota mcp webui" .github/scripts/changed-zones.sh
expect "actions" .github/dependabot.yml
expect "deploy dotnet webui" webui/package.json src/Foundry.Domain/X.cs

(( failures == 0 )) || { echo "$failures case(s) failed"; exit 1; }
