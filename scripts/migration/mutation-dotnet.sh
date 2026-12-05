#!/usr/bin/env bash
# Mutation testing of the .NET core with Stryker.NET (Microsoft Testing Platform runner, preview), run at the end of
# each migration epic. Fails under 90 %, the threshold of the Java gate.
# Usage: scripts/migration/mutation-dotnet.sh [Foundry.Domain.csproj | Foundry.Application.csproj]
set -euo pipefail

root="$(cd "$(dirname "$0")/../.." && pwd)"
project="${1:-Foundry.Domain.csproj}"
export PATH="$PATH:$HOME/.dotnet/tools"
command -v dotnet-stryker >/dev/null || dotnet tool install --global dotnet-stryker
cd "$root/dotnet/tests/Foundry.UnitTest"
dotnet-stryker --test-runner mtp --project "$project" --break-at 90 --reporter cleartext --reporter html
