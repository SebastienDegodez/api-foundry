#!/usr/bin/env bash
# End-to-end smoke test of the running sample stack (README.md). Needs only bash, curl and jq.
#   ./smoke.sh            exit code 0 when no route is KO
# Tokens come from Keycloak's direct grant on the dedicated client foundry-smoke (never the web page's client).
# No -e: a failing route must not stop the run, every call is judged by its status and counted.
set -uo pipefail

here="$(cd "$(dirname "$0")" && pwd)"
API="${FOUNDRY_API:-http://localhost:8088}"
MICROCKS="${MICROCKS_URL:-http://localhost:8585}"
KEYCLOAK="${KEYCLOAK_URL:-http://localhost:8180}"
OTLP="${FOUNDRY_OTLP_HTTP:-http://localhost:14318}"
TEAM_TOKEN="${FOUNDRY_TEAM_TOKEN:-fdy_5b0e9c71d4a2e83f2a}"
CLAIMS_TOKEN="${FOUNDRY_CLAIMS_TOKEN:-fdy_7c31a9e4f05b62d8c1}"
TEAM="payments-team"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
rows="$work/rows"
: > "$rows"
ko=0

token() {
  curl -fsS --max-time 30 "$KEYCLOAK/realms/foundry/protocol/openid-connect/token" \
    -d grant_type=password -d client_id=foundry-smoke -d "username=$1" -d "password=$2" | jq -er .access_token
}

# call <label> <expected statuses, | separated; 501 means "501 expected, not delivered yet"> <token> <method> <path> [curl args...]
# The body of the answer is kept in $work/body, its status in $status.
call() {
  local label="$1" expected="$2" bearer="$3" method="$4" path="$5"
  shift 5
  local auth=()
  [[ -n "$bearer" ]] && auth=(-H "Authorization: Bearer $bearer")
  status=$(curl -s -o "$work/body" -w '%{http_code}' --max-time 90 --connect-timeout 10 -X "$method" ${auth[@]+"${auth[@]}"} "$@" "$API$path")
  local verdict
  if [[ "|$expected|" == *"|$status|"* ]]; then
    # 501 is the placeholder of an adapter not delivered yet (EP-014-S03).
    if [[ "$status" == "501" ]]; then verdict="501-EXPECTED"; else verdict="OK"; fi
  else
    verdict="KO"; ko=$((ko + 1))
    echo "KO $method $path -> $status: $(head -c 300 "$work/body")" >> "$work/failures"
  fi
  printf '%s\t%s\t%s\t%s\n' "$label" "$method $path" "$status" "$verdict" >> "$rows"
}

echo "== tokens"
NADIA=$(token nadia nadia-password) || { echo "no token for nadia: is the stack up (docker compose -p foundry-sample up -d)?"; exit 2; }
KARIM=$(token karim karim-password) || { echo "no token for karim"; exit 2; }
ADA=$(token ada ada-password) || { echo "no token for ada"; exit 2; }
echo "nadia (payments-team), karim (claims-team), ada (foundry-admins)"
nadia_groups=$(cut -d. -f2 <<<"$NADIA" | tr '_-' '/+' | base64 -d 2>/dev/null | jq -c '{aud,groups}') && echo "nadia's token: $nadia_groups"

echo "== probes and messages"
for probe in /q/health /q/health/live /q/health/ready /q/health/started; do call probe 200 "" GET "$probe"; done
call "messages (en)" 200 "$NADIA" GET /api/messages
call "messages (fr)" 200 "$NADIA" GET /api/messages -H 'Accept-Language: fr'
call algorithms 200 "$NADIA" GET /api/algorithms

echo "== team space and team folder"
call "team space" 200 "$NADIA" GET /api/team-space
call "team dictionaries" 200 "$NADIA" GET /api/team-space/dictionaries
call "team setup" 200 "$NADIA" GET /api/team-space/setup
call "team folder" 200 "$NADIA" GET /api/team-folder
call "team folder settings" 200 "$NADIA" GET /api/team-folder/settings
call "team memory" 200 "$NADIA" GET /api/team-memory
call "dictionary proposals" 200 "$NADIA" GET /api/dictionary-proposals
call "skills" "200|501" "$NADIA" GET /api/skills
call "microcks connection" 200 "$NADIA" GET /api/microcks/connection
call "inspect a contract" 200 "$NADIA" POST /api/contracts -F "contract=@$here/contracts/order-api-1.3.yaml"
call "microcks API read" 200 "$NADIA" GET "/api/microcks/apis/Order%20API/1.3"
call "confidence threshold preview" 200 "$NADIA" POST /api/team-folder/confidence-threshold/preview -H 'Content-Type: application/json' -d '{"threshold":"0.8"}'

