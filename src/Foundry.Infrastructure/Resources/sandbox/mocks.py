#!/usr/bin/env python3
"""Checks the mocks of this repository, or makes Microcks serve them. Written by Foundry; the standard library alone.

mocks.py check    the mocks the pull request checked out changes, before anything is imported
mocks.py import   Microcks serves the mocks of mocks/, and no other service that carries their label

A mock is mocks/<name>/openapi.json, whose title is <name>, and mocks/<name>/examples.yaml. The names and the contents of the
files are data: none is run, nor given to a shell. A secret is never printed.
"""

import base64
import hashlib
import json
import os
import re
import subprocess
import sys
import urllib.error
import urllib.parse
import urllib.request
import uuid

MOCKS = "mocks"
CONTRACT = "openapi.json"
EXAMPLES = "examples.yaml"
LABEL = ("foundry", "partner-mock")
NAME = re.compile(r"[a-z0-9]+(?:-[a-z0-9]+)*--[a-z0-9]+(?:-[a-z0-9]+)*")
# The mocks, the CI, and the files a repository is created with.
OWN = re.compile(r"mocks/|\.github/|(?:README|LICEN[CS]E|CODEOWNERS|\.gitignore|\.gitattributes)[^/]*\Z", re.IGNORECASE)
OPENAPI = re.compile(r"3\.[0-9]+\.[0-9]+")
METHODS = {"get", "put", "post", "delete", "options", "head", "patch", "trace"}
# The dispatchers that run nothing: a script would run in Microcks.
DISPATCHERS = {"URI_PARTS", "URI_PARAMS", "URI_ELEMENTS", "QUERY_ARGS", "JSON_BODY"}
SCHEMAS = "#/components/schemas/"
LARGEST = 32 * 1024 * 1024
TIMEOUT = 30
PAGE = 100


class Refused(Exception):
    """What a person must put right, in words that hold no secret."""


class Mock:
    """A mock of this repository, checked as it is read."""

    def __init__(self, name):
        require(NAME.fullmatch(name), f"{MOCKS}/{printable(name)}: not the name of a mock")
        folder = os.path.join(MOCKS, name)
        require(os.path.isdir(folder) and not os.path.islink(folder), f"{folder}: not a folder")
        require(sorted(os.listdir(folder)) == sorted([CONTRACT, EXAMPLES]), f"{folder}: holds something else than {CONTRACT} and {EXAMPLES}")
        self.name = name
        self.contract = text_of(os.path.join(folder, CONTRACT))
        self.examples = text_of(os.path.join(folder, EXAMPLES))
        described = json_of(self.contract, f"{folder}/{CONTRACT}")
        self.version = self.check_contract(described, f"{folder}/{CONTRACT}")
        self.count = self.check_examples(described, f"{folder}/{EXAMPLES}")

    def check_contract(self, contract, path):
        require(isinstance(contract, dict) and OPENAPI.fullmatch(str(contract.get("openapi"))), f"{path}: not an OpenAPI 3 contract")
        info = contract.get("info")
        require(isinstance(info, dict) and info.get("title") == self.name, f"{path}: its title is not the name of its folder")
        version = info.get("version")
        require(isinstance(version, str) and version, f"{path}: has no version")
        require(info.get("x-microcks") == {"labels": {LABEL[0]: LABEL[1]}}, f"{path}: does not carry the label of the mocks")
        require(isinstance(contract.get("paths"), dict), f"{path}: has no paths")
        self.operations = set()
        for template, item in contract["paths"].items():
            require(template.startswith("/") and isinstance(item, dict) and set(item) <= METHODS, f"{path}: a path holds something else than operations")
            for method, operation in item.items():
                require(isinstance(operation, dict) and isinstance(operation.get("responses"), dict), f"{path}: an operation has no response")
                dispatch = operation.get("x-microcks-operation", {"dispatcher": "URI_PARTS"})
                require(isinstance(dispatch, dict) and dispatch.get("dispatcher") in DISPATCHERS, f"{path}: a dispatcher is not one of {', '.join(sorted(DISPATCHERS))}")
                self.operations.add(f"{method.upper()} {template}")
        schemas = (contract.get("components") or {}).get("schemas") or {}
        for reference in references_of(contract):
            require(isinstance(reference, str) and reference.startswith(SCHEMAS) and reference[len(SCHEMAS):] in schemas, f"{path}: a reference names nothing in the contract")
        return version

    def check_examples(self, contract, path):
        lines = self.examples.split("\n")
        header = ["apiVersion: mocks.microcks.io/v1alpha1", "kind: APIExamples"]
        require(len(lines) == 5 and lines[:2] == header and lines[4] == "", f"{path}: not written as Foundry writes it")
        require(lines[2].startswith("metadata: ") and lines[3].startswith("operations: "), f"{path}: not written as Foundry writes it")
        require(json_of(lines[2][len("metadata: "):], path) == {"name": self.name, "version": self.version}, f"{path}: is of another mock than its contract")
        printed = "sha256:" + hashlib.sha256((lines[3] + "\n").encode("utf-8")).hexdigest()
        require(contract["info"].get("x-foundry-examples") == printed, f"{path}: is not the one its contract was written with")
        operations = json_of(lines[3][len("operations: "):], path)
        require(isinstance(operations, dict) and set(operations) <= self.operations, f"{path}: has an example of no operation of the contract")
        require(all(isinstance(examples, dict) for examples in operations.values()), f"{path}: not written as Foundry writes it")
        return sum(len(examples) for examples in operations.values())


