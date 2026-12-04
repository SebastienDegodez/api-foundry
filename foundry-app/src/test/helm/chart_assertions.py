"""Assertions on the rendered Foundry chart (story #8, AC-01 and AC-02; story #32).

Usage: chart_assertions.py <values.yaml> <install.yaml> <no-secret.yaml>
"""
import sys

import yaml

failures = []


def check(condition, message):
    if not condition:
        failures.append(message)


def load(path):
    with open(path, encoding="utf-8") as stream:
        return [doc for doc in yaml.safe_load_all(stream) if doc]


def one(docs, kind):
    found = [doc for doc in docs if doc["kind"] == kind]
    check(len(found) == 1, f"expected one {kind}, found {len(found)}")
    return found[0] if found else {}


values_path, install_path, no_secret_path = sys.argv[1:4]
values = yaml.safe_load(open(values_path, encoding="utf-8"))
install = load(install_path)
no_secret = load(no_secret_path)

# AC-01 — Installation par le chart: 2 replicas at 1 CPU and 512 Mi, ingress, ports 4317 and 4318.
for doc in install:
    check(doc["metadata"].get("namespace") == "foundry-preprod",
          f"{doc['kind']} {doc['metadata']['name']} is not in foundry-preprod")
deployment = one(install, "Deployment")
spec = deployment.get("spec", {})
check(spec.get("replicas") == 2, f"replicas: {spec.get('replicas')}")
pod = spec.get("template", {}).get("spec", {})
container = (pod.get("containers") or [{}])[0]
resources = container.get("resources", {})
for bound in ("requests", "limits"):
    check(str(resources.get(bound, {}).get("cpu")) == "1", f"{bound}.cpu: {resources.get(bound)}")
    check(resources.get(bound, {}).get("memory") == "512Mi", f"{bound}.memory: {resources.get(bound)}")
ports = {port["name"]: port["containerPort"] for port in container.get("ports", [])}
check(ports == {"http": 8080, "otlp-grpc": 4317, "otlp-http": 4318}, f"container ports: {ports}")
check(container.get("livenessProbe", {}).get("httpGet", {}).get("path") == "/q/health/live", "liveness probe")
check(container.get("readinessProbe", {}).get("httpGet", {}).get("path") == "/q/health/ready", "readiness probe")
check(container.get("securityContext", {}).get("runAsNonRoot") is True, "container must run as non-root")

service = one(install, "Service")
service_ports = {port["name"]: port["port"] for port in service.get("spec", {}).get("ports", [])}
check(service_ports == {"http": 8080, "otlp-grpc": 4317, "otlp-http": 4318}, f"service ports: {service_ports}")
check(service.get("spec", {}).get("sessionAffinity") == "ClientIP", "service session affinity")

ingress = one(install, "Ingress")
rules = ingress.get("spec", {}).get("rules", [])
check([rule.get("host") for rule in rules] == ["foundry.preprod.example"], f"ingress hosts: {rules}")
backend = rules[0]["http"]["paths"][0]["backend"]["service"] if rules else {}
check(backend == {"name": service["metadata"]["name"], "port": {"name": "http"}}, f"ingress backend: {backend}")

env = {item["name"]: item.get("value") for item in container.get("env", [])}
check(env.get("FOUNDRY_MICROCKS_URL") == "http://microcks.microcks:8080", f"microcks url: {env}")
# E2.1, §11 Scalabilité: the span queue between reception and keeping, 4096 spans unless the operator sets another.
check(values.get("traffic") == {"queueSpans": 4096}, f"traffic values: {values.get('traffic')}")
check(env.get("FOUNDRY_TRAFFIC_QUEUE_SPANS") == "4096", f"span queue: {env.get('FOUNDRY_TRAFFIC_QUEUE_SPANS')}")

# AC-02 — Secrets fournis par des Secrets existants: 1 Secret referenced, 0 secret value rendered or in values.
check(not [doc for doc in install + no_secret if doc["kind"] == "Secret"], "the chart must not create a Secret")
volumes = {volume["name"]: volume for volume in pod.get("volumes", [])}
mounts = {mount["name"]: mount for mount in container.get("volumeMounts", [])}
secret_volumes = sorted(volume["secret"]["secretName"] for volume in volumes.values() if "secret" in volume)
check(secret_volumes == ["foundry-azure-devops", "foundry-github-app", "foundry-microcks-reader", "foundry-oidc"],
      f"secret volumes: {secret_volumes}")


