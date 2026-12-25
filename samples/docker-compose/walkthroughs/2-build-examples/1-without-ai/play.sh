#!/usr/bin/env bash
# Walkthrough 2.1: examples from a contract and the team's Gherkin scenarios, without AI.
source "$(dirname "$0")/../../lib.sh"

title

step
need_stack
pause

step
run grep -E '^  /|operationId' "$SAMPLE/contracts/claims-api-1.0.yaml"
curl -fs "http://localhost:8585/api/services?size=100" | jq -e '.[] | select(.name == "Claims API" and .version == "1.0")' >/dev/null \
  && ok "Microcks holds Claims API 1.0" || ko "Claims API 1.0 is not in Microcks: docker compose ... restart microcks-import"
pause

step
run cat "$HERE/claims.feature"
linked=$(call karim "/api/proposals/scenarios/check" \
  -F name="Claims API" -F version=1.0 -F feature=@"$HERE/claims.feature" -F featurePath=claims.feature | jq .linkedOperations)
[ "$linked" = 3 ] && ok "each scenario is linked to an operation of the contract" || ko "$linked of 3 scenarios linked to an operation"
pause

step
browse "#generate" "karim / karim-password"
pause

step
proposal=$(call karim "/api/proposals/scenarios" -X POST \
  -F name="Claims API" -F version=1.0 -F features=@"$HERE/claims.feature" -F featurePaths=claims.feature)
printf '%s' "$proposal" | jq -r '.proposal.files[0].content' | sed -n '1,26p' | sed 's/^/   /'
count=$(printf '%s' "$proposal" | jq -r '.proposal.files[0].content' | grep -cE '^    [a-z-]+-[0-9]+:$')
[ "$count" -eq 5 ] && ok "5 examples proposed, one per row" || ko "expected 5 examples, got $count"
printf '%s' "$proposal" | jq -e '[.. | .kind? // empty] | index("ai") == null' >/dev/null && ok "no value comes from an AI" || ko "a value comes from an AI"
pause

step
browse "#review"
pause
