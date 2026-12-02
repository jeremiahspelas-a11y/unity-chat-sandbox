"""Write results/<request_id>.json and results/latest.json (sanitised, no secrets) from env + summary.json."""
import json, os, sys, datetime
e = os.environ.get
summary = {}
if os.path.exists("artifacts/summary.json"):
    summary = json.load(open("artifacts/summary.json"))
tests = {k: {x: v[x] for x in ("total", "passed", "failed", "skipped")} for k, v in summary.get("tests", {}).items()}
valid = e("REQ_VALID") == "true"
unity_result, deploy_result = e("UNITY_RESULT", "skipped"), e("DEPLOY_RESULT", "skipped")
if not valid:
    status = "rejected"
elif e("REQ_RUN_UNITY") == "true" and (unity_result != "success" or summary.get("status") != "success"):
    status = "failure"
elif e("REQ_PUBLISH") == "true" and deploy_result != "success":
    status = "failure"
else:
    status = "success"
run_url = f"{e('GITHUB_SERVER_URL')}/{e('GITHUB_REPOSITORY')}/actions/runs/{e('GITHUB_RUN_ID')}"
owner, repo = e("GITHUB_REPOSITORY", "/").split("/")
def load_optional(path):
    try:
        with open(path) as f: return json.load(f)
    except (OSError, ValueError): return None

doc = {
    "request_id": e("REQ_ID"), "request_source": e("REQ_SOURCE"), "operations": [o for o in e("REQ_OPS", "").split(",") if o],
    "status": status, "reason": e("REQ_REASON") or "; ".join(n for n in summary.get("notes", []) if "fail" in n) or ("Unity or browser acceptance job failed; see run logs" if status == "failure" and unity_result != "success" else "Deployment failed" if status == "failure" else ""),
    "source_commit": e("GITHUB_SHA"), "engine_version": e("UNITY_VERSION"),
    "execution_backend": f"GitHub-hosted {e('RUNNER_NAME_HINT', 'ubuntu-24.04')} runner + {e('UNITY_IMAGE')}",
    "tests": tests, "farm_metrics": load_optional("artifacts/farm-metrics.json"),
    "browser_metrics": load_optional("artifacts/browser/browser-metrics.json"), "site_release_gate": load_optional("artifacts/site-release-gate.json"), "notes": summary.get("notes", []),
    "run_url": run_url, "artifact": "unity-webgl-and-logs" if e("REQ_RUN_UNITY") == "true" else None,
    "playable_url": f"https://{owner}.github.io/{repo}/" if status == "success" and e("REQ_PUBLISH") == "true" else None,
    "finished_utc": datetime.datetime.now(datetime.timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
}
os.makedirs("results", exist_ok=True)
names = [f"results/{doc['request_id']}.json"]
if e("GITHUB_REF_NAME", "main") == "main": names.append("results/latest.json")
for name in names:
    json.dump(doc, open(name, "w"), indent=2)
desc = {"success": "OK", "failure": "FAILED", "rejected": "REJECTED"}[status]
if tests:
    desc += " · " + " ".join(f"{k[:4]} {v['passed']}/{v['total']}" for k, v in tests.items())
if doc["reason"]:
    desc += " · " + doc["reason"]
with open(e("GITHUB_OUTPUT", os.devnull), "a") as f:
    f.write(f"state={'success' if status == 'success' else 'failure'}\ndescription={desc[:139]}\n")
print(json.dumps(doc, indent=2))