echo "== proposals: generate, list, review, preview"
call "generate from the sample contract" 200\|201 "$NADIA" POST /api/proposals -F "contract=@$here/contracts/order-api-1.3.yaml" -F technique=nominal -F technique=declared-error -F technique=constraint-negative -F technique=boundary-values
proposal=$(jq -r '.proposalId // empty' "$work/body")
echo "proposal: ${proposal:-none}"
if [[ -n "$proposal" ]]; then
  op=$(jq -r '.items[0].operation // empty' "$work/body"); item=$(jq -r '.items[0].itemName // empty' "$work/body")
  echo "items: $(jq '.items | length' "$work/body"), first: $op / $item, pending: $(jq .pendingCount "$work/body")"
  call "open proposals" 200 "$NADIA" GET /api/proposals/open
  call "read the proposal" 200 "$NADIA" GET "/api/proposals/$proposal"
  call "review: accept an item" 200 "$NADIA" POST "/api/proposals/$proposal/items/accept" -H 'Content-Type: application/json' \
    -d "$(jq -nc --arg o "$op" --arg i "$item" '{operation:$o,itemName:$i}')"
  second=$(curl -s --max-time 30 -H "Authorization: Bearer $NADIA" "$API/api/proposals/$proposal")
  call "review: reject an item" 200 "$NADIA" POST "/api/proposals/$proposal/items/reject" -H 'Content-Type: application/json' \
    -d "$(jq -nc --argjson p "$second" '{operation:$p.items[1].operation,itemName:$p.items[1].itemName,reason:"not wanted"}')"
  # An approval needs every item decided: accept those still pending.
  pending=$(curl -s --max-time 30 -H "Authorization: Bearer $NADIA" "$API/api/proposals/$proposal" | jq -c '.items[] | select(.decision == "pending") | {operation,itemName}')
  while IFS= read -r decided; do
    [[ -n "$decided" ]] && call "review: accept the others" 200 "$NADIA" POST "/api/proposals/$proposal/items/accept" -H 'Content-Type: application/json' -d "$decided"
  done <<<"$pending"
  call "preview of the delivery" 200 "$NADIA" GET "/api/proposals/$proposal/preview"
  call "checks of the delivery" 200 "$NADIA" GET "/api/proposals/$proposal/checks"
  call "coverage of the proposal" 200 "$NADIA" GET "/api/proposals/$proposal/coverage"
  call "decision journal" 200 "$NADIA" GET "/api/decisions?proposal=$proposal"
  call "pull request description" 200 "$NADIA" GET "/api/proposals/$proposal/pull-request-description"
  call "approve the proposal" 200 "$NADIA" POST "/api/proposals/$proposal/approval"
  call "download the examples archive" 200 "$NADIA" GET "/api/proposals/$proposal/archive"
  call "automatic merge status" 200\|404\|409 "$NADIA" GET "/api/proposals/$proposal/automatic-merge"
