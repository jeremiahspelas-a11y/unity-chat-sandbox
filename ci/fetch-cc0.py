"""Fetch CC0 Poly Haven maps (1k albedo + OpenGL normal) into Assets/ThirdPartyCC0 with a licence ledger.
Hosts and file signatures are checked; nothing is executed from downloads. Safe to re-run (skips existing)."""
import hashlib, json, pathlib, sys, urllib.parse, urllib.request
SLUGS = ["leafy_grass", "brown_mud_leaves_01", "rocky_trail"]
out = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else "Assets/ThirdPartyCC0"); out.mkdir(parents=True, exist_ok=True)
def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": "UnityChatSandbox/1.0"})
    with urllib.request.urlopen(req, timeout=40) as r:
        return r.read(20_000_001)
ledger = []
for slug in SLUGS:
    meta = json.loads(get("https://api.polyhaven.com/files/" + slug))
    for use, key in (("diffuse", "Diffuse"), ("normal", "nor_gl")):
        target = out / f"{slug}_{use}.jpg"
        entry = meta[key]["1k"]["jpg"]; url = entry["url"]; host = urllib.parse.urlparse(url).hostname
        assert host in {"dl.polyhaven.org", "cdn.polyhaven.com"}, host
        if not target.exists():
            raw = get(url); assert raw[:2] == b"\xff\xd8" and len(raw) < 20_000_000
            if entry.get("md5"): assert hashlib.md5(raw).hexdigest() == entry["md5"]
            target.write_bytes(raw)
        ledger.append({"file": target.name, "source": url, "asset": "https://polyhaven.com/a/" + slug, "license": "CC0-1.0",
                       "sha256": hashlib.sha256(target.read_bytes()).hexdigest()})
(out / "LICENSES.json").write_text(json.dumps({"provider": "Poly Haven (CC0)", "files": ledger}, indent=2))
print("cc0 maps:", len(ledger))
