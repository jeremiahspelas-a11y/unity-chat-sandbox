# Unity execution infrastructure — engineering handoff

## Mission and acceptance criteria

Make real Unity development available from ordinary ChatGPT through the existing GitHub integration, independent of ongoing AI coding-agent sessions. This repository is a PUBLIC, synthetic-only sandbox. Do not put private game source, proprietary assets, credentials or license material here. Do not migrate any existing game. Android browser usability is a required deliverable, not an optional extra.

First establish repeatable batch execution; live Editor control is a separate capability and must not be claimed unless independently demonstrated.

## Verified repository baseline (2026-12-01)

Repository: https://github.com/jeremiahspelas-a11y/unity-chat-sandbox
Branch: main
Observed commit: c3ef269c04c716966d9958bed1e680717319c1d1
Ordinary ChatGPT GitHub connector has successfully read and written files. It has no exposed methods to create repositories, configure secrets/Pages, dispatch new workflows, or control Codespaces/Unity Cloud directly. The connector can read commits, combined statuses, known workflow run/job IDs, logs and artifacts; its commit-workflow discovery method filters to PR-triggered runs. Design for these limitations and verify each required operation through ordinary chat.

- ProjectSettings/ProjectVersion.txt pins 6000.0.80f1.
- Packages/manifest.json contains Unity IMGUI and physics modules.
- Assets/Editor/SandboxBuild.cs: PrepareScene generates a ground, camera, directional light, ball and six rigidbody blocks; saves Assets/Sandbox.unity, configures scene list and disables WebGL compression. Build calls PrepareScene and BuildPipeline.BuildPlayer, recognizes -customBuildPath, checks BuildResult.Succeeded, logs UNITY_SANDBOX_BUILD_SUCCESS. Actual engine execution not established.
- Assets/Scripts/PhysicsDemo.cs: launch/reset UI and rigidbody operations. Actual runtime behavior untested.
- .github/workflows/unity.yml: GameCI unity-builder v4, WebGL, standard Ubuntu runner; pushes to main for selected source paths or manual dispatch; 45-minute timeout, cancellation, three-secret preflight, input checks, WebAssembly/index.html validation, provenance JSON, downloadable artifact, GitHub Pages deployment.
- .devcontainer/: attempted Unity Hub/noVNC environment; remote desktop connected but mobile input unusable and Hub emitted unreadable errors. Do not send the user back through this UI.
- setup-cli.sh: attempted official CLI sign-in fallback; not executed successfully or validated. CLI entitlement is not evidence of a reusable legacy ULF.
- README.md: initial setup description; refresh after actual results.

Owner reports UNITY_EMAIL and UNITY_PASSWORD are configured and GitHub Pages source was set to GitHub Actions (Pages configuration confirmed via screenshot). Secret values are not readable or independently checked; UNITY_LICENSE is unresolved. A Unity Cloud project named Unity Chat Sandbox exists per owner interaction; Free Tier overview reached, source control connection not established. Do not assume subscription, free quota, cloud access or license validity.

## Autonomous execution procedure

