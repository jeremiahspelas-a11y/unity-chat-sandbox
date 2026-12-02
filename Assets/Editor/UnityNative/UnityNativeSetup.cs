using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Puts the project on Unity's real production pipeline before scenes are built:
///  - URP (Mobile RP asset from Unity's 3D URP template) active for every quality level;
///  - every Built-in "Standard" material converted to URP/Lit (they render magenta under URP);
///  - Unity's official Shader Graph "Production Ready Shaders" sample imported from the installed package
///    (Unity Companion License; imported at build time, not committed);
///  - CC0 Poly Haven maps (fetched by ci/fetch-cc0.py) imported as albedo / normal textures.
/// </summary>
public static class UnityNativeSetup {
    public const string RpPath = "Assets/Settings/Mobile_RPAsset.asset";
    public const string Cc0Root = "Assets/ThirdPartyCC0";
    public const string SampleName = "Production Ready Shaders";

    public static RenderPipelineAsset EnsureUrp() {
        var rp = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(RpPath);
        if (rp == null) throw new Exception("URP asset missing: " + RpPath);
        GraphicsSettings.defaultRenderPipeline = rp;
        int current = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = rp; }
        QualitySettings.SetQualityLevel(current, false);
        // Unity 6 bakes automatically when a scene without lighting data is loaded (default IfMissingLightingData):
        // in Play Mode tests that starts a CPU GI bake and stalls the run. The build performs one explicit bake.
        Lightmapping.bakeOnSceneLoad = Lightmapping.BakeOnSceneLoadMode.Never;
        AssetDatabase.SaveAssets();
        Debug.Log("UNITY_NATIVE urp=" + rp.GetType().Name + " asset=" + RpPath);
        return rp;
    }

    /// <summary>Converts Built-in Standard materials to URP/Lit, preserving colour, maps and smoothness.</summary>
    public static int ConvertBuiltinMaterials() {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        int converted = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" })) {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.StartsWith("Assets/Samples/")) continue;
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null && m.shader == lit && m.HasProperty("_Color")) {
                // Builders that set material.color on URP/Lit write its hidden legacy _Color, leaving _BaseColor white.
                var legacy = m.GetColor("_Color");
                if (legacy != Color.white && m.GetColor("_BaseColor") != legacy) { m.SetColor("_BaseColor", legacy); EditorUtility.SetDirty(m); }
                continue;
            }
            if (m == null || m.shader == null || m.shader.name != "Standard") continue;
            Color c = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
            Texture main = m.HasProperty("_MainTex") ? m.GetTexture("_MainTex") : null;
            Texture bump = m.HasProperty("_BumpMap") ? m.GetTexture("_BumpMap") : null;
            float gloss = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : .3f;
            float metal = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            Vector2 tiling = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one;
            m.shader = lit;
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", gloss); m.SetFloat("_Metallic", metal);
            if (main != null) { m.SetTexture("_BaseMap", main); m.SetTextureScale("_BaseMap", tiling); }
            if (bump != null) { m.SetTexture("_BumpMap", bump); m.EnableKeyword("_NORMALMAP"); }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m); converted++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("UNITY_NATIVE converted_standard_materials=" + converted);
        return converted;
    }

    /// <summary>Imports Unity's official Production Ready Shaders sample from the installed Shader Graph package.</summary>
    public static string ImportProductionReadyShaders() {
        var sample = Sample.FindByPackage("com.unity.shadergraph", null).FirstOrDefault(s => s.displayName == SampleName);
        if (string.IsNullOrEmpty(sample.displayName)) throw new Exception("Shader Graph sample not found: " + SampleName);
        CopySharedSampleDependencies(sample);
        if (!sample.isImported) {
            if (!sample.Import(Sample.ImportOptions.HideImportWindow | Sample.ImportOptions.OverridePreviousImports))
                throw new Exception("Sample import failed: " + SampleName);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
        string root = sample.importPath.Replace('\\', '/');
        int i = root.IndexOf("Assets/", StringComparison.Ordinal);
        root = i >= 0 ? root.Substring(i) : root;
        ReimportGraphsInDependencyOrder(root);
        Debug.Log("UNITY_NATIVE sample=" + SampleName + " path=" + root);
        return root;
    }

    /// <summary>
    /// Unity's Production Ready sample references sub-graphs/includes in the package's shared Samples~/Common folder,
    /// which Sample.Import does not copy (missing AlphaMerge etc. -> KeyNotFoundException, Rock/Rain/Snow graphs fail).
    /// Copy Common/Subgraphs, Common/Shaders and only the Common textures they reference, with original .meta GUIDs.
    /// </summary>
    static void CopySharedSampleDependencies(Sample sample) {
        var pkg = UnityEditor.PackageManager.PackageInfo.FindForAssetPath("Packages/com.unity.shadergraph");
        string src = Path.Combine(pkg.resolvedPath, "Samples~", "Common");
        string versionRoot = Path.GetDirectoryName(sample.importPath.TrimEnd('/', '\\'));
        string dst = Path.Combine(versionRoot, "Common");
        if (!Directory.Exists(src) || Directory.Exists(Path.Combine(dst, "Subgraphs"))) return;
        foreach (var dir in new[] { "Subgraphs", "Shaders" }) CopyTree(Path.Combine(src, dir), Path.Combine(dst, dir));
        var text = string.Concat(Directory.GetFiles(Path.Combine(dst, "Subgraphs"), "*.shadersubgraph").Select(File.ReadAllText));
        foreach (var meta in Directory.GetFiles(Path.Combine(src, "Textures"), "*.meta", SearchOption.AllDirectories)) {
            var guid = File.ReadLines(meta).FirstOrDefault(l => l.StartsWith("guid: "))?.Substring(6).Trim();
            if (guid == null || !text.Contains(guid)) continue;
            string rel = Path.GetRelativePath(src, meta), outMeta = Path.Combine(dst, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(outMeta));
            File.Copy(meta, outMeta, true); File.Copy(meta.Substring(0, meta.Length - 5), outMeta.Substring(0, outMeta.Length - 5), true);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("UNITY_NATIVE copied shared sample dependencies to " + dst);
    }

    static void CopyTree(string from, string to) {
        foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories)) {
            string o = Path.Combine(to, Path.GetRelativePath(from, f)); Directory.CreateDirectory(Path.GetDirectoryName(o)); File.Copy(f, o, true);
        }
        if (File.Exists(from + ".meta")) File.Copy(from + ".meta", to + ".meta", true);
    }

    /// <summary>
    /// A single bulk import can process sub-graphs before the sub-graphs they reference (Shader Graph then throws
    /// KeyNotFoundException in ContainsCircularDependency and dependent graphs fail to build). Re-import sub-graphs,
    /// then graphs, once everything exists. Idempotent; done once per fresh sample import.
    /// </summary>
    static void ReimportGraphsInDependencyOrder(string root) {
        string marker = root + "/.graphs-reimported";
        if (File.Exists(marker)) return;
        foreach (var ext in new[] { "*.shadersubgraph", "*.shadergraph" })
            foreach (var f in Directory.GetFiles(root, ext, SearchOption.AllDirectories).OrderBy(x => x))
                AssetDatabase.ImportAsset(f.Replace('\\', '/'), ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        File.WriteAllText(marker, DateTime.UtcNow.ToString("o"));
    }

    /// <summary>Separate pre-test step (ci/unity-run.sh): pipeline + official samples imported before any test runs.</summary>
    public static void PrepareProject() {
        try { EnsureUrp(); ImportProductionReadyShaders(); EditorApplication.Exit(0); }
        catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
    }

    /// <summary>Loads a CC0 map pair fetched by ci/fetch-cc0.py; returns false if the fetch was skipped (offline).</summary>
    public static bool Cc0Maps(string slug, out Texture2D albedo, out Texture2D normal) {
        string a = $"{Cc0Root}/{slug}_diffuse.jpg", n = $"{Cc0Root}/{slug}_normal.jpg";
        albedo = null; normal = null;
        if (!File.Exists(a) || !File.Exists(n)) return false;
        AssetDatabase.ImportAsset(a); AssetDatabase.ImportAsset(n);
        var ni = (TextureImporter)AssetImporter.GetAtPath(n);
        if (ni.textureType != TextureImporterType.NormalMap) { ni.textureType = TextureImporterType.NormalMap; ni.SaveAndReimport(); }
        foreach (var p in new[] { a, n }) {
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.maxTextureSize = 1024; ti.anisoLevel = 4; ti.mipmapEnabled = true; ti.wrapMode = TextureWrapMode.Repeat;
            ti.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "WebGL", overridden = true, maxTextureSize = 1024, format = TextureImporterFormat.ASTC_6x6 });
            ti.SaveAndReimport();
        }
        albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(a); normal = AssetDatabase.LoadAssetAtPath<Texture2D>(n);
        return albedo != null && normal != null;
    }
}
