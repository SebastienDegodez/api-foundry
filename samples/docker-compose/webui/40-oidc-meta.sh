#!/bin/sh
# Enables the OIDC login of the page at container start: sets <meta name="foundry-oidc-authority"> (the realm,
# FOUNDRY_OIDC_AUTHORITY) and <meta name="foundry-oidc-client-id"> before </head>. The page ships them commented out.
# Idempotent: the tags it wrote on an earlier start are replaced, never repeated.
set -eu
page=/usr/share/nginx/html/index.html
: "${FOUNDRY_OIDC_AUTHORITY:?FOUNDRY_OIDC_AUTHORITY is required}"
mark='<!--foundry-sample-oidc-->'
sed -i "s|${mark}.*${mark}||" "$page"
metas="${mark}<meta name=\"foundry-oidc-authority\" content=\"${FOUNDRY_OIDC_AUTHORITY}\"><meta name=\"foundry-oidc-client-id\" content=\"${FOUNDRY_OIDC_CLIENT_ID:-microcks-foundry}\">${mark}"
sed -i "s|</head>|${metas}</head>|" "$page"
grep -q "name=\"foundry-oidc-authority\" content=\"${FOUNDRY_OIDC_AUTHORITY}\"" "$page"