class Microcks:
    """The Microcks of the sandbox, as a service account that may import and delete."""

    def __init__(self, environment):
        self.url = environment.get("MICROCKS_URL", "").rstrip("/")
        require(self.url.startswith(("https://", "http://")), "the variable MICROCKS_URL is not set to the address of Microcks")
        self.headers = {"Accept": "application/json"}
        token_url = environment.get("MICROCKS_TOKEN_URL", "")
        if token_url:
            self.headers["Authorization"] = "Bearer " + self.token(token_url, environment.get("MICROCKS_CLIENT_ID", ""), environment.get("MICROCKS_CLIENT_SECRET", ""))

    @staticmethod
    def token(url, client, secret):
        require(client and secret, "the secrets MICROCKS_CLIENT_ID and MICROCKS_CLIENT_SECRET are not set")
        account = base64.b64encode(f"{client}:{secret}".encode("utf-8")).decode("ascii")
        answer = json_of(sent("POST", url, {"Authorization": "Basic " + account, "Content-Type": "application/x-www-form-urlencoded"}, b"grant_type=client_credentials", "the token"), "the token")
        token = answer.get("access_token") if isinstance(answer, dict) else None
        require(isinstance(token, str) and token, "the identity provider gave no token")
        if os.environ.get("GITHUB_ACTIONS") == "true":
            print("::add-mask::" + token)
        return token

    def services(self):
        found, page = [], 0
        while True:
            read = self.read(f"/api/services?page={page}&size={PAGE}")
            found += read
            if len(read) < PAGE:
                return found
            page += 1

    def serves(self, service, mock):
        """Whether this service is this mock as it is written, its examples all imported."""
        identifier = quoted(service["id"])
        texts = [resource.get("content") for resource in self.read(f"/api/resources/service/{identifier}") if resource.get("type") == "OPEN_API_SPEC"]
        if texts != [mock.contract]:
            return False
        messages = self.read(f"/api/services/{identifier}?messages=true").get("messagesMap") or {}
        return sum(len(pairs) for pairs in messages.values()) == mock.count

    def delete(self, service):
        sent("DELETE", f"{self.url}/api/services/{quoted(service['id'])}", self.headers, None, "a removal in Microcks")

    def upload(self, mock):
        self.send_file(CONTRACT, mock.contract, "true")
        if mock.count:
            self.send_file(EXAMPLES, mock.examples, "false")

    def send_file(self, name, text, main):
        boundary = uuid.uuid4().hex
        body = (f'--{boundary}\r\nContent-Disposition: form-data; name="file"; filename="{name}"\r\n'
                f"Content-Type: application/octet-stream\r\n\r\n").encode("ascii") + text.encode("utf-8") + f"\r\n--{boundary}--\r\n".encode("ascii")
        sent("POST", f"{self.url}/api/artifact/upload?mainArtifact={main}", {**self.headers, "Content-Type": "multipart/form-data; boundary=" + boundary}, body, "an import in Microcks")

    def read(self, path):
        return json_of(sent("GET", self.url + path, self.headers, None, "a reading of Microcks"), "the answer of Microcks")


class NoRedirect(urllib.request.HTTPRedirectHandler):
    """A redirection would carry the token elsewhere."""

    def redirect_request(self, *_):
        return None