fi
call "generate from a Microcks API" 200\|201 "$NADIA" POST /api/proposals/microcks -F name="Order API" -F version=1.3
# ai_verdict <label> <request> <passed: 0|1> <failure text>: OK, else KO with EXPECT_AI=1, else KNOWN-GAP.
ai_verdict() {
  local verdict
  if [[ "$3" == 1 ]]; then verdict=OK
  elif [[ "${EXPECT_AI:-0}" == 1 ]]; then verdict=KO; ko=$((ko + 1)); echo "KO $4 (EXPECT_AI=1)" >> "$work/failures"
  else verdict="KNOWN-GAP"; fi
  printf '%s\t%s\t%s\t%s\n' "$1" "$2" "-" "$verdict" >> "$rows"
}
# probe_failed <label> <request> <why>: a probe that cannot be read is a failure, never a known gap.
probe_failed() {
  ko=$((ko + 1)); echo "KO $1: $3" >> "$work/failures"
  printf '%s\t%s\t%s\t%s\n' "$1" "$2" "-" "PROBE-FAILED" >> "$rows"
}
# Calls Microcks counted today on the LLM simulation; empty when the metric cannot be read. Microcks answers 200 with an
# empty body for a service not invoked yet today: that is 0 calls.
ai_calls() {
  local body
  body=$(curl -fsS --max-time 10 --connect-timeout 5 "$MICROCKS/api/metrics/invocations/OpenAI-compatible%20AI%20engine/1.0.0") || return 1
  if [[ -z "${body//[[:space:]]/}" ]]; then echo 0; else jq -er '.dailyCount' <<<"$body" 2>/dev/null; fi
}
# Calls the AI usage journal holds over its window, every provider; empty when it cannot be read.
journal_calls() {
  curl -fsS --max-time 10 --connect-timeout 5 -H "Authorization: Bearer $ADA" "$API/api/admin/ai-usage" | jq -er '[.providers[].calls] | add // 0' 2>/dev/null
}
calls_before=$(ai_calls || true)
journal_before=$(journal_calls || true)
# regenerateAi: every gap is asked again, so outputs kept on the volume by an earlier run never stand in for this one.
call "generate, the AI fills a gap" 201 "$NADIA" POST /api/proposals -F "contract=@$here/uploads/pastry-ai-gap.yaml" -F technique=nominal -F regenerateAi=true
ai_values=$(jq '[.items[].values[]? | select(.kind == "ai")] | length' "$work/body" 2>/dev/null || echo 0)
echo "values the AI engine filled: $ai_values"
ai_verdict "AI engine fills the price gap" "(value of kind ai in the proposal)" "$(( ai_values > 0 ))" "the AI engine filled no value"
# Microcks counts its invocations asynchronously: wait up to 10 s for the count to move.
calls_after=""
if [[ -n "$calls_before" ]]; then
  for _ in $(seq 1 10); do
    calls_after=$(ai_calls || true)
    [[ -n "$calls_after" && "$calls_after" -gt "$calls_before" ]] && break
    sleep 1
  done
fi
echo "calls Microcks saw on the AI simulation: ${calls_before:-?} -> ${calls_after:-?}"
if [[ -z "$calls_before" || -z "$calls_after" ]]; then
  probe_failed "Microcks invoked by the AI engine" "(invocations of OpenAI-compatible AI engine)" "the Microcks invocation metric cannot be read"
else
  ai_verdict "Microcks invoked by the AI engine" "(invocations of OpenAI-compatible AI engine)" "$(( calls_after > calls_before ))" "Microcks saw no call on the AI simulation"
fi
journal_after=$(journal_calls || true)
echo "calls in the AI usage journal: ${journal_before:-?} -> ${journal_after:-?}"
if [[ -z "$journal_before" || -z "$journal_after" ]]; then
  probe_failed "AI usage journal keeps this call" "(providers of /api/admin/ai-usage)" "the AI usage journal cannot be read"
else
  ai_verdict "AI usage journal keeps this call" "(providers of /api/admin/ai-usage)" "$(( journal_after > journal_before ))" "the AI usage journal kept no new call"
fi

echo "== traffic: OTLP in, observed exchanges, divergences, coverage"
otlp=$(curl -s -o "$work/otlp" -w '%{http_code}' --max-time 30 -X POST "$OTLP/v1/traces" -H 'Content-Type: application/json' -H "x-foundry-token: $TEAM_TOKEN" \
  --data-binary "@$here/traffic/pastry-session.otlp.json")
record() { # <label> <request> <status> <expected status> [failure detail]
  local verdict=OK
  [[ "$3" == "$4" ]] || { verdict=KO; ko=$((ko + 1)); echo "KO $2 -> $3 (expected $4): ${5:-}" >> "$work/failures"; }
  printf '%s\t%s\t%s\t%s\n' "$1" "$2" "$3" "$verdict" >> "$rows"
}
record "OTLP export (HTTP/JSON)" "POST $OTLP/v1/traces" "$otlp" 200 "$(head -c 300 "$work/otlp")"
record "OTLP export without token" "POST $OTLP/v1/traces" \
  "$(curl -s -o /dev/null -w '%{http_code}' --max-time 30 -X POST "$OTLP/v1/traces" -H 'Content-Type: application/json' --data-binary '{}')" 401
