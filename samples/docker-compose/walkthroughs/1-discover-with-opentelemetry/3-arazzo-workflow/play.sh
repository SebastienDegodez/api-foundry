#!/usr/bin/env bash
# Walkthrough 1.3: an Arazzo workflow discovered in the correlated traffic of an insurance service.
source "$(dirname "$0")/../../lib.sh"
contract="$SAMPLE/contracts/underwriting-cases-1.0.0.yaml"

title

step
need_stack
fresh_traffic
pause

step
run grep -nE 'operationId:|operationRef|caseId: \$response|^ +atelier-durand[a-z-]*:' "$contract"
pause

step
run compose --profile insurance up -d --build --no-deps --force-recreate --wait underwriting
pause

step
run compose --profile insurance run --rm --no-deps advisor-navigation
sleep 5
call karim /api/traffic/bindings \
  | jq -e '.apis[] | select(.apiName == "Underwriting cases") | .flows[] | select(.service == "underwriting-cases" and .exchanges > 0)' >/dev/null \
  && ok "the traffic of underwriting-cases is bound to the contract Underwriting cases" || ko "no traffic of underwriting-cases yet: wait a few seconds and run the step again"
pause

step
browse "#workflows" "karim / karim-password"
built=$(call karim "/api/workflows/traffic" -F "contract=@$contract" -F header=x-correlation-id -F traceFallback=false)
printf '%s' "$built" | jq -r '.workflows.workflows[] | "   \(.workflow.workflowId) · \(.journey.sessions) sessions", (.workflow.steps[] | "     \(.position). \(.stepId)  \(.operation)  example \(.example)"),
  (.journey.variants[] | "   variant · \(.sessions) sessions: \(.operations | join(" → "))")'
printf '%s' "$built" | jq -e '.workflows.workflows[] | select(.journey.correlation == "x-correlation-id" and .journey.sessions == 8 and (.workflow.steps | length) == 5)' >/dev/null \
  && ok "one workflow of five steps, found in 8 sessions" || ko "no workflow of five steps found in 8 sessions"
printf '%s' "$built" | jq -e '.deliveries[] | select(.checks.deliverable)' >/dev/null && ok "every check passed (Arazzo, no secret)" \
  || ko "a check of the workflow failed"
pause

step
delivery=$(printf '%s' "$built" | jq -c '.deliveries[0]')
call karim "/api/workflows/traffic/file" -F "contract=@$contract" -F header=x-correlation-id -F traceFallback=false \
  -F "workflow=$(printf '%s' "$delivery" | jq -r .workflowId)" -F "previewed=$(printf '%s' "$delivery" | jq -r .digest)" \
  -o "$SAMPLE/out/underwriting.arazzo.yaml"
run grep -nE 'arazzo:|workflowId:|stepId:|operationId:|caseId' "$SAMPLE/out/underwriting.arazzo.yaml"
ok "written to samples/docker-compose/out/underwriting.arazzo.yaml"
pause
