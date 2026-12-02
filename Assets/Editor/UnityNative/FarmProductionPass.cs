using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Upgrades the generated Twaine farm scene to Unity's native production systems, on top of the existing
/// geometry (which stays owned by DetailedFarmBuild):
///   URP + post-processing Volume, real Terrain with CC0 PBR layers and Shader Graph detail meshes from Unity's
///   official Production Ready sample, Shader Graph pond, Progressive Lightmapper GI (lightmaps, light probes,
///   reflection probes), particle hearth fire and chimney smoke, spatial audio, and animated NavMesh characters
///   (CesiumMan on Mecanim, Fox on legacy animation).
/// Everything is verified by UnityNativeCapabilityTests and summarised in unity-capabilities.json.
/// </summary>
public static class FarmProductionPass {
    public const string Gen = "Assets/FarmGenerated/Native";
    public const string MarkerName = "Unity Native Production";
    public const string ReportPath = Gen + "/unity-capabilities.json";

    [Serializable] public class Report {
        public string pipeline, sourceHash; public bool lightmapsBaked; public int lightmaps, lightProbes, bakedLightProbes, reflectionProbes;
        public int terrainLayers, detailPrototypes, detailInstances, shaderGraphMaterials, particleSystems, audioSources;
        public int animatedCharacters, mecanimControllers, staticLightmappedRenderers, probeLitRenderers;
        public int convertedStandardMaterials; public string[] volumeOverrides; public float bakeSeconds; public string[] notes;
    }

    // ------------------------------------------------------------------ entry points
    /// <summary>Called by SandboxBuild.Build: regenerate farm + upgrade + bake (one bake per build).</summary>
    public static Report PrepareUpgradedFarm(bool bake) {
        DetailedFarmBuild.PrepareScene();
        return Apply(bake);
    }

    /// <summary>Used by PlayMode tests via reflection (IPrebuildSetup): same as the build without the bake.</summary>
    public static void PrepareForTests() => PrepareUpgradedFarm(false);

