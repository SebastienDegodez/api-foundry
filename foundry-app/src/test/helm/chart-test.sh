#!/usr/bin/env bash
# Renders the Foundry Helm chart and asserts what Kubernetes would receive
# (story #8, AC-01 and AC-02; NFR-005, NFR-003). Needs Helm 3 and Python 3 with
# PyYAML. HELM may name another Helm command, for instance:
#   HELM="docker run --rm -v $PWD:$PWD -w $PWD alpine/helm:3.19.0" bash foundry-app/src/test/helm/chart-test.sh
set -euo pipefail

cd "$(dirname "$0")/../../../.."
chart=foundry-app/src/main/helm/foundry
here=foundry-app/src/test/helm
read -r -a helm <<<"${HELM:-helm}"
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT

"${helm[@]}" lint --strict "$chart" --set githubApp.existingSecret=foundry-github-app

# AC-01 and AC-02: the install of the story, in foundry-preprod.
"${helm[@]}" template foundry "$chart" --namespace foundry-preprod \
  --set githubApp.existingSecret=foundry-github-app \
  --set ingress.host=foundry.preprod.example \
  --set microcks.url=http://microcks.microcks:8080 >"$out/install.yaml"

# Without any Secret: Foundry runs without a GitHub App key.
"${helm[@]}" template foundry "$chart" --namespace foundry-preprod >"$out/no-secret.yaml"

# AC-02: a secret value in the values is refused by the chart's schema.
if "${helm[@]}" template foundry "$chart" --set githubApp.privateKey=inline-value >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart accepted a secret value under githubApp" >&2
  exit 1
fi

python3 -I "$here/chart_assertions.py" "$chart/values.yaml" "$out/install.yaml" "$out/no-secret.yaml"
echo "Chart test passed."
