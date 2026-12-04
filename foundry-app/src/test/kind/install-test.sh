#!/usr/bin/env bash
# Installs Foundry with its Helm chart on a running kind cluster and proves
# story #8 (AC-01, AC-02, AC-03; NFR-005, NFR-003), with the OIDC sign-in of
# story #32 (PRD H12) against a throwaway Keycloak realm (oidc-realm.json). CI
# runs it in the "Install on kind" job; it needs kubectl, helm, openssl, jq and
# curl, and the Foundry image already loaded in the cluster:
#   FOUNDRY_IMAGE=foundry:ci bash foundry-app/src/test/kind/install-test.sh
set -euo pipefail

cd "$(dirname "$0")/../../../.."
chart=foundry-app/src/main/helm/foundry
image=${FOUNDRY_IMAGE:?FOUNDRY_IMAGE names the image loaded in the cluster, repository:tag}
microcks_image=${MICROCKS_IMAGE:-quay.io/microcks/microcks-uber:1.16.0-native}
keycloak_image=${KEYCLOAK_IMAGE:-quay.io/keycloak/keycloak:26.2.5}
traefik_chart_version=${TRAEFIK_CHART_VERSION:-42.4.3}
namespace=foundry-preprod
host=foundry.preprod.local
issuer=http://keycloak.oidc.svc.cluster.local:8080/realms/foundry
work=$(mktemp -d)
forwards=()

cleanup() {
  for pid in "${forwards[@]}"; do kill "$pid" 2>/dev/null || true; done
  rm -rf "$work"
}
trap cleanup EXIT

fail() {
  echo "FAIL: $*" >&2
  kubectl -n "$namespace" get pods -o wide >&2 || true
  exit 1
}

# Forwards a local port to a Service and remembers the process.
forward() {
  local ns=$1 target=$2 ports=$3
  kubectl -n "$ns" port-forward "$target" "$ports" >"$work/forward-${ns}-${ports%%:*}.log" 2>&1 &
  forwards+=("$!")
}

# Retries a command for up to $1 seconds.
eventually() {
  local deadline=$((SECONDS + $1))
  shift
  until "$@"; do
    ((SECONDS < deadline)) || return 1
    sleep 2
  done
}

through_ingress() {
  curl --silent --show-error --noproxy '*' --max-time 5 -H "Host: ${host}" "http://127.0.0.1:18080$1"
}

status_through_ingress() {
  curl --silent --output /dev/null --write-out '%{http_code}' --noproxy '*' --max-time 5 \
    -H "Host: ${host}" "http://127.0.0.1:18080$1"
}

# A token of nadia, member of payments-team. Keycloak names its fixed issuer in
# it, whatever host the port-forward gives the request.
member_token() {
  curl --silent --show-error --fail --noproxy '*' --max-time 10 \
    --data grant_type=password --data client_id=microcks-foundry --data-urlencode "client_secret=${client_secret}" \
    --data username=nadia --data password=nadia-kind-password \
    http://127.0.0.1:18180/realms/foundry/protocol/openid-connect/token | jq -r .access_token
}

as_member() {
  curl --silent --show-error --noproxy '*' --max-time 5 -H "Host: ${host}" \
    -H "Authorization: Bearer $(member_token)" "http://127.0.0.1:18080$1"
}

# Without a token, the page sends the browser to the OIDC provider's sign-in.
page_redirects_to_sign_in() {
  local location
  location=$(curl --silent --output /dev/null --write-out '%{redirect_url}' --noproxy '*' --max-time 5 \
    -H "Host: ${host}" -H 'Accept: text/html' "http://127.0.0.1:18080/")
  [[ "$location" == "${issuer}/protocol/openid-connect/auth?"*client_id=microcks-foundry* ]]
}

page_answers() {
  # grep without -q reads the whole page: an early exit makes curl fail under pipefail
  as_member / | grep '<title>' >/dev/null
}

microcks_check_is() {
  [[ "$(through_ingress /q/health/well | jq -r '.checks[] | select(.name == "microcks") | .status')" == "$1" ]]
}

echo "== Ingress controller (Traefik chart ${traefik_chart_version})"
helm repo add traefik https://traefik.github.io/charts >/dev/null
helm upgrade --install traefik traefik/traefik --version "$traefik_chart_version" \
  --namespace traefik --create-namespace --set service.spec.type=ClusterIP --wait --timeout 5m

echo "== Microcks, beside Foundry, in its own namespace"
kubectl create namespace microcks --dry-run=client -o yaml | kubectl apply -f -
kubectl -n microcks create deployment microcks --image="$microcks_image" --port=8080 \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl -n microcks expose deployment microcks --port=8080 --dry-run=client -o yaml | kubectl apply -f -
kubectl -n microcks rollout status deployment/microcks --timeout=5m

