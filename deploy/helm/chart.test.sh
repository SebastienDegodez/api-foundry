#!/usr/bin/env bash
# Tests of the Foundry chart (deploy/helm/foundry): lint, then what it renders and what it refuses for given values.
# Usage: bash deploy/helm/chart.test.sh       needs helm; HELM may name another command, for instance
#        HELM="docker run --rm -v $PWD:$PWD -w $PWD alpine/helm:3.19.0" bash deploy/helm/chart.test.sh
set -euo pipefail

cd "$(dirname "$0")/../.."
read -r -a helm <<<"${HELM:-helm}"
chart=deploy/helm/foundry
oidc=(--set oidc.authServerUrl=https://sso.example/realms/foundry)
failures=0

fail() { echo "FAIL: $*"; failures=$((failures + 1)); }
pass() { echo "ok: $*"; }

# Renders the chart with these values: the manifests on stdout, the error on stderr, the exit code of helm.
render() { "${helm[@]}" template foundry "$chart" "$@" 2>&1; }

# The chart renders with these values (named by $1), the remaining arguments being the values.
renders() {
  local name="$1"; shift
  if output="$(render "$@")"; then pass "$name"; else fail "$name: $output"; fi
}

# The chart refuses these values (named by $1) with a message holding $2.
refuses() {
  local name="$1" message="$2"; shift 2
  if output="$(render "$@")"; then
    fail "$name: rendered"
  elif [[ "$output" != *"$message"* ]]; then
    fail "$name: refused with $output"
  else
    pass "$name"
  fi
}

"${helm[@]}" lint --strict "$chart" "${oidc[@]}" --set decisions.volume.persistentVolumeClaim.claimName=foundry-decisions >/dev/null \
  && pass "lint" || fail "lint"
renders "one replica with traffic tokens and an AI engine" "${oidc[@]}" --set replicaCount=1 --set traffic.tokens.existingSecret=tokens \
  --set ai.openai.url=https://ai.example/v1 --set ai.openai.model=m --set ai.openai.existingSecret=openai
refuses "no OIDC issuer" "oidc.authServerUrl" --set replicaCount=1
refuses "two replicas without decisions.volume" "decisions.volume is required" "${oidc[@]}"

# Storage of the state (#617)
sqlite=("${oidc[@]}" --set storage.mode=sqlite --set storage.sqlite.volume.persistentVolumeClaim.claimName=foundry-state)
refuses "AC-03 sqlite with three replicas" \
  "storage.mode sqlite : une seule réplique (replicaCount: 1) ; choisir postgresql pour plusieurs répliques" \
  "${sqlite[@]}" --set replicaCount=3

refuses "sqlite without its volume" "storage.sqlite.volume is required" "${oidc[@]}" --set storage.mode=sqlite --set replicaCount=1
refuses "sqlite on an emptyDir" "storage.sqlite.volume is required" "${oidc[@]}" --set storage.mode=sqlite --set replicaCount=1 \
  --set-json 'storage.sqlite.volume={"emptyDir":{}}'
refuses "a storage mode the chart does not know" "storage/mode" "${oidc[@]}" --set storage.mode=postgresql --set replicaCount=1

output="$(render "${sqlite[@]}" --set replicaCount=1)" || fail "AC-08 sqlite with one replica: $output"
if grep -q 'kind: Job' <<<"$output" && grep -q '"helm.sh/hook": pre-install,pre-upgrade' <<<"$output" \
  && grep -q 'schema' <<<"$output" && grep -q 'apply' <<<"$output" && grep -q 'value: "sqlite"' <<<"$output"; then
  pass "AC-08 sqlite renders the Atlas schema Job before the start, and Foundry in sqlite mode"
else
  fail "AC-08 sqlite renders no Atlas schema Job hook, or Foundry not in sqlite mode"
fi

output="$(render "${sqlite[@]}" --set replicaCount=1 --set decisions.volume.persistentVolumeClaim.claimName=foundry-decisions)" \
  || fail "sqlite with a former decisions volume: $output"
if grep -q 'FOUNDRY_DECISIONS_DIRECTORY\|name: decisions\|claimName: foundry-decisions' <<<"$output"; then
  fail "sqlite still gives Foundry the decisions directory or mounts its volume"
else
  pass "sqlite keeps no state in files: no decisions directory, no decisions volume"
fi

output="$(render "${oidc[@]}" --set replicaCount=1)" || fail "AC-02 default storage: $output"
if grep -q 'kind: Job' <<<"$output"; then
  fail "AC-08 file mode renders a Job"
elif ! grep -A1 'FOUNDRY_STORAGE_MODE' <<<"$output" | grep -q 'value: "file"'; then
  fail "AC-02 the default storage is not file"
elif ! grep -q 'FOUNDRY_DECISIONS_DIRECTORY' <<<"$output" || ! grep -q 'name: decisions' <<<"$output"; then
  fail "AC-02 the file mode does not mount the decisions directory"
else
  pass "AC-02 / AC-08 the default storage is file, with no schema Job"
fi

if (( failures > 0 )); then
  echo "$failures chart test(s) failed"; exit 1
fi
echo "every chart test passed"
