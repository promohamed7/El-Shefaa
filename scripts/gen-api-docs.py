#!/usr/bin/env python3
"""Builds docs/api/API.md from the Swagger document and the controllers' [Authorize] attributes.

Usage (the API must run in Development so Swagger is on):
    curl -s http://localhost:5000/swagger/v1/swagger.json -o docs/api/swagger.json
    python3 scripts/gen-api-docs.py
"""
import json
import pathlib
import re

ROOT = pathlib.Path(__file__).resolve().parent.parent
SWAGGER = ROOT / "docs/api/swagger.json"
OUT = ROOT / "docs/api/API.md"
CONTROLLERS = ROOT / "src/Shefaa.API/Controllers"

HTTP = re.compile(r'\[Http(Get|Post|Put|Patch|Delete)(?:\("([^"]*)"\))?')
ROUTE = re.compile(r'\[Route\("([^"]*)"\)\]')
AUTH = re.compile(r'\[(Authorize(?:\(Roles\s*=\s*([^)]*)\))?|AllowAnonymous)\]')


def access_text(attr: str | None, roles: str | None) -> str:
    if attr is None or attr == "AllowAnonymous":
        return "Public"
    if not roles:
        return "Signed in"
    names = re.findall(r"Roles\.(\w+)|\"(\w+)\"", roles)
    return ", ".join(a or b for a, b in names) or roles


def read_access() -> dict[tuple[str, str], str]:
    """Maps (METHOD, /api/route) to who may call it."""
    access: dict[tuple[str, str], str] = {}
    for file in CONTROLLERS.glob("*Controller.cs"):
        text = file.read_text(encoding="utf-8")
        head, _, body = text.partition("public class ")
        route = ROUTE.search(head)
        base = route.group(1) if route else ""
        class_auth = None
        for m in AUTH.finditer(head):
            class_auth = (m.group(1).split("(")[0], m.group(2))
        # Each action: the attribute block right above a "public async" or "public" method.
        for block in re.findall(r"((?:\s*\[[^\n]*\]\s*\n)+)\s*public ", body):
            http = HTTP.search(block)
            if not http:
                continue
            method, sub = http.group(1).upper(), http.group(2) or ""
            path = "/" + "/".join(p for p in (base, sub) if p).strip("/")
            auth = class_auth
            for m in AUTH.finditer(block):
                auth = (m.group(1).split("(")[0], m.group(2))
            access[(method, normalise(path))] = access_text(*(auth or (None, None)))
    return access


def normalise(path: str) -> str:
    return re.sub(r"\{(\w+)(:[^}]*)?\??\}", "{}", path).lower()


def schema_name(schema: dict | None) -> str:
    if not schema:
        return ""
    if "$ref" in schema:
        return schema["$ref"].rsplit("/", 1)[-1]
    if schema.get("type") == "array":
        return schema_name(schema.get("items")) + "[]"
    return schema.get("type", "")


def main() -> None:
    doc = json.loads(SWAGGER.read_text(encoding="utf-8"))
    access = read_access()
    groups: dict[str, list[tuple[str, str, dict]]] = {}
    for path, ops in doc["paths"].items():
        for method, op in ops.items():
            tag = (op.get("tags") or ["Other"])[0]
            groups.setdefault(tag, []).append((method.upper(), path, op))

    total = sum(len(v) for v in groups.values())
    lines = [
        "# Wasla API reference",
        "",
        "Generated from the Swagger document by `scripts/gen-api-docs.py`. Do not edit by hand.",
        "",
        f"**{total} endpoints** in {len(groups)} groups. Base URL: `https://wasla.inbyte.dev` (or `http://localhost:8080` locally).",
        "",
        "- **Auth:** send `Authorization: Bearer <accessToken>` from `POST /api/auth/login`, `POST /api/auth/register` + confirm, or `POST /api/auth/google`. Refresh with `POST /api/auth/refresh`.",
        "- **Errors:** every error is a [ProblemDetails](https://www.rfc-editor.org/rfc/rfc9457) JSON body; validation errors list the fields under `errors`.",
        "- **Real time:** SignalR hubs at `/hubs/chat` and `/hubs/notifications` (token in the `access_token` query string).",
        "- **Interactive:** run the API in Development and open `/swagger`. The raw OpenAPI file is [swagger.json](swagger.json).",
        "",
        "Access: **Public** = no token, **Signed in** = any account, otherwise the role(s) allowed (DonorSeeker, Doctor, Partner, Admin).",
        "",
        "## Contents",
        "",
    ]
    for tag in sorted(groups):
        lines.append(f"- [{tag}](#{tag.lower()}) ({len(groups[tag])})")
    lines.append("")

    for tag in sorted(groups):
        lines += [f"## {tag}", "", "| Method | Path | Access | Description | Body | Returns |", "|---|---|---|---|---|---|"]
        for method, path, op in sorted(groups[tag], key=lambda x: (x[1], x[0])):
            body = ""
            if "requestBody" in op:
                content = op["requestBody"].get("content", {})
                first = next(iter(content.items()), (None, {}))
                body = schema_name(first[1].get("schema")) if first[0] and "json" in first[0] else ("file (multipart)" if first[0] else "")
            returns = ""
            for code, resp in op.get("responses", {}).items():
                if code.startswith("2"):
                    schema = next(iter(resp.get("content", {}).values()), {}).get("schema")
                    returns = f"{code} {schema_name(schema)}".strip()
                    break
            summary = (op.get("summary") or "").replace("|", "\\|").replace("\n", " ")
            who = access.get((method, normalise(path)), "Signed in")
            lines.append(f"| `{method}` | `{path}` | {who} | {summary} | {body} | {returns} |")
        lines.append("")

    schemas = doc.get("components", {}).get("schemas", {})
    lines += ["## Models", "", "Request and response shapes. Field names are camelCase in JSON; enums are sent as strings.", ""]
    for name in sorted(schemas):
        s = schemas[name]
        if "enum" in s:
            lines.append(f"- **{name}** (enum): {', '.join(f'`{v}`' for v in s['enum'])}")
            continue
        props = s.get("properties", {})
        required = set(s.get("required", []))
        fields = ", ".join(f"`{k}`{'*' if k in required else ''}: {schema_name(v) or 'object'}" for k, v in props.items())
        lines.append(f"- **{name}**: {fields}")
    lines.append("")
    lines.append("`*` = required.")
    OUT.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print(f"wrote {OUT.relative_to(ROOT)}: {total} endpoints")


if __name__ == "__main__":
    main()
