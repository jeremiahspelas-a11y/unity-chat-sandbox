# Unity Chat Sandbox

Public, synthetic-only Unity 6 project that a chat assistant can develop through plain GitHub
commits. Every qualifying push runs the **real Unity Editor** on a free GitHub-hosted runner:
licence → EditMode tests → PlayMode tests → WebGL build → GitHub Pages, then reports back on the
commit.

**Play:** https://jeremiahspelas-a11y.github.io/unity-chat-sandbox/ (phone or desktop browser)

Tap to throw a ball · drag to orbit · pinch to zoom · Launch / Swing / Blast / Slow-mo / Reset.

## Drive it from ordinary ChatGPT (GitHub connector)

1. Edit files under `Assets/` (C#), `Packages/` or `ProjectSettings/`.
2. Commit **last** a request file `requests/<id>.json`:
   ```json
   { "id": "req-004-my-change", "operations": ["validate", "test", "build", "publish"], "note": "what changed" }
   ```
   `id` must equal the file name; operations are limited to `validate`, `test`, `build`, `publish`.
   Nothing in a request is executed as a command.
3. Read the result (≈5–7 minutes):
   - commit status `unity/sandbox` on that commit (`OK · edit 3/3 play 8/8`, or the failure reason), and
   - `results/<id>.json` / `results/latest.json` on `main` (status, tests, run URL, playable URL).

Full contract, verified evidence and security boundaries: [UNITY_HANDOFF.md](UNITY_HANDOFF.md).

## Local reproduction (licensed Editor 6000.3.29f1)

```sh
UNITY_BIN=/path/to/Unity OUT=$PWD/artifacts bash ci/unity-run.sh        # tests + WebGL build
node ci/browser-check.js http://127.0.0.1:8000/index.html ./shots       # mobile browser check (Playwright)
```

`.devcontainer/` and `setup-cli.sh` are superseded attempts (Codespaces desktop / interactive CLI
sign-in) and are not used by the pipeline.
