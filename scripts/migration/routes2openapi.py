#!/usr/bin/env python3
"""Hand-generates an OpenAPI 3.0 document from the JAX-RS resources (EP-009-S05).

Reads foundry-app/src/main/java (the Java code stays untouched, no smallrye-openapi
dependency) and writes docs/migration/foundry-api-java.yaml: every route with its
verb, path, path/query/form parameters and produces/consumes media types.

Approximations: request and response bodies are loose `type: object` schemas
(the Java DTO name goes in `x-java-type`); status codes are 200 only (plus
`default`), the real ones depend on exception mappers; parameters of unknown
kind are not listed. The file is meant as a route-level contract skeleton for
the Microcks contract test, to be refined from the .NET side.

Usage: routes2openapi.py [--root REPO] [--output docs/migration/foundry-api-java.yaml]
"""
import argparse
import json
import re
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import inventory  # noqa: E402

INJECTED = ("@Context", "@Inject", "@HeaderParam", "@CookieParam", "@BeanParam")
# Types RESTEasy Reactive injects without @Context: never a request body.
CONTEXT_TYPES = ("HttpHeaders", "UriInfo", "Request", "SecurityContext", "HttpServerRequest")
COLLECTIONS = ("List<", "Set<", "Collection<")



def response_schema(returns):
    """Loose schema of a response body: text and bytes are strings, anything else an object."""
    if returns == "String":
        return {"type": "string", "x-java-type": returns}
    if returns == "byte[]":
        return {"type": "string", "format": "binary", "x-java-type": returns}
    if returns.startswith(COLLECTIONS):
        return {"type": "array", "x-java-type": returns}
    return {"type": "object", "x-java-type": returns}

def split_parameters(text):
    depth, current, found = 0, "", []
    for char in text:
        if char in "<(":
            depth += 1
        elif char in ">)":
            depth -= 1
        if char == "," and depth == 0:
            found.append(current.strip())
            current = ""
        else:
            current += char
    if current.strip():
        found.append(current.strip())
    return found


def parse_signature(signature):
    match = re.search(r"(?:public\s+|protected\s+)?([\w<>\[\]?., ]+?)\s+(\w+)\s*\((.*)\)\s*(?:throws [\w., ]+)?\s*[{;]?\s*$",
                      signature)
    if not match:
        return "", "", []
    return match.group(1).strip(), match.group(2), split_parameters(match.group(3))


def operation(verb, path, produces, consumes, file, signature):
    returns, name, parameters = parse_signature(signature)
    declared = {m.group(1) for m in re.finditer(r"\{(\w+)", path)}
    listed, form, body = [], [], None
    for parameter in parameters:
        kind = re.match(r'@(PathParam|QueryParam|RestForm|FormParam|RestPath|RestQuery)\("(\w+)"\)\s*(.*)', parameter)
        if kind:
            annotation, pname, rest = kind.groups()
            java_type = rest.rsplit(" ", 1)[0].strip()
            is_list = java_type.startswith(COLLECTIONS)
            if annotation in ("PathParam", "RestPath"):
                declared.discard(pname)
                listed.append({"name": pname, "in": "path", "required": True, "schema": {"type": "string"}})
            elif annotation in ("QueryParam", "RestQuery"):
                schema = {"type": "array", "items": {"type": "string"}} if is_list else {"type": "string"}
                listed.append({"name": pname, "in": "query", "required": False, "schema": schema})
            else:
                file_part = "FileUpload" in java_type
                inner = {"type": "string", "format": "binary"} if file_part else {"type": "string"}
                form.append((pname, {"type": "array", "items": inner} if is_list else inner))
        elif not parameter.startswith(INJECTED) and not parameter.startswith("@"):
            java_type = parameter.rsplit(" ", 1)[0].strip()
            body = body if java_type in CONTEXT_TYPES else java_type
    for pname in sorted(declared):  # path variable without @PathParam (e.g. bean-bound)
        listed.append({"name": pname, "in": "path", "required": True, "schema": {"type": "string"}})
    op = {"operationId": f"{file.removesuffix('.java')}_{name}", "x-java-resource": file, "parameters": listed}
    if form:
        content = {"multipart/form-data": {"schema": {"type": "object",
                   "properties": {k: v for k, v in form}}}}
        op["requestBody"] = {"content": content}
    elif body:
        types = list(consumes) or ["application/json"]
        op["requestBody"] = {"required": True, "content": {t: {"schema": {"type": "object", "x-java-type": body}}
                                                           for t in types}}
    types = list(produces) or ["application/json"]
    wrapped = re.fullmatch(r"(?:Rest)?Response<(.+)>", returns)
    if wrapped:
        returns = wrapped.group(1)
    if returns in ("void", "Response", "Void"):
        ok = {"description": "OK"}
    else:
        ok = {"description": "OK", "content": {t: {"schema": response_schema(returns)} for t in types}}
    op["responses"] = {"200": ok, "default": {"description": "Error mapped by the Java exception mappers"}}
    if not listed:
        del op["parameters"]
    return op


def build(root):
    paths = {}
    for context, routes in sorted(inventory.all_routes(root).items()):
        for verb, path, produces, consumes, file, signature in routes:
            item = paths.setdefault(path, {})
            op = operation(verb, path, produces, consumes, file, signature)
            op["tags"] = [context]
            item[verb.lower()] = op
    return {"openapi": "3.0.3",
            "info": {"title": "Foundry HTTP API (Java, frozen)", "version": "java-frozen",
                     "description": "Generated by scripts/migration/routes2openapi.py from the JAX-RS resources; "
                                    "schemas are loose, see scripts/migration/README.md."},
            "paths": {p: dict(sorted(paths[p].items())) for p in sorted(paths)}}


def dump(value, indent=0):
    """Minimal YAML writer (stdlib only); JSON scalars are valid YAML scalars."""
    pad = "  " * indent
    lines = []
    if isinstance(value, dict):
        for key, item in value.items():
            key = json.dumps(key) if re.search(r"[^\w./-]|^\d", key) else key
            if isinstance(item, (dict, list)) and item:
                lines.append(f"{pad}{key}:")
                lines += dump(item, indent + 1)
            else:
                lines.append(f"{pad}{key}: {json.dumps(item) if not isinstance(item, (dict, list)) else ('{}' if isinstance(item, dict) else '[]')}")
    else:
        for item in value:
            if isinstance(item, (dict, list)) and item:
                nested = dump(item, indent + 1)
                lines.append(f"{pad}- {nested[0].lstrip()}")
                lines += nested[1:]
            else:
                lines.append(f"{pad}- {json.dumps(item)}")
    return lines


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--output", type=Path, default=None)
    args = parser.parse_args(argv)
    output = args.output or args.root / "docs/migration/foundry-api-java.yaml"
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text("\n".join(dump(build(args.root))) + "\n", encoding="utf-8")
    print(f"written {output}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
