#!/usr/bin/env bash
# Tests of the API Foundry MCP image (deploy/mcp/Dockerfile): its name, its notice, and the pages a person sees, which
# say "API Foundry" and never "reShapr". The gateway runs alone (no control plane): the elicitation pages still answer.
# Usage: bash deploy/mcp/image.test.sh              builds the image first
#        IMAGE=api-foundry-mcp:dev bash deploy/mcp/image.test.sh   tests an image already built
set -euo pipefail

cd "$(dirname "$0")/../.."
image="${IMAGE:-}"
if [[ -z "$image" ]]; then
  image=api-foundry-mcp:test
  docker build --quiet --file deploy/mcp/Dockerfile --tag "$image" . > /dev/null
fi
failures=0
fail() { echo "FAIL: $*"; failures=$((failures + 1)); }
pass() { echo "ok: $*"; }

# The text a person or an agent receives holds the name of the product, never the name of the third-party component.
branded() {
  local name="$1" text="$2"
  if grep -qi 'reshapr' <<< "$text"; then fail "$name names reShapr: $(grep -io '.\{0,40\}reshapr.\{0,40\}' <<< "$text" | head -1)"
  elif ! grep -q 'API Foundry' <<< "$text"; then fail "$name does not say API Foundry"
  else pass "$name says API Foundry, never reShapr"; fi
}

title="$(docker image inspect "$image" --format '{{index .Config.Labels "org.opencontainers.image.title"}}')"
[[ "$title" == "API Foundry MCP" ]] && pass "image title" || fail "image title is '$title'"
licenses="$(docker image inspect "$image" --format '{{index .Config.Labels "org.opencontainers.image.licenses"}}')"
[[ "$licenses" == "Apache-2.0" ]] && pass "image license" || fail "image license is '$licenses'"
notice="$(docker run --rm --entrypoint cat "$image" /licenses/NOTICE /licenses/LICENSE 2>/dev/null || true)"
grep -q 'reShapr' <<< "$notice" && grep -q 'Apache License' <<< "$notice" \
  && pass "the notice keeps reShapr's Apache 2.0 license" || fail "no notice or license in /licenses"

# The tools the configuration gives the gateway: each one named in the plan, an operation of the contract of the Foundry API
# the plan includes, which says whether it reads or changes data, the only sign an agent has (ADR-001); the image's own Python reads them.
if tools="$(docker run --rm --entrypoint python3 --volume "$PWD/deploy/mcp/configuration:/configuration:ro" \
  --volume "$PWD/tests/Resources/api/foundry-api.yaml:/foundry-api.yaml:ro" "$image" -I -c '
import glob, json, os, re, sys
plan = json.load(open("/configuration/api-foundry-mcp.json"))
declared = [os.path.basename(path) for path in plan["tools"]]
included = plan["configurationPlan"]["includedOperations"]
files = sorted(os.path.basename(p) for p in glob.glob("/configuration/*.json") if "customTools" in json.load(open(p)))
wrong = [] if sorted(declared) == files == sorted(plan["configurationPlan"]["includedArtifacts"]) else ["the plan names %s, the tools are %s" % (declared, files)]
contract, path, verbs = open("/foundry-api.yaml").read(), None, set()
for line in contract.splitlines():
    if m := re.match(r"  (/\S+):$", line): path = m[1]
    elif m := re.match(r"    (get|post|put|patch|delete):$", line): verbs.add(m[1].upper() + " " + str(path))
# The one tool that is not a GET: the text of a contract does not fit in an address, and nothing of it is kept.
kept_nothing = {"score_contract": "POST /api/portal/agents/contract-score"}
# The tools that change something, each by the operation named here and no other: a proposal a person reviews, and what administers (PRD-access A6.8).
writing = {"propose_contract_change": "POST /api/portal/agents/contract-evolutions", "change_api_visibility": "PUT /api/portal/apis/{name}/visibility", "announce_service_end": "POST /api/portal/apis/{name}/calendar/service-end",
    "give_space_role": "PUT /api/admin/team-spaces/{space}/roles", "withdraw_space_role": "DELETE /api/admin/team-spaces/{space}/roles"}
