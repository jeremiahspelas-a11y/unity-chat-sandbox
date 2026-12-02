# Agent execution contract

## Interpret questions as corrective feedback
During an active implementation task, questions such as "how can we improve this?", "why did this fail?", "are you actually using X?", or "how would you do this better?" normally request application of the answer to the current task, not just an explanation. If the improvement is within the already authorized scope, use the answer as a corrective action and execute it in the same turn. Do not require another "proceed." A genuinely informational question outside an active implementation task remains informational. Do not extend authorization to unrelated, irreversible, costly, or security-sensitive changes.

## Delivery gate
1. Read current source, handoff and latest verified result; preserve working builds and use a rollback point.
2. Identify the smallest observable outcome that satisfies the request. Research version-matched established tools only when it changes execution; apply the findings, not merely list them.
3. Author assets in the actual Unity Editor using native Unity APIs and applicable installed packages. Blender is optional; do not replace Unity execution with external geometry or a substitute renderer.
4. Run the real Editor, verify compile/test outcomes, and inspect rendered evidence. A declared dependency is not a resolved dependency; a resolved dependency is not a verified invocation.
5. For visible changes, produce a new Android-accessible rotatable/playable preview. Verify its exact revision and route before labeling it updated. Keep last-known-good preview accessible when a candidate fails.
6. If blocked, investigate a feasible alternative and execute it within scope. Do not repeat unchanged failing attempts. Never imply completion when a build is queued, tests are unrun, or publication is unverified.
7. Report the usable result first. Concisely state what changed, verification, remaining limitations, and decisions made. Do not substitute plans, apologies, tool names or GitHub links for the requested observable outcome.

## Current project
Pinned Unity version: consult ProjectSettings/ProjectVersion.txt.
Read UNITY_HANDOFF.md, then current results/latest.json and relevant branch state (the handoff can be stale).
Use existing CI and its verified license handling. Batch changes in atomic commits; avoid duplicate engine builds. Do not expose Unity credentials or private Orlane assets in the public sandbox.
The current native-wall preview candidate is req-014-native-unity-wall-preview; do not represent the existing farm URL as the new wall preview until its specific route is confirmed.

## Mandatory release checklist — persistent authority
Open and read GitHub issue #1: https://github.com/jeremiahspelas-a11y/unity-chat-sandbox/issues/1 at the start of each Twaine Farm work session. Treat its acceptance gates as the release contract, preserve its existing requirements, and extend it when new defects/requirements emerge. Post exact test/run/commit evidence and change checklist status only for gates that actually pass. Prioritize the active integration candidate; never cancel a valid queued build just to show more commits. The user requires usable Android previews and evidence, not source-only claims. No new preview link labeled updated until the matching deployment is verified.
## Mandatory upstream Unity skills
Before Unity implementation or diagnosis, load the relevant official skill and references from https://github.com/Unity-Technologies/skills/tree/47e4261e2476dd0302679ad823042b1bc550879e. Shell-based agents must run `bash tools/install-unity-skills.sh` at checkout. Follow the repository's documented Editor commands and capture actual execution results. See docs/UNITY-SKILLS.md. Do not claim the GitHub connector automatically activates skills.

## Unity-native production layer
The farm build runs on URP with baked GI (Progressive Lightmapper), URP post-processing, Unity Terrain, Shader Graph assets from Unity's official Production Ready sample, particles, audio and Mecanim/NavMesh characters, applied by `Assets/Editor/UnityNative/FarmProductionPass.cs` on top of the generated geometry. Keep `Orlane/SourceSurface` URP-compatible (port new branches into its HLSL, keep the Meta pass). Read docs/UNITY-NATIVE.md before changing lighting, materials or the pipeline; `UnityNativeCapabilityTests` and `NativeFarmPlayTests` must stay green. Reusable CI for other repos: `.github/workflows/unity-reusable.yml`, `template/README.md`.
