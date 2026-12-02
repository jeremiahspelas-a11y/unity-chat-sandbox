# Unity execution infrastructure — engineering handoff

Last verified: 2026-12-02 (UTC). Read this file first; it is the single source of truth for resuming.

## Update 2026-12-02 — Unity-native production layer (Claude Code)
The farm build no longer just imports three.js geometry into a Built-in shader. On top of DetailedFarmBuild geometry,
`Assets/Editor/UnityNative/FarmProductionPass.cs` (called from `SandboxBuild.Build`) applies URP + post-processing,
Progressive Lightmapper probe GI (baked under xvfb/glcore, validated), Unity Terrain with CC0 layers, Shader Graph details
and pond from Unity's official Production Ready sample, particle fire/smoke, spatial audio, and Mecanim/NavMesh characters.
Full details, verification and the 10 problems found by executing: **docs/UNITY-NATIVE.md**. Evidence: run 46919165722 (Unity
27/27 + 10/10 + build passed; farm gate rejected audio decode errors → fixed in req-024). Reusable CI for other repositories:
`.github/workflows/unity-reusable.yml` + `template/README.md`. Known gaps: build 28.5 MB (> 22 MB budget), path material still
pale, no lightmap textures (probe GI only), not measured on a phone.

## Status: acceptance gates MET (with evidence)

