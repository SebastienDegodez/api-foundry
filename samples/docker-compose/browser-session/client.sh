#!/usr/bin/env bash
# Gives Keycloak's client foundry-bff the public half of Foundry's key (browser-session/keys.sh), in the realm foundry.
# Idempotent: run by browser-session-client at each up.
set -euo pipefail
kcadm=/opt/keycloak/bin/kcadm.sh
"$kcadm" config credentials --server http://keycloak:8080 --realm master --user admin --password admin >/dev/null
client="$("$kcadm" get clients -r foundry -q clientId=foundry-bff --fields id --format csv --noquotes)"
# kcadm reads a value as JSON: the JWKS goes in as a JSON string.
jwks="$(sed 's/"/\\"/g' /browser-session/jwks.json)"
"$kcadm" update "clients/$client" -r foundry -s "attributes.\"jwks.string\"=\"$jwks\""
echo "foundry-bff: public key given"
