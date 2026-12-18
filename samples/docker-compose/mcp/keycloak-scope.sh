#!/usr/bin/env bash
# Gives the agent tokens of the stand-in client foundry-mcp-check the scope API Foundry MCP requires,
# api_foundry.catalogue, in the realm foundry of the sample's Keycloak. Idempotent: run by mcp-keycloak-scope at each up.
set -euo pipefail
kcadm=/opt/keycloak/bin/kcadm.sh
"$kcadm" config credentials --server http://keycloak:8080 --realm master --user admin --password admin >/dev/null
scope_id() { "$kcadm" get client-scopes -r foundry --fields id,name --format csv --noquotes | grep ',api_foundry.catalogue$' | cut -d, -f1 || true; }
scope="$(scope_id)"
if [[ -z "$scope" ]]; then
  "$kcadm" create client-scopes -r foundry -s name=api_foundry.catalogue -s protocol=openid-connect \
    -s 'attributes."include.in.token.scope"=true' -s 'attributes."display.on.consent.screen"=true' >/dev/null
  scope="$(scope_id)"
fi
client="$("$kcadm" get clients -r foundry -q clientId=foundry-mcp-check --fields id --format csv --noquotes)"
"$kcadm" update "clients/$client/default-client-scopes/$scope" -r foundry
echo "foundry-mcp-check: scope api_foundry.catalogue"
