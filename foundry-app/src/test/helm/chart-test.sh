#!/usr/bin/env bash
# Renders the Foundry Helm chart and asserts what Kubernetes would receive
# (story #8, AC-01 and AC-02; NFR-005, NFR-003; story #32, PRD H12; story #29, E1.1; E1.5; Azure DevOps; E2.1 span queue; E5.6 host origins and OIDC audience). Needs Helm 3 and Python 3 with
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
decisions=(--set decisions.volume.persistentVolumeClaim.claimName=foundry-decisions)
"${helm[@]}" lint --strict "$chart" "${oidc[@]}" "${decisions[@]}" --set githubApp.existingSecret=foundry-github-app

# AC-01 and AC-02: the install of the story, in foundry-preprod.
"${helm[@]}" template foundry "$chart" --namespace foundry-preprod \
  "${oidc[@]}" --set oidc.existingSecret=foundry-oidc \
  --set githubApp.existingSecret=foundry-github-app --set githubApp.appId=123456 \
  --set azureDevOps.existingSecret=foundry-azure-devops \
  --set teamSpaces.volume.persistentVolumeClaim.claimName=foundry-team-spaces \
  --set 'teamSpaces.githubBindings.payments-team[0]=payments/*' \
  --set 'teamSpaces.githubBindings.claims-team[0]=claims/claims-api' \
  --set 'teamSpaces.azureDevOpsBindings.claims-team[0]=contoso/Claims/*' \
  --set 'teamSpaces.azureDevOpsBindings.payments-team[0]=contoso/Payments/order-api' \
  --set githubApp.installUrl=https://github.com/apps/foundry/installations/new \
  --set decisions.volume.persistentVolumeClaim.claimName=foundry-decisions \
  --set ingress.host=foundry.preprod.example \
  --set 'hostOrigins={https://microcks.preprod.example,http://localhost:8585}' \
  --set microcks.url=http://microcks.microcks:8080 \
  --set microcks.tokenUrl=https://sso.example/realms/microcks/protocol/openid-connect/token \
  --set microcks.existingSecret=foundry-microcks-reader >"$out/install.yaml"

# Without any Secret: Foundry runs without a GitHub App key, as a public OIDC client.
# One replica: its decision journal may stay in an emptyDir.
"${helm[@]}" template foundry "$chart" --namespace foundry-preprod "${oidc[@]}" --set replicaCount=1 \
  >"$out/no-secret.yaml"

# Story #59: several replicas share one decision journal, so the chart refuses to
# render them without a decisions volume, naming it.
if "${helm[@]}" template foundry "$chart" "${oidc[@]}" >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart rendered 2 replicas without decisions.volume" >&2
  exit 1
fi
grep -q "decisions.volume is required when replicaCount > 1" "$out/refused.yaml" || {
  echo "FAIL: the refusal does not name decisions.volume: $(cat "$out/refused.yaml")" >&2
  exit 1
}

# Story #32: Foundry does not start without its OIDC provider, so the chart refuses to render.
if "${helm[@]}" template foundry "$chart" >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart rendered without oidc.authServerUrl" >&2
  exit 1
fi

# AC-02: a secret value in the values is refused by the chart's schema.
# Story #29: a Microcks client secret needs the token endpoint it is sent to.
if "${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" \
  --set microcks.existingSecret=foundry-microcks-reader >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart rendered microcks.existingSecret without microcks.tokenUrl" >&2
  exit 1
fi
grep -q "microcks.tokenUrl is required when microcks.existingSecret is set" "$out/refused.yaml" || {
  echo "FAIL: the refusal does not name microcks.tokenUrl: $(cat "$out/refused.yaml")" >&2
  exit 1
}

# E1.1, E1.5: an App ID written as a YAML number in a values file, as an operator writes it.
"${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" -f "$here/github-app-values.yaml" \
  >"$out/github-app.yaml"
