#!/usr/bin/env bash
# The .NET Foundry on a kind cluster, as Kubernetes runs it: builds the Native AOT image (deploy/Dockerfile),
# creates the cluster, loads the image, installs Keycloak and Microcks beside it (each in its own namespace), installs
# the chart deploy/helm/foundry with two replicas, then runs the compose sample's smoke test
# (samples/docker-compose/smoke.sh) through port-forwards, then upgrades it to storage.mode sqlite (one replica, the
# chart's Atlas schema Job before the start) and restarts it. The CI job "Install on kind" runs it.
#   bash samples/kind/install.sh            from anywhere; needs docker, kind, kubectl, helm, curl and jq
# Settings: KIND_CLUSTER (foundry), FOUNDRY_IMAGE (foundry:kind), FOUNDRY_SKIP_BUILD=1 to use an image already built,
# HELM to run Helm another way (HELM="docker run --rm --network host -v $HOME/.kube:/root/.kube -v $PWD:$PWD -w $PWD
# alpine/helm:3.19.0"). The cluster stays up afterwards: kind delete cluster --name foundry.
# The realm, the team spaces, the team tokens and the contracts are the compose sample's (samples/docker-compose/).
set -euo pipefail

cd "$(dirname "$0")/../.."
sample=samples/docker-compose
chart=deploy/helm/foundry
cluster=${KIND_CLUSTER:-foundry}
image=${FOUNDRY_IMAGE:-foundry:kind}
microcks_image=${MICROCKS_IMAGE:-microcks/microcks-uber:1.16.0}
keycloak_image=${KEYCLOAK_IMAGE:-keycloak/keycloak:26.2.5}
read -r -a helm <<<"${HELM:-helm}"
namespace=foundry
# Keycloak names this fixed issuer in every token, whatever address the token was asked at (a port-forward here).
issuer=http://keycloak.oidc.svc.cluster.local:8080/realms/foundry
microcks_in_cluster=http://microcks.microcks.svc.cluster.local:8080
work=$(mktemp -d)
forwards=()

cleanup() {
  for pid in ${forwards[@]+"${forwards[@]}"}; do kill "$pid" 2>/dev/null || true; done
  rm -rf "$work"
}
trap cleanup EXIT