echo "== OIDC provider: Keycloak with the foundry realm, in its own namespace"
client_secret=$(openssl rand -hex 24)
jq --arg secret "$client_secret" '.clients[0].secret = $secret' foundry-app/src/test/kind/oidc-realm.json \
  >"$work/foundry-realm.json"
kubectl create namespace oidc --dry-run=client -o yaml | kubectl apply -f -
kubectl -n oidc create secret generic foundry-realm --from-file=foundry-realm.json="$work/foundry-realm.json" \
  --dry-run=client -o yaml | kubectl apply -f -
kubectl -n oidc apply -f - <<YAML
apiVersion: apps/v1
kind: Deployment
metadata:
  name: keycloak
spec:
  selector:
    matchLabels: {app: keycloak}
  template:
    metadata:
      labels: {app: keycloak}
    spec:
      containers:
        - name: keycloak
          image: ${keycloak_image}
          args: [start-dev, --import-realm]
          env:
            - {name: KC_HOSTNAME, value: "http://keycloak.oidc.svc.cluster.local:8080"}
          ports:
            - {containerPort: 8080}
          readinessProbe:
            httpGet: {path: /realms/foundry, port: 8080}
            periodSeconds: 5
          volumeMounts:
            - {name: realm, mountPath: /opt/keycloak/data/import, readOnly: true}
      volumes:
        - name: realm
          secret: {secretName: foundry-realm}
---
apiVersion: v1
kind: Service
metadata:
  name: keycloak
spec:
  selector: {app: keycloak}
  ports:
    - {port: 8080, targetPort: 8080}
YAML
kubectl -n oidc rollout status deployment/keycloak --timeout=5m
forward oidc svc/keycloak 18180:8080

echo "== Existing Secrets foundry-oidc (key client-secret) and foundry-github-app (key private-key.pem), created outside the chart"
openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out "$work/private-key.pem" 2>/dev/null
kubectl create namespace "$namespace" --dry-run=client -o yaml | kubectl apply -f -
printf '%s' "$client_secret" >"$work/client-secret"
kubectl -n "$namespace" create secret generic foundry-oidc \
  --from-file=client-secret="$work/client-secret" --dry-run=client -o yaml | kubectl apply -f -
kubectl -n "$namespace" create secret generic foundry-github-app \
  --from-file=private-key.pem="$work/private-key.pem" --dry-run=client -o yaml | kubectl apply -f -

echo "== Decision journal claim, shared by both replicas (E1.13)"
# The chart refuses several replicas without a shared decisions volume. On a real
# cluster that claim is ReadWriteMany; kind has a single node, so its local-path
# ReadWriteOnce claim is mounted by both pods of that node.
kubectl -n "$namespace" apply -f - <<'YAML'
apiVersion: v1
kind: PersistentVolumeClaim
metadata:
  name: foundry-decisions
spec:
  accessModes: [ReadWriteOnce]
  resources:
    requests:
      storage: 64Mi
YAML

echo "== AC-01: helm install foundry in ${namespace}"
helm upgrade --install foundry "$chart" --namespace "$namespace" \
  --set image.repository="${image%:*}" --set image.tag="${image##*:}" --set image.pullPolicy=Never \
  --set ingress.className=traefik --set ingress.host="$host" \
  --set-string 'service.annotations.traefik\.ingress\.kubernetes\.io/service\.sticky\.cookie=true' \
  --set oidc.authServerUrl="$issuer" --set oidc.existingSecret=foundry-oidc \
  --set githubApp.existingSecret=foundry-github-app \
  --set decisions.volume.persistentVolumeClaim.claimName=foundry-decisions \
  --set microcks.url=http://microcks.microcks.svc.cluster.local:8080 \
  --wait --timeout 5m

ready=$(kubectl -n "$namespace" get deployment foundry -o jsonpath='{.status.readyReplicas}')
[[ "$ready" == "2" ]] || fail "expected 2 ready replicas, found ${ready:-0}"
limits=$(kubectl -n "$namespace" get deployment foundry -o jsonpath='{.spec.template.spec.containers[0].resources.limits}')
[[ "$(jq -r .cpu <<<"$limits")" == "1" && "$(jq -r .memory <<<"$limits")" == "512Mi" ]] || fail "limits: $limits"

forward traefik svc/traefik 18080:80
# Story #32: the probes stay public, the page needs a team member.
liveness_is_public() { [[ "$(status_through_ingress /q/health/live)" == "200" ]]; }
# The ingress route takes a few seconds to appear after the install.
eventually 60 liveness_is_public || fail "the liveness probe needs a token"
eventually 60 page_redirects_to_sign_in || fail "the page does not send an anonymous browser to the OIDC sign-in"
[[ "$(status_through_ingress /api/team-space/dictionaries)" != "200" ]] || fail "the API answers without a token"
eventually 60 page_answers || fail "the web page does not answer a team member through the ingress"
[[ "$(as_member /api/team-space/dictionaries | jq -c .)" == '{"names":[]}' ]] ||
  fail "the token's groups claim does not open the member's team space"

