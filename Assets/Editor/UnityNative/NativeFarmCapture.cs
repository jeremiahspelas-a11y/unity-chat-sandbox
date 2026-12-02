using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Renders the built farm scene from fixed viewpoints in the Editor (URP) to PNGs for inspection.</summary>
public static class NativeFarmCapture {
    public static void Capture() {
        EditorSceneManager.OpenScene(FarmBuild.ScenePath);
        Directory.CreateDirectory("artifacts/captures");
        var cam = new GameObject("CaptureCam").AddComponent<Camera>();
        cam.fieldOfView = 55; cam.nearClipPlane = .05f; cam.farClipPlane = 200;
        var data = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(cam); data.renderPostProcessing = true;
        Shot(cam, new Vector3(16, 9, -16), new Vector3(-2, 1.5f, 5), "editor-aerial.png");
        Shot(cam, new Vector3(9, 1.7f, -9), new Vector3(2, 2.2f, 3), "editor-eye-level.png");
        Shot(cam, new Vector3(-24, 2.5f, 26), new Vector3(-24, -.4f, 38), "editor-pond.png");
        EditorApplication.Exit(0);
    }
    static void Shot(Camera cam, Vector3 from, Vector3 at, string name) {
        cam.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        var req = new RenderPipeline.StandardRequest { destination = rt };
        if (RenderPipeline.SupportsRenderRequest(cam, req)) RenderPipeline.SubmitRenderRequest(cam, req); else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
        RenderTexture.active = rt; var t = new Texture2D(1280, 720, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); t.Apply(); RenderTexture.active = null;
        File.WriteAllBytes("artifacts/captures/" + name, t.EncodeToPNG());
    }
}
