#!/usr/bin/env bash
# Checks API Foundry MCP (profile mcp) as an agent and as the person behind it, with curl:
#   the refusals (no token, a token for another service), the discovery of RFC 9728, the name of the server,
#   the elicitation toward the Foundry API (karim signs in and connects the agent on the page of Foundry, outside the client), then a tool call
#   with the person's own token, and that no answer names reShapr nor carries a token.
# Usage: bash samples/docker-compose/mcp/check.sh     after: docker compose ... --profile mcp up -d --build --wait
# MCP_URL, KEYCLOAK_URL, FOUNDRY_URL and MCP_USER/MCP_PASSWORD change the defaults. Exits 1 on any KO.
set -euo pipefail

mcp="${MCP_URL:-http://localhost:7777/mcp/api-foundry/catalogue}"
keycloak="${KEYCLOAK_URL:-http://localhost:8180/realms/foundry}"
foundry="${FOUNDRY_URL:-http://localhost:8084}"
user="${MCP_USER:-karim}"
password="${MCP_PASSWORD:-karim-password}"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
failures=0
ok() { echo "OK  $*"; }
ko() { echo "KO  $*"; failures=$((failures + 1)); }

# Everything the agent or the person receives is kept, to look for reShapr and for tokens at the end.
seen="$work/seen"
: > "$seen"
json() { python3 -I -c "import json,sys; d=json.load(sys.stdin); print(eval(sys.argv[1], {'d': d}))" "$1"; }
token() { # client_id: an access token of the user, by direct grant
  curl -fsS "$keycloak/protocol/openid-connect/token" -d grant_type=password -d "client_id=$1" \
    --data-urlencode "username=$user" --data-urlencode "password=$password" | json "d['access_token']"
}
# rpc <id> <method> <params-json> [session]: one JSON-RPC call; headers in $work/h, body in $work/b, status echoed.
rpc() {
  local session_header=()
  [[ -n "${4:-}" ]] && session_header=(-H "MCP-Session-Id: $4" -H "MCP-Protocol-Version: 2025-06-18")
  curl -s -D "$work/h" -o "$work/b" -w '%{http_code}' -H 'content-type: application/json' \
    -H 'accept: application/json, text/event-stream' ${bearer:+-H "Authorization: Bearer $bearer"} ${session_header[@]+"${session_header[@]}"} \
    "$mcp" -d "{\"jsonrpc\":\"2.0\",\"id\":$1,\"method\":\"$2\",\"params\":$3}"
  cat "$work/h" "$work/b" >> "$seen"
}
initialize='{"protocolVersion":"2025-06-18","capabilities":{"elicitation":{"url":{}}},"clientInfo":{"name":"check","version":"1"}}'

# Refusals.
bearer=""
status="$(rpc 1 initialize "$initialize")"
challenge="$(grep -i '^www-authenticate:' "$work/h" | tr -d '\r' || true)"
[[ "$status" == 401 && "$challenge" == *resource_metadata=* ]] && ok "no token: 401 with the resource metadata" \
  || ko "no token: $status $challenge"