sleep 1
call "traffic reception" 200 "$NADIA" GET /api/traffic
call "observed exchanges" 200 "$NADIA" GET /api/traffic/exchanges
echo "exchanges: $(jq 'if type=="array" then length else (.exchanges // [] | length) end' "$work/body" 2>/dev/null)"
call "traffic bindings" 200 "$NADIA" GET /api/traffic/bindings
call "traffic candidates" 200 "$NADIA" GET /api/traffic/candidates
call "traffic coverage" 200 "$NADIA" GET /api/traffic/coverage
call "field divergences" 200 "$NADIA" GET /api/traffic/divergences
call "divergence follow-ups" 200 "$NADIA" GET /api/traffic/divergences/follow-ups
call "path patterns" 200 "$NADIA" GET /api/traffic/path-patterns
call "HAR import" 200 "$NADIA" POST /api/traffic/har -H 'Content-Type: application/json' --data-binary "@$here/traffic/pastry-session.har"
call "contract from traffic (bound flow: 409)" 200\|409 "$NADIA" GET "/api/traffic/contracts?flow=api-pastry"

echo "== GraphQL API of the catalogue"
call "queries and mutations" 200 "$KARIM" GET /api/portal/apis/Claims%20graph/graphql
call "a query, its fields and its call" 200 "$KARIM" GET "/api/portal/apis/Claims%20graph/graphql/operation" --get --data-urlencode "operation=QUERY claim"
# The call a person copies, sent to the mock as it is given.
jq -c '.detail.call | {query, variables: (.variables | fromjson)}' "$work/body" > "$work/graphql-call" 2>/dev/null
answered=$(curl -s --max-time 30 -X POST "$MICROCKS/graphql/Claims+graph/1.0.0" -H 'Content-Type: application/json' --data-binary "@$work/graphql-call" | jq -r '.data.claim.number' 2>/dev/null)
if [[ "$answered" == CLM-2026-0001 ]]; then verdict=OK
else verdict=KO; ko=$((ko + 1)); echo "KO the copied GraphQL call: the mock answered no claim" >> "$work/failures"; fi
printf '%s\t%s\t%s\t%s\n' "copied GraphQL call" "POST /graphql/Claims+graph/1.0.0 (Microcks)" "-" "$verdict" >> "$rows"
# The call of its example, sent the same way: the mock answers with this example.
jq -c '.mock.examples[0] | {query, variables: (.variables | fromjson)}' "$work/body" > "$work/graphql-example" 2>/dev/null
expected=$(jq -r '.mock.examples[0].response | fromjson | .data.claim.status' "$work/body" 2>/dev/null)
answered=$(curl -s --max-time 30 -X POST "$MICROCKS/graphql/Claims+graph/1.0.0" -H 'Content-Type: application/json' --data-binary "@$work/graphql-example" | jq -r '.data.claim.status' 2>/dev/null)
if [[ "$answered" == UNDER_REVIEW && "$answered" == "$expected" ]]; then verdict=OK
else verdict=KO; ko=$((ko + 1)); echo "KO the GraphQL example: the mock did not answer with it" >> "$work/failures"; fi
printf '%s\t%s\t%s\t%s\n' "GraphQL example" "POST /graphql/Claims+graph/1.0.0 (Microcks)" "-" "$verdict" >> "$rows"

# Its recorded traffic: a case decided, one declared, a null, an error and a mutation, and a call without the body of its request.
sent=$(curl -s -o "$work/otlp" -w '%{http_code}' --max-time 30 -X POST "$OTLP/v1/traces" -H 'Content-Type: application/json' -H "x-foundry-token: $CLAIMS_TOKEN" \
  --data-binary "@$here/traffic/claims-graph-session.otlp.json")
record "OTLP export of a GraphQL API" "POST $OTLP/v1/traces" "$sent" 200 "$(head -c 300 "$work/otlp")"
sleep 1
call "traffic candidates of claims-team" 200 "$KARIM" GET /api/traffic/candidates
found=$(jq -r '.apis[] | select(.apiName == "Claims graph") | "\(.candidates) on \(.operations), not read: \([.unread[].reason] | join(","))"' "$work/body" 2>/dev/null)
record "candidates of the GraphQL API" "GET /api/traffic/candidates (Claims graph)" "$found" "5 on 2, not read: no-request-body" "see the candidates of Claims graph"

