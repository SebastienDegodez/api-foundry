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
refuses "a storage mode the chart does not know" "storage/mode" "${oidc[@]}" --set storage.mode=mysql --set replicaCount=1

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

# Storage of the state in PostgreSQL (#618): the connection string stays in an existing Secret, mounted read-only.
postgresql=("${oidc[@]}" --set storage.mode=postgresql --set replicaCount=3)
withSecret=("${postgresql[@]}" --set storage.postgresql.connectionSecret.name=foundry-postgresql)
secretDir=/var/run/secrets/foundry/postgresql

# S6 (AC-03): refused without the Secret, never a connection string as a value nor in the rendering, the Secret mounted
# read-only, Foundry given only the path of its file (default key connection-uri, design D9).
refuses "S6 AC-03 postgresql without its connection secret" \
  "storage.mode postgresql : postgresql.connectionSecret est requis" "${postgresql[@]}"
refuses "S6 AC-03 a connection string given as a value of the chart" "connectionString" \
  "${withSecret[@]}" --set storage.postgresql.connectionString=postgresql://foundry:secret@db.example:5432/foundry
output="$(render "${withSecret[@]}")" || fail "S6 AC-03 postgresql with its connection secret: $output"
if grep -q 'postgresql://' <<<"$output"; then
  fail "S6 AC-03 the rendered chart holds a connection string"
elif ! grep -A1 'FOUNDRY_STORAGE_POSTGRESQL_CONNECTION_PATH' <<<"$output" | grep -q "value: \"$secretDir/connection-uri\""; then
  fail "S6 AC-03 Foundry is not given the path of the file of the connection Secret"
elif ! grep -A1 "mountPath: $secretDir" <<<"$output" | grep -q 'readOnly: true' || ! grep -q 'secretName: foundry-postgresql' <<<"$output"; then
  fail "S6 AC-03 the connection Secret is not mounted read-only"
else
  pass "S6 AC-03 postgresql gives Foundry only the path of the file of the connection Secret, mounted read-only"
fi

# Given of AC-01, no scenario of its own: an instance in postgresql mode runs three replicas, rolled one at a time.
if grep -q 'type: Recreate' <<<"$output" || ! grep -q 'replicas: 3' <<<"$output"; then
  fail "AC-01 postgresql limits the replicas or stops them all at an upgrade"
else
  pass "AC-01 postgresql runs three replicas rolled one at a time"
fi

# AC-03 (PR 4 of #618): every state is in the database, so three replicas need no shared volume and no state is kept
# in files: no decisions volume nor directory is given to Foundry.
output="$(render "${oidc[@]}" --set storage.mode=postgresql --set replicaCount=3 --set storage.postgresql.connectionSecret.name=foundry-postgresql)" \
  || fail "AC-03 postgresql with three replicas and no decisions.volume: $output"
if grep -q 'FOUNDRY_DECISIONS_DIRECTORY\|name: decisions\|claimName: foundry-decisions' <<<"$output"; then
  fail "AC-03 postgresql still keeps a state in the files of a decisions volume"
else
  pass "AC-03 postgresql runs three replicas with no shared volume and no decisions directory"
fi

# S7 (AC-06): the schema is applied by the chart's Atlas Job before the start, never by Foundry. Rendered again: refuses
# above leaves its own output in $output.
output="$(render "${withSecret[@]}")" || fail "S7 AC-06 postgresql with its connection secret: $output"
job="$(sed -n '/^kind: Job/,/^---/p' <<<"$output")"
if [[ -n "$job" ]] && grep -q '"helm.sh/hook": pre-install,pre-upgrade' <<<"$job" \
  && grep -A1 -- '- --env' <<<"$job" | grep -q 'postgresql' && grep -q "mountPath: $secretDir" <<<"$job"; then
  pass "S7 AC-06 postgresql renders the Atlas schema Job before the start, on the env postgresql, with the connection Secret mounted"
else
  fail "S7 AC-06 postgresql renders no Atlas schema Job hook on the env postgresql with the connection Secret mounted"
fi

