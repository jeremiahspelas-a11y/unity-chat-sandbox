"""Summarise a unity-run.sh output folder into summary.json (status, notes, NUnit test counts)."""
import json, os, sys, xml.etree.ElementTree as ET
out = sys.argv[1]
read = lambda n: open(os.path.join(out, n)).read().strip() if os.path.exists(os.path.join(out, n)) else ""
tests = {}
for mode in ("editmode", "playmode"):
    f = os.path.join(out, f"{mode}-results.xml")
    if os.path.exists(f):
        r = ET.parse(f).getroot()
        tests[mode] = {k: int(r.get(k, 0)) for k in ("total", "passed", "failed", "skipped")}
        tests[mode]["cases"] = [{"name": c.get("name"), "result": c.get("result")} for c in r.iter("test-case")]
summary = {"status": read("status.txt") or "failure", "notes": [n for n in read("notes.txt").splitlines() if n], "tests": tests}
json.dump(summary, open(os.path.join(out, "summary.json"), "w"), indent=2)
print(json.dumps({"status": summary["status"], "notes": summary["notes"],
                  "tests": {k: {x: v[x] for x in ("total", "passed", "failed")} for k, v in tests.items()}}))
