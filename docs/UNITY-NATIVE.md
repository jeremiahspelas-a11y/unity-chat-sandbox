# Unity-native production layer (farm)

Branch work by Claude Code, 2026-12-02. Purpose: make the Twaine farm build use Unity's real production systems
instead of only importing three.js geometry and rendering it with a Built-in surface shader.

## What was actually running before (audit of main 65669ec)
Built-in render pipeline, `Standard` materials, custom Built-in surface shader; no lightmaps/probes, no post-processing,
no Shader Graph, no Terrain, no Animator, no audio, no particles. Behavior and Animation Rigging installed but unused.

## What the build now does (Assets/Editor/UnityNative, called from SandboxBuild.Build)
| System | Implementation | Verified by |
|---|---|---|
| URP | `Assets/Settings/Mobile_RPAsset.asset` (Unity 3D URP template) set as default + every quality level | `UrpIsTheActivePipeline` |
| Material conversion | Built-in `Standard` → `URP/Lit` (colour, maps, smoothness kept) after every scene builder | `NoLegacyOrBrokenShadersInFarm` |
| Farm surface shader | `Orlane/SourceSurface` ported to URP HLSL (same name/properties, incl. main's imported-PBR, shingle, wood, wool, limewash branches); passes ForwardLit, ShadowCaster, DepthOnly, DepthNormals, **Meta** | `FarmSurfaceShaderIsUrpWithLightmapperMetaPass` |
| Terrain | Unity Terrain 160 m, yard surface at the old box top (−0.02 m), hills outside, pond basin; 3 layers with CC0 Poly Haven albedo+normal (`ci/fetch-cc0.py`, licence ledger `Assets/ThirdPartyCC0/LICENSES.json`) | `RealTerrainWithPbrLayersAndShaderGraphDetails` |
| Shader Graph | Unity's official **Production Ready Shaders** sample (Shader Graph package, Unity Companion License) imported at build time: wind-animated grass, nettle, fern terrain details; WaterLake pond | report `shaderGraphMaterials` (5) |
| Baked GI | Progressive CPU lightmapper, Baked Indirect (sun stays realtime), AO, lightmap UVs generated for farm meshes, 556 light probes, 3 baked box-projected reflection probes; one explicit `Lightmapping.Bake()` in the build (throws if no lightmaps) | `GlobalIlluminationIsConfiguredForBaking`, build report `lightmapsBaked` |
| Post-processing | URP Volume: ACES tonemapping, bloom, colour adjustments, white balance, vignette; FXAA on cameras | `PostProcessingVolumeIsActiveOnCameras` |
| Particles | Hearth fire + chimney smoke (ParticleSystem, URP particle materials) positioned from hearth data / chimney crown | `FireSmokeAndAudioPlay` (PlayMode) |
| Audio | Synthesised looping wind (2D) and hearth fire (3D spatial, log rolloff); one AudioListener on the main camera | EditMode + PlayMode |
| Animation + AI | CesiumMan (CC-BY 4.0, logo texture not used) on a Mecanim AnimatorController (Walk, Speed-driven) and Fox (legacy clips), both NavMeshAgents walking yard waypoints | `CharactersWalkTheNavMeshAndAnimate` (PlayMode) |

Capability report: `Assets/FarmGenerated/Native/unity-capabilities.json`, copied to the build root as
`unity-capabilities.json` (published next to `index.html`).

## Pipeline order (ci/unity-run.sh)
fetch CC0 → farm source export → `UnityNativeSetup.PrepareProject` (URP + official sample import) → playground scene →
EditMode tests → `FarmProductionPass.PrepareForTestsCli` → PlayMode tests → `SandboxBuild.Build` (farm + native pass + bake).

## Problems found by executing, and fixes (keep these)
1. Official sample import omits `Samples~/Common` sub-graphs → `KeyNotFoundException` in ShaderSubGraphImporter; Rock/Rain/Snow
   graphs fail. Fix: copy Common/Subgraphs, Common/Shaders and referenced textures with original GUIDs before import.
2. Bulk import builds some graphs before their sub-graphs → re-import sub-graphs then graphs once.
3. Farm camera had no AudioListener → "no audio listeners" logged every frame (476k lines, run crawled).
4. Unity 6 `Lightmapping.bakeOnSceneLoad` defaults to baking scenes without lighting data → Play Mode tests stalled on a
   background CPU bake. Set to `Never`; the build does the one explicit bake. (`LightingSettings.autoGenerate` is obsolete.)
5. An IPrebuildSetup that rewrote assets while entering Play Mode stalled the test runner → explicit pre-PlayMode step.
6. `SV_IsFrontFace` normal flip + Subtractive mixed lighting gave black roofs in WebGL → view-facing normals + Baked Indirect.

## Local measurements (this container, software GL)
Full run: native-setup 19 s, EditMode 43 s (25/25), farm prep 34 s, PlayMode 54 s (10/10), WebGL build 923 s incl. a 23 s
bake and first-time URP shader variant compilation; build 28.3 MB (over the issue #1 initial 22 MB budget — next target:
texture sizes, detail density, shader variant stripping). Not measured on a phone.

## Reusable template
`.github/workflows/unity-reusable.yml` (workflow_call) + `template/unity-batch.sh`; usage in `template/README.md`.