# The session Foundry holds itself for the web page (a cookie, signed in on the server with private_key_jwt).
session=("${oidc[@]}" --set replicaCount=1 --set oidc.browserSession.clientId=foundry-bff)
refuses "a browser session without the Secret of its key" "oidc.browserSession.existingSecret is required" "${session[@]}"
renders "a browser session on two replicas, which share the key of the cookie from the Secret and the sessions in their storage" \
  "${oidc[@]}" --set oidc.browserSession.clientId=foundry-bff --set oidc.browserSession.existingSecret=foundry-bff \
  --set decisions.volume.persistentVolumeClaim.claimName=foundry-decisions
output="$(render "${session[@]}" --set oidc.browserSession.existingSecret=foundry-bff)" || fail "a browser session: $output"
if grep -A1 'FOUNDRY_BFF_CLIENT_ID' <<<"$output" | grep -q 'value: "foundry-bff"' \
  && grep -A1 'FOUNDRY_BFF_CLIENT_KEY_FILE' <<<"$output" | grep -q 'value: "/var/run/secrets/foundry/browser-session/client-key.pem"' \
  && grep -q 'secretName: foundry-bff' <<<"$output" && grep -q 'mountPath: /var/run/secrets/foundry/browser-session' <<<"$output" \
  && grep -A1 'FOUNDRY_WEBUI_DIRECTORY' <<<"$output" | grep -q 'value: "/app/webui"'; then
  pass "a browser session gives Foundry its client id, the file of its key mounted from the Secret, and the page to serve"
else
  fail "a browser session does not give Foundry its client id and the file of its key"
fi
if grep -A1 'FOUNDRY_BFF_COOKIE_KEY_FILE' <<<"$output" | grep -q 'value: "/var/run/secrets/foundry/browser-session/cookie.key"' \
  && grep -B1 'path: cookie.key' <<<"$output" | grep -q 'key: cookie.key'; then
  pass "outside PostgreSQL, a browser session reads the key of its cookie from the same Secret"
else
  fail "outside PostgreSQL, a browser session does not read the key of its cookie from the Secret"
fi
github=("${session[@]}" --set oidc.browserSession.existingSecret=foundry-github --set oidc.browserSession.provider=github)
refuses "a sign-in with GitHub without its admitted organisations" "oidc.browserSession.github.organizations is required" "${github[@]}"
output="$(render "${github[@]}" --set 'oidc.browserSession.github.organizations={acme,partners}' \
  --set oidc.browserSession.github.url=https://git.acme.example)" || fail "a sign-in with GitHub: $output"
if grep -A1 'FOUNDRY_BFF_PROVIDER' <<<"$output" | grep -q 'value: "github"' \
  && grep -A1 'FOUNDRY_BFF_CLIENT_SECRET_FILE' <<<"$output" | grep -q 'value: "/var/run/secrets/foundry/browser-session/client-secret"' \
  && grep -A1 'FOUNDRY_BFF_GITHUB_ORGANIZATIONS' <<<"$output" | grep -q 'value: "acme,partners"' \
  && grep -A1 'FOUNDRY_BFF_GITHUB_URL' <<<"$output" | grep -q 'value: "https://git.acme.example"' \
  && grep -B1 'path: client-secret' <<<"$output" | grep -q 'key: client-secret' \
  && ! grep -q 'FOUNDRY_BFF_CLIENT_KEY_FILE' <<<"$output"; then
  pass "a sign-in with GitHub gives Foundry its client, the file of its secret, the admitted organisations and the server"
else
  fail "a sign-in with GitHub does not give Foundry its client, its secret, the organisations and the server"
fi
output="$(render "${withSecret[@]}" --set oidc.browserSession.clientId=foundry-bff --set oidc.browserSession.existingSecret=foundry-bff)" \
  || fail "a browser session on PostgreSQL: $output"
if ! grep -q 'FOUNDRY_BFF_COOKIE_KEY_FILE' <<<"$output" && ! grep -q 'path: cookie.key' <<<"$output"; then
  pass "on PostgreSQL, a browser session keeps the keys of its cookie in the database and reads none from the Secret"
else
  fail "on PostgreSQL, a browser session still reads the key of its cookie from the Secret"
fi
output="$(render "${oidc[@]}" --set replicaCount=1)"
if grep -q 'FOUNDRY_BFF_\|browser-session\|FOUNDRY_WEBUI_DIRECTORY' <<<"$output"; then
  fail "without a browser session the chart still renders one"