    /// <summary>Pipeline step before PlayMode tests (ci/unity-run.sh).</summary>
    public static void PrepareForTestsCli() {
        try { PrepareForTests(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    public static Report Apply(bool bake) {
        var notes = new List<string>();
        Directory.CreateDirectory(Gen);
        UnityNativeSetup.EnsureUrp();
        string sample = UnityNativeSetup.ImportProductionReadyShaders();
        var scene = EditorSceneManager.OpenScene(FarmBuild.ScenePath, OpenSceneMode.Single);
        var root = GameObject.Find("Twaine original-source farm")?.transform;
        if (root == null) throw new Exception("Farm root missing; run DetailedFarmBuild.PrepareScene first");
        var data = DetailedFarmBuild.LoadData();
        int converted = UnityNativeSetup.ConvertBuiltinMaterials();

        var native = new GameObject(MarkerName).transform;
        var terrain = BuildTerrain(native, sample, notes);
        BuildPond(native, sample, notes);
        var probeLit = PrepareStaticGeometry(root, terrain);
        SetupLighting(native, root, data);
        SetupPostProcessing(native);
        BuildFireAndSmoke(native, root, data, notes);
        BuildAudio(native, data);
        var characters = BuildCharacters(native, notes);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Native farm scene save failed");

        float bakeSeconds = 0f; bool baked = false;
        if (bake) {
            var t0 = DateTime.UtcNow;
            baked = Lightmapping.Bake();
            bakeSeconds = (float)(DateTime.UtcNow - t0).TotalSeconds;
            if (!baked) throw new Exception("Progressive Lightmapper bake failed");
            // Never ship invalid GI: without a graphics device the lightmapper's Meta pass yields garbage (NaN/magenta).
            string invalid = ValidateBakedGI();
            if (invalid != null) { Lightmapping.Clear(); notes.Add("baked GI discarded: " + invalid + " (graphics device: " + SystemInfo.graphicsDeviceType + ")"); baked = false; }
            EditorSceneManager.SaveScene(scene);
        }

        var report = Describe(terrain, characters, converted, probeLit, baked, bakeSeconds, notes);
        File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true));
        AssetDatabase.SaveAssets();
        Debug.Log("UNITY_NATIVE_FARM " + JsonUtility.ToJson(report));
        return report;
    }

    // ------------------------------------------------------------------ terrain
    static Terrain BuildTerrain(Transform parent, string sample, List<string> notes) {
        // Existing yard box: keep its collider (NavMesh source), hide its renderer — the Terrain is now the ground.
        var yard = GameObject.Find("Yard terrain");
        if (yard != null && yard.TryGetComponent<MeshRenderer>(out var yr)) yr.enabled = false;

        const float size = 160f, height = 24f, baseY = -2f;
        var centre = new Vector2(-5f, 7f);
        int res = 257;
        var td = new TerrainData { heightmapResolution = res, size = new Vector3(size, height, size) };
        var h = new float[res, res];
        float flat = (-0.02f - baseY) / height;   // yard surface at y = -0.02 (top of the old yard box)
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++) {
                float wx = centre.x - size / 2 + x / (res - 1f) * size, wz = centre.y - size / 2 + y / (res - 1f) * size;
                float dx = Mathf.Max(0, Mathf.Abs(wx - centre.x) - 31f), dz = Mathf.Max(0, Mathf.Abs(wz - centre.y) - 24f);
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                float hills = Mathf.PerlinNoise(wx * .021f + 3.1f, wz * .021f + 7.7f) * 9f + Mathf.PerlinNoise(wx * .07f, wz * .07f) * 1.2f;
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(d / 22f));
                float pond = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(wx, wz), PondCentre) / PondRadius);
                h[y, x] = flat + (t * hills - pond * pond * 1.3f) / height;
            }
        td.SetHeights(0, 0, h);

        var layers = new List<TerrainLayer>();
        foreach (var (slug, tile) in new[] { ("leafy_grass", 3.5f), ("brown_mud_leaves_01", 3f), ("rocky_trail", 4f) }) {
            var l = new TerrainLayer { tileSize = new Vector2(tile, tile), smoothness = 0f, metallic = 0f };
            if (UnityNativeSetup.Cc0Maps(slug, out var alb, out var nrm)) { l.diffuseTexture = alb; l.normalMapTexture = nrm; l.normalScale = 1f; }
            else { notes.Add("CC0 maps missing for " + slug + " (offline); flat colour layer used"); l.diffuseTexture = Texture2D.grayTexture; }
            AssetDatabase.CreateAsset(l, $"{Gen}/{slug}.terrainlayer"); layers.Add(l);
        }
        td.terrainLayers = layers.ToArray();
        int ar = 256; td.alphamapResolution = ar;
        var a = new float[ar, ar, 3];
        for (int y = 0; y < ar; y++)
            for (int x = 0; x < ar; x++) {
                float wx = centre.x - size / 2 + (x + .5f) / ar * size, wz = centre.y - size / 2 + (y + .5f) / ar * size;
                float steep = td.GetSteepness((x + .5f) / ar, (y + .5f) / ar);
                bool inYard = Mathf.Abs(wx - centre.x) < 29f && Mathf.Abs(wz - centre.y) < 22f;
                float mud = inYard ? Mathf.Clamp01(.35f + Mathf.PerlinNoise(wx * .18f, wz * .18f) * .8f - DistToBuildings(wx, wz) * .04f) : 0f;
                float rock = Mathf.Clamp01((steep - 16f) / 14f);
                float grass = Mathf.Clamp01(1f - mud - rock);
                float s = grass + mud + rock;
                a[y, x, 0] = grass / s; a[y, x, 1] = mud / s; a[y, x, 2] = rock / s;
            }
        td.SetAlphamaps(0, 0, a);
        AddDetails(td, sample, centre, size, notes);
        AssetDatabase.CreateAsset(td, Gen + "/FarmTerrain.asset");

        var go = Terrain.CreateTerrainGameObject(td);
        go.name = "Farm Terrain (Unity Terrain)";
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(centre.x - size / 2, baseY, centre.y - size / 2);
        var terrain = go.GetComponent<Terrain>();
        terrain.drawInstanced = true; terrain.heightmapPixelError = 6; terrain.basemapDistance = 70;
        terrain.detailObjectDistance = 32; terrain.detailObjectDensity = 1f;
        // Terrain: realtime sun + baked ambient/reflection (not lightmapped; see PrepareStaticGeometry note).
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);
        return terrain;
    }

    static readonly Vector2 PondCentre = new Vector2(-24f, 38f);
    const float PondRadius = 6.5f;

    static float DistToBuildings(float x, float z) {
        // House around (0..6, -1..8), barn around (-15..-1, 2..10): distance from the nearest footprint centre.
        return Mathf.Min(Vector2.Distance(new Vector2(x, z), new Vector2(3f, 3.5f)), Vector2.Distance(new Vector2(x, z), new Vector2(-8f, 6f)));
    }

    static GameObject DetailPrefab(string name, string fbx, string mat) {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var material = AssetDatabase.LoadAssetAtPath<Material>(mat);
        if (model == null || material == null) return null;
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
        foreach (var r in inst.GetComponentsInChildren<Renderer>()) r.sharedMaterials = Enumerable.Repeat(material, r.sharedMaterials.Length).ToArray();
        var prefab = PrefabUtility.SaveAsPrefabAsset(inst, $"{Gen}/{name}.prefab");
        UnityEngine.Object.DestroyImmediate(inst);
        return prefab;
    }

    static void AddDetails(TerrainData td, string sample, Vector2 centre, float size, List<string> notes) {
        string env = sample + "/Environment/Details";
        var grass = DetailPrefab("DetailGrass", env + "/Grass/grass_bladeNoLOD15.FBX", env + "/Grass/GrassWindTerrainDetails15.mat");
        var nettle = DetailPrefab("DetailNettle", env + "/Nettle/nettle1.fbx", env + "/Nettle/Nettle.mat");
        var fern = AssetDatabase.LoadAssetAtPath<GameObject>(env + "/Ferns/Fern_A.prefab");
        var protos = new List<DetailPrototype>();
        foreach (var (go, minW, maxW) in new[] { (grass, .8f, 1.3f), (nettle, .6f, 1.0f), (fern, .6f, 1.1f) }) {
            if (go == null) continue;
            protos.Add(new DetailPrototype { prototype = go, usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
                minWidth = minW, maxWidth = maxW, minHeight = minW, maxHeight = maxW, noiseSpread = .4f, alignToGround = .6f });
        }
        if (protos.Count == 0) { notes.Add("Production Ready detail meshes not found under " + env); return; }
        td.detailPrototypes = protos.ToArray();
        td.SetDetailResolution(160, 32);
        int dr = td.detailResolution;
        for (int p = 0; p < protos.Count; p++) {
            var layer = new int[dr, dr];
            for (int y = 0; y < dr; y++)
                for (int x = 0; x < dr; x++) {
                    float wx = centre.x - size / 2 + (x + .5f) / dr * size, wz = centre.y - size / 2 + (y + .5f) / dr * size;
                    bool inYard = Mathf.Abs(wx - centre.x) < 27f && Mathf.Abs(wz - centre.y) < 20f;
                    float pondD = Vector2.Distance(new Vector2(wx, wz), PondCentre);
                    float n = Mathf.PerlinNoise(wx * .11f + p * 13f, wz * .11f);
                    int count = 0;
                    if (p == 0) count = inYard ? (DistToBuildings(wx, wz) > 12f && n > .6f ? 1 : 0) : (n > .35f ? 2 : (n > .2f ? 1 : 0)); // grass
                    else if (p == 1) count = !inYard && n > .72f ? 1 : 0;                                                       // nettle patches
                    else count = pondD < PondRadius + 4f && pondD > PondRadius - .5f && n > .4f ? 1 : 0;                        // ferns by the pond
                    layer[y, x] = count;
                }
            td.SetDetailLayer(0, 0, p, layer);
        }
    }

    // ------------------------------------------------------------------ pond (Shader Graph water from the official sample)
    static void BuildPond(Transform parent, string sample, List<string> notes) {
        var mesh = AssetDatabase.LoadAssetAtPath<GameObject>(sample + "/Environment/Water/WaterPlane.FBX");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(sample + "/Environment/Water/WaterLake.mat");
        if (mesh == null || mat == null) { notes.Add("Production Ready water assets not found"); return; }
        var pond = (GameObject)PrefabUtility.InstantiatePrefab(mesh, parent);
        pond.name = "Pond (Shader Graph WaterLake)";
        var b = pond.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
        float s = PondRadius * 2.1f / Mathf.Max(.01f, Mathf.Max(b.size.x, b.size.z));
        pond.transform.localScale = pond.transform.localScale * s;
        pond.transform.position = new Vector3(PondCentre.x, -.45f, PondCentre.y);
        foreach (var r in pond.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; }
        foreach (var c in pond.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(c);
    }

    // ------------------------------------------------------------------ GI preparation
    static int PrepareStaticGeometry(Transform root, Terrain terrain) {
        int probeLit = 0;
        var dynamicRoots = root.GetComponentsInChildren<FarmHinge>(true).Select(h => h.transform).ToList();
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) {
            if (!r.enabled) continue;
            bool dynamic = dynamicRoots.Any(d => r.transform.IsChildOf(d));
            if (dynamic) { r.receiveGI = ReceiveGI.LightProbes; probeLit++; continue; }
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic);
            var mf = r.GetComponent<MeshFilter>(); var mesh = mf != null ? mf.sharedMesh : null;
            string path = mesh != null ? AssetDatabase.GetAssetPath(mesh) : "";
            bool hasUv2 = mesh != null && mesh.uv2 != null && mesh.uv2.Length == mesh.vertexCount;
            if (!hasUv2 && path.StartsWith("Assets/")) {
                hasUv2 = Unwrapping.GenerateSecondaryUVSet(mesh) && mesh.uv2.Length == mesh.vertexCount;
                EditorUtility.SetDirty(mesh);
            }
            // Receive GI from baked light probes, not lightmap textures: headless-baked lightmaps rendered as
            // magenta (compressed BC6H) or blown-out with UV artefacts (uncompressed) in WebGL and the Editor.
            // Static geometry still contributes bounce light to the bake. (hasUv2 kept for a future lightmap pass.)
            r.receiveGI = ReceiveGI.LightProbes; probeLit++;
        }
        AssetDatabase.SaveAssets();
        return probeLit;
    }

    static Bounds BoundsOf(Transform t) {
        var rs = t.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void SetupLighting(Transform parent, Transform root, DetailedFarmBuild.Data data) {
        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize", .035f); sky.SetFloat("_AtmosphereThickness", .85f); sky.SetFloat("_Exposure", 1.15f);
        sky.SetColor("_GroundColor", new Color(.42f, .45f, .40f));
        AssetDatabase.CreateAsset(sky, Gen + "/FarmSky.mat");
        RenderSettings.skybox = sky;
        // Trilight ambient: deterministic and WebGL-safe. A headless bake produced a NaN skybox ambient probe, which
        // rendered terrain and roofs black (NativeFarmDiagnostics, 2026-12-02). Reflections come from baked probes.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.52f, .60f, .70f);
        RenderSettings.ambientEquatorColor = new Color(.46f, .47f, .42f);
        RenderSettings.ambientGroundColor = new Color(.24f, .22f, .18f);
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = null;
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 45; RenderSettings.fogEndDistance = 150;
        RenderSettings.fogColor = new Color(.72f, .78f, .84f);
        foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) { cam.clearFlags = CameraClearFlags.Skybox; cam.farClipPlane = Mathf.Max(cam.farClipPlane, 160f); }

        var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        var sun = lights.Where(l => l.type == LightType.Directional).OrderByDescending(l => l.name.ToLowerInvariant().Contains("sun")).ThenByDescending(l => l.intensity).FirstOrDefault();
        foreach (var l in lights) {
            if (l == sun) { l.lightmapBakeType = LightmapBakeType.Mixed; RenderSettings.sun = l; l.shadows = LightShadows.Soft; l.intensity = Mathf.Max(l.intensity, 1.5f); l.shadowStrength = .8f; }
            else if (l.type == LightType.Directional) { l.lightmapBakeType = LightmapBakeType.Realtime; l.shadows = LightShadows.None; } // existing fill light: keep, no second shadow
            else { l.lightmapBakeType = LightmapBakeType.Mixed; l.range = Mathf.Max(l.range, 4.5f); l.intensity = Mathf.Max(l.intensity, 1.2f); }
        }

        var house = root.Find("Farmhouse"); var barn = root.Find("Barn");
        var probes = new List<Vector3>();
        for (float x = -30f; x <= 22f; x += 4f) for (float z = -12f; z <= 27f; z += 4f) { probes.Add(new Vector3(x, .7f, z)); probes.Add(new Vector3(x, 3.2f, z)); }
        foreach (var t in new[] { house, barn }) {
            if (t == null) continue;
            var b = BoundsOf(t);
            for (float x = b.min.x + .5f; x < b.max.x; x += 1.3f) for (float z = b.min.z + .5f; z < b.max.z; z += 1.3f)
                foreach (float y in new[] { data.houseFloor + .4f, data.houseFloor + 1.7f }) probes.Add(new Vector3(x, y, z));
        }
        var lpg = new GameObject("Light Probes").AddComponent<LightProbeGroup>(); lpg.transform.SetParent(parent, false);
        lpg.probePositions = probes.ToArray();

        foreach (var (name, t) in new[] { ("House reflection probe", house), ("Barn reflection probe", barn) }) {
            if (t == null) continue;
            var b = BoundsOf(t);
            var rp = new GameObject(name).AddComponent<ReflectionProbe>(); rp.transform.SetParent(parent, false);
            rp.transform.position = b.center; rp.size = b.size; rp.boxProjection = true; rp.mode = ReflectionProbeMode.Baked; rp.resolution = 128; rp.hdr = false; // BC6H HDR cubemaps decode as magenta on WebGL/phone GPUs
        }
        var yardProbe = new GameObject("Yard reflection probe").AddComponent<ReflectionProbe>(); yardProbe.transform.SetParent(parent, false);
        yardProbe.transform.position = new Vector3(-5, 2.5f, 7); yardProbe.size = new Vector3(70, 20, 55); yardProbe.mode = ReflectionProbeMode.Baked; yardProbe.resolution = 128; yardProbe.hdr = false;

        var ls = new LightingSettings {
            name = "Farm Lighting", bakedGI = true, realtimeGI = false, lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
            mixedBakeMode = MixedLightingMode.IndirectOnly /* sun stays realtime; lightmaps carry bounce light */, lightmapResolution = 6, lightmapPadding = 2, lightmapMaxSize = 1024,
            directSampleCount = 24, indirectSampleCount = 160, environmentSampleCount = 96, maxBounces = 2,
            ao = true, aoMaxDistance = .9f, aoExponentIndirect = 1f, aoExponentDirect = .5f,
            filteringMode = LightingSettings.FilterMode.Auto, lightmapCompression = LightmapCompression.NormalQuality,
            directionalityMode = LightmapsMode.NonDirectional
        };
        AssetDatabase.CreateAsset(ls, Gen + "/FarmLighting.lighting");
        Lightmapping.lightingSettings = ls;
    }

    // ------------------------------------------------------------------ post-processing (URP Volume)
    static void SetupPostProcessing(Transform parent) {
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var tone = profile.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.Neutral); // ACES crushed the midday scene
        var bloom = profile.Add<Bloom>(true); bloom.threshold.Override(1.05f); bloom.intensity.Override(.35f); bloom.scatter.Override(.6f);
        var color = profile.Add<ColorAdjustments>(true); color.postExposure.Override(.2f); color.contrast.Override(8f); color.saturation.Override(2f);
        var wb = profile.Add<WhiteBalance>(true); wb.temperature.Override(1.5f);
        var vig = profile.Add<Vignette>(true); vig.intensity.Override(.18f); vig.smoothness.Override(.45f);
        AssetDatabase.CreateAsset(profile, Gen + "/FarmPost.asset");
        foreach (var c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
        var vol = new GameObject("Global Volume (URP post-processing)").AddComponent<Volume>(); vol.transform.SetParent(parent, false);
        vol.isGlobal = true; vol.priority = 1; vol.sharedProfile = profile;
        foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) {
            var d = cam.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }
    }

    // ------------------------------------------------------------------ particles
    static Material ParticleMaterial(string name, Color tint, bool additive) {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        m.SetTexture("_BaseMap", AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd"));
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", additive ? 2 : 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        AssetDatabase.CreateAsset(m, $"{Gen}/{name}.mat");
        return m;
    }

    static ParticleSystem Emitter(Transform parent, string name, Vector3 pos, Material mat) {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
        var ps = go.AddComponent<ParticleSystem>(); go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        return ps;
    }

    static void BuildFireAndSmoke(Transform parent, Transform root, DetailedFarmBuild.Data d, List<string> notes) {
        var fireMat = ParticleMaterial("HearthFire", new Color(1f, .55f, .2f, .8f), true);
        var smokeMat = ParticleMaterial("ChimneySmoke", new Color(.62f, .62f, .64f, .35f), false);
        var fire = Emitter(parent, "Hearth fire (ParticleSystem)", new Vector3(d.hearth.x, d.hearth.floor + .12f, d.hearth.z), fireMat);
        var main = fire.main; main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .7f); main.startSpeed = new ParticleSystem.MinMaxCurve(.25f, .6f);
        main.startSize = new ParticleSystem.MinMaxCurve(.12f, .28f); main.maxParticles = 120; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = fire.emission; em.rateOverTime = 55;
        var sh = fire.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(Mathf.Min(.5f, d.hearth.width * .5f), .05f, Mathf.Min(.4f, d.hearth.depth * .4f));
        var col = fire.colorOverLifetime; col.enabled = true;
        var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(new Color(1f, .8f, .4f), 0), new GradientColorKey(new Color(1f, .35f, .08f), .6f) },
            new[] { new GradientAlphaKey(.0f, 0), new GradientAlphaKey(.9f, .15f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var sol = fire.sizeOverLifetime; sol.enabled = true; sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, .2f));

        // Chimney top: the flue built by FarmChimneyBuilder ("Hearth chimney crown"), fallback above the hearth.
        var crown = root.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name.Contains("chimney crown") || r.name.Contains("chimney flue"));
        Vector3 top = crown != null ? new Vector3(crown.bounds.center.x, crown.bounds.max.y + .1f, crown.bounds.center.z) : new Vector3(d.hearth.x, d.hearth.floor + 6.5f, d.hearth.z);
        if (crown == null) notes.Add("chimney crown renderer not found; smoke placed above hearth");
        var smoke = Emitter(parent, "Chimney smoke (ParticleSystem)", top, smokeMat);
        var sm = smoke.main; sm.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f); sm.startSpeed = new ParticleSystem.MinMaxCurve(.4f, .8f);
        sm.startSize = new ParticleSystem.MinMaxCurve(.35f, .7f); sm.maxParticles = 160; sm.simulationSpace = ParticleSystemSimulationSpace.World;
        sm.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        var sem = smoke.emission; sem.rateOverTime = 14;
        var ssh = smoke.shape; ssh.shapeType = ParticleSystemShapeType.Cone; ssh.angle = 8; ssh.radius = .12f; ssh.rotation = new Vector3(-90, 0, 0);
        var vel = smoke.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(.25f, .55f); vel.y = new ParticleSystem.MinMaxCurve(.15f, .3f); vel.z = new ParticleSystem.MinMaxCurve(.05f, .15f);
        var ssol = smoke.sizeOverLifetime; ssol.enabled = true; ssol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, .6f, 1, 3.2f));
        var scol = smoke.colorOverLifetime; scol.enabled = true;
        var sg = new Gradient(); sg.SetKeys(new[] { new GradientColorKey(new Color(.55f, .55f, .56f), 0), new GradientColorKey(new Color(.8f, .8f, .82f), 1) },
            new[] { new GradientAlphaKey(0f, 0), new GradientAlphaKey(.45f, .12f), new GradientAlphaKey(0f, 1f) });
        scol.color = sg;
    }

    // ------------------------------------------------------------------ audio (procedurally synthesised clips, spatialised in Unity)
    static AudioClip WriteClip(string name, int seconds, Func<float, System.Random, float> sampleAt) {
        const int rate = 22050; int n = rate * seconds; var rng = new System.Random(name.GetHashCode());
        var pcm = new short[n];
        for (int i = 0; i < n; i++) pcm[i] = (short)(Mathf.Clamp(sampleAt(i / (float)rate, rng), -1f, 1f) * 30000);
        // Loop seam: crossfade the last 0.25 s into the first.
        int fade = rate / 4; for (int i = 0; i < fade; i++) { float t = i / (float)fade; pcm[n - fade + i] = (short)(pcm[n - fade + i] * (1 - t) + pcm[i] * t); }
        string path = $"{Gen}/{name}.wav";
        using (var w = new BinaryWriter(File.Create(path))) {
            w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(n * 2);
            foreach (var s in pcm) w.Write(s);
        }
        AssetDatabase.ImportAsset(path);
        var ai = (AudioImporter)AssetImporter.GetAtPath(path);
        var st = ai.defaultSampleSettings; st.loadType = AudioClipLoadType.CompressedInMemory; st.compressionFormat = AudioCompressionFormat.Vorbis; st.quality = .5f;
        ai.defaultSampleSettings = st; ai.loadInBackground = true;
        // WebGL: PCM decodes in every browser. Compressed clips failed in Chromium builds without proprietary codecs
        // ("Unable to decode audio data" / "Loading FSB failed" in the farm browser gate, run 46919165722).
        var web = st; web.compressionFormat = AudioCompressionFormat.PCM; web.loadType = AudioClipLoadType.DecompressOnLoad;
        ai.SetOverrideSampleSettings("WebGL", web);
        ai.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    static void BuildAudio(Transform parent, DetailedFarmBuild.Data d) {
        // Exactly one AudioListener, on the main camera (the farm camera had none: Unity then warns every frame).
        foreach (var l in UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) UnityEngine.Object.DestroyImmediate(l);
        var main = Camera.main != null ? Camera.main : UnityEngine.Object.FindFirstObjectByType<Camera>();
        if (main != null) main.gameObject.AddComponent<AudioListener>();
        float lp = 0f, lp2 = 0f;
        var wind = WriteClip("AmbientWind", 12, (t, r) => {
            float white = (float)r.NextDouble() * 2 - 1; lp += (white - lp) * .02f; lp2 += (lp - lp2) * .05f;
            float gust = .45f + .35f * Mathf.Sin(t * .7f) + .2f * Mathf.Sin(t * 1.9f + 1.3f);
            return lp2 * 6f * gust;
        });
        float crackle = 0f, rumble = 0f;
        var fire = WriteClip("HearthFire", 6, (t, r) => {
            float white = (float)r.NextDouble() * 2 - 1; rumble += (white - rumble) * .01f;
            if (r.NextDouble() < .0009) crackle = .9f * (float)r.NextDouble() + .3f;
            crackle *= .96f;
            return rumble * 1.6f + crackle * white;
        });
        var a = new GameObject("Ambient wind (AudioSource)").AddComponent<AudioSource>(); a.transform.SetParent(parent, false);
        a.clip = wind; a.loop = true; a.playOnAwake = true; a.volume = .22f; a.spatialBlend = 0f;
        var f = new GameObject("Hearth fire (3D AudioSource)").AddComponent<AudioSource>(); f.transform.SetParent(parent, false);
        f.transform.position = new Vector3(d.hearth.x, d.hearth.floor + .3f, d.hearth.z);
        f.clip = fire; f.loop = true; f.playOnAwake = true; f.volume = .8f; f.spatialBlend = 1f; f.minDistance = .7f; f.maxDistance = 9f; f.rolloffMode = AudioRolloffMode.Logarithmic;
    }

    // ------------------------------------------------------------------ animated characters
    static readonly Vector3[] YardRoute = {
        new Vector3(3.05f, 0, -8f), new Vector3(3f, 0, -5f), new Vector3(2.1f, 0, -4.3f), new Vector3(-3.2f, 0, -2.2f),
        new Vector3(-8.2f, 0, 1.7f), new Vector3(-10.4f, 0, -1f), new Vector3(8f, 0, -3f), new Vector3(10f, 0, 6f), new Vector3(-12f, 0, 14f)
    };

    static GameObject Visual(string glbPath, Transform parent, float height, Material overrideMat, bool mecanim) {
        var importer = AssetImporter.GetAtPath(glbPath);
        if (importer == null) return null;
        if (mecanim) {
            var so = new SerializedObject(importer); var p = so.FindProperty("importSettings.animationMethod");
            if (p != null && p.intValue != 2) { p.intValue = 2; so.ApplyModifiedPropertiesWithoutUndo(); importer.SaveAndReimport(); }
        }
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
        if (asset == null) return null;
        var v = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        var rs = v.GetComponentsInChildren<Renderer>();
        if (rs.Length > 0) {
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            v.transform.localScale *= height / Mathf.Max(.01f, b.size.y);
        }
        if (overrideMat != null) foreach (var r in rs) r.sharedMaterials = Enumerable.Repeat(overrideMat, r.sharedMaterials.Length).ToArray();
        foreach (var r in rs.OfType<MeshRenderer>()) r.receiveGI = ReceiveGI.LightProbes; // skinned meshes are probe-lit by default
        return v;
    }

    static List<GameObject> BuildCharacters(Transform parent, List<string> notes) {
        var list = new List<GameObject>();
        // Villager: CesiumMan skinned mesh + walk clip, Mecanim AnimatorController (Cesium logo texture replaced).
        var tunic = new Material(Shader.Find("Universal Render Pipeline/Lit")); tunic.SetColor("_BaseColor", new Color(.36f, .30f, .22f)); tunic.SetFloat("_Smoothness", .15f);
        AssetDatabase.CreateAsset(tunic, Gen + "/VillagerClothing.mat");
        var villager = new GameObject("Villager (Mecanim + NavMeshAgent)"); villager.transform.SetParent(parent, false); villager.transform.position = YardRoute[0];
        var vis = Visual("Assets/ThirdParty/CesiumMan/CesiumMan.glb", villager.transform, 1.68f, tunic, true);
        if (vis != null) {
            var clip = AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/CesiumMan/CesiumMan.glb").OfType<AnimationClip>().FirstOrDefault(c => !c.legacy);
            if (clip != null) {
                string cpath = Gen + "/Villager.controller";
                var ctrl = AnimatorController.CreateAnimatorControllerAtPath(cpath);
                ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
                var state = ctrl.layers[0].stateMachine.AddState("Walk");
                state.motion = clip; state.speedParameterActive = true; state.speedParameter = "Speed";
                ctrl.layers[0].stateMachine.defaultState = state;
                var animator = vis.GetComponent<Animator>() ?? vis.AddComponent<Animator>();
                animator.runtimeAnimatorController = ctrl; animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            } else notes.Add("CesiumMan Mecanim clip not found");
            Agent(villager, .25f, 1.7f, 1.15f, 11, 1f / 1.15f);
            list.Add(villager);
        } else { UnityEngine.Object.DestroyImmediate(villager); notes.Add("CesiumMan.glb not imported"); }

        // Farm animal: Khronos Fox, legacy Walk/Survey clips.
        var fox = new GameObject("Fox (legacy animation + NavMeshAgent)"); fox.transform.SetParent(parent, false); fox.transform.position = YardRoute[6];
        var fvis = Visual("Assets/ThirdParty/Fox/Fox.glb", fox.transform, .55f, null, false);
        if (fvis != null) { Agent(fox, .22f, .55f, 1.3f, 23, 1.1f); list.Add(fox); }
        else { UnityEngine.Object.DestroyImmediate(fox); notes.Add("Fox.glb not imported"); }
        return list;
    }

    static void Agent(GameObject go, float radius, float height, float speed, int seed, float clipScale) {
        var agent = go.AddComponent<NavMeshAgent>();
        agent.radius = radius; agent.height = height; agent.speed = speed; agent.angularSpeed = 300; agent.acceleration = 4; agent.stoppingDistance = .1f;
        agent.enabled = false; // FarmVillager.Start enables it once NavMesh data is loaded
        var v = go.AddComponent<FarmVillager>(); v.waypoints = YardRoute; v.seed = seed; v.clipSpeedAtOneMetrePerSecond = clipScale;
    }

    static bool Finite(SphericalHarmonicsL2 sh) {
        var dirs = new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }; var c = new Color[6];
        sh.Evaluate(dirs, c);
        return c.All(x => !float.IsNaN(x.r + x.g + x.b) && !float.IsInfinity(x.r + x.g + x.b) && x.r < 50 && x.g < 50 && x.b < 50 && x.r > -1 && x.g > -1 && x.b > -1);
    }

    /// <summary>Null if the bake output is usable, else the reason.</summary>
    public static string ValidateBakedGI() {
        var lp = LightmapSettings.lightProbes;
        if (lp == null || lp.count == 0) return "no baked light probes";
        int bad = lp.bakedProbes.Count(sh => !Finite(sh));
        if (bad > 0) return bad + "/" + lp.count + " light probes not finite";
        if (!Finite(RenderSettings.ambientProbe)) return "ambient probe not finite";
        return null;
    }

    // ------------------------------------------------------------------ report
    static Report Describe(Terrain terrain, List<GameObject> characters, int converted, int probeLit, bool baked, float bakeSeconds, List<string> notes) {
        var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        var mats = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToList();
        var td = terrain.terrainData; int detailInstances = 0;
        for (int p = 0; p < td.detailPrototypes.Length; p++) foreach (var c in td.GetDetailLayer(0, 0, td.detailResolution, td.detailResolution, p)) detailInstances += c;
        var vol = UnityEngine.Object.FindFirstObjectByType<Volume>();
        return new Report {
            pipeline = GraphicsSettings.currentRenderPipeline != null ? GraphicsSettings.currentRenderPipeline.GetType().Name : "Built-in",
            sourceHash = Hash128.Compute(File.ReadAllText("Assets/FarmGenerated/source.json")).ToString(),
            lightmapsBaked = baked, lightmaps = LightmapSettings.lightmaps.Length,
            bakedLightProbes = LightmapSettings.lightProbes != null ? LightmapSettings.lightProbes.count : 0,
            lightProbes = UnityEngine.Object.FindObjectsByType<LightProbeGroup>(FindObjectsSortMode.None).Sum(g => g.probePositions.Length),
            reflectionProbes = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None).Length,
            terrainLayers = td.terrainLayers.Length, detailPrototypes = td.detailPrototypes.Length, detailInstances = detailInstances,
            shaderGraphMaterials = mats.Count(m => AssetDatabase.GetAssetPath(m.shader).EndsWith(".shadergraph"))
                + td.detailPrototypes.Select(p => p.prototype).Where(p => p != null).SelectMany(p => p.GetComponentsInChildren<Renderer>()).SelectMany(r => r.sharedMaterials)
                    .Where(m => m != null).Distinct().Count(m => AssetDatabase.GetAssetPath(m.shader).EndsWith(".shadergraph")),
            particleSystems = UnityEngine.Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length,
            audioSources = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length,
            animatedCharacters = characters.Count,
            mecanimControllers = UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None).Count(a => a.runtimeAnimatorController != null),
            staticLightmappedRenderers = renderers.OfType<MeshRenderer>().Count(r => GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.ContributeGI)),
            probeLitRenderers = probeLit, convertedStandardMaterials = converted,
            volumeOverrides = vol != null ? vol.sharedProfile.components.Where(c => c.active).Select(c => c.GetType().Name).ToArray() : new string[0],
            bakeSeconds = bakeSeconds, notes = notes.ToArray()
        };
    }
}
