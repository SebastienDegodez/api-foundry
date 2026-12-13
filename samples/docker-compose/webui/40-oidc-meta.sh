#!/bin/sh
# Enables the OIDC login of the page at container start: sets <meta name="foundry-oidc-authority"> (the realm,
# FOUNDRY_OIDC_AUTHORITY) and <meta name="foundry-oidc-client-id"> before </head>. The page ships them commented out.
# The built page stays read-only (root's); the page served, with the tags, is written to /tmp at each start.
set -eu
page=/usr/share/nginx/html/index.html
served=/tmp/foundry-page/index.html
: "${FOUNDRY_OIDC_AUTHORITY:?FOUNDRY_OIDC_AUTHORITY is required}"
mark='<!--foundry-sample-oidc-->'
metas="${mark}<meta name=\"foundry-oidc-authority\" content=\"${FOUNDRY_OIDC_AUTHORITY}\"><meta name=\"foundry-oidc-client-id\" content=\"${FOUNDRY_OIDC_CLIENT_ID:-microcks-foundry}\">${mark}"
mkdir -p "$(dirname "$served")"
sed "s|</head>|${metas}</head>|" "$page" > "$served"
grep -q "name=\"foundry-oidc-authority\" content=\"${FOUNDRY_OIDC_AUTHORITY}\"" "$served"
