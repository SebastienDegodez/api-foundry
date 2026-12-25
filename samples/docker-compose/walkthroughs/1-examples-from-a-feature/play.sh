#!/usr/bin/env bash
# Walkthrough 1: examples from a contract and the team's Gherkin scenarios. Read README.md first.
source "$(dirname "$0")/../lib.sh"
here="$SAMPLE/walkthroughs/1-examples-from-a-feature"

title "Walkthrough 1 · Examples from a contract and its scenarios" \
  "Claims API 1.0 is in Microcks without a single example. The claims team writes its scenarios in Gherkin; Foundry turns each row of their Examples into an example of the API, and Microcks can mock it."

step "Start API Foundry, Keycloak and Microcks"
need_stack
pause

step "The contract: Claims API 1.0, imported in Microcks"
say "Three operations: declare a claim, read it, close it. Constraints (amounts, dates, enumerations) but no example." \
    "microcks-import imported it from samples/docker-compose/contracts/claims-api-1.0.yaml."
run grep -E '^  /|operationId' "$SAMPLE/contracts/claims-api-1.0.yaml"
curl -fs "http://localhost:8585/api/services?size=100" | jq -e '.[] | select(.name == "Claims API" and .version == "1.0")' >/dev/null \
  && ok "Microcks holds Claims API 1.0" || ko "Claims API 1.0 is not in Microcks: docker compose ... restart microcks-import"
pause

step "The scenarios: claims.feature"
say "Each scenario names its operation with a tag (@operation:POST_/claims). Each row of its Examples table becomes one" \
    "example; a column gives the field of the same name its value. The contract still has the last word on what it" \
    "fixes itself: an enumerated field (kind, status) takes the contract's value (PRD §9), so the file leaves them out."
run cat "$here/claims.feature"
pause

step "Check the scenarios against the contract, as the Generate screen does when you drop the file"
KARIM=$(token karim)
run curl -fsS -H "Authorization: Bearer $KARIM" "$API/api/proposals/scenarios/check" \
  -F name="Claims API" -F version=1.0 -F feature=@"$here/claims.feature" -F featurePath=claims.feature | jq .
pause

step "Generate in the page"
say "Sign in as karim / karim-password (claims-team). In Generate:" \
    "  1 · What to build: Examples from a contract" \
    "  1 · Contract: API imported in Microcks › Claims API 1.0 (a common API: no team owns it, every team may use it)" \
    "  2 · Scenarios: drop samples/docker-compose/walkthroughs/1-examples-from-a-feature/claims.feature" \
    "  then Generate examples. The Review opens on the proposal." \
    "Lost? Tutorial (top bar) › Deliver examples from a contract walks you through the same screens."
browse "#generate" "karim / karim-password"
pause

step "What the Review shows"
say "Five examples, one per row: declarer-un-sinistre-1 to 3, consulter-un-sinistre-1, clore-un-sinistre-1. Each value" \
    "says where it comes from: gherkin for the cells of the table, contract for kind and status, a generator for the rest." \
    "The same request, made through the API:"
proposal=$(curl -fsS -X POST -H "Authorization: Bearer $KARIM" "$API/api/proposals/scenarios" \
  -F name="Claims API" -F version=1.0 -F features=@"$here/claims.feature" -F featurePaths=claims.feature)
printf '%s' "$proposal" | jq -r '.proposal.files[0].content' | sed -n '1,26p' | sed 's/^/   /'
count=$(printf '%s' "$proposal" | jq -r '.proposal.files[0].content' | grep -cE '^    [a-z-]+-[0-9]+:$')
[ "$count" -eq 5 ] && ok "5 examples proposed, one per row of Examples" || ko "expected 5 examples, got $count"
pause

step "Decide"
say "Accept the examples one by one (or reject one: say why), then Preview: the checks run (OpenAPI valid, APIExamples" \
    "valid, bodies conform, no secret) before anything leaves Foundry. Here no forge is simulated: Approve, then" \
    "Download ZIP, and import it into Microcks to mock Claims API with these examples."
browse "#review"
pause

say "" "Done. Next: walkthrough 2, a contract from the traffic of a service that has none."
