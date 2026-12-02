# Twaine Farm quality scorecard — tracked each release

## Baseline (verified, not a visual pass)

- req-006 / ad004019: 6/6 EditMode + 8/8 PlayMode tests; 14,905,493-byte WebGL artifact; Unity and Pages deployment passed. User saw the physics playground on startup and rated the farm visual quality unacceptable. No browser gate was run. No actual phone FPS or room reachability data.
- req-007: farm-first startup correction; not confirmed at the time this scorecard was authored.
- req-008: original source mesh conversion, material approximation and reconstructed barn/yard; build not confirmed at the time this scorecard was authored.

## Acceptance targets (not measurements)

| Metric | Target | Measurement |
|---|---|---|
| Direct farm startup | 100% | Runtime scene telemetry in mobile-size Chromium; gate before publish |
| Browser controls | 4/4 checks (direct startup, roof cutaway, eye view, farm wide) | Real touch input + runtime telemetry; gate before publish |
| Original dimensions | 6.10 x 8.33 m house; 14.22 x 8.13 m barn | Source export and Unity tests |
| Original house pieces retained | Report exact count and ratio; review any deliberate removal | Identity-based count of retained source geometry |
| Rooms/furnishings | 5 rooms / 15 furniture records; 6 hinged doors incl. barn | Source geometry metadata and engine assertions |
| Room reachability | 5/5 static baked routes, then live movement through doors | Unity NavMesh paths per room; diagnostic until baseline |
| Visual quality | User-approved exterior/interior; no missing walls, incorrect depth or empty rooms | 4 browser screenshots (exterior, cutaway, eye view, farm wide) each release; not replaced by mesh counts |
| Performance | Physical Android sustained median >=30 FPS, p95 frame time <=50 ms (proposed) | Physical phone test, not CI software-rendered FPS |
| Browser errors | 0 | Browser console + page errors before deploy |
| Build size | Track actual bytes; investigate growth >20% | Existing build notes |
| Terrain and materials | Actual terrain source, textured surfaces and coherent light | Separate visual/manual checks; currently reconstructed |

Metrics are persisted under results/<request-id>.json and results/latest.json. Screenshots reside in the run artifact unity-webgl-and-logs/browser/; build failures still upload evidence. CI browser FPS is a software-rendered diagnostic and never an Android result. Do not claim visual acceptance from compilation or numeric geometry counts. Do not send the previous version as a new deliverable. Keep the original Orlane production repository intact. A change should name which metric it improves and what it risks. No private adventure text or treasure contents in this public sandbox.

## Revision 009 — measured baseline, rejected before deployment

- 8/8 EditMode and 8/8 PlayMode; 15,002,068 bytes WebGL compiled.
- Original house geometry retained: 116/122 pieces (95.08%); 98 original barn pieces; 4 window apertures; 15 furnishing records; 6 hinged doors.
- Export: 25 mesh groups, 12,627 vertices, 5,528 triangles, 483 source pieces; scene 134 renderers, 52 colliders.
- Static baked navigation: 0/5 reachable rooms (all sampled). Browser acceptance did not run: Playwright 1.51.1 rejected ubuntu26.04 runner. No deployment.
- Evidence: results/req-009-farm-scorecard.json; run 46785764261.

## Revision 010 — submitted repair

Pin Unity/Playwright job to ubuntu-24.04; add physical timber access ramps to original elevated door thresholds; refine NavMesh voxels; use clear room approach points; delay door obstacles until after baked route diagnostics; record sampled positions and path status. Preserve original source mesh counts and visual browser gate. No claim of improved navigation or deployment until actual results return.

## Revision 011 — functional Unity package integration (candidate)

Audit: AI Navigation and Test Framework were genuinely used. Six other packages were registered but lacked feature integration. This revision replaces primitive fence construction with reusable ProBuilder-generated mesh prefab assets (8 segments, 24 mesh instances sharing 3 assets), replaces disconnected road slabs with 2 editable Unity Spline paths and continuous strip meshes, routes the inspection camera through CinemachineCamera + CinemachineBrain, and measures actual spline sampling cost through Unity Performance Testing. Tests require generated objects, mesh reuse, colliders and camera components. The browser suite still verifies control interaction. Behavior and Animation Rigging remain installed-only until a credible rigged NPC and behavior graph are implemented. URP, glTFast, Addressables, Input System, Terrain Tools and third-party assets not yet integrated. No claim of execution or rendered quality before results. Original house mesh import preserved.

## Native terrain and mobile input candidate (branch farm-native-terrain-input-lod)

- Recover all 18 recorded original terrain elevations into a native Unity TerrainData heightmap (257 x 257) and TerrainCollider. Inverse-distance interpolation between source points is reconstructed, not the original town-wide heightfield.
- Drape the actual Unity spline road meshes over the terrain. Reposition fence modules and crop beds; adjust ramp rises and visitor spawn.
- Replace 70 primitive cube crops with shared leaf meshes and real Unity LODGroup switching; 2 levels of detail per plant, fewer triangles at distance.
- Use Unity Input System EnhancedTouch for farm orbit and pinch with existing legacy mouse/IMGUI fallback. Both input backends enabled while migration is under test. API reference: https://github.com/Unity-Technologies/InputSystem/blob/develop/Packages/com.unity.inputsystem/Documentation~/touch-polling.md .
- Tests: exact sample count, terrain height error < 2.5 cm, terrain collider, 70 LOD groups and lower triangle count at LOD1. Metrics: source sample error, resolution, LOD group count.
- Preserved current main and queued 010/011 builds. Candidate branch does not deploy or count as tested until explicitly built. No claim of original full terrain, Android FPS gain, official sample project import or NPC behavior/rigging integration.

## Revision 013 — real external asset import and lighting (candidate)

- glTFast 6.14.1 imports Khronos Lantern.glb (Microsoft and Frank Galligan, CC0) into native Unity mesh/material assets. Source https://github.com/KhronosGroup/glTF-Sample-Assets/tree/main/Models/Lantern ; docs https://docs.unity3d.com/Packages/com.unity.cloud.gltfast@6.14/manual/index.html .
- Two scaled instances on the actual dining table and kitchen prep counter, sharing imported mesh assets. Separate working point lights, procedural sky, day/night switch and hearth glow. Native engine state test verifies mesh reuse and lighting transition.
- Source file is retrieved by CI, header/length verified, SHA256 recorded. URL points to upstream main rather than a pinned commit; checksum is evidence, not yet an immutable lock. No external asset is claimed imported until CI passes.
- This branch runs Unity tests + WebGL and browser acceptance without publishing to production. Its report does not overwrite main's latest result. Subsequent main merge is contingent on evidence. URP, Behavior, rigging, Addressables and full terrain recovery remain outstanding.
