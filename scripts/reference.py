#!/usr/bin/env python3
"""Writes docs/reference.md from the resource classes, so the method table never drifts from the code."""
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "src/MailerMine"
ORDER = ["Emails", "Projects", "ApiKeys", "Domains", "Templates", "Contacts", "Lists", "Segments", "Tags",
         "Audiences", "Campaigns", "Imports", "Exports", "Analytics", "Events", "Messages", "Webhooks", "Suppressions"]

client = (SRC / "MailerMineClient.cs").read_text()
props = dict((name, cls) for cls, name in re.findall(r"public (\w+Resource) (\w+) \{ get; \}", client))

sources = "\n".join(p.read_text() for p in sorted((SRC / "Resources").glob("*.cs")))
classes = {}
for m in re.finditer(r"public sealed (?:partial )?class (\w+Resource) : ResourceBase\s*\{", sources):
    depth, i = 1, m.end()
    while depth:
        depth += {"{": 1, "}": -1}.get(sources[i], 0)
        i += 1
    classes[m.group(1)] = sources[m.end():i]

METHOD = re.compile(
    r"((?:[ \t]*///[^\n]*\n)+)[ \t]*public (?:async )?([\w<>?, \[\]]+?) (\w+)\(((?:[^()]|\([^()]*\))*)\)", re.S)


def summary(doc):
    text = " ".join(l.strip()[3:].strip() for l in doc.strip().splitlines())
    m = re.search(r"<summary>(.*?)</summary>", text)
    text = m.group(1).strip() if m else ""
    text = re.sub(r'<see cref="WebhookSignature\.(\w+)(?:\([^"]*\))?"\s*/>', r"`WebhookSignature.\1`", text)
    text = re.sub(r'<see cref="(?:[\w.]+\.)?(\w+)(?:\([^"]*\))?"\s*/>', r"`\1`", text)
    text = re.sub(r"<(?:c|paramref name=\"(\w+)\")>?([^<]*)(?:</c>)?/?>?", lambda x: "`" + (x.group(1) or x.group(2)) + "`", text)
    return text


def clean(params):
    params = params.replace("CancellationToken cancellationToken = default", "CancellationToken ct = default")
    return re.sub(r"\s+", " ", params).strip()


out = ["# Reference", "",
       "Every public method, generated from the source by `scripts/reference.py`. Every `...Async`",
       "method also takes an optional `CancellationToken` as its last argument (shown as `ct`).",
       "Request and response classes are in the `MailerMine` namespace.", ""]
total = set()
for name in ORDER:
    cls = props[name]
    out += [f"## `client.{name}` ({cls})", "", "| Method | Returns | Description |", "|---|---|---|"]
    for doc, ret, method, params in METHOD.findall(classes[cls]):
        if method == cls:
            continue
        total.add(f"{name}.{method}")
        desc = summary(doc).replace("|", "\\|")
        out.append(f"| `{method}({clean(params)})` | `{ret.strip()}` | {desc} |")
    out.append("")
out[6:6] = [f"{len(ORDER)} resources, {len(total)} distinct methods (the same list as every MailerMine SDK).", ""]
(ROOT / "docs/reference.md").write_text("\n".join(out))
print(f"wrote docs/reference.md: {len(total)} methods")