slices=$(kubectl -n "$namespace" get endpointslices -l kubernetes.io/service-name=foundry -o json)
for port in 8080 4317 4318; do
  jq -e --argjson port "$port" '[.items[].ports[].port] | index($port)' <<<"$slices" >/dev/null ||
    fail "port $port is not routed by the Service"
done
ready_endpoints=$(jq '[.items[].endpoints[] | select(.conditions.ready)] | length' <<<"$slices")
[[ "$ready_endpoints" == "2" ]] || fail "expected 2 ready endpoints behind ports 4317 and 4318, found $ready_endpoints"

echo "== AC-02: Foundry starts with the key of the existing Secret, shown nowhere"
pod=$(kubectl -n "$namespace" get pods -l app.kubernetes.io/name=foundry -o jsonpath='{.items[0].metadata.name}')
key_path=$(kubectl -n "$namespace" get pod "$pod" \
  -o jsonpath='{.spec.containers[0].env[?(@.name=="FOUNDRY_GITHUB_APP_PRIVATE_KEY_PATH")].value}')
kubectl -n "$namespace" exec "$pod" -- test -s "$key_path" || fail "the key is not mounted at $key_path"
key_check=$(through_ingress /q/health/ready | jq -c '.checks[] | select(.name == "github-app-key")')
[[ "$(jq -r .status <<<"$key_check")" == "UP" && "$(jq -r .data.path <<<"$key_check")" == "$key_path" ]] ||
  fail "readiness does not report the mounted GitHub App key: $key_check"
key_line=$(sed -n 2p "$work/private-key.pem")
helm get values foundry --namespace "$namespace" --all -o yaml >"$work/values.yaml"
helm get manifest foundry --namespace "$namespace" >"$work/manifest.yaml"
for file in values.yaml manifest.yaml; do
  ! grep -q -e 'PRIVATE KEY' -e "$key_line" -e "$client_secret" "$work/$file" || fail "a secret appears in the release $file"
done
for p in $(kubectl -n "$namespace" get pods -l app.kubernetes.io/name=foundry -o name); do
  kubectl -n "$namespace" logs "$p" >"$work/logs.txt"
  ! grep -q -e 'PRIVATE KEY' -e "$key_line" -e "$client_secret" "$work/logs.txt" || fail "a secret appears in the logs of $p"
done

echo "== AC-03: Microcks stopped, then restarted"
eventually 60 microcks_check_is UP || fail "Foundry does not report Microcks reachable"
restarts_before=$(kubectl -n "$namespace" get pods -l app.kubernetes.io/name=foundry \
  -o jsonpath='{range .items[*]}{.status.containerStatuses[0].restartCount}{" "}{end}')
kubectl -n microcks scale deployment/microcks --replicas=0
kubectl -n microcks wait --for=delete pod -l app=microcks --timeout=2m
eventually 60 microcks_check_is DOWN || fail "Foundry does not report Microcks unreachable"
[[ "$(status_through_ingress /q/health/well)" == "503" ]] || fail "wellness does not report the outage"
# Kubelet probes run every 10 s: let several of them see the outage.
sleep 35
[[ "$(status_through_ingress /q/health/ready)" == "200" ]] || fail "Foundry is not ready while Microcks is down"
page_answers || fail "the web page is down while Microcks is down"
ready=$(kubectl -n "$namespace" get deployment foundry -o jsonpath='{.status.readyReplicas}')
[[ "$ready" == "2" ]] || fail "Foundry lost ready replicas while Microcks was down: ${ready:-0}"
restarts_after=$(kubectl -n "$namespace" get pods -l app.kubernetes.io/name=foundry \
  -o jsonpath='{range .items[*]}{.status.containerStatuses[0].restartCount}{" "}{end}')
[[ "$restarts_after" == "$restarts_before" ]] || fail "Foundry restarted while Microcks was down"

kubectl -n microcks scale deployment/microcks --replicas=1
kubectl -n microcks rollout status deployment/microcks --timeout=5m
eventually 90 microcks_check_is UP || fail "Foundry does not report Microcks reachable again"

echo "== AC-03: a Foundry outage leaves Microcks untouched"
kubectl -n "$namespace" scale deployment/foundry --replicas=0
kubectl -n "$namespace" wait --for=delete pod -l app.kubernetes.io/name=foundry --timeout=2m
forward microcks svc/microcks 18585:8080
eventually 60 curl --silent --fail --noproxy '*' --max-time 5 -o /dev/null http://127.0.0.1:18585/api/health ||
  fail "Microcks is not healthy while Foundry is down"
kubectl -n microcks rollout restart deployment/microcks
kubectl -n microcks rollout status deployment/microcks --timeout=5m
kubectl -n "$namespace" scale deployment/foundry --replicas=2
kubectl -n "$namespace" rollout status deployment/foundry --timeout=5m

echo "Install test passed."
