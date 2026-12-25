#!/usr/bin/env bash
# Walkthrough 3.2: the .NET client of an API, written by the command its page gives.
source "$(dirname "$0")/../../lib.sh"
client="$SAMPLE/out/src/Generated/UnderwritingCases"

title

step
need_stack
pause

step
browse "#catalogue" "karim / karim-password"
pause

step
FOUNDRY_TOKEN=$(token karim)
export FOUNDRY_TOKEN
run compose --profile client run --rm --no-deps --user "$(id -u):$(id -g)" -e FOUNDRY_TOKEN foundry-client \
  client generate "Underwriting cases" --lang csharp
[ -s "$client/UnderwritingCasesClient.cs" ] && ok "the client is written" || ko "no client in $client"
pause

step
find "$client" -name '*.cs' | sed "s|$SAMPLE/out/|   |" | sort | head -12
grep -q "Underwriting+cases/1.0.0" "$client/UnderwritingCasesClient.cs" && ok "the client aims at the mock" || ko "the client does not aim at the mock"
pause
