#!/bin/sh
# Makes the keys of the browser session once, in the volume browser-session: the private key Foundry signs in with at
# Keycloak (private_key_jwt), the key of its session cookie, and the public half as a JWKS for Keycloak. Kept across ups.
set -eu
dir=/browser-session
[ -s "$dir/client-key.pem" ] || openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out "$dir/client-key.pem" 2>/dev/null
[ -s "$dir/cookie.key" ] || openssl rand -base64 64 | tr -d '\n' >"$dir/cookie.key"
b64url() { base64 | tr -d '\n=' | tr '+/' '-_'; }
n="$(openssl rsa -in "$dir/client-key.pem" -noout -modulus | cut -d= -f2 | xxd -r -p | b64url)"
# Foundry names its key by its JWK thumbprint (RFC 7638): Keycloak finds it by that kid.
kid="$(printf '{"e":"AQAB","kty":"RSA","n":"%s"}' "$n" | openssl dgst -sha256 -binary | b64url)"
printf '{"keys":[{"kty":"RSA","use":"sig","alg":"RS256","kid":"%s","e":"AQAB","n":"%s"}]}' "$kid" "$n" >"$dir/jwks.json"
# Foundry runs as 1654 (the chiseled image's app user); only it reads the private keys.
chown 1654:1654 "$dir/client-key.pem" "$dir/cookie.key"
chmod 0400 "$dir/client-key.pem" "$dir/cookie.key"
echo "browser session: keys ready (kid $kid)"