echo "== gRPC service of the catalogue"
claims_service=/api/portal/apis/acme.claims.v1.ClaimsService
call "methods of a gRPC service" 200 "$KARIM" GET "$claims_service/grpc"
call "download of its .proto file" 200 "$KARIM" GET "$claims_service/contract"
call "a method, its messages and its call" 200 "$KARIM" GET "$claims_service/grpc/method?method=GetClaim"
# The commands a person copies, run as they are given, where grpcurl is installed: the call written from the contract, then its example.
if command -v grpcurl >/dev/null; then
  for copied in '.detail.call.command' '.mock.examples[0].command'; do
    answered=$(bash -c "$(jq -r "$copied" "$work/body")" 2>/dev/null | jq -r '.number' 2>/dev/null)
    if [[ "$answered" == CLM-2026-0001 ]]; then verdict=OK
    else verdict=KO; ko=$((ko + 1)); echo "KO the grpcurl command $copied: the mock answered no claim" >> "$work/failures"; fi
    printf '%s\t%s\t%s\t%s\n' "grpcurl command $copied" "ClaimsService/GetClaim (Microcks)" "-" "$verdict" >> "$rows"
  done
else
  echo "grpcurl is not installed: the copied commands are not run"
fi

echo "== contract audits"
call "audit rules" 200 "$NADIA" GET /api/audits/rules
call "run the audits" 200 "$NADIA" POST /api/audits/
contract=$(jq -r '.contracts[] | select(.apiName == "Order API") | .key' "$work/body")
echo "audited: $(jq -c '[.contracts[] | {api: (.apiName + " " + .apiVersion), errors, warnings}]' "$work/body")"
call "list the audits" 200 "$NADIA" GET /api/audits/
call "audit findings" 200 "$NADIA" GET "/api/audits/findings" --get --data-urlencode "contract=$contract"
call "audit SARIF" 200 "$NADIA" GET "/api/audits/sarif" --get --data-urlencode "contract=$contract"
call "contract changes" 200 "$NADIA" GET /api/contract-changes

echo "== administration (ada), AI engines, Microcks lists"
call "AI providers (admin)" 200 "$ADA" GET /api/admin/ai-providers
call "AI usage (admin)" 200 "$ADA" GET /api/admin/ai-usage
call "AI engines" 200 "$NADIA" GET /api/ai-engines
call "Microcks APIs (Generate, Overview)" 200 "$NADIA" GET /api/microcks/apis
call "contract sources (Sources screen)" 200 "$NADIA" GET /api/contracts/sources
call "AI providers (not admin)" 403 "$NADIA" GET /api/admin/ai-providers

echo "== refusals"
call "no token" 401 "" GET /api/team-space
call "bad token" 401 "garbage" GET /api/team-space
call "wrong team space" 403 "$KARIM" GET /api/team-space -H "Foundry-Team-Space: $TEAM"
call "admin names no team space" 400\|403 "$ADA" GET /api/team-space
if [[ -n "$proposal" ]]; then
  call "other team does not see the proposal" "403|404" "$KARIM" GET "/api/proposals/$proposal"
else
  record "other team does not see the proposal" "(no proposal was created)" SKIPPED 404 "the generation failed, nothing to hide"
fi

echo
printf '%-38s %-62s %-6s %s\n' ROUTE REQUEST STATUS VERDICT
while IFS=$'\t' read -r label request status verdict; do
  printf '%-38s %-62s %-6s %s\n' "$label" "${request:0:62}" "$status" "$verdict"
done < "$rows"
echo
echo "OK: $(grep -c $'\tOK$' "$rows")  501-EXPECTED: $(grep -c $'\t501-EXPECTED$' "$rows")  KNOWN-GAP: $(grep -c $'\tKNOWN-GAP$' "$rows")  KO: $ko"
[[ -s "$work/failures" ]] && { echo; echo "failures:"; cat "$work/failures"; }
cp "$rows" "${SMOKE_RESULT:-/dev/null}" 2>/dev/null || true
exit $(( ko > 0 ))