def sent(method, url, headers, body, what):
    request = urllib.request.Request(url, data=body, headers=headers, method=method)
    try:
        with urllib.request.build_opener(NoRedirect).open(request, timeout=TIMEOUT) as answer:
            return answer.read().decode("utf-8")
    except urllib.error.HTTPError as refused:
        raise Refused(f"{what} was answered {refused.code}") from None
    except (urllib.error.URLError, OSError, ValueError) as failed:
        raise Refused(f"{what} was not answered ({type(failed).__name__})") from None


def check():
    """The files a pull request changes are Foundry's, and each mock it leaves is right; one it removes has nothing to check."""
    listed = subprocess.run(["git", "diff", "--name-only", "--no-renames", "-z", "HEAD^1", "HEAD"], check=True, capture_output=True).stdout.decode("utf-8")
    changed = [path for path in listed.split("\0") if path]
    foreign = [path for path in changed if not OWN.match(path)]
    require(not foreign, "\n".join(printable(path) + ": not a file of a repository dedicated to the mocks" for path in foreign))
    names = sorted({path.split("/")[1] for path in changed if path.startswith(MOCKS + "/")})
    present = [name for name in names if os.path.lexists(os.path.join(MOCKS, name))]
    for name in present:
        Mock(name)
        print("checked", name)
    print(len(present), "written,", len(names) - len(present), "removed")


def import_mocks():
    """What is no longer here is removed first, then each mock that is not served as it is here is imported again."""
    microcks = Microcks(os.environ)
    failures, mocks = [], {}
    names = sorted(os.listdir(MOCKS)) if os.path.isdir(MOCKS) else []
    for name in names:
        try:
            mocks[name] = Mock(name)
        except Refused as refused:
            failures.append(str(refused))
    services = microcks.services()
    served, others = {}, set()
    for service in services:
        labels = (service.get("metadata") or {}).get("labels") or {}
        if labels.get(LABEL[0]) != LABEL[1]:
            others.add(service.get("name"))
        elif service.get("name") in mocks and service.get("version") == mocks[service["name"]].version:
            served[service["name"]] = service
        else:
            attempt(failures, lambda removed=service: (microcks.delete(removed), print("removed", printable(removed.get("name")), printable(removed.get("version")))))
    for name, mock in mocks.items():
        attempt(failures, lambda mock=mock: import_one(microcks, mock, served.get(mock.name), others))
    require(not failures, "\n".join(failures))


def import_one(microcks, mock, service, others):
    require(mock.name not in others, f"{mock.name}: Microcks serves a service of this name that is no mock of a partner; it is left as it is")
    if service is not None:
        if microcks.serves(service, mock):
            return
        # An import alone would keep the examples that are no longer there.
        microcks.delete(service)
    microcks.upload(mock)
    print("imported", mock.name, printable(mock.version), "with", mock.count, "examples")


def attempt(failures, action):
    """One mock that fails does not keep the others from being served, nor from being removed."""
    try:
        action()
    except Refused as refused:
        failures.append(str(refused))


def text_of(path):
    require(os.path.isfile(path) and not os.path.islink(path) and os.path.getsize(path) <= LARGEST, f"{path}: not a file, or a larger one than a mock has")
    with open(path, encoding="utf-8", newline="") as file:
        try:
            return file.read()
        except UnicodeDecodeError:
            raise Refused(f"{path}: not UTF-8") from None


def json_of(text, what):
    try:
        return json.loads(text)
    except (ValueError, RecursionError):
        raise Refused(f"{what}: not JSON") from None


def references_of(contract):
    """Every reference of the schemas and of the operations, a property that bears the name $ref excepted."""
    pending = [(contract, False)]
    while pending:
        node, names = pending.pop()
        if isinstance(node, list):
            pending += [(item, False) for item in node]
        elif isinstance(node, dict):
            if "$ref" in node and not names:
                yield node["$ref"]
            pending += [(child, key in ("properties", "schemas") and not names) for key, child in node.items() if key not in ("enum", "const") or names]


def printable(text):
    """A text of a file or of Microcks as a log may show it: no line of its own, hence no command of the runner."""
    return re.sub(r"[^A-Za-z0-9._-]", "?", str(text))[:120]


def quoted(text):
    return urllib.parse.quote(str(text), safe="")


def require(condition, words):
    if not condition:
        raise Refused(words)


def main(arguments):
    commands = {"check": check, "import": import_mocks}
    if len(arguments) != 1 or arguments[0] not in commands:
        sys.exit("mocks.py check | import")
    try:
        commands[arguments[0]]()
    except Refused as refused:
        sys.exit(str(refused))


if __name__ == "__main__":
    main(sys.argv[1:])
