using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Fails unless Unity's production systems are actually active in the farm scene — not merely installed.
/// (Lightmap baking itself is asserted by the build, which throws if the Progressive Lightmapper produces none,
/// and is recorded in unity-capabilities.json.)
/// </summary>
public class UnityNativeCapabilityTests {
    FarmProductionPass.Report report;

    [OneTimeSetUp] public void Upgrade() { report = FarmProductionPass.PrepareUpgradedFarm(false); }

    static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsSortMode.None);

    [Test] public void UrpIsTheActivePipeline() {
        Assert.IsInstanceOf<UniversalRenderPipelineAsset>(GraphicsSettings.defaultRenderPipeline);
        Assert.IsInstanceOf<UniversalRenderPipelineAsset>(QualitySettings.renderPipeline ?? GraphicsSettings.defaultRenderPipeline);
    }

    [Test] public void NoLegacyOrBrokenShadersInFarm() {
        var bad = All<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct()
            .Where(m => m.shader == null || !m.shader.isSupported || m.shader.name == "Standard" || m.shader.name.StartsWith("Legacy") || m.shader.name.Contains("InternalErrorShader"))
            .Select(m => m.name + ":" + (m.shader != null ? m.shader.name : "null")).ToArray();
        Assert.IsEmpty(bad, string.Join(", ", bad));
    }

    [Test] public void FarmSurfaceShaderIsUrpWithLightmapperMetaPass() {
        var s = Shader.Find("Orlane/SourceSurface");
        Assert.IsTrue(s.isSupported);
        // Material.FindPass omits editor-only Meta passes; read the compiled shader's actual passes instead.
        var sub = ShaderUtil.GetShaderData(s).GetSubshader(0);
        var names = Enumerable.Range(0, sub.PassCount).Select(i => sub.GetPass(i).Name).ToArray();
        CollectionAssert.IsSubsetOf(new[] { "ForwardLit", "ShadowCaster", "DepthOnly", "Meta" }, names, string.Join(",", names));
    }

    [Test] public void RealTerrainWithPbrLayersAndShaderGraphDetails() {
        var t = Object.FindFirstObjectByType<Terrain>();
        Assert.IsNotNull(t, "Unity Terrain");
        Assert.AreEqual(3, t.terrainData.terrainLayers.Length);
        Assert.IsTrue(t.terrainData.terrainLayers.All(l => l.diffuseTexture != null && l.normalMapTexture != null), "CC0 albedo + normal on every layer");
        Assert.GreaterOrEqual(t.terrainData.detailPrototypes.Length, 2, "Production Ready detail meshes");
        Assert.Greater(report.detailInstances, 1000);
        Assert.Greater(report.shaderGraphMaterials, 1, "Shader Graph materials in use");
    }

    [Test] public void GlobalIlluminationIsConfiguredForBaking() {
        Assert.IsTrue(Lightmapping.lightingSettings.bakedGI);
        Assert.AreEqual(Lightmapping.BakeOnSceneLoadMode.Never, Lightmapping.bakeOnSceneLoad, "explicit bake only (bake-on-load stalls Play Mode)");
        Assert.AreEqual(LightingSettings.Lightmapper.ProgressiveCPU, Lightmapping.lightingSettings.lightmapper);
        Assert.Greater(report.staticLightmappedRenderers, 20, "static geometry contributing to GI");
        Assert.Greater(report.lightProbes, 100);
        Assert.GreaterOrEqual(report.reflectionProbes, 2);
        Assert.IsTrue(All<ReflectionProbe>().All(p => !p.hdr), "LDR probes: HDR (BC6H) cubemaps render magenta in WebGL");
        Assert.IsTrue(All<MeshRenderer>().Where(r => GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.ContributeGI)).All(r => r.receiveGI == ReceiveGI.LightProbes),
            "static geometry contributes to the bake but samples baked probes (lightmap textures were unreliable in WebGL)");
        Assert.IsTrue(All<Light>().Any(l => l.type == LightType.Directional && l.lightmapBakeType == LightmapBakeType.Mixed));
    }

    [Test] public void AmbientLightingIsFinite() {
        // Regression: a headless bake produced a NaN skybox ambient probe (black terrain/roofs in WebGL).
        Assert.AreEqual(AmbientMode.Trilight, RenderSettings.ambientMode);
        var c = new Color[1]; RenderSettings.ambientProbe.Evaluate(new[] { Vector3.up }, c);
        Assert.IsFalse(float.IsNaN(c[0].r + c[0].g + c[0].b));
        Assert.AreEqual(1, All<Light>().Count(l => l.type == LightType.Directional && l.shadows != LightShadows.None), "one shadowing sun");
    }

    [Test] public void PostProcessingVolumeIsActiveOnCameras() {
        var v = Object.FindFirstObjectByType<Volume>();
        Assert.IsTrue(v != null && v.isGlobal);
        Assert.IsTrue(v.sharedProfile.TryGet<Tonemapping>(out var tm) && tm.active && tm.mode.value != TonemappingMode.None);
        Assert.IsTrue(v.sharedProfile.TryGet<Bloom>(out var b) && b.active);
        Assert.IsTrue(All<Camera>().All(c => c.GetUniversalAdditionalCameraData().renderPostProcessing), "post-processing enabled on all cameras");
    }

    [Test] public void FireSmokeAudioAndAnimatedCharactersExist() {
        Assert.GreaterOrEqual(report.particleSystems, 2, "hearth fire + chimney smoke");
        Assert.GreaterOrEqual(All<AudioSource>().Count(a => a.clip != null && a.playOnAwake && a.loop), 2);
        Assert.IsTrue(All<AudioSource>().Any(a => a.spatialBlend > .9f), "spatial hearth audio");
        Assert.AreEqual(1, All<AudioListener>().Length, "exactly one AudioListener");
        foreach (var a in All<AudioSource>()) {
            var ai = (AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(a.clip));
            Assert.AreEqual(AudioCompressionFormat.PCM, ai.GetOverrideSampleSettings("WebGL").compressionFormat, a.clip.name + ": WebGL PCM (regression: browser decode errors)");
        }
        Assert.GreaterOrEqual(report.mecanimControllers, 1, "Mecanim AnimatorController on villager");
        Assert.GreaterOrEqual(report.animatedCharacters, 2);
    }

    [Test] public void CapabilityReportWritten() {
        Assert.IsTrue(File.Exists(FarmProductionPass.ReportPath));
        StringAssert.Contains("UniversalRenderPipelineAsset", File.ReadAllText(FarmProductionPass.ReportPath));
    }
}
