"""Applies the configuration of API Foundry MCP to its control plane, through the control plane's own API.

Desired state: the JSON file named by MCP_PLAN (organization, service and its contract, the tools it renames, the
secret of the elicitation toward the Foundry API, the configuration plan, the exposition). Every step finds the object
by name first, so the script can run again at every start of the control plane: it creates what is missing and updates
what changed.

The desired state names what depends on the installation as {{NAME}}: each is read from the environment variable
MCP_NAME (MCP_FOUNDRY_API_URL, MCP_PUBLIC_ADDRESS...), and a missing one stops the script. ${env:...} is left as is:
the gateway reads it from its own environment, so that a secret never reaches the control plane.

Environment:
  CTRL_URL       the control plane, e.g. http://mcp-ctrl:5555
  CTRL_API_KEY   the control plane's admin key (a secret)
  MCP_PLAN       the desired state, e.g. /mcp/api-foundry-mcp.json
  MCP_<NAME>     the value of each {{NAME}} of the desired state

Runs with the Python of the control plane's image (standard library only).
"""

import base64
import json
import os
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import uuid

CTRL_URL = os.environ["CTRL_URL"].rstrip("/")
ADMIN_KEY = os.environ["CTRL_API_KEY"]


def expanded(value):
    """The value with each {{NAME}} replaced by the environment variable MCP_NAME; a missing one stops the script."""
    if isinstance(value, dict):
        return {key: expanded(item) for key, item in value.items()}
    if isinstance(value, list):
        return [expanded(item) for item in value]
    if not isinstance(value, str):
        return value

    def setting(match):
        name = "MCP_" + match.group(1)
        if not os.environ.get(name):
            sys.exit("%s is not set: the desired state names {{%s}}" % (name, match.group(1)))
        return os.environ[name]

    return re.sub(r"\{\{([A-Z_]+)\}\}", setting, value)


PLAN = expanded(json.load(open(os.environ["MCP_PLAN"], encoding="utf-8")))


def call(method, path, body=None, token=None, admin=False, content_type="application/json", accept=(200, 201)):
    """One call to the control plane: the decoded answer and the status. Raises on a status outside `accept`."""
    headers = {"Accept": "application/json, text/plain"}
    data = None
    if body is not None:
        data = body if isinstance(body, bytes) else json.dumps(body).encode("utf-8")
        headers["Content-Type"] = content_type
    if admin:
        headers["x-reshapr-api-key"] = ADMIN_KEY
    if token:
        headers["Authorization"] = "Bearer " + token
    request = urllib.request.Request(CTRL_URL + path, data=data, method=method, headers=headers)
    try:
        with urllib.request.urlopen(request, timeout=30) as response:
            status, raw = response.status, response.read()
    except urllib.error.HTTPError as error:
        status, raw = error.code, error.read()
    if status not in accept:
        raise RuntimeError("%s %s answered %d: %s" % (method, path, status, raw[:300].decode("utf-8", "replace")))
    text = raw.decode("utf-8")
    try:
        return json.loads(text), status
    except ValueError:
        return text, status


def wait_for_control_plane():
    for _ in range(90):
        try:
            with urllib.request.urlopen(CTRL_URL + "/q/health/ready", timeout=5) as response:
                if response.status == 200:
                    return
        except (urllib.error.URLError, OSError):
            pass
        time.sleep(2)
    sys.exit("The control plane is not ready at " + CTRL_URL)


def multipart(fields, file_field, file_name, file_bytes):
    boundary = uuid.uuid4().hex
    parts = []
    for name, value in fields:
        parts.append(('--%s\r\nContent-Disposition: form-data; name="%s"\r\n\r\n%s\r\n' % (boundary, name, value)).encode("utf-8"))
    parts.append(('--%s\r\nContent-Disposition: form-data; name="%s"; filename="%s"\r\nContent-Type: application/octet-stream\r\n\r\n'
                  % (boundary, file_field, file_name)).encode("utf-8") + file_bytes + b"\r\n")
    parts.append(("--%s--\r\n" % boundary).encode("utf-8"))
    return b"".join(parts), "multipart/form-data; boundary=" + boundary


def by_name(items, name):
    return next((item for item in items if item.get("name") == name), None)


