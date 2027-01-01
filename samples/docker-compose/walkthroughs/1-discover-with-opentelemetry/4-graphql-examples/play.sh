#!/usr/bin/env bash
# Walkthrough 1.4: the examples of a GraphQL API, from the calls it received.
source "$(dirname "$0")/../../lib.sh"
api="Claims graph"

title

step
need_stack
fresh_traffic
pause

step
run grep -nE '^type (Query|Mutation)|^  claim\(|^  declareClaim' "$SAMPLE/contracts/claims-graph-1.0.0.graphql"
pause

step
run compose --profile demo run --rm --no-deps graphql-traffic
sleep 2
call karim /api/traffic/bindings \
  | jq -e --arg api "$api" '.apis[] | select(.apiName == $api) | .flows[] | select(.service == "claims-graph" and .exchanges == 7)' >/dev/null \
  && ok "the 7 calls of claims-graph are bound to $api" || ko "no traffic bound to $api yet: wait a few seconds and run the step again"
pause

step
browse "#sources" "karim / karim-password"
found=$(call karim /api/traffic/candidates | jq -c --arg api "$api" '.apis[] | select(.apiName == $api)')
printf '%s' "$found" | jq -r '"   \(.candidates) candidates on \(.operations) operations", (.unread[] | "   not read: \(.calls), \(.reason)")'
printf '%s' "$found" | jq -e '.candidates == 5 and .operations == 2' >/dev/null && ok "one candidate per case" || ko "expected 5 candidates on 2 operations"
printf '%s' "$found" | jq -e '.unread == [{"reason": "no-request-body", "calls": 1}]' >/dev/null && ok "the call without the body of its request is told apart" \
  || ko "the call that was not read is not told"
pause

step
proposal=$(call karim /api/traffic/candidates -H 'Content-Type: application/json' -d "$(jq -nc --arg api "$api" '{apiName: $api, apiVersion: "1.0.0"}')")
browse "#review"
examples=$(printf '%s' "$proposal" | jq -r '.files[0].content')
printf '%s\n' "$examples" | sed 's/^/   /'
for expected in "claim: null" "FORBIDDEN" "declareClaim:"; do
  grep -qF "$expected" <<<"$examples" && ok "the examples hold $expected" || ko "no example holds $expected"
done
pause