else
  pass "without a browser session, no web page is served (no FOUNDRY_BFF_*)"
fi

# The address of Foundry for the CI of the SDK repositories (EP-007): none, no CI reads a contract.
output="$(render "${oidc[@]}" --set replicaCount=1)" || fail "no public address: $output"
if grep -q 'FOUNDRY_PUBLIC_URL' <<<"$output"; then
  fail "by default Foundry is given a public address"
else
  pass "by default Foundry has no public address"
fi
output="$(render "${oidc[@]}" --set replicaCount=1 --set publicUrl=https://foundry.example.com)" || fail "a public address: $output"
if grep -A1 'name: FOUNDRY_PUBLIC_URL' <<<"$output" | grep -q 'value: "https://foundry.example.com"'; then
  pass "publicUrl gives Foundry the audience of the tokens of the CI"
else
  fail "publicUrl does not give Foundry the audience of the tokens of the CI"
fi

# The issuer of the tokens of GitHub Actions (EP-007): told by the address of GitHub unless the enterprise has its own.
if grep -q 'FOUNDRY_GITHUB_ACTIONS_ISSUER' <<<"$output"; then
  fail "by default Foundry is given an issuer of GitHub Actions"
else
  pass "by default the issuer of GitHub Actions is left to the address of GitHub"
fi
output="$(render "${oidc[@]}" --set replicaCount=1 --set githubApp.actionsIssuer=https://token.actions.githubusercontent.com/acme)" \
  || fail "an issuer of GitHub Actions: $output"
if grep -A1 'name: FOUNDRY_GITHUB_ACTIONS_ISSUER' <<<"$output" | grep -q 'value: "https://token.actions.githubusercontent.com/acme"'; then
  pass "githubApp.actionsIssuer gives Foundry the issuer of the tokens of GitHub Actions"
else
  fail "githubApp.actionsIssuer does not give Foundry the issuer of the tokens of GitHub Actions"
fi
refuses "a githubApp.actionsIssuer without TLS" "actionsIssuer" "${oidc[@]}" --set replicaCount=1 --set githubApp.actionsIssuer=http://issuer.example.com

# The issuers of the pipelines of Azure DevOps (EP-007): those of Azure DevOps unless told otherwise, with or without a token there.
output="$(render "${oidc[@]}" --set replicaCount=1)" || fail "the issuers of the pipelines by default: $output"
if grep -q 'FOUNDRY_AZURE_DEVOPS_PIPELINES_ISSUER' <<<"$output"; then
  fail "by default Foundry is given an address for the issuers of the pipelines"
else
  pass "by default the issuers of the pipelines are those of Azure DevOps"
fi
output="$(render "${oidc[@]}" --set replicaCount=1 --set azureDevOps.pipelinesIssuer=https://issuers.example.com)" \
  || fail "an address for the issuers of the pipelines: $output"
if grep -A1 'name: FOUNDRY_AZURE_DEVOPS_PIPELINES_ISSUER' <<<"$output" | grep -q 'value: "https://issuers.example.com"'; then
  pass "azureDevOps.pipelinesIssuer gives Foundry the address of the issuers of the pipelines"
else
  fail "azureDevOps.pipelinesIssuer does not give Foundry the address of the issuers of the pipelines"
fi
refuses "an azureDevOps.pipelinesIssuer without TLS" "pipelinesIssuer" "${oidc[@]}" --set replicaCount=1 --set azureDevOps.pipelinesIssuer=http://issuers.example.com
refuses "an azureDevOps.pipelinesIssuer with a query, which Foundry would refuse at its start" "pipelinesIssuer" "${oidc[@]}" --set replicaCount=1 --set 'azureDevOps.pipelinesIssuer=https://issuers.example.com/?a=b'
refuses "an azureDevOps.pipelinesIssuer with a password, which Foundry would refuse at its start" "pipelinesIssuer" "${oidc[@]}" --set replicaCount=1 --set azureDevOps.pipelinesIssuer=https://foundry:secret@issuers.example.com
refuses "a publicUrl without TLS" "publicUrl" "${oidc[@]}" --set replicaCount=1 --set publicUrl=http://foundry.example.com

