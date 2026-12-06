#!/usr/bin/env bash
# The parity contract of the migration (EP-014): Microcks (Testcontainers) imports the OpenAPI of the Java HTTP API
# (docs/migration/foundry-api-java.yaml) with the requests of docs/migration/parity/foundry-api-examples.yaml, then tests
# the .NET host, started on a real port, with its OpenAPI schema runner, on the operations ported so far
# (docs/migration/parity/ported-operations.txt: add a line, and an example, with each story that ports a route).
# The test is Foundry.IntegrationTest's ParityContractTest: CI runs it with the other integration tests.
# Needs Docker. Usage: scripts/migration/parity-contract.sh [--no-build]
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$root"
if [[ "${1:-}" != "--no-build" ]]; then
  dotnet build dotnet/Foundry.slnx -c Release
fi
echo "Parity contract on: $(grep -vE '^\s*(#|$)' docs/migration/parity/ported-operations.txt | paste -sd ',' -)"
dotnet test --project dotnet/tests/Foundry.IntegrationTest -c Release --no-build --filter-class "*.ParityContractTest"
