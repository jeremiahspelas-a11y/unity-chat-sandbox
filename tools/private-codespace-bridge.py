#!/usr/bin/env python3
"""Bounded, opt-in private Codespace diagnostic mailbox. No arbitrary execution."""
import argparse, datetime, json, os, re, secrets, subprocess, sys, time
from urllib.request import urlopen

def run(argv, seconds=8):
    try:
        p = subprocess.run(argv, text=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=seconds)
        return p.returncode, p.stdout
    except (OSError, subprocess.TimeoutExpired):
        return 255, ""

def api(path, fields=None):
    argv = ["gh", "api", path]
    if fields is not None:
        argv += ["--method", "POST", "--input", "-"]
    p = subprocess.run(argv, text=True, input=None if fields is None else json.dumps(fields), stdout=subprocess.PIPE, stderr=subprocess.PIPE, timeout=20)
    if p.returncode:
        raise RuntimeError("GitHub API denied or unavailable; no public fallback. Check private-repository access.")
    return json.loads(p.stdout)

def snapshot():
    env = os.environ
    name, domain = env.get("CODESPACE_NAME",""), env.get("GITHUB_CODESPACES_PORT_FORWARDING_DOMAIN","")
    address = None
    if re.fullmatch(r"[a-z0-9-]+",name) and re.fullmatch(r"[a-z0-9.-]+",domain):
        address = "https://" + name + "-6080." + domain
    os.environ.setdefault("DISPLAY",":1")
    os.environ["PATH"] = os.path.expanduser("~/.local/bin") + ":" + env.get("PATH","")
    try:
        with urlopen("http://127.0.0.1:6080/",timeout=3) as resp:
            http = resp.status
    except Exception:
        http = None
    display_ok = run(["xdpyinfo"])[0] == 0
    wm_code, wm = run(["xprop","-root","_NET_SUPPORTING_WM_CHECK"])
    license_code, _ = run(["unity","license","status"],15)
    code, installed = run(["unity","editors","-i"],15)
    project = os.path.expanduser("~/unity-phone-studio/cottage/UnityOnly")
    return {"desktop_url":address,"desktop_http":http,"display":env.get("DISPLAY"),"x_display_responds":display_ok,
            "window_manager_property":wm_code==0 and bool(re.search(r"0x[1-9a-f][0-9a-f]*",wm,re.I)),
            "fluxbox_running":run(["pgrep","-x","fluxbox"])[0]==0,
            "browser_running":any(run(["pgrep","-x",p])[0]==0 for p in ("chrome","chromium","chromium-browse")),
            "unity_list_exit":code,"pinned_version_listed": "6000.3.29f1" in installed,
            "license_status_exit":license_code,"cottage_checkout_exists":os.path.isfile(project+"/Assets/Editor/CottageStudio.cs"),
            "native_scene_exists":os.path.isfile(project+"/Assets/CottageStudioGenerated/Cottage.unity")}

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("repository")
    parser.add_argument("issue",type=int)
    a = parser.parse_args()
    if not re.fullmatch(r"[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+",a.repository) or a.issue<1:
        raise RuntimeError("Invalid mailbox")
    if not os.environ.get("CODESPACE_NAME"):
        raise RuntimeError("Run only inside the existing Codespace")
    repo = api("repos/"+a.repository)
    if repo.get("private") is not True:
        raise RuntimeError("Refusing non-private mailbox")
    issue_path = "repos/"+a.repository+"/issues/"+str(a.issue)
    issue = api(issue_path)
    owner = issue["user"]["login"]
    if owner.lower()!=repo["owner"]["login"].lower() or issue.get("state")!="open" or "pull_request" in issue:
        raise RuntimeError("Refusing mailbox not created by repository owner")
    session = secrets.token_hex(12)
    started = datetime.datetime.now(datetime.timezone.utc).isoformat()
    endpoint = issue_path+"/comments"
    def report(kind,data):
        api(endpoint,{"body":"unity-bridge/v1 result "+session+" "+kind+"\n\n```json\n"+json.dumps(data,indent=2)+"\n```"})
    report("connected",snapshot())
    print("Private diagnostic handshake posted. Bridge active for up to 10 minutes.",flush=True)
    deadline=time.monotonic()+600
    seen=set()
    while time.monotonic()<deadline:
        for comment in api(endpoint+"?per_page=100&sort=created&direction=desc"):
            if comment["id"] in seen:
                continue
            seen.add(comment["id"])
            if comment["user"]["login"].lower()!=owner.lower():
                continue
            if comment["created_at"] < started[:19]+"Z":
                continue
            body=comment.get("body","").strip()
            prefix="unity-bridge/v1 request "+session+" "
            if not body.startswith(prefix):
                continue
            action=body[len(prefix):]
            if action=="status":
                report("status",snapshot())
            elif action=="stop":
                report("stopped",{"reason":"owner request"})
                return
        time.sleep(10)
    report("expired",{"reason":"10-minute session limit"})

if __name__=="__main__":
    try:
        main()
    except (RuntimeError, subprocess.TimeoutExpired, ValueError, KeyError) as e:
        print("Bridge stopped:",str(e),file=sys.stderr)
        sys.exit(1)