1. Inspect the actual currently working Unity environment before installing anything. Record editor binary path, editor version, platform, installed WebGL module, CLI/Hub version, authentication mechanism, entitlement status, execution backend, disk and resource limits. Verify with real commands, not a package name or installed executable alone. Run an isolated minimal batch-mode engine invocation and capture sanitized evidence. Identify whether the reported working Unity is a real Editor, CLI, remote adapter or another service. Check whether the environment persists after the coding-agent session ends.
2. Clone/fetch the sandbox. Compare HEAD to baseline and preserve newer changes. Inspect existing workflow and any actual runs. Check available GitHub CLI/API permissions, Pages status and secret NAMES only. Never print secret values, tokens, license files or full environment dumps. Use official Unity and GameCI licensing documentation for the actual license type. If an existing license can legitimately be used on the chosen runner, configure it securely through authorized secret-management tooling. Do not copy machine-bound or session-bound credentials to another host unless the vendor explicitly supports it. Do not deactivate another project or use unsupported activation tricks. If an authenticated persistent worker or Unity Build Automation is already available, evaluate that before reinstalling Unity.
3. Choose the least expensive verified backend: standard public GitHub runner for synthetic-only builds, an already-authorized persistent worker, or approved Unity Cloud free-tier capacity. No paid service, increased spending limit, additional trial billing or publishing private content without explicit approval. Use bounded timeouts, cancellation, dependency caches keyed by Unity version/platform, and avoid unnecessary builds. Verify availability of editor image/version and WebGL module; correct pin or API compatibility only when evidence requires it.
4. Run the existing sandbox's real Unity build. Inspect failures and fix their actual cause. Preserve useful logs and artifacts. Avoid repeatedly retrying identical failures. Record exact commands, versions, exit codes and build/run identifiers. Add actual EditMode/PlayMode tests where supported (scene object/rigidbody invariants, launch changes velocity, collision displaces block, reset restores pose and velocities); distinguish scene generation checks from executed physics tests. Ensure WebGL works in mobile Chrome; use responsive canvas, touch-accessible controls and conservative memory/performance settings.
5. Verify a published browser build at https://jeremiahspelas-a11y.github.io/unity-chat-sandbox/ or report the actual alternative URL. Check HTTP status, asset requests, WebAssembly startup, runtime console, build-info commit, and interaction where automation is available. Capture a screenshot or short video from the actual built application; a generated mockup is not evidence. Android physical-device testing remains separate until verified. Keep last-known-good release available when later builds fail.
6. Prove ordinary ChatGPT can drive a second meaningful revision without a coding-agent session: use a GitHub file commit or bounded request manifest as the trigger. No dependency on workflow_dispatch if ordinary chat cannot invoke it. Record result on the same commit via a GitHub status/check or a sanitized tracked result manifest with request ID, source commit, engine version, execution backend, status, test counts, artifact/run URL and playable URL. Ensure result writes do not retrigger builds. Test both a successful revision and a deliberately invalid request in isolation. Make result discovery usable by the actual ordinary-chat connector, not merely by a privileged CLI. Do not claim this acceptance gate is met until it is demonstrated.
7. Design reusable infrastructure only after the first successful build: versioned workflow/runner contract, per-project configuration, isolated workspaces/output, least-privilege access, explicit allowlisted operations (inspect, validate, build, test, capture, publish), reproducible toolchain and rollback. Never expose an arbitrary command execution endpoint or public unauthenticated Editor bridge. A public sandbox must never pull private repositories into public runner logs/artifacts. Private projects require separate authorized runners/repos or appropriately private reusable workflows; public runner benefits do not imply free private runner capacity. Keep CI execution separate from live scene inspection/control. If live control is needed later, use authenticated bounded commands, real scene snapshots and command-result verification.
8. Produce a handoff in this repository with current HEAD, actual verified capabilities, exact trigger/result contract, commands used, test counts, logs, artifact and playable URLs, resource usage, remaining blockers, rollback reference and security boundaries. Record whether Claude can be shut down without breaking execution. Do not ask the owner to navigate a desktop or copy secrets. If authentication, consent, billing or a permission genuinely requires user action, isolate the single necessary action with a verified URL and exact expected result. No speculative UI instructions.

## Definition of done

A real Unity build runs successfully, a playable browser URL is published and verified, a second revision triggered from ordinary chat produces independently discoverable evidence, and ongoing execution does not depend on Claude/Codex/ChatGPT Work. A prepared script, committed source, installed package, green static check, or license hypothesis alone is insufficient. Report explicitly what is implemented, executed, deployed and accessible. Preserve all existing game projects until this infrastructure meets the acceptance gates.

## Reference documentation to verify against current versions

https://game.ci/docs/github/activation/
https://game.ci/docs/github/builder/
https://github.com/Unity-Technologies/unity-agent-plugin
https://docs.unity.com/en-us/build-automation/
https://docs.github.com/en/actions

The above describes the sandbox and acceptance criteria, not evidence that the integration is working.
