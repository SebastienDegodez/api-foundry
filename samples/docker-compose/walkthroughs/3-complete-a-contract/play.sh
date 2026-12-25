#!/usr/bin/env bash
# Walkthrough 3: an existing contract completed from the traffic of its service. Read README.md first.
source "$(dirname "$0")/../lib.sh"
api="Greenhouse API"
query="api=Greenhouse%20API&version=1.0"
# Every compose call of this walkthrough keeps that name: it binds the flow to the contract Greenhouse API.
export GREENHOUSE_SERVICE_NAME=greenhouse-api

title "Walkthrough 3 · Complete an existing contract" \
  "Greenhouse API has a contract in Microcks, written before the last changes of the service. The traffic shows what the contract does not say: a new path, new fields, a new status, an answer it does not declare. For each gap the team decides who is right; Foundry then writes the contract update."

step "Start the stack"
need_stack
fresh_traffic
pause

step "The contract as it stands"
say "contracts/greenhouse-api-1.0.yaml, imported in Microcks: three operations, the statuses seedling, growing and ready," \
    "a required species. No waterings, no moisture, no 404."
run grep -nE '^  /|operationId|enum:|required:' "$SAMPLE/contracts/greenhouse-api-1.0.yaml"
pause

step "Start Greenhouse under its contract's name, and replay a navigation"
say "Its service.name is greenhouse-api: Foundry binds its traffic to the contract Greenhouse API by name. The navigation" \
    "is the one of walkthrough 2: list, read, plant, water, ask for an unknown plant."
run compose --profile demo up -d --build --no-deps --force-recreate --wait greenhouse otel-collector
run compose --profile demo run --rm --no-deps demo-traffic
sleep 5
NADIA=$(token nadia)
curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/bindings" \
  | jq -e --arg api "$api" '.apis[] | select(.apiName == $api) | .flows[] | select(.service == "greenhouse-api" and .exchanges > 0)' >/dev/null \
  && ok "the traffic of greenhouse-api is bound to the contract $api" || ko "no traffic bound to $api yet: wait a few seconds and run the step again"
pause

step "Contract vs traffic: what the contract does not say"
say "Sign in as nadia / nadia-password. Contract vs traffic lists, per operation, each departure of the traffic from the" \
    "contract. Some are signals (a field or an answer not declared); others wait for a decision (a value outside the" \
    "enum or the type). Below, Contract coverage lists the paths the traffic uses and the contract ignores." \
    "Tutorial › Discover what the contract does not say shows the way."
browse "#divergences" "nadia / nadia-password"
curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/divergences/follow-ups" \
  | jq -r --arg api "$api" '.followUps[] | select(.divergence.apiName == $api) | .divergence as $d
      | "   \($d.operation)  \($d.part)  \($d.field // "" | if . == "" then $d.location else . end)  \($d.rule)  → \(.treatment)"'
curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/coverage" \
  | jq -r --arg api "$api" '.apis[] | select(.apiName == $api) | .undocumented[] | "   not in the contract: \(.method) \(.pattern)  \(.calls) calls"'
pause

step "Who is right?"
say "Review GET /plants/{id}. In Who is right?, pick in the Divergence list each one that waits for a decision:"
say "  · 200 · species = null: the fern was never given a species, yet the contract requires one. Choose The implementation looks wrong, then Propose the Microcks test: the click records the decision, the contract stays as is, and a link leads to the test of GET /plants/{id} in Microcks."
say "  · 200 · status = flowering: the service has a new status. Choose The contract is outdated, then Create PR on git: the click records the decision and opens the update of the next step."
say "A decision is kept in the decision journal (volume foundry-decisions): on a second run it is already taken."
follow_ups=$(curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/divergences/follow-ups")
if [ "${AUTO:-0}" = 1 ]; then
  for decision in status=contract-outdated species=implementation-suspect; do
    printf '%s' "$follow_ups" \
      | jq -c --arg f "${decision%%=*}" --arg c "${decision#*=}" '.followUps[] | select(.divergence.field == $f and .awaitsDecision) | .divergence + {choice: $c}' \
      | while read -r body; do
          curl -fsS -o /dev/null -H "Authorization: Bearer $NADIA" -H 'Content-Type: application/json' -d "$body" "$API/api/traffic/divergences/decisions"
        done
  done
  ok "decisions taken through the API (AUTO=1)"
fi
curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/divergences/follow-ups" \
  | jq -r --arg api "$api" '.followUps[] | select(.divergence.apiName == $api and .choice != "none") | "   \(.divergence.field): \(.choice) (\(.decider))"'
curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/divergences/test-proposal?$query&operation=GET%20%2Fplants%2F%7Bid%7D" \
  | jq -r '"   Microcks test of \(.operation): \(.address)"'
pause

step "The contract update"
say "Create PR on git, on the divergence decided The contract is outdated, opened the update: the contract with the lines" \
    "the decisions change, and the checks of every delivery. Greenhouse API was read in Microcks, not in a team" \
    "repository: there is no pull request to open, so Download fixed contract gives the file to commit yourself."
say "Signals (moisture, the 404) change no line: the contract update writes only what a decision settled. The waterings" \
    "path is in Contract coverage: Propose the addition gives the snippet to add to the contract."
update=$(curl -fsS -H "Authorization: Bearer $NADIA" "$API/api/traffic/divergences/contract-update?$query")
printf '%s' "$update" | jq -r '.diff[] | select(.kind != "UNCHANGED") | "   \(if .kind == "ADDED" then "+" else "-" end) \(.text)"'
printf '%s' "$update" | jq -e '.diff[] | select(.kind == "ADDED" and (.text | test("flowering")))' >/dev/null \
  && ok "the contract update adds the status flowering" || ko "no flowering in the contract update: decide status as The contract is outdated"
printf '%s' "$update" | jq -e '.checks.deliverable' >/dev/null && ok "every check of the updated contract passed"
pause

say "" "Done. Walkthrough 4 starts another service, whose calls chain into workflows."
