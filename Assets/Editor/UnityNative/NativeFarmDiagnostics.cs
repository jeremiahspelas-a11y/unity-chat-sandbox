using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
public static class NativeFarmDiagnostics {
    static string Sh(SphericalHarmonicsL2 sh) { var d = new Vector3[] { Vector3.up, Vector3.down, Vector3.forward }; var c = new Color[3]; sh.Evaluate(d, c); return string.Join(" | ", d.Select((v, i) => v + "=" + c[i])); }
    public static void Run() {
        EditorSceneManager.OpenScene(FarmBuild.ScenePath);
        Debug.Log("DIAG ambientMode=" + RenderSettings.ambientMode + " ambientProbe " + Sh(RenderSettings.ambientProbe) + " skybox=" + (RenderSettings.skybox ? RenderSettings.skybox.shader.name : "null"));
        var lp = LightmapSettings.lightProbes; Debug.Log("DIAG lightProbes=" + (lp ? lp.count : 0));
        LightProbes.GetInterpolatedProbe(new Vector3(-10, 1, 0), null, out var p); Debug.Log("DIAG probe(-10,1,0) " + Sh(p));
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)) Debug.Log($"DIAG light {l.name} {l.type} mode={l.lightmapBakeType} int={l.intensity} shadows={l.shadows} rot={l.transform.eulerAngles} bakingOutput={l.bakingOutput.lightmapBakeType}/{l.bakingOutput.isBaked}");
        var t = Object.FindFirstObjectByType<Terrain>(); Debug.Log("DIAG terrain mat=" + (t.materialTemplate ? t.materialTemplate.shader.name : "null(default)") + " pos=" + t.transform.position + " castShadows=" + t.shadowCastingMode);
        var roof = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(r => r.name.Contains("roof"));
        if (roof) Debug.Log("DIAG roof " + roof.name + " mat=" + roof.sharedMaterial.name + " shader=" + roof.sharedMaterial.shader.name + " pbr=" + roof.sharedMaterial.GetFloat("_ImportedPBR") + " receiveGI=" + roof.receiveGI + " lmIndex=" + roof.lightmapIndex);
        EditorApplication.Exit(0);
    }
}