fail() {
  echo "FAIL: $*" >&2
  kubectl -n "$namespace" get pods -o wide >&2 || true
  for log in "$work"/*.log; do [[ -f $log ]] && { echo "--- $log" >&2; tail -n 50 "$log" >&2; }; done
  exit 1
}

# Forwards a local port to a Service or a pod, remembers the process and waits until the port answers.
forward() {
  local ns=$1 target=$2 ports=$3
  kubectl -n "$ns" port-forward "$target" "$ports" >"$work/forward-${ns}-${ports%%:*}.log" 2>&1 &
  forwards+=("$!")
  eventually 30 bash -c "exec 3<>/dev/tcp/127.0.0.1/${ports%%:*}" 2>/dev/null || fail "port-forward $ns $target $ports"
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

echo "== Image ${image}"
if [[ "${FOUNDRY_SKIP_BUILD:-0}" != 1 ]]; then
  docker build --file deploy/Dockerfile --target api --tag "$image" .
fi

echo "== kind cluster ${cluster}"
kind get clusters 2>/dev/null | grep -qx "$cluster" || kind create cluster --name "$cluster" --wait 2m
kubectl config use-context "kind-${cluster}" >/dev/null
kind load docker-image "$image" --name "$cluster"

echo "== Microcks (${microcks_image}), in its own namespace"
kubectl create namespace microcks --dry-run=client -o yaml | kubectl apply -f -
kubectl -n microcks apply -f - <<YAML
apiVersion: apps/v1
kind: Deployment
metadata:
  name: microcks
spec:
  selector:
    matchLabels: {app: microcks}
  template:
    metadata:
      labels: {app: microcks}
    spec:
      containers:
        - name: microcks
          image: ${microcks_image}
          ports:
            - {containerPort: 8080}
          readinessProbe:
            httpGet: {path: /api/health, port: 8080}
            periodSeconds: 5
            failureThreshold: 60
---
apiVersion: v1
kind: Service
metadata:
  name: microcks
spec:
  selector: {app: microcks}
  ports:
    - {port: 8080, targetPort: 8080}
YAML

echo "== Keycloak (${keycloak_image}) with the sample's foundry realm, in its own namespace"
kubectl create namespace oidc --dry-run=client -o yaml | kubectl apply -f -
kubectl -n oidc create secret generic foundry-realm --from-file=foundry-realm.json="$sample/keycloak/foundry-realm.json" \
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
            - {name: KC_BOOTSTRAP_ADMIN_USERNAME, value: admin}
            - {name: KC_BOOTSTRAP_ADMIN_PASSWORD, value: admin}
          ports:
            - {containerPort: 8080}
          readinessProbe:
            httpGet: {path: /realms/foundry, port: 8080}
            periodSeconds: 5
            failureThreshold: 60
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
kubectl -n microcks rollout status deployment/microcks --timeout=5m
kubectl -n oidc rollout status deployment/keycloak --timeout=5m
forward oidc svc/keycloak 18180:8080
forward microcks svc/microcks 18585:8080
# The mocks of the gRPC services, at the address Foundry gives in its commands (microcks.grpcUrl): the smoke test runs them where grpcurl is installed.
forward microcks deployment/microcks 19090:9090

echo "== Microcks: the OpenAI-compatible simulation and the sample contracts (as microcks/import.sh does in compose)"
for artifact in "$sample/microcks/openai-ai-engine.yaml" "$sample"/contracts/*.yaml "$sample"/contracts/*.graphql "$sample"/contracts/*.proto "$sample"/microcks/*.examples.yaml; do
  echo "importing $artifact"
  # A GraphQL schema or a .proto file holds no example: they come from a file of their own, after it.
  main=true
  [[ "$artifact" != *.examples.yaml ]] || main=false
  curl -fsS --noproxy '*' --max-time 60 -F "file=@$artifact" "http://127.0.0.1:18585/api/artifact/upload?mainArtifact=$main" >/dev/null
done

echo "== Existing Secret and ConfigMap of ${namespace}, created outside the chart"
kubectl create namespace "$namespace" --dry-run=client -o yaml | kubectl apply -f -
kubectl -n "$namespace" create secret generic foundry-traffic-tokens --from-file=tokens="$sample/traffic/tokens.properties" \
  --dry-run=client -o yaml | kubectl apply -f -
# The team spaces as a read-only ConfigMap: a ConfigMap key holds no "/", so each file gets a key and its path comes back
# in the volume's items (compose mounts the same folder read only).
args=() items='[]' index=0
while IFS= read -r file; do
  index=$((index + 1))
  args+=(--from-file="file-${index}=${file}")
  items=$(jq -c --arg key "file-${index}" --arg path "${file#"$sample/team-spaces/"}" '. + [{key: $key, path: $path}]' <<<"$items")
done < <(find "$sample/team-spaces" -type f | sort)
kubectl -n "$namespace" create configmap foundry-team-spaces "${args[@]}" --dry-run=client -o yaml | kubectl apply -f -
# The decision journal, shared by both replicas: ReadWriteMany on a real cluster; kind has one node, so its local-path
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

# The tag is what follows the last `:` after the last `/` (a registry port is not a tag); none: latest.
repository=$image tag=latest
if [[ ${image##*/} == *:* ]]; then repository=${image%:*} tag=${image##*:}; fi

jq -n --argjson items "$items" --arg issuer "$issuer" --arg microcks "$microcks_in_cluster" \
  --arg repository "$repository" --arg tag "$tag" '{
  image: {repository: $repository, tag: $tag, pullPolicy: "Never"},
  ingress: {enabled: false},
  oidc: {authServerUrl: $issuer, personClients: ["foundry-smoke"]},
  teamSpaces: {volume: {configMap: {name: "foundry-team-spaces", items: $items}}},
  decisions: {volume: {persistentVolumeClaim: {claimName: "foundry-decisions"}}},
  microcks: {url: $microcks, consoleUrl: "http://localhost:18585", grpcUrl: "http://localhost:19090"},
  otlp: {endpoint: "http://localhost:14318"},
  traffic: {tokens: {existingSecret: "foundry-traffic-tokens"}},
  ai: {openai: {url: ($microcks + "/rest/OpenAI-compatible+AI+engine/1.0.0"), model: "gpt-4o-mini", spaces: "payments-team"}}
}' >"$work/values.json"

echo "== helm install foundry in ${namespace}"
"${helm[@]}" upgrade --install foundry "$chart" --namespace "$namespace" --values "$work/values.json" --wait --timeout 5m

ready=$(kubectl -n "$namespace" get deployment foundry -o jsonpath='{.status.readyReplicas}')
[[ "$ready" == "2" ]] || fail "expected 2 ready replicas, found ${ready:-0}"
deployment=$(kubectl -n "$namespace" get deployment foundry -o json)
jq -e '.spec.template.spec.containers[0].securityContext.readOnlyRootFilesystem == true
  and .spec.template.spec.securityContext.runAsUser == 1654' <<<"$deployment" >/dev/null ||
  fail "the pod does not run as 1654 on a read-only root"