grep -q 'value: "1234567"' "$out/github-app.yaml" || {
  echo "FAIL: githubApp.appId 1234567 is not rendered as \"1234567\": $(grep -A1 FOUNDRY_GITHUB_APP_ID "$out/github-app.yaml")" >&2
  exit 1
}

# E1.1, E1.5: the GitHub App signs with its key, and sends its tokens over https only.
if "${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" \
  --set githubApp.appId=123456 >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart rendered githubApp.appId without githubApp.existingSecret" >&2
  exit 1
fi
grep -q "githubApp.existingSecret is required when githubApp.appId is set" "$out/refused.yaml" || {
  echo "FAIL: the refusal does not name githubApp.existingSecret: $(cat "$out/refused.yaml")" >&2
  exit 1
}
if "${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" \
  --set githubApp.apiUrl=http://github.example.com/api/v3 >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart accepted a plain HTTP githubApp.apiUrl" >&2
  exit 1
fi

# E1.1, E1.5: the Azure DevOps token goes over https only, as a PAT or a bearer token.
if "${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" \
  --set azureDevOps.apiUrl=http://tfs.example.com/tfs >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart accepted a plain HTTP azureDevOps.apiUrl" >&2
  exit 1
fi
if "${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" \
  --set azureDevOps.tokenKind=password >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart accepted azureDevOps.tokenKind=password" >&2
  exit 1
fi

# E2.1, §11 Scalabilité: the span queue is the operator's to size (4096 by default), never below 1 span.
"${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" --set traffic.queueSpans=2048 >"$out/queue.yaml"
grep -A1 'name: FOUNDRY_TRAFFIC_QUEUE_SPANS' "$out/queue.yaml" | grep -q 'value: "2048"' || {
  echo "FAIL: traffic.queueSpans 2048 is not rendered: $(grep -A1 FOUNDRY_TRAFFIC_QUEUE_SPANS "$out/queue.yaml")" >&2
  exit 1
}
for spans in 0 -1; do
  if "${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" --set "traffic.queueSpans=$spans" \
    >"$out/refused.yaml" 2>&1; then
    echo "FAIL: the chart accepted traffic.queueSpans=$spans" >&2
    exit 1
  fi
  grep -q "queueSpans" "$out/refused.yaml" || {
    echo "FAIL: the refusal does not name traffic.queueSpans: $(cat "$out/refused.yaml")" >&2
    exit 1
  }
done

# E5.6: host origins are exact origins, never a wildcard, a path or a pattern; an audience is never empty.
for origin in '*' 'https://*.example.com' 'https://microcks.example.com/' 'microcks.example.com' \
  'https://Microcks.example.com' 'https://microcks.example.com.'; do
  if "${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" --set "hostOrigins[0]=$origin" \
    >"$out/refused.yaml" 2>&1; then
    echo "FAIL: the chart accepted the host origin $origin" >&2
    exit 1
  fi
done
if "${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" --set oidc.audience= >"$out/refused.yaml" 2>&1; then
  echo "FAIL: the chart accepted an empty oidc.audience" >&2
  exit 1
fi

for inline in githubApp.privateKey azureDevOps.token oidc.clientSecret microcks.clientSecret; do
  if "${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" --set "$inline=inline-value" >"$out/refused.yaml" 2>&1; then
    echo "FAIL: the chart accepted a secret value under $inline" >&2
    exit 1
  fi
done

# E5.6: an operator's own audience reaches Foundry.
"${helm[@]}" template foundry "$chart" "${oidc[@]}" "${decisions[@]}" --set oidc.audience=foundry-api >"$out/audience.yaml"
grep -A1 'name: FOUNDRY_OIDC_AUDIENCE' "$out/audience.yaml" | grep -q 'value: "foundry-api"' || {
  echo "FAIL: oidc.audience foundry-api is not rendered: $(grep -A1 FOUNDRY_OIDC_AUDIENCE "$out/audience.yaml")" >&2
  exit 1
}

python3 -I "$here/chart_assertions.py" "$chart/values.yaml" "$out/install.yaml" "$out/no-secret.yaml"
echo "Chart test passed."
