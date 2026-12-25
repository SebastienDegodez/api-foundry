#!/usr/bin/env bash
# Walkthrough 1.2: an existing contract completed from the traffic of its service.
source "$(dirname "$0")/../../lib.sh"
api="Greenhouse API"
query="api=Greenhouse%20API&version=1.0"
# Every compose call of this walkthrough keeps that name: it binds the flow to the contract Greenhouse API.
export GREENHOUSE_SERVICE_NAME=greenhouse-api

title

step
need_stack
fresh_traffic
pause

step
run grep -nE '^  /|operationId|enum:|required:' "$SAMPLE/contracts/greenhouse-api-1.0.yaml"
pause

step
run compose --profile demo up -d --build --no-deps --force-recreate --wait greenhouse otel-collector
run compose --profile demo run --rm --no-deps demo-traffic
sleep 5
call nadia /api/traffic/bindings \
  | jq -e --arg api "$api" '.apis[] | select(.apiName == $api) | .flows[] | select(.service == "greenhouse-api" and .exchanges > 0)' >/dev/null \
  && ok "the traffic of greenhouse-api is bound to the contract $api" || ko "no traffic bound to $api yet: wait a few seconds and run the step again"
pause

step
browse "#divergences" "nadia / nadia-password"
follow_ups=$(call nadia /api/traffic/divergences/follow-ups)
printf '%s' "$follow_ups" \
  | jq -r --arg api "$api" '.followUps[] | select(.divergence.apiName == $api) | .divergence as $d
      | "   \($d.operation)  \($d.part)  \($d.field // "" | if . == "" then $d.location else . end)  \($d.rule)  → \(.treatment)"'
call nadia /api/traffic/coverage \
  | jq -r --arg api "$api" '.apis[] | select(.apiName == $api) | .undocumented[] | "   not in the contract: \(.method) \(.pattern)  \(.calls) calls"'
pause

step
browse "#divergences"
if [ "${AUTO:-0}" = 1 ]; then
  for decision in status=contract-outdated species=implementation-suspect; do
    printf '%s' "$follow_ups" \
      | jq -c --arg f "${decision%%=*}" --arg c "${decision#*=}" '.followUps[] | select(.divergence.field == $f and .awaitsDecision) | .divergence + {choice: $c}' \
      | while read -r body; do
          call nadia "/api/traffic/divergences/decisions" -o /dev/null -H 'Content-Type: application/json' -d "$body"
        done
  done
  ok "decisions taken through the API (AUTO=1)"
fi
pause
call nadia /api/traffic/divergences/follow-ups \
  | jq -r --arg api "$api" '.followUps[] | select(.divergence.apiName == $api and .choice != "none") | "   \(.divergence.field): \(.choice) (\(.decider))"'

step
update=$(call nadia "/api/traffic/divergences/contract-update?$query")
printf '%s' "$update" | jq -r '.diff[] | select(.kind != "UNCHANGED") | "   \(if .kind == "ADDED" then "+" else "-" end) \(.text)"'
printf '%s' "$update" | jq -e '.diff[] | select(.kind == "ADDED" and (.text | test("flowering")))' >/dev/null \
  && ok "the contract update adds the status flowering" || ko "no flowering in the contract update: decide status as The contract is outdated"
printf '%s' "$update" | jq -e '.checks.deliverable' >/dev/null && ok "every check of the updated contract passed" \
  || ko "a check of the updated contract failed"
pause
