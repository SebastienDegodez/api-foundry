#!/usr/bin/env bash
# Walkthrough 4: Arazzo workflows discovered in the correlated traffic of an insurance service. Read README.md first.
source "$(dirname "$0")/../lib.sh"
contract="$SAMPLE/contracts/underwriting-cases-1.0.0.yaml"
tmp="${TMPDIR:-/tmp}"
out="${OUT:-${tmp%/}/foundry-walkthrough-4}"

title "Walkthrough 4 · Discover the Arazzo workflows" \
  "Underwriting cases is the API advisors use to underwrite a company's insurance: open a case, wait for the data review, validate the data, wait for the suggestion, decide. Each advisor session carries an x-correlation-id header; Foundry groups the calls of a session and turns the journey most sessions follow into an Arazzo 1.1 workflow."

step "Start the stack (profiles demo and insurance)"
need_stack demo insurance
fresh_traffic
pause

step "The contract"
say "contracts/underwriting-cases-1.0.0.yaml, imported in Microcks: five operations. Its links say which output feeds" \
    "which input (caseId from the 202 of createUnderwritingCase), its named examples tell one case: UW-1002," \
    "Atelier Mécanique Durand. A workflow step takes an operation and one of these examples; no value of the traffic."
run grep -nE 'operationId:|operationRef|caseId: \$response|^ +atelier-durand[a-z-]*:' "$contract"
pause

step "Start the underwriting service"
say "A small .NET service (samples/docker-compose/underwriting) that implements the contract, its cases in memory. Its" \
    "service.name is underwriting-cases, which binds its traffic to the contract by name; it sends its spans straight" \
    "to Foundry with claims-team's token."
run compose --profile insurance up -d --build --no-deps --force-recreate --wait underwriting
pause

step "Advisors at work"
say "underwriting/advisor.sh replays the same navigation each time: two rounds of five companies. For each, open the case," \
    "poll it until the data review, validate the data, poll until the decision, decide. An unknown company skips the" \
    "data review; for Restaurant Le Vieux Moulin the advisor first forgets to acknowledge the reasons (400)."
run compose --profile insurance run --rm --no-deps advisor-navigation
sleep 5
KARIM=$(token karim)
curl -fsS -H "Authorization: Bearer $KARIM" "$API/api/traffic/bindings" \
  | jq -e '.apis[] | select(.apiName == "Underwriting cases") | .flows[] | select(.service == "underwriting-cases" and .exchanges > 0)' >/dev/null \
  && ok "the traffic of underwriting-cases is bound to the contract Underwriting cases" || ko "no traffic of underwriting-cases yet: wait a few seconds and run the step again"
pause

step "Workflows › Build from traffic"
say "Sign in as karim / karim-password (claims-team). In Workflows, Build from traffic: Contract (OpenAPI) is the file" \
    "above, Correlation header is x-correlation-id. Leave Fall back to trace_id off: every advisor call carries the" \
    "header. Then Build the workflows from traffic. Tutorial › Chain operations with Arazzo shows the way."
browse "#workflows" "karim / karim-password"
built=$(curl -fsS -H "Authorization: Bearer $KARIM" -F "contract=@$contract" -F header=x-correlation-id -F traceFallback=false "$API/api/workflows/traffic")
printf '%s' "$built" | jq -r '.workflows.workflows[] | "   \(.workflow.workflowId) · \(.journey.sessions) sessions", (.workflow.steps[] | "     \(.position). \(.stepId)  \(.operation)  example \(.example)"),
  (.journey.variants[] | "   variant · \(.sessions) sessions: \(.operations | join(" → "))")'
printf '%s' "$built" | jq -e '.workflows.workflows[] | select(.journey.correlation == "x-correlation-id" and (.workflow.steps | length) == 5)' >/dev/null \
  && ok "one workflow of five steps, built from the sessions of x-correlation-id" || ko "no workflow of five steps"
printf '%s' "$built" | jq -e '.deliveries[] | select(.checks.deliverable)' >/dev/null && ok "every check passed (Arazzo 1.1, no secret)"
pause

step "Download .arazzo.yaml"
say "Download .arazzo.yaml gives the workflow. Consecutive polls of the same case collapse into one step; caseId flows" \
    "from the 202 of the first step to every later one, through the contract's links."
delivery=$(printf '%s' "$built" | jq -c '.deliveries[0]')
mkdir -p "$out"
curl -fsS -H "Authorization: Bearer $KARIM" -F "contract=@$contract" -F header=x-correlation-id -F traceFallback=false \
  -F "workflow=$(printf '%s' "$delivery" | jq -r .workflowId)" -F "previewed=$(printf '%s' "$delivery" | jq -r .digest)" \
  -o "$out/underwriting.arazzo.yaml" "$API/api/workflows/traffic/file"
run grep -nE 'arazzo:|workflowId:|stepId:|operationId:|caseId' "$out/underwriting.arazzo.yaml"
ok "written to $out/underwriting.arazzo.yaml"
pause

step "Compare with the workflow written by hand"
say "The team of arazzo-insurance-demo wrote underwriting.arazzo.yaml by hand. Its workflow advisorValidatesThenDecides" \
    "has the same five steps: openCase, waitForDataReview, validateData, waitForSuggestion, decide. The traffic found" \
    "the journey; the hand added what traffic cannot show: retries while a case is not ready, and the success criteria" \
    "on its status. The variant (no data review) is unknownCustomerNeedsNoAnalysis, the journey of an unknown company." \
    "The refusals (400) make no journey: only 2xx calls are read, so the hand's error workflows stay the hand's."
if [ -n "${ARAZZO_DEMO:-}" ] && [ -f "$ARAZZO_DEMO/contracts/underwriting.arazzo.yaml" ]; then
  awk '/workflowId:/ { keep = ($NF == "advisorValidatesThenDecides" || $NF == "unknownCustomerNeedsNoAnalysis") }
       keep && /workflowId:|stepId:/ { sub(/^ +- /, ""); print "   " $0 }' "$ARAZZO_DEMO/contracts/underwriting.arazzo.yaml"
fi
pause

say "" "Done. The four walkthroughs are played; walkthroughs/README.md lists them."