metadata_url="$(sed 's/.*resource_metadata="\([^"]*\)".*/\1/' <<< "$challenge")"
metadata="$(curl -fsS "$metadata_url")"
echo "$metadata" >> "$seen"
[[ "$(json "d['resource']" <<< "$metadata")" == "$mcp" ]] && ok "RFC 9728: the resource is the server's address" \
  || ko "RFC 9728: $metadata"
json "d['authorization_servers']" <<< "$metadata" | grep -q "${keycloak%/}" && ok "RFC 9728: the authorization server" \
  || ko "RFC 9728: no authorization server $keycloak"
bearer="$(token foundry-smoke)"
status="$(rpc 1 initialize "$initialize")"
[[ "$status" == 403 ]] && ok "a token issued for another service (the Foundry API): $status" || ko "a token for another service: $status"
bearer="$bearer.tampered"
status="$(rpc 1 initialize "$initialize")"
[[ "$status" == 401 ]] && ok "a token whose signature is wrong: $status" || ko "a forged token: $status"

# The agent connects.
agent_token="$(token foundry-mcp-check)"
bearer="$agent_token"
status="$(rpc 1 initialize "$initialize")"
name="$(json "d['result']['serverInfo']['name']" < "$work/b" 2>/dev/null || true)"
[[ "$status" == 200 && "$name" == "API Foundry MCP"* ]] && ok "initialize: the server is \"$name\"" || ko "initialize: $status $name"
session="$(grep -i '^mcp-session-id:' "$work/h" | cut -d' ' -f2 | tr -d '\r')"
status="$(rpc 2 tools/list '{}' "$session")"
tools="$(json "' '.join(sorted(t['name'] for t in d['result']['tools']))" < "$work/b" 2>/dev/null || true)"
[[ "$status" == 200 && "$tools" == "announce_service_end change_api_visibility get_agent_card get_api_calendar get_api_visibility get_changes get_contract_score get_contract_text get_guide get_operation get_space_roles get_team_context give_space_role propose_contract_change score_contract search_apis withdraw_space_role" ]] && ok "tools/list: $tools" || ko "tools/list: $status $tools"
search_tool=search_apis

# First call: the server asks the person to connect to the Foundry API, by a page outside the client.
call="{\"name\":\"$search_tool\",\"arguments\":{\"q\":\"claim\"}}"
rpc 3 tools/call "$call" "$session" > /dev/null
url="$(json "d['error']['data']['elicitations'][0]['url']" < "$work/b" 2>/dev/null || true)"
mode="$(json "d['error']['data']['elicitations'][0]['mode']" < "$work/b" 2>/dev/null || true)"
[[ "$mode" == url && "$url" == http*elicitation/connect* ]] && ok "tools/call before consent: URL elicitation $url" \
  || ko "tools/call before consent: $(head -c 300 "$work/b")"

# The person's browser: they sign in to the web page of Foundry; the link of the agent opens « Connecter un agent », where they tick what they give it (here by the
# calls of the page, with their session); the browser goes on to Keycloak, which knows them by now and sends them back to the gateway.
jar="$work/cookies"
browse() { curl -sL -c "$jar" -b "$jar" "$@"; }
browse "$foundry/bff/login?returnUrl=/" > "$work/login.html"
action="$(python3 -I -c "import html,re,sys; print(html.unescape(re.search(r'action=\"([^\"]+)\"', open(sys.argv[1]).read()).group(1)))" "$work/login.html")"
browse "$action" --data-urlencode "username=$user" --data-urlencode "password=$password" > "$work/signed-in.html"
# Keycloak answers a form the browser posts back to Foundry by itself (response_mode form_post).
python3 -I - "$work/signed-in.html" > "$work/back" <<'PYTHON'
import html, re, sys, urllib.parse
page = open(sys.argv[1]).read()
print(html.unescape(re.search(r'action="([^"]+)"', page, re.I).group(1)))
fields = [dict((name.lower(), html.unescape(value)) for name, value in re.findall(r'(\w+)="([^"]*)"', tag)) for tag in re.findall(r'<input[^>]*>', page, re.I)]
print(urllib.parse.urlencode([(field["name"], field.get("value", "")) for field in fields if "name" in field]))
PYTHON
browse -o /dev/null "$(sed -n 1p "$work/back")" --data "$(sed -n 2p "$work/back")"
mine() { curl -fsS -b "$jar" -H 'X-CSRF: 1' -H 'content-type: application/json' "$foundry/api/my-agents/$1" "${@:2}"; }
asked="$(curl -s -o /dev/null -w '%{redirect_url}' "$url")"
[[ "$asked" == "$foundry"/connect-agent\?* ]] && ok "the elicitation page sends the person to connect the agent" || ko "the elicitation page: $asked"
waiting="$(mine waiting || true)"
case "$(json "('foundry-mcp-check' in [a['client'] for a in d['agents']], d['hasConnected'])" <<< "$waiting" 2>/dev/null || true)" in
  "(True, "*)
    mine connections -d '{"client":"foundry-mcp-check","space":"claims-team","mayPropose":false}' \
      && ok "the person connects the agent, to read, for claims-team" || ko "the connection of the agent" ;;
  "(False, True)") ok "the agent is already connected" ;;
  *) ko "the agents that wait for the person: $waiting" ;;
