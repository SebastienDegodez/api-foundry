"""Assertions on the rendered Foundry chart (story #8, AC-01 and AC-02).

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

# AC-02 — Secrets fournis par des Secrets existants: 1 Secret referenced, 0 secret value rendered or in values.
check(not [doc for doc in install + no_secret if doc["kind"] == "Secret"], "the chart must not create a Secret")
volumes = [volume for volume in pod.get("volumes", []) if "secret" in volume]
check(len(volumes) == 1, f"secret volumes: {volumes}")
if volumes:
    secret = volumes[0]["secret"]
    check(secret.get("secretName") == "foundry-github-app", f"secret name: {secret}")
    check(secret.get("items") == [{"key": "private-key.pem", "path": "private-key.pem"}], f"secret items: {secret}")
    mounts = [mount for mount in container.get("volumeMounts", []) if mount["name"] == volumes[0]["name"]]
    check(len(mounts) == 1 and mounts[0].get("readOnly") is True, f"secret mount: {mounts}")
    if mounts:
        check(env.get("FOUNDRY_GITHUB_APP_PRIVATE_KEY_PATH") == mounts[0]["mountPath"] + "/private-key.pem",
              f"key path: {env}")
check(not any("secretKeyRef" in str(item) for item in container.get("env", [])),
      "no secret value goes through an environment variable")
check(values.get("githubApp") == {"existingSecret": "", "privateKeyKey": "private-key.pem"},
      f"githubApp values must name a Secret and a key only: {values.get('githubApp')}")

no_secret_pod = one(no_secret, "Deployment").get("spec", {}).get("template", {}).get("spec", {})
check(not [volume for volume in no_secret_pod.get("volumes", []) if "secret" in volume],
      "no Secret volume without githubApp.existingSecret")
no_secret_env = [item["name"] for item in no_secret_pod.get("containers", [{}])[0].get("env", [])]
check("FOUNDRY_GITHUB_APP_PRIVATE_KEY_PATH" not in no_secret_env, "no key path without githubApp.existingSecret")

if failures:
    print("Chart assertions failed:", *failures, sep="\n  - ", file=sys.stderr)
    sys.exit(1)