def mounted_secret_file(name, secret_name, key, file, env_name):
    """An existing Secret's key, mounted read-only, of which Foundry receives only the path."""
    secret = volumes.get(name, {}).get("secret", {})
    check(secret.get("secretName") == secret_name, f"{name} secret: {secret}")
    check(secret.get("items") == [{"key": key, "path": file}], f"{name} secret items: {secret}")
    mount = mounts.get(name, {})
    check(mount.get("readOnly") is True, f"{name} mount: {mount}")
    check(env.get(env_name) == f"{mount.get('mountPath')}/{file}", f"{env_name}: {env}")


mounted_secret_file("github-app", "foundry-github-app", "private-key.pem", "private-key.pem",
                    "FOUNDRY_GITHUB_APP_PRIVATE_KEY_PATH")
# E1.1, E1.5: Foundry acts as its GitHub App at the explicit GitHub API URL.
check(env.get("FOUNDRY_GITHUB_APP_ID") == "123456", f"github app id: {env}")
check(env.get("FOUNDRY_GITHUB_URL") == "https://api.github.com", f"github url: {env}")
# E1.1, E1.5: Foundry reads and writes Azure DevOps with the token file of an existing Secret, at the explicit URL.
mounted_secret_file("azure-devops", "foundry-azure-devops", "token", "token", "FOUNDRY_AZURE_DEVOPS_TOKEN_PATH")
check(env.get("FOUNDRY_AZURE_DEVOPS_URL") == "https://dev.azure.com", f"azure devops url: {env}")
check(env.get("FOUNDRY_AZURE_DEVOPS_TOKEN_KIND") == "pat", f"azure devops token kind: {env}")
# Story #32 (PRD H12): Foundry is a client of the OIDC provider, its secret a mounted file.
mounted_secret_file("oidc", "foundry-oidc", "client-secret", "client-secret", "FOUNDRY_OIDC_CLIENT_SECRET_PATH")
check(env.get("FOUNDRY_OIDC_AUTH_SERVER_URL") == "https://sso.example/realms/foundry", f"oidc url: {env}")
check(env.get("FOUNDRY_OIDC_CLIENT_ID") == "microcks-foundry", f"oidc client id: {env}")
# E5.6: only tokens whose aud claim names Foundry, microcks-foundry unless the operator sets another.
check(env.get("FOUNDRY_OIDC_AUDIENCE") == "microcks-foundry", f"oidc audience: {env.get('FOUNDRY_OIDC_AUDIENCE')}")
# E5.6: Microcks' page, and only it, calls Foundry cross-origin.
check(env.get("FOUNDRY_HOST_ORIGINS") == "https://microcks.preprod.example,http://localhost:8585",
      f"host origins: {env.get('FOUNDRY_HOST_ORIGINS')}")
check(values.get("hostOrigins") == [], f"hostOrigins must default to none: {values.get('hostOrigins')}")
# Story #29 (E1.1): Foundry reads Microcks as a read-only service account, its secret a mounted file.
mounted_secret_file("microcks", "foundry-microcks-reader", "client-secret", "client-secret",
                    "FOUNDRY_MICROCKS_CLIENT_SECRET_PATH")
check(env.get("FOUNDRY_MICROCKS_CLIENT_ID") == "foundry-reader", f"microcks client id: {env}")
check(env.get("FOUNDRY_MICROCKS_TOKEN_URL") == "https://sso.example/realms/microcks/protocol/openid-connect/token",
      f"microcks token url: {env}")
team_spaces = volumes.get("team-spaces", {})
check(team_spaces.get("persistentVolumeClaim") == {"claimName": "foundry-team-spaces"}, f"team spaces: {team_spaces}")
# E5.6: a first launch records its choices in the team folder, so the mount is writable.
check(not mounts.get("team-spaces", {}).get("readOnly"), f"team spaces mount is writable: {mounts.get('team-spaces')}")
check(env.get("FOUNDRY_GITHUB_TEAM_BINDINGS") == "claims-team=claims/claims-api,payments-team=payments/*",
      f"team bindings (E5.6, §11 Isolation): {env.get('FOUNDRY_GITHUB_TEAM_BINDINGS')}")
check(env.get("FOUNDRY_AZURE_DEVOPS_TEAM_BINDINGS") == "claims-team=contoso/Claims/*,payments-team=contoso/Payments/order-api",
      f"Azure DevOps team bindings (§11 Isolation, API ownership): {env.get('FOUNDRY_AZURE_DEVOPS_TEAM_BINDINGS')}")