# The client an ingress names (FR-603, NFR-07): believed only when the platform says that nothing but the ingress reaches the pod.
output="$(render "${oidc[@]}" --set replicaCount=1)" || fail "the ingress by default: $output"
if grep -q 'FORWARDEDHEADERS' <<<"$output"; then
  fail "by default Foundry believes the address X-Forwarded-For gives"
else
  pass "by default Foundry believes no X-Forwarded-For"
fi
output="$(render "${oidc[@]}" --set replicaCount=1 --set ingress.trustForwardedHeaders=true)" || fail "an ingress whose headers are believed: $output"
if grep -A1 'name: ASPNETCORE_FORWARDEDHEADERS_ENABLED' <<<"$output" | grep -q 'value: "true"'; then
  pass "ingress.trustForwardedHeaders gives Foundry the client the ingress names"
else
  fail "ingress.trustForwardedHeaders does not give Foundry the client the ingress names"
fi
refuses "ingress.trustForwardedHeaders that is no boolean" "ingress/trustForwardedHeaders" "${oidc[@]}" --set replicaCount=1 \
  --set-string ingress.trustForwardedHeaders=yes

# The address the partner companies reach Microcks at (EP-006-S10)
partners=("${oidc[@]}" --set replicaCount=1 --set decisions.volume.persistentVolumeClaim.claimName=foundry-decisions)
output="$(render "${partners[@]}" --set microcks.partnersUrl=https://sandbox.acme.example)" || fail "microcks.partnersUrl: $output"
if grep -A1 'FOUNDRY_MICROCKS_PARTNERS_URL' <<<"$output" | grep -q 'value: "https://sandbox.acme.example"'; then
  pass "microcks.partnersUrl is given to Foundry"
else
  fail "microcks.partnersUrl is not given to Foundry"
fi
for address in sandbox.acme.example ftp://sandbox.acme.example 'https://lea:secret@sandbox.acme.example' 'https://sandbox.acme.example?q=1'; do
  refuses "microcks.partnersUrl $address" "microcks/partnersUrl" "${partners[@]}" --set-string "microcks.partnersUrl=$address"
done

# The address people reach the gRPC mocks of Microcks at (PRD-portal FR-105)
output="$(render "${partners[@]}" --set microcks.grpcUrl=http://mocks.acme.example:9090)" || fail "microcks.grpcUrl: $output"
if grep -A1 'FOUNDRY_MICROCKS_GRPC_URL' <<<"$output" | grep -q 'value: "http://mocks.acme.example:9090"'; then
  pass "microcks.grpcUrl is given to Foundry"
else
  fail "microcks.grpcUrl is not given to Foundry"
fi
output="$(render "${partners[@]}")" || fail "no microcks.grpcUrl: $output"
if grep -q 'FOUNDRY_MICROCKS_GRPC_URL' <<<"$output"; then
  fail "an address of the gRPC mocks is given while there is none"
else
  pass "without microcks.grpcUrl, no address is given"
fi
for address in mocks.acme.example:9090 grpc://mocks.acme.example:9090 'http://lea:secret@mocks.acme.example' 'http://mocks.acme.example/grpc' 'http://mocks.acme.example?q=1'; do
  refuses "microcks.grpcUrl $address" "microcks/grpcUrl" "${partners[@]}" --set-string "microcks.grpcUrl=$address"
done