| Gate | Result | Evidence |
|---|---|---|
| Real Unity engine build on CI | **Met** | Run [46772085271](https://github.com/jeremiahspelas-a11y/unity-chat-sandbox/actions/runs/46772085271) (rev 1) and [46774761270](https://github.com/jeremiahspelas-a11y/unity-chat-sandbox/actions/runs/46774761270) (rev 2): licence acquired, tests executed, WebGL built, licence returned |
| Executed EditMode + PlayMode tests | **Met** | rev 2: EditMode 3/3, PlayMode 8/8 (NUnit XML in the run artifact `unity-webgl-and-logs`) |
| Playable browser URL published and verified | **Met** | https://jeremiahspelas-a11y.github.io/unity-chat-sandbox/ — HTTP 200, `build-info.json` = commit `aaccf0c`, engine started in 2.1 s in headless Chromium (412×915, touch, Galaxy A53 UA), no failed requests, real taps on Launch/Swing/scene changed the simulation (`docs/evidence/`) |
| Second revision via chat-style trigger | **Met (simulated connector)** | Commit `aaccf0c` added `requests/req-002-playground.json` + source → status `unity/sandbox: OK · edit 3/3 play 8/8`, `results/req-002-playground.json`, Pages updated. Performed with a plain `git commit`/push — the same operation the ChatGPT GitHub connector performs (file commit). **Not yet executed by ChatGPT itself**; see "Owner check" |
| Invalid request isolated | **Met** | Commit `33c9598` (`requests/req-003-invalid.json`: disallowed op + unknown field) → status `failure · REJECTED · unknown field(s): command`; Unity and deploy jobs skipped; Pages kept rev 2 |
| Independent of Claude/Codex/ChatGPT Work | **Met** | Everything runs on GitHub-hosted runners from repo contents + 2 existing secrets. No container, session, token or service from the coding agent is used. Claude can be shut down |
| Android physical device | **Not verified** | Browser emulation only. Owner should open the URL on the phone |

## Architecture (as implemented)

```
ChatGPT / anyone with write access
   └─ commits Assets/**, Packages/**, ProjectSettings/** and/or requests/<id>.json to main
        └─ .github/workflows/unity.yml  (push trigger; concurrency group "unity-sandbox", queued, not cancelled)
             plan    ci/request.py: pick request (changed requests/*.json, else implicit push-<sha7>), allowlist-validate,
                     set commit status unity/sandbox=pending
             unity   docker run unityci/editor:ubuntu-6000.3.29f1-webgl-4.0.0  bash ci/unity-run.sh
                       1. Editor-bundled Unity Licensing Client 1.19.0: --activate-ulf --username $UNITY_EMAIL --password $UNITY_PASSWORD
                          -> Unity Personal Unity_lic.ulf inside the container (never printed, never uploaded)
                       2. SandboxBuild.PrepareScene  3. EditMode tests  4. PlayMode tests  5. SandboxBuild.Build (WebGL)
                       6. trap: --return-ulf (licence returned when the container exits)
                     upload artifact unity-webgl-and-logs (7 days) + Pages artifact
             deploy  actions/deploy-pages (only if unity succeeded and publish requested -> last good build stays live otherwise)
             report  ci/report.py -> results/<id>.json + results/latest.json committed by github-actions[bot] "[skip ci]";
                     final commit status unity/sandbox = success|failure with test counts / reason
```

Why this licensing route: GameCI's documented Personal flow needs a Hub-generated `.ulf` in `UNITY_LICENSE`. Unity 6's
licensing (Unity CLI / Hub entitlement licences) produced no `.ulf` here (only a machine-bound `UnityEntitlementLicense.xml`,
which must not be copied). Unity's own Licensing Client (shipped inside every Editor, so inside the GameCI image) has
`--activate-ulf` (Personal unless `--serial` is given) and `--return-ulf`. Acquiring per run on the runner and returning
on exit uses only the vendor tool and the owner's existing `UNITY_EMAIL`/`UNITY_PASSWORD` secrets. `UNITY_LICENSE` is not used.

## Trigger / result contract (for ordinary ChatGPT)

Request file `requests/<id>.json` (commit it **last**; the workflow reads the request file changed by the triggering commit):
```json
{ "id": "req-004-short-name", "operations": ["validate", "test", "build", "publish"], "note": "optional, <= 500 chars" }
```
- `id`: `[A-Za-z0-9._-]{1,64}`, must equal the file name. Allowed keys: `id`, `operations`, `note`.
- `operations` ⊆ `validate, test, build, publish`; `publish` requires `build`. Values are matched against the allowlist only;
  nothing is executed from a request. Unity runs if `test` or `build` is present.
- A source-only commit (no request file) is an implicit request `push-<sha7>` with all four operations.
- Each connector file commit can start a run. Runs are serialized; GitHub keeps only the newest *pending* run in the group,
  so intermediate commits may be skipped — the last commit (the request file) is always built.

Results (all readable through the GitHub connector):
- Commit status `unity/sandbox` on the triggering commit: `pending` → `success` / `failure`, description e.g.
  `OK · edit 3/3 play 8/8` or `REJECTED · <reason>` / `FAILED · tests failed`; target URL = the Actions run.
- `results/<id>.json` and `results/latest.json` on `main`: `request_id, status (success|failure|rejected), reason,
  source_commit, engine_version, execution_backend, tests{editmode,playmode}, notes, run_url, artifact, playable_url`.
- Result commits are made with `GITHUB_TOKEN` and `results/` is outside the paths filter → they never retrigger (verified:
  `bd6dcf7`, `7a5e234`, `bdf7e1d` started no runs).
- Live build provenance: `https://jeremiahspelas-a11y.github.io/unity-chat-sandbox/build-info.json`.

Typical durations (GitHub-hosted ubuntu-latest, public repo = no minute charges): plan 5 s, unity 4.7–5.5 min
(image pull ~1.5 min, licence a few s, scene 13–17 s, EditMode 7–12 s, PlayMode 16–32 s, WebGL 107–152 s), deploy 9–15 s,
report ~10 s. Library folder cached by Unity version + package manifest.

## Owner check (one action, optional but recommended)

In ordinary ChatGPT with the GitHub connector, ask: *"In jeremiahspelas-a11y/unity-chat-sandbox, change the launch ball
colour in Assets/Editor/SandboxBuild.cs to green, then create requests/req-004-green-ball.json with
{"id":"req-004-green-ball","operations":["validate","test","build","publish"]}. After ~7 minutes read results/req-004-green-ball.json."*
Expected: `status: success`, tests 3/3 + 8/8, and a green ball at the playable URL. This converts the "simulated connector"
row above into a direct demonstration.

## Verified local environment used to develop (not required by CI)

Claude Code cloud container, Ubuntu 24.04 x86_64, 4 vCPU / 15 GiB, no GPU (Mesa llvmpipe GL 4.5 via Xvfb). Unity CLI 1.1.0,
Editor 6000.3.29f1 + WebGL + Android at `/root/Unity/Hub/Editor/6000.3.29f1`, Unity Personal entitlement (owner signed in
2026-12-01). The container is ephemeral; CI does not depend on it. Local reproduction:
`UNITY_BIN=<Editor>/Unity OUT=$PWD/artifacts bash ci/unity-run.sh` then `node ci/browser-check.js <url> <dir>` (Playwright).

## History and decisions

- 0f9b35e baseline: GameCI workflow with 3-secret preflight; 3 runs failed at "Check license configuration" (no `UNITY_LICENSE`).
- a00adc8: pin 6000.3.29f1 (verified locally; GameCI image exists), in-container ULF licensing, tests, gzip+decompression
  fallback for Pages, request/result contract. First CI run green.
- Bugs found by executed tests and fixed: launch only nudged the stack 0.28 m (rev 1); dominoes toppled at rest and the
  launch ball bounced off the loaded tower base; portrait buttons clipped (rev 2).
- aaccf0c rev 2 playground: Jenga tower (30), pyramid (15) + hinged 40 kg wrecking ball, 14 dominoes, 10 kg launch ball,
  tap-to-fire (pool of 12), blast, slow-mo, orbit/pinch camera, knocked counter.
- `.devcontainer/` and `setup-cli.sh` are superseded (unusable mobile desktop / interactive sign-in); kept for history only.

## Rollback

- Last known good: `aaccf0c` (live). Previous good: `a00adc8`. To roll back the live site, revert the bad commit on main
  (a source change triggers a rebuild) — failed builds never deploy, so Pages always holds the last successful build.

## Security boundaries

- Public repo, synthetic content only. No private game source/assets. Never pull private repositories into this workflow.
- Secrets: only `UNITY_EMAIL`, `UNITY_PASSWORD` (Actions secrets, masked). The ULF exists only inside the job container and
  is returned at exit; logs pass through a redaction filter; `*.ulf/*.alf/*.lic` are git-ignored.
- No arbitrary command endpoint: requests are allowlist-validated data; request-derived values reach shell steps only via
  environment variables (no `${{ }}` interpolation into scripts). Job permissions are least-privilege per job.
- Anyone with write access to this repo can trigger builds; do not grant write access to untrusted parties.
- Live Editor control (Unity Pipeline package) is NOT part of this CI and is not claimed here.

## Remaining work / next steps

1. Owner check above (ChatGPT-driven revision), and open the URL on the Android phone.
2. Reusable template for other projects: copy `ci/` + workflow; private projects need private repos (Actions minutes then
   count against the account's free allowance) — do not route private code through this public sandbox.
3. Optional: Android APK artifact job (needs `unityci/editor:ubuntu-6000.3.29f1-android-*` image; expect Maven Central 429
   retries for Gradle on shared runners).
4. Optional: cache the Docker image layer (pull ~1.5 min) if run frequency grows.