check(env.get("FOUNDRY_GITHUB_APP_INSTALL_URL") == "https://github.com/apps/foundry/installations/new",
      f"GitHub App install link: {env.get('FOUNDRY_GITHUB_APP_INSTALL_URL')}")
check(env.get("FOUNDRY_TEAM_SPACES_DIRECTORY") == mounts.get("team-spaces", {}).get("mountPath"),
      f"team spaces directory: {env}")
# Story #59 (E1.13, §11 Audit): the decision journal is the one directory Foundry writes.
decisions = volumes.get("decisions", {})
check(decisions.get("persistentVolumeClaim") == {"claimName": "foundry-decisions"}, f"decisions: {decisions}")
check(not mounts.get("decisions", {}).get("readOnly"), f"decisions mount is writable: {mounts.get('decisions')}")
check(env.get("FOUNDRY_DECISIONS_DIRECTORY") == mounts.get("decisions", {}).get("mountPath"),
      f"decisions directory: {env}")
check(not any("secretKeyRef" in str(item) for item in container.get("env", [])),
      "no secret value goes through an environment variable")
check(values.get("githubApp") == {"appId": "", "apiUrl": "https://api.github.com", "existingSecret": "",
                                  "privateKeyKey": "private-key.pem", "installUrl": ""},
      f"githubApp values must name a Secret and a key only: {values.get('githubApp')}")
check(values.get("azureDevOps") == {"apiUrl": "https://dev.azure.com", "tokenKind": "pat", "existingSecret": "",
                                    "tokenKey": "token"},
      f"azureDevOps values must name a Secret and a key only: {values.get('azureDevOps')}")
check(values.get("oidc") == {"authServerUrl": "", "clientId": "microcks-foundry", "audience": "microcks-foundry",
                             "existingSecret": "", "clientSecretKey": "client-secret"},
      f"oidc values must name a Secret and a key only: {values.get('oidc')}")
check(values.get("microcks") == {"url": "", "tokenUrl": "", "clientId": "foundry-reader", "existingSecret": "",
                                 "clientSecretKey": "client-secret"},
      f"microcks values must name a Secret and a key only: {values.get('microcks')}")

no_secret_pod = one(no_secret, "Deployment").get("spec", {}).get("template", {}).get("spec", {})
check(not [volume for volume in no_secret_pod.get("volumes", []) if "secret" in volume],
      "no Secret volume without githubApp.existingSecret")
no_secret_env = [item["name"] for item in no_secret_pod.get("containers", [{}])[0].get("env", [])]
check("FOUNDRY_GITHUB_APP_PRIVATE_KEY_PATH" not in no_secret_env, "no key path without githubApp.existingSecret")
check("FOUNDRY_GITHUB_APP_ID" not in no_secret_env, "no GitHub App without githubApp.appId")
check("FOUNDRY_GITHUB_APP_INSTALL_URL" not in no_secret_env, "no install link by default (E5.6)")
check("FOUNDRY_GITHUB_TEAM_BINDINGS" not in no_secret_env, "no team binding by default: deny by default (E5.6)")
check("FOUNDRY_AZURE_DEVOPS_TEAM_BINDINGS" not in no_secret_env, "no Azure DevOps team binding by default: deny by default")
check("FOUNDRY_AZURE_DEVOPS_TOKEN_PATH" not in no_secret_env, "no Azure DevOps token without azureDevOps.existingSecret")
check("FOUNDRY_OIDC_CLIENT_SECRET_PATH" not in no_secret_env, "no client secret path without oidc.existingSecret")
check("FOUNDRY_MICROCKS_CLIENT_SECRET_PATH" not in no_secret_env,
      "no Microcks client secret path without microcks.existingSecret")
check("FOUNDRY_HOST_ORIGINS" not in no_secret_env, "no cross-origin caller by default (E5.6)")
check("FOUNDRY_MICROCKS_TOKEN_URL" not in no_secret_env, "no Microcks token endpoint without microcks.tokenUrl")
no_secret_team_spaces = [volume for volume in no_secret_pod.get("volumes", []) if volume["name"] == "team-spaces"]
check(no_secret_team_spaces == [{"name": "team-spaces", "emptyDir": {}}],
      f"team spaces default to an empty directory: {no_secret_team_spaces}")
no_secret_decisions = [volume for volume in no_secret_pod.get("volumes", []) if volume["name"] == "decisions"]
check(no_secret_decisions == [{"name": "decisions", "emptyDir": {}}],
      f"decisions default to an empty directory: {no_secret_decisions}")

if failures:
    print("Chart assertions failed:", *failures, sep="\n  - ", file=sys.stderr)
    sys.exit(1)