# Microcks read as the person who asks (PRD-access A1.5)
session=(--set oidc.browserSession.clientId=foundry-bff --set oidc.browserSession.existingSecret=foundry-bff)
token=(--set microcks.tokenUrl=https://sso.example.com/realms/microcks/protocol/openid-connect/token)
output="$(render "${partners[@]}" "${session[@]}" "${token[@]}")" || fail "no microcks.personToken: $output"
if grep -q 'FOUNDRY_MICROCKS_PERSON' <<<"$output"; then
  fail "by default a person reads Microcks with a token of their own"
else
  pass "by default the service account reads Microcks"
fi
output="$(render "${partners[@]}" "${session[@]}" "${token[@]}" --set microcks.personToken.mode=separate-realms \
  --set microcks.personToken.audience=https://sso.example.com/realms/microcks)" || fail "microcks.personToken: $output"
if grep -A1 'FOUNDRY_MICROCKS_PERSON_TOKEN' <<<"$output" | grep -q 'value: "separate-realms"' \
  && grep -A1 'FOUNDRY_MICROCKS_PERSON_AUDIENCE' <<<"$output" | grep -q 'value: "https://sso.example.com/realms/microcks"'; then
  pass "microcks.personToken is given to Foundry"
else
  fail "microcks.personToken is not given to Foundry"
fi
refuses "microcks.personToken.mode that is unknown" "microcks/personToken/mode" "${partners[@]}" "${session[@]}" "${token[@]}" --set microcks.personToken.mode=both
refuses "separate realms without the issuer of Microcks" "microcks.personToken.audience" "${partners[@]}" "${session[@]}" "${token[@]}" --set microcks.personToken.mode=separate-realms
refuses "microcks.personToken without the session of the web page" "oidc.browserSession.clientId" "${partners[@]}" "${token[@]}" --set microcks.personToken.mode=same-realm
refuses "microcks.personToken with a sign-in at GitHub" "GitHub exchanges no token" "${partners[@]}" "${session[@]}" "${token[@]}" \
  --set oidc.browserSession.provider=github --set 'oidc.browserSession.github.organizations={acme}' --set microcks.personToken.mode=same-realm
refuses "microcks.personToken without the token endpoint of Microcks" "microcks.tokenUrl" "${partners[@]}" "${session[@]}" --set microcks.personToken.mode=same-realm

# The languages the typed clients are offered in (FR-410)
output="$(render "${partners[@]}")" || fail "no clients.languages: $output"
if grep -q 'FOUNDRY_CLIENTS_LANGUAGES' <<<"$output"; then
  fail "a list of languages is given to Foundry though none was chosen"
else
  pass "without clients.languages, Foundry offers every language"
fi
output="$(render "${partners[@]}" --set 'clients.languages={typescript,csharp}')" || fail "clients.languages: $output"
if grep -A1 'FOUNDRY_CLIENTS_LANGUAGES' <<<"$output" | grep -q 'value: "typescript,csharp"'; then
  pass "clients.languages is given to Foundry, in its order"
else
  fail "clients.languages is not given to Foundry"
fi
refuses "a language Kiota does not write" "clients/languages" "${partners[@]}" --set 'clients.languages={csharp,cobol}'
refuses "an empty list of languages" "clients/languages" "${partners[@]}" --set-json 'clients.languages=[]'

# The administrators named by their e-mail address (PRD-access A2.1)
output="$(render "${partners[@]}")" || fail "no adminEmails: $output"
if grep -q 'FOUNDRY_ADMIN_EMAILS' <<<"$output"; then
  fail "administrators are given to Foundry by their address though none was named"
else
  pass "without adminEmails, only the group names administrators"
fi
output="$(render "${partners[@]}" --set 'adminEmails={nadia@acme.example,paul@acme.example}')" || fail "adminEmails: $output"
if grep -A1 'FOUNDRY_ADMIN_EMAILS' <<<"$output" | grep -q 'value: "nadia@acme.example,paul@acme.example"'; then
  pass "adminEmails is given to Foundry"
else
  fail "adminEmails is not given to Foundry"
fi
refuses "an administrator who is no address" "adminEmails" "${partners[@]}" --set 'adminEmails={nadia}'
refuses "administrators separated by a semicolon" "adminEmails" "${partners[@]}" --set 'adminEmails={nadia@acme.example;paul}'

# A bearer token does not administer, but those of the clients named (PRD-access, principle 5)
output="$(render "${partners[@]}")" || fail "no personClients: $output"
if grep -q 'FOUNDRY_OIDC_PERSON_CLIENTS' <<<"$output"; then
  fail "a client keeps the administration of the person though none was named"
else
  pass "without personClients, no bearer token administers"
fi
output="$(render "${partners[@]}" --set 'oidc.personClients={microcks-app-js,portal}')" || fail "personClients: $output"
if grep -A1 'FOUNDRY_OIDC_PERSON_CLIENTS' <<<"$output" | grep -q 'value: "microcks-app-js,portal"'; then
  pass "personClients is given to Foundry"
else
  fail "personClients is not given to Foundry"
fi
refuses "clients separated by a space" "personClients" "${partners[@]}" --set 'oidc.personClients={microcks-app-js portal}'

if (( failures > 0 )); then
  echo "$failures chart test(s) failed"; exit 1
fi
echo "every chart test passed"
