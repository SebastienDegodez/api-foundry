#!/usr/bin/env bash
# Renders the Foundry Helm chart and asserts what Kubernetes would receive
# (story #8, AC-01 and AC-02; NFR-005, NFR-003; story #32, PRD H12; story #29, E1.1). Needs Helm 3 and Python 3 with
# PyYAML. HELM may name another Helm command, for instance:
#   HELM="docker run --rm -v $PWD:$PWD -w $PWD alpine/helm:3.19.0" bash foundry-app/src/test/helm/chart-test.sh
set -euo pipefail

cd "$(dirname "$0")/../../../.."
chart=foundry-app/src/main/helm/foundry
here=foundry-app/src/test/helm
read -r -a helm <<<"${HELM:-helm}"
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT

oidc=(--set oidc.authServerUrl=https://sso.example/realms/foundry)
"${helm[@]}" lint --strict "$chart" "${oidc[@]}" --set githubApp.existingSecret=foundry-github-app

# AC-01 and AC-02: the install of the story, in foundry-preprod.
"${helm[@]}" template foundry "$chart" --namespace foundry-preprod \
  "${oidc[@]}" --set oidc.existingSecret=foundry-oidc \
  --set githubApp.existingSecret=foundry-github-app \
  --set teamSpaces.volume.persistentVolumeClaim.claimName=foundry-team-spaces \
  --set ingress.host=foundry.preprod.example \
  --set microcks.url=http://microcks.microcks:8080 \
  --set microcks.tokenUrl=https://sso.example/realms/microcks/protocol/openid-connect/token \
  --set microcks.existingSecret=foundry-microcks-reader >"$out/install.yaml"

# Without any Secret: Foundry runs without a GitHub App key, as a public OIDC client.
"${helm[@]}" template foundry "$chart" --namespace foundry-preprod "${oidc[@]}" >"$out/no-secret.yaml"

# Story #32: Foundry does not start without its OIDC provider, so the chart refuses to render.
if "${helm[@]}" template foundry "$chart" >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart rendered without oidc.authServerUrl" >&2
  exit 1
fi

# AC-02: a secret value in the values is refused by the chart's schema.
for inline in githubApp.privateKey oidc.clientSecret microcks.clientSecret; do
  if "${helm[@]}" template foundry "$chart" "${oidc[@]}" --set "$inline=inline-value" >"$out/refused.yaml" 2>&1; then
    echo "FAIL: the chart accepted a secret value under $inline" >&2
    exit 1
  fi
done

python3 -I "$here/chart_assertions.py" "$chart/values.yaml" "$out/install.yaml" "$out/no-secret.yaml"
echo "Chart test passed."
