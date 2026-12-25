#!/usr/bin/env bash
# Walkthrough 1.1: a contract deduced from the traffic of a service that has none.
source "$(dirname "$0")/../../lib.sh"
flow=greenhouse-lab
# Every compose call of this walkthrough keeps that name, or one of them would start Greenhouse again under its default.
export GREENHOUSE_SERVICE_NAME=$flow

title

step
need_stack
fresh_traffic
pause

step
run compose --profile demo up -d --build --no-deps --force-recreate --wait greenhouse otel-collector
pause

step
run compose --profile demo run --rm --no-deps demo-traffic
sleep 5
call nadia /api/traffic/bindings | jq -e --arg flow "$flow" '.unmatched[] | select(.service == $flow)' >/dev/null \
  && ok "Foundry received the traffic of $flow, bound to no contract" || ko "no traffic of $flow yet: wait a few seconds and run the step again"
pause

step
browse "#sources" "nadia / nadia-password"
patterns=$(call nadia /api/traffic/path-patterns)
printf '%s' "$patterns" | jq -r '.patterns[] | "   \(.pattern)  \(.calls) calls  \(.status)"'
if [ "${AUTO:-0}" = 1 ]; then
  for pattern in $(printf '%s' "$patterns" | jq -r '.patterns[] | select(.status == "proposed") | .pattern'); do
    call nadia "/api/traffic/path-patterns/confirmation" -o /dev/null -H 'Content-Type: application/json' \
      -d "{\"pattern\":\"$pattern\"}"
  done
  ok "patterns confirmed through the API (AUTO=1)"
fi
pause

step
browse "#generate"
preview=$(call nadia "/api/traffic/contracts?flow=$flow")
operations=$(printf '%s' "$preview" | jq '.contract.operations | length')
pending=$(printf '%s' "$preview" | jq '.contract.toConfirm | length')
[ "$operations" -gt 0 ] || ko "no operation yet: $pending paths wait for their pattern to be confirmed in Sources"
ok "$operations operations in the proposed contract, $pending still to confirm"
printf '%s' "$preview" | jq -e '.checks.deliverable' >/dev/null && ok "every check passed: the contract may leave Foundry" \
  || ko "a check of the proposed contract failed"
pause

step
browse ""
call nadia /api/proposed-contracts \
  | jq -e --arg flow "$flow" '.contracts[] | select(.flow == $flow)' >/dev/null \
  && ok "the contract of $flow is in the proposed contracts" || ko "the contract of $flow is not in the proposed contracts"
pause
