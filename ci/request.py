"""Decide what this push asks for. A push that adds/changes requests/<id>.json is a chat request; any other
source push is an implicit full request. Requests are validated against an allowlist; nothing in a request
is ever executed as a command. Writes GitHub step outputs."""
import json, os, re, subprocess, sys
ALLOWED_OPS = ["validate", "test", "build", "publish"]
ALLOWED_KEYS = {"id", "operations", "note"}
sha = os.environ.get("GITHUB_SHA", "local")[:7]

def changed_requests():
    try:
        out = subprocess.run(["git", "diff", "--name-only", "--diff-filter=AM", "HEAD~1", "HEAD", "--", "requests/"],
                             capture_output=True, text=True, check=True).stdout.split()
    except subprocess.CalledProcessError:
        out = []
    return sorted(p for p in out if p.endswith(".json"))

def validate(path):
    try:
        req = json.load(open(path))
    except Exception as e:
        return None, f"invalid JSON in {path}: {e.__class__.__name__}"
    if not isinstance(req, dict):
        return None, "request must be a JSON object"
    extra = set(req) - ALLOWED_KEYS
    if extra:
        return req, f"unknown field(s): {', '.join(sorted(extra))}"
    rid = req.get("id")
    if not isinstance(rid, str) or not re.fullmatch(r"[A-Za-z0-9._-]{1,64}", rid):
        return req, "id must be 1-64 chars of letters, digits, . _ -"
    if os.path.basename(path) != rid + ".json":
        return req, f"file name must be requests/{rid}.json"
    ops = req.get("operations")
    if not isinstance(ops, list) or not ops or not all(isinstance(o, str) for o in ops):
        return req, "operations must be a non-empty list of strings"
    bad = [o for o in ops if o not in ALLOWED_OPS]
    if bad:
        return req, f"operation(s) not allowed: {', '.join(bad)} (allowed: {', '.join(ALLOWED_OPS)})"
    if "publish" in ops and "build" not in ops:
        return req, "publish requires build"
    if "note" in req and (not isinstance(req["note"], str) or len(req["note"]) > 500):
        return req, "note must be a string of at most 500 characters"
    return req, ""

files = changed_requests()
if files:
    path = files[-1]
    req, reason = validate(path)
    rid = req.get("id") if isinstance(req, dict) and isinstance(req.get("id"), str) and re.fullmatch(r"[A-Za-z0-9._-]{1,64}", req.get("id", "")) else os.path.splitext(os.path.basename(path))[0][:64]
    rid = re.sub(r"[^A-Za-z0-9._-]", "_", rid) or f"invalid-{sha}"
    ops = req.get("operations") if not reason else []
    source = path
else:
    rid, ops, reason, source = f"push-{sha}", ["validate", "test", "build", "publish"], "", "source push"
reason = re.sub(r"[^ -~]", "?", reason)[:200]  # printable ASCII only, bounded
result = {"request_id": rid, "operations": ",".join(ops), "valid": "false" if reason else "true",
          "reason": reason, "source": source, "run_unity": "true" if (not reason and ({"test", "build"} & set(ops))) else "false",
          "publish": "true" if (not reason and "publish" in ops) else "false"}
print(json.dumps(result))
with open(os.environ.get("GITHUB_OUTPUT", os.devnull), "a") as f:
    for k, v in result.items():
        f.write(f"{k}={v}\n")
