#!/bin/sh
# Enables the OIDC login of the page at container start: adds <meta name="foundry-oidc-authority"> (the realm,
# FOUNDRY_OIDC_AUTHORITY) and <meta name="foundry-oidc-client-id"> before </head>. The page ships them commented out.
set -eu
page=/usr/share/nginx/html/index.html
: "${FOUNDRY_OIDC_AUTHORITY:?FOUNDRY_OIDC_AUTHORITY is required}"
if ! grep -q 'name="foundry-oidc-authority" content="http' "$page" || grep -q '<!-- Single sign-on' "$page"; then
  metas="<meta name=\"foundry-oidc-authority\" content=\"${FOUNDRY_OIDC_AUTHORITY}\"><meta name=\"foundry-oidc-client-id\" content=\"${FOUNDRY_OIDC_CLIENT_ID:-microcks-foundry}\">"
  sed -i "s|</head>|${metas}</head>|" "$page"
fi
grep -q "name=\"foundry-oidc-authority\" content=\"${FOUNDRY_OIDC_AUTHORITY}\"" "$page"