def organization_and_token():
    """The organization and its configuration account, then a short-lived token of that account."""
    organization = PLAN["organization"]
    account = PLAN["configurationAccount"]
    call("POST", "/api/admin/users", admin=True, accept=(201, 409), body={
        "username": account, "email": account + "@" + organization.replace("_", "-") + ".invalid",
        # Never used: the account only signs in through the admin key's delegated login.
        "password": uuid.uuid4().hex + uuid.uuid4().hex})
    call("POST", "/api/admin/users/%s/organization" % account, admin=True, accept=(201, 409),
         body={"name": organization, "description": PLAN["organizationDescription"]})
    # The account belongs to this organization only, even when the organization existed before the account.
    call("PUT", "/api/admin/users/%s/memberships" % account, admin=True, body=[organization])
    call("POST", "/api/admin/quotas/organization/" + organization, admin=True, body=PLAN["quotas"])
    token, _ = call("POST", "/auth/login/token", admin=True, body={"username": account})
    token = token.strip()
    payload = token.split(".")[1]
    claims = json.loads(base64.urlsafe_b64decode(payload + "=" * (-len(payload) % 4)))
    if claims.get("org") != organization:
        sys.exit("The configuration account signs in to %s, not %s" % (claims.get("org"), organization))
    return token


def apply_service(token):
    service = PLAN["service"]
    contract_path = service["contract"]
    with open(contract_path, "rb") as contract:
        body, content_type = multipart(
            [("serviceName", service["name"]), ("serviceVersion", service["version"]), ("mainArtifact", "true")],
            "file", os.path.basename(contract_path), contract.read())
    imported, _ = call("POST", "/api/v1/artifacts", body=body, token=token, content_type=content_type)
    print("service %s %s: %s" % (imported["name"], imported["version"], imported["id"]))
    return imported["id"]


def apply_tools(token, service_id):
    """The CustomTools artifacts of the service: each tool they declare replaces the tool of its target operation.
    An artifact already attached under the same name is detached first, so that the one of the desired state is kept."""
    attached, _ = call("GET", "/api/v1/artifacts/service/" + urllib.parse.quote(service_id), token=token)
    for path in PLAN.get("tools", []):
        name = os.path.basename(path)
        existing = by_name(attached, name)
        if existing is not None:
            call("DELETE", "/api/v1/artifacts/" + existing["id"], token=token, accept=(200, 204))
        with open(path, "rb") as tools:
            body, content_type = multipart([], "file", name, tools.read())
        call("POST", "/api/v1/artifacts/attach", body=body, token=token, content_type=content_type)
        print("tools %s attached" % name)


def apply_secret(token):
    secret = dict(PLAN["elicitationSecret"])
    existing = by_name(call("GET", "/api/v1/secrets?size=200", token=token)[0], secret["name"])
    if existing is None:
        created, _ = call("POST", "/api/v1/secrets", body=secret, token=token)
        print("secret %s created" % secret["name"])
        return created["id"]
    call("PUT", "/api/v1/secrets/" + existing["id"], body=secret, token=token)
    print("secret %s updated" % secret["name"])
    return existing["id"]


def apply_plan(token, service_id, secret_id):
    plan = dict(PLAN["configurationPlan"], serviceId=service_id, backendSecretId=secret_id)
    plans, _ = call("GET", "/api/v1/configurationPlans?serviceId=" + urllib.parse.quote(service_id), token=token)
    existing = by_name(plans, plan["name"])
    if existing is None:
        created, _ = call("POST", "/api/v1/configurationPlans", body=plan, token=token)
        print("configuration plan %s created" % plan["name"])
        return created["id"]
    call("PUT", "/api/v1/configurationPlans/" + existing["id"], body=dict(plan, id=existing["id"]), token=token)
    print("configuration plan %s updated" % plan["name"])
    return existing["id"]


def apply_exposition(token, service_id, plan_id):
    exposition = PLAN["exposition"]
    expositions, _ = call("GET", "/api/v1/expositions?serviceId=" + urllib.parse.quote(service_id), token=token)
    existing = by_name(expositions, exposition["name"])
    if existing is not None and existing["configurationPlan"]["id"] == plan_id \
            and existing["gatewayGroup"]["id"] == exposition["gatewayGroupId"]:
        print("exposition %s unchanged" % exposition["name"])
        return
    if existing is not None:
        call("DELETE", "/api/v1/expositions/" + existing["id"], token=token, accept=(200, 204))
    call("POST", "/api/v1/expositions", token=token, body={
        "name": exposition["name"], "gatewayGroupId": exposition["gatewayGroupId"], "configurationPlanId": plan_id})
    print("exposition %s: /mcp/%s/%s" % (exposition["name"], PLAN["organization"], exposition["name"]))


def main():
    wait_for_control_plane()
    token = organization_and_token()
    service_id = apply_service(token)
    apply_tools(token, service_id)
    secret_id = apply_secret(token)
    plan_id = apply_plan(token, service_id, secret_id)
    apply_exposition(token, service_id, plan_id)


if __name__ == "__main__":
    main()
