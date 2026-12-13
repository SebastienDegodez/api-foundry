#!/usr/bin/env bash
# Walkthrough 2: a contract deduced from the traffic of a service that has none. Read README.md first.
source "$(dirname "$0")/../lib.sh"
flow=greenhouse-lab
# Every compose call of this walkthrough keeps that name, or one of them would start Greenhouse again under its default.
export GREENHOUSE_SERVICE_NAME=$flow

title "Walkthrough 2 · A contract from the traffic" \
  "Greenhouse Lab, a plant-care service, runs in production without any contract. Its OpenTelemetry traces reach Foundry; Foundry names its paths, infers its schemas and proposes the OpenAPI contract its traffic implies. Only the structure is kept, never a value of the traffic."

step "Start the stack, with the OpenTelemetry demo (profile demo)"
need_stack demo
fresh_traffic
pause

step "Start Greenhouse under the name $flow"
say "Its service.name is $flow: no contract of Microcks bears that name, so Foundry keeps its traffic as a flow without" \
    "contract. Its traces go to an OpenTelemetry Collector, which exports them to Foundry with payments-team's token" \
    "(x-foundry-token)."
run compose --profile demo up -d --no-deps --force-recreate --wait greenhouse otel-collector
pause

step "A user navigates: Greenhouse receives calls"
say "samples/docker-compose/greenhouse/traffic.sh plays the same session each time: list the plants, read four of them," \
    "plant a chive, water two plants, ask for a plant that does not exist (404), three rounds."
run compose --profile demo run --rm --no-deps demo-traffic
sleep 5
NADIA=$(token nadia)
curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/bindings" | jq -e --arg flow "$flow" '.unmatched[] | select(.service == $flow)' >/dev/null \
  && ok "Foundry received the traffic of $flow, bound to no contract" || ko "no traffic of $flow yet: wait a few seconds and run the step again"
pause

step "Sources: name the paths"
say "Sign in as nadia / nadia-password (payments-team). In Sources › Path patterns, Foundry proposes a pattern per path:" \
    "/plants/{id} takes its parameter name from the contract Greenhouse API, /plants/{plantId}/waterings from the" \
    "segment before it. Confirm each pattern (Confirm), or correct one: only confirmed patterns become operations." \
    "Tutorial › Build a contract from the traffic shows the way."
browse "#sources" "nadia / nadia-password"
patterns=$(curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/path-patterns")
printf '%s' "$patterns" | jq -r '.patterns[] | "   \(.pattern)  \(.calls) calls  \(.status)"'
if [ "${AUTO:-0}" = 1 ]; then
  for pattern in $(printf '%s' "$patterns" | jq -r '.patterns[] | select(.status == "proposed") | .pattern'); do
    curl -fsS -o /dev/null -H "Authorization: Bearer $NADIA" -H 'Content-Type: application/json' \
      -d "{\"pattern\":\"$pattern\"}" "$API/api/traffic/path-patterns/confirmation"
  done
  ok "patterns confirmed through the API (AUTO=1)"
fi
pause

step "Generate › Contract from traffic"
say "In Generate, 1 · What to build: Contract from traffic. 1 · Flow without contract: $flow. Then Preview changes:" \
    "the operations, their parameters and their schemas, inferred from what was observed, and the checks of every" \
    "delivery (OpenAPI valid, no secret)."
browse "#generate"
preview=$(curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/contracts?flow=$flow")
printf '%s' "$preview" | jq -r '.contract.operations[]? | "   \(.method) \(.pattern // .path // .operation)"' 2>/dev/null || true
operations=$(printf '%s' "$preview" | jq '.contract.operations | length')
pending=$(printf '%s' "$preview" | jq '.contract.toConfirm | length')
[ "$operations" -gt 0 ] && ok "$operations operations in the proposed contract, $pending still to confirm" \
  || say "No operation yet: $pending paths wait for their pattern to be confirmed in Sources."
printf '%s' "$preview" | jq -e '.checks.deliverable' >/dev/null && ok "every check passed: the contract may leave Foundry"
pause

step "Overview › Proposed contracts"
say "The preview is now a proposed contract, pending review: Read it (its operations, the fields required or optional)," \
    "then Accept or Reject it. Download OpenAPI in Generate gives the file to import in Microcks: the service then has" \
    "a contract, and walkthrough 3 shows what happens when the service and its contract drift apart."
browse ""
curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/proposed-contracts" \
  | jq -e --arg flow "$flow" '.contracts[] | select(.flow == $flow and .state == "pending")' >/dev/null \
  && ok "the contract of $flow waits for a decision in Overview › Proposed contracts"
pause

say "" "Done. Greenhouse still runs as $flow: walkthrough 3 starts it again under its contract's name."
