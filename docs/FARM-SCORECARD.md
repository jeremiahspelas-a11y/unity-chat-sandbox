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