esac
authorize="$(mine sign-in -G --data-urlencode "request=${asked#*\?}" | json "d['address']" || true)"
[[ "$authorize" == "$keycloak"/protocol/openid-connect/auth* ]] && ok "then Foundry sends the person to the identity provider" || ko "the sign-in: $authorize"
callback="$(curl -s -o /dev/null -w '%{redirect_url}' -b "$jar" "$authorize")"
curl -s -i "$callback" > "$work/page"
cat "$work/page" >> "$seen"
grep -q 'API Foundry' "$work/page" && grep -q '200 OK' "$work/page" && ok "the page after sign-in says API Foundry" \
  || ko "the page after sign-in: $(head -1 "$work/page")"

# Second call: the gateway calls the Foundry API with the person's own token, never the agent's.
status="$(rpc 4 tools/call "$call" "$session")"
if [[ "$status" == 200 ]] && json "d['result']['isError']" < "$work/b" 2>/dev/null | grep -q False; then
  found="$(json "d['result']['content'][0]['text']" < "$work/b")"
  [[ "$(jq -r '[.results[] | select(.kind == "operation") | .operation] | sort | join(" ")' <<< "$found")" == *closeClaim* ]] \
    && ok "tools/call after consent: $(jq -r '"\(.total) results, " + ([.results[] | select(.kind == "operation") | .operation] | join(", "))' <<< "$found")" \
    || ko "tools/call after consent: no operation of Claims API in $(head -c 300 <<< "$found")"
else
  ko "tools/call after consent: $status $(head -c 300 "$work/b")"
fi

# One operation the search found, read in one call.
operation='{"name":"get_operation","arguments":{"api":"Claims API","operation":"closeClaim"}}'
status="$(rpc 5 tools/call "$operation" "$session")"
context="$(json "d['result']['content'][0]['text']" < "$work/b" 2>/dev/null || true)"
[[ "$status" == 200 && "$context" == *closeClaim* && "$context" == *'```text'* ]] && json "d['result']['isError']" < "$work/b" | grep -q False \
  && ok "get_operation: closeClaim of Claims API, $(grep -c '```text' <<< "$context") blocks of the contract" \
  || ko "get_operation: $status $(head -c 300 "$work/b")"

# What changed since a version, read in one call: nothing since the one in force, and the versions known for another one.
changes='{"name":"get_changes","arguments":{"api":"Claims API","since":"1.0"}}'
status="$(rpc 6 tools/call "$changes" "$session")"
context="$(json "d['result']['content'][0]['text']" < "$work/b" 2>/dev/null || true)"
[[ "$status" == 200 && "$context" == *"No change since 1.0"* ]] && json "d['result']['isError']" < "$work/b" | grep -q False \
  && ok "get_changes: no change of Claims API since 1.0" || ko "get_changes: $status $(head -c 300 "$work/b")"
status="$(rpc 7 tools/call "${changes/1.0/0.1}" "$session")"
context="$(json "d['result']['content'][0]['text']" < "$work/b" 2>/dev/null || true)"
[[ "$status" == 200 && "$context" == *VersionNotKnown* && "$context" == *'"1.0"'* ]] && ok "get_changes: 0.1 is unknown, 1.0 is named" \
  || ko "get_changes since an unknown version: $status $(head -c 300 "$work/b")"

# The guides the team wrote: the sample imports its contracts from files, so Claims API has none.
status="$(rpc 10 tools/call '{"name":"get_guide","arguments":{"api":"Claims API"}}' "$session")"
context="$(json "d['result']['content'][0]['text']" < "$work/b" 2>/dev/null || true)"
[[ "$status" == 200 && "$context" == *"This API has no guide."* ]] && ok "get_guide: no guide of Claims API" \
  || ko "get_guide: $status $(head -c 300 "$work/b")"

# The points of a contract: the status an agent chooses an API by.
status="$(rpc 8 tools/call '{"name":"get_contract_score","arguments":{"api":"Claims API"}}' "$session")"
score="$(json "d['result']['content'][0]['text']" < "$work/b" 2>/dev/null || true)"
[[ "$status" == 200 ]] && jq -e 'has("score")' <<< "$score" > /dev/null 2>&1 \
  && ok "get_contract_score: Claims API, $(jq -r '.score.agents.status // "no points yet"' <<< "$score") for the agents" \
  || ko "get_contract_score: $status $(head -c 300 "$work/b")"

# The points of a contract before its import: the text of the sample itself.
contract="$(jq -n --rawfile contract "$(dirname "$0")/../contracts/claims-api-1.0.yaml" '{name: "score_contract", arguments: {contract: $contract}}')"
status="$(rpc 9 tools/call "$contract" "$session")"
score="$(json "d['result']['content'][0]['text']" < "$work/b" 2>/dev/null || true)"
[[ "$status" == 200 ]] && jq -e '.score.agents.possible > 0' <<< "$score" > /dev/null 2>&1 \
  && ok "score_contract: $(jq -r '"\(.score.agents.earned) / \(.score.agents.possible)"' <<< "$score") for the agents" \
  || ko "score_contract: $status $(head -c 300 "$work/b")"

# The person gave this agent nothing to administer: a tool that changes data changes nothing, and says why.
status="$(rpc 11 tools/call '{"name":"give_space_role","arguments":{"space":"claims-team","kind":"person","name":"someone@acme.example","role":"reader"}}' "$session")"
grep -q AgentMayNotAdminister "$work/b" && ok "give_space_role: refused, nothing was given to administer" || ko "give_space_role: $status $(head -c 300 "$work/b")"

# What the agent and the person received.
if grep -qi 'reshapr' "$seen"; then ko "an answer names reShapr: $(grep -io '.\{0,40\}reshapr.\{0,40\}' "$seen" | head -1)"
else ok "no answer names reShapr"; fi
if grep -q 'eyJ[A-Za-z0-9_-]*\.eyJ' "$seen"; then ko "an answer carries a token"
else ok "no answer carries a token"; fi

(( failures == 0 )) || { echo "$failures KO"; exit 1; }