slices=$(kubectl -n "$namespace" get endpointslices -l kubernetes.io/service-name=foundry -o json)
for port in 8080 4317 4318; do
  jq -e --argjson port "$port" '[.items[].ports[].port] | index($port)' <<<"$slices" >/dev/null ||
    fail "port $port is not routed by the Service"
done
[[ "$(jq '[.items[].endpoints[] | select(.conditions.ready)] | length' <<<"$slices")" == "2" ]] ||
  fail "expected 2 ready endpoints"

echo "== Smoke test through one replica (its received traffic is its own)"
pod=$(kubectl -n "$namespace" get pods -l app.kubernetes.io/name=foundry -o jsonpath='{.items[0].metadata.name}')
forward "$namespace" "pod/$pod" 18088:8080
forward "$namespace" "pod/$pod" 14318:4318
echo "== The team space of each API, as an administrator assigns it (an API without owner shows no detail)"
admin=$(curl -fsS --noproxy '*' --max-time 30 http://127.0.0.1:18180/realms/foundry/protocol/openid-connect/token \
  -d grant_type=password -d client_id=foundry-smoke -d username=ada -d password=ada-password | jq -er .access_token)
while IFS= read -r assignment; do
  # 409: already assigned, by an earlier run on this cluster.
  answer=$(curl -s --noproxy '*' --max-time 30 -o "$work/assigned" -w '%{http_code}' -X PUT \
    http://127.0.0.1:18088/api/admin/api-assignments -H "Authorization: Bearer $admin" -H 'Content-Type: application/json' \
    -d "$(jq -c '{api, space, confirmed: []}' <<<"$assignment")")
  [[ "$answer" == 200 || "$answer" == 409 ]] || fail "assignment $assignment: $answer $(head -c 300 "$work/assigned")"
done <"$sample/delivered-examples/api-assignments.jsonl"
status=0
NO_PROXY="127.0.0.1,localhost${NO_PROXY:+,$NO_PROXY}" no_proxy="127.0.0.1,localhost${no_proxy:+,$no_proxy}" \
  FOUNDRY_API=http://127.0.0.1:18088 KEYCLOAK_URL=http://127.0.0.1:18180 FOUNDRY_OTLP_HTTP=http://127.0.0.1:14318 \
  MICROCKS_URL=http://127.0.0.1:18585 \
  bash "$sample/smoke.sh" || status=$?
for p in $(kubectl -n "$namespace" get pods -l app.kubernetes.io/name=foundry -o name); do
  restarts=$(kubectl -n "$namespace" get "$p" -o jsonpath='{.status.containerStatuses[0].restartCount}')
  [[ "$restarts" == "0" ]] || fail "$p restarted $restarts times"
done
((status == 0)) || fail "the smoke test found KO routes"

echo "== helm upgrade foundry to storage.mode sqlite (one replica, the schema Job of Atlas before the start)"
# The SQLite database on a ReadWriteOnce claim of its own. Switching from file imports nothing (Q1 of #617).
kubectl -n "$namespace" apply -f - <<'YAML'
apiVersion: v1
kind: PersistentVolumeClaim
metadata:
  name: foundry-state
spec:
  accessModes: [ReadWriteOnce]
  resources:
    requests:
      storage: 64Mi
YAML
jq '. + {replicaCount: 1, storage: {mode: "sqlite", sqlite: {volume: {persistentVolumeClaim: {claimName: "foundry-state"}}}}}' \
  "$work/values.json" >"$work/values-sqlite.json"
"${helm[@]}" upgrade foundry "$chart" --namespace "$namespace" --values "$work/values-sqlite.json" --wait --timeout 5m
# Foundry refuses to start on a database without the schema: a ready pod is one the schema Job prepared.
sqlite_ready() {
  kubectl -n "$namespace" rollout status deployment/foundry --timeout=180s
  ready=$(kubectl -n "$namespace" get deployment foundry -o jsonpath='{.status.readyReplicas}')
  [[ "$ready" == "1" ]] || fail "expected 1 ready replica in sqlite mode, found ${ready:-0}"
  pod=$(kubectl -n "$namespace" get pods -l app.kubernetes.io/name=foundry --field-selector=status.phase=Running -o jsonpath='{.items[0].metadata.name}')
  [[ "$(kubectl -n "$namespace" get pod "$pod" -o jsonpath='{.status.containerStatuses[0].restartCount}')" == "0" ]] ||
    fail "$pod restarted in sqlite mode"
}
sqlite_ready
echo "== restart foundry in sqlite mode: it starts again on the same database"
kubectl -n "$namespace" rollout restart deployment/foundry
sqlite_ready
echo "kind install, smoke test and sqlite mode passed. Remove the cluster with: kind delete cluster --name ${cluster}"