names = []
for file in files:
    for name, tool in json.load(open("/configuration/" + file))["customTools"].items():
        names.append(name)
        inputs, sent = tool["input"], re.findall(r"\$\{(\w+)\}", " ".join(tool["arguments"].values()))
        if not tool["tool"].startswith("GET ") and tool["tool"] not in (kept_nothing.get(name), writing.get(name)): wrong.append(name + " changes something and is not named here")
        if tool["tool"] not in included or tool["tool"] not in verbs: wrong.append(name + " calls " + tool["tool"] + ", which the plan or the contract does not hold")
        said = "Changes data." if name in writing else "Read only."
        if not tool["description"].endswith(said): wrong.append(name + " does not say: " + said)
        if sorted(sent) != sorted(inputs["properties"]) or not set(inputs.get("required", [])) <= set(sent): wrong.append(name + " does not send what it asks")
called = sorted(tool["tool"] for file in files for tool in json.load(open("/configuration/" + file))["customTools"].values())
if sorted(included) != called: wrong.append("the plan opens %s, the tools call %s" % (sorted(included), called))
print("; ".join(wrong) or " ".join(sorted(names)))
sys.exit(bool(wrong))' 2>&1)"; then pass "each tool is an operation the contract holds, and says whether it changes data: $tools"
else fail "the tools of the configuration: $tools"; fi
for tool in get_operation get_changes get_guide get_agent_card get_contract_text get_contract_score score_contract propose_contract_change \
  get_api_visibility change_api_visibility get_api_calendar announce_service_end get_space_roles give_space_role withdraw_space_role; do
  [[ " $tools " == *" $tool "* ]] && pass "$tool is configured" || fail "$tool is not configured"
done

# Every elicitation template of the application jar, the pages the gateway can render.
templates="$(docker run --rm --entrypoint python3 "$image" -I -c '
import glob, zipfile
jar = zipfile.ZipFile(glob.glob("/deployments/app/*.jar")[0])
for name in sorted(n for n in jar.namelist() if n.startswith("templates/") and n.endswith(".html")):
    print("=== " + name)
    print(jar.read(name).decode("utf-8"))
')"
for template in base.html ElicitationController/complete.html ElicitationController/configError.html \
  ElicitationController/error.html ElicitationController/form.html ElicitationController/tokenError.html; do
  content="$(awk -v t="=== templates/$template" '$0 == t {on = 1; next} /^=== / {on = 0} on' <<< "$templates")"
  [[ -n "$content" ]] || { fail "templates/$template is missing"; continue; }
  if [[ "$template" == base.html ]]; then branded "templates/$template" "$content"
  elif grep -qi 'reshapr' <<< "$content"; then fail "templates/$template names reShapr"
  else pass "templates/$template does not name reShapr"; fi
done
grep -q '<input' <<< "$templates" && fail "a page asks for a value (A6.9)" || pass "no page asks for a token or a secret"

container="api-foundry-mcp-test-$$"
trap 'docker rm -f "$container" > /dev/null 2>&1 || true' EXIT
docker run --detach --name "$container" --publish 127.0.0.1::7777 \
  --env RESHAPR_GATEWAY_STARTUP_FAIL_FAST=false --env RESHAPR_CTRL_HOST=127.0.0.1 --env QUARKUS_OTEL_SDK_DISABLED=true \
  "$image" > /dev/null
port="$(docker port "$container" 7777/tcp | head -1 | sed 's/.*://')"
base="http://127.0.0.1:$port"
for _ in $(seq 60); do curl -fs "$base/api/version" > /dev/null 2>&1 && break; sleep 1; done

# Rendered by the running gateway: the templates are read from the jar at start-up, so this is what a person sees.
for page in "/elicitation/form?elicitationId=unknown" "/elicitation/connect?elicitationId=unknown" \
  "/elicitation/callback?code=x&state=unknown"; do
  branded "GET $page" "$(curl -s -i "$base$page")"
done
logs="$(docker logs "$container" 2>&1)"
grep -q 'Rendering error' <<< "$logs" && fail "a template failed to render: $(grep -m1 'Rendering error' <<< "$logs")" || true

size="$(curl -s -o /dev/null -w '%{size_download}' "$base/static/assets/reshapr-icon.png")"
[[ "$size" -lt 200 ]] && pass "the reShapr icon is gone (${size} bytes)" || fail "the reShapr icon is still served (${size} bytes)"

if (( failures > 0 )); then echo "$failures failure(s)"; exit 1; fi
echo "all passed"
