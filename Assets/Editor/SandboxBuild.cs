using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;

/// <summary>
/// Generates the physics playground scene (Assets/Sandbox.unity) and builds WebGL.
/// Layout (metres, platform centred on (0,0,3), 12 x 12): Jenga tower (30 planks) at x=+2.5,
/// pyramid (15 cubes) at x=-3 under a hinged 40 kg wrecking ball, curved run of 14 dominoes,
/// classic launch ball lined up with the tower.
/// </summary>
public static class SandboxBuild {
    const string ScenePath = "Assets/Sandbox.unity";

    static Material MaterialAsset(string name, Color color, float smooth = 0.25f, float metal = 0f) {
        var path = "Assets/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, path); }
        material.color = color; material.SetFloat("_Glossiness", smooth); material.SetFloat("_Metallic", metal);
        material.enableInstancing = true;
        EditorUtility.SetDirty(material); return material;
    }

    static GameObject Shape(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Transform parent = null) {
        var obj = GameObject.CreatePrimitive(type); obj.name = name; obj.transform.position = position;
        obj.transform.localScale = scale; obj.GetComponent<Renderer>().sharedMaterial = material;
        if (parent != null) obj.transform.SetParent(parent, true);
        return obj;
    }

    static Rigidbody Body(GameObject go, float mass) {
        var rb = go.AddComponent<Rigidbody>(); rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate;
        return rb;
    }

    public static void PrepareScene() {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var ground = MaterialAsset("Ground", new Color(.20f, .27f, .30f), 0.1f);
        var platform = MaterialAsset("Platform", new Color(.33f, .42f, .46f), 0.15f);
        var blue = MaterialAsset("Ball", new Color(.12f, .82f, .25f), 0.6f);
        var red = MaterialAsset("Projectile", new Color(.92f, .25f, .22f), 0.55f);
        var steel = MaterialAsset("Steel", new Color(.35f, .37f, .40f), 0.75f, 0.9f);
        var rope = MaterialAsset("Rope", new Color(.55f, .45f, .30f), 0.1f);
        var woodA = MaterialAsset("WoodA", new Color(.86f, .66f, .40f), 0.2f);
        var woodB = MaterialAsset("WoodB", new Color(.72f, .50f, .28f), 0.2f);
        var dominoW = MaterialAsset("DominoW", new Color(.95f, .95f, .92f), 0.4f);
        var dominoK = MaterialAsset("DominoK", new Color(.12f, .12f, .14f), 0.4f);
        var pyr = new Material[5];
        for (int i = 0; i < 5; i++) pyr[i] = MaterialAsset("Pyramid" + i, Color.Lerp(new Color(.95f, .55f, .20f), new Color(1f, .85f, .35f), i / 4f));

        var root = new GameObject("Playground").transform;
        var g = Shape(PrimitiveType.Cube, "Ground", new Vector3(0, -.25f, 3), new Vector3(60, .5f, 60), ground, root);
        var plat = Shape(PrimitiveType.Cube, "PlatformMark", new Vector3(0, .005f, 3), new Vector3(12, .01f, 12), platform, root);
        UnityEngine.Object.DestroyImmediate(plat.GetComponent<Collider>());

        var blocks = new List<Rigidbody>();
        // Jenga tower: 10 layers of 3 planks, alternating direction.
        var tower = new GameObject("JengaTower").transform; tower.SetParent(root);
        const float plankH = 0.4f, plankW = 0.8f, plankL = 2.4f;
        for (int layer = 0; layer < 10; layer++)
            for (int i = 0; i < 3; i++) {
                bool alongX = layer % 2 == 0;
                float off = (i - 1) * (plankW + 0.01f);
                var pos = new Vector3(2.5f + (alongX ? 0 : off), plankH * 0.5f + layer * (plankH + 0.002f), 3f + (alongX ? off : 0));
                var size = alongX ? new Vector3(plankL, plankH, plankW) : new Vector3(plankW, plankH, plankL);
                blocks.Add(Body(Shape(PrimitiveType.Cube, "Plank", pos, size, (layer + i) % 2 == 0 ? woodA : woodB, tower), 1.2f));
            }
        // Pyramid: 5-4-3-2-1 cubes of 0.8 m.
        var pyramid = new GameObject("Pyramid").transform; pyramid.SetParent(root);
        const float c = 0.8f;
        for (int row = 0; row < 5; row++)
            for (int i = 0; i < 5 - row; i++) {
                var pos = new Vector3(-3f + (i - (4 - row) / 2f) * (c + 0.01f), c * 0.5f + row * (c + 0.002f), 3f);
                blocks.Add(Body(Shape(PrimitiveType.Cube, "Cube", pos, Vector3.one * c, pyr[row], pyramid), 1f));
            }
        // Dominoes evenly spaced along a curve in front-left, thin face along the path so they chain.
        // (First version packed them unevenly and sideways: two toppled at rest - PlayMode diagnostic.)
        var dominoes = new GameObject("Dominoes").transform; dominoes.SetParent(root);
        System.Func<float, Vector3> curve = t => {
            float ang = Mathf.Lerp(-70f, 20f, t) * Mathf.Deg2Rad;
            return new Vector3(-2.2f + Mathf.Sin(ang) * 3.2f, 0.5f, -0.6f - Mathf.Cos(ang) * 1.6f);
        };
        var samples = new List<Vector3>(); var lengths = new List<float>(); float total = 0f;
        for (int i = 0; i <= 400; i++) { var p = curve(i / 400f); if (i > 0) total += Vector3.Distance(p, samples[i - 1]); samples.Add(p); lengths.Add(total); }
        float spacing = Mathf.Min(0.42f, total / 13f);
        for (int i = 0, j = 0; i < 14; i++) {
            float want = i * spacing;
            while (j < samples.Count - 2 && lengths[j + 1] < want) j++;
            Vector3 pos = samples[j], tangent = (samples[j + 1] - samples[Mathf.Max(0, j - 1)]).normalized;
            var d = Shape(PrimitiveType.Cube, "Domino", pos, new Vector3(0.5f, 1.0f, 0.14f), i % 2 == 0 ? dominoW : dominoK, dominoes);
            d.transform.rotation = Quaternion.LookRotation(new Vector3(tangent.x, 0f, tangent.z), Vector3.up);
            blocks.Add(Body(d, 0.4f));
        }
        // Classic launch ball lined up with the tower's base.
        // 10 kg: a 3 kg ball (~37 N·s) could not overcome friction under five layers of planks.
        var ball = Body(Shape(PrimitiveType.Sphere, "Ball", new Vector3(2.5f, .6f, -5f), Vector3.one, blue, root), 10f);
        ball.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        // Wrecking ball: hinged at (-3, 8, 3), pulled back 70 degrees toward -z, kinematic until Swing.
        Vector3 pivot = new Vector3(-3f, 8f, 3f); const float ropeLen = 6f; float a = 70f * Mathf.Deg2Rad;
        Vector3 start = pivot + new Vector3(0, -ropeLen * Mathf.Cos(a), -ropeLen * Mathf.Sin(a));
        var wreckGo = Shape(PrimitiveType.Sphere, "WreckingBall", start, Vector3.one * 1.6f, steel, root);
        var wreck = Body(wreckGo, 40f); wreck.isKinematic = true; wreck.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var hinge = wreckGo.AddComponent<HingeJoint>();
        hinge.axis = Vector3.right; hinge.autoConfigureConnectedAnchor = false;
        hinge.anchor = wreckGo.transform.InverseTransformPoint(pivot); hinge.connectedAnchor = pivot;
        var ropeVis = Shape(PrimitiveType.Cylinder, "Rope", (start + pivot) * 0.5f, new Vector3(.06f, ropeLen * 0.5f, .06f), rope);
        UnityEngine.Object.DestroyImmediate(ropeVis.GetComponent<Collider>());
        ropeVis.transform.up = (pivot - start).normalized; ropeVis.transform.SetParent(wreckGo.transform, true);
        Shape(PrimitiveType.Cube, "Gantry", pivot + Vector3.up * 0.15f, new Vector3(3f, .3f, .3f), steel, root);

        var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
        camera.transform.position = new Vector3(9, 8, -9); camera.transform.LookAt(new Vector3(0, 1.5f, 3));
        camera.clearFlags = CameraClearFlags.Skybox; camera.farClipPlane = 200f;
        var sky = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(sky, "Assets/Sky.mat");
        sky.SetFloat("_AtmosphereThickness", 0.8f); sky.SetFloat("_Exposure", 1.2f);
        RenderSettings.skybox = sky;
        var light = new GameObject("Sun").AddComponent<Light>(); light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -35, 0); light.intensity = 1.25f; light.shadows = LightShadows.Soft;
        RenderSettings.sun = light;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(.55f, .62f, .72f); RenderSettings.ambientEquatorColor = new Color(.42f, .43f, .42f);
        RenderSettings.ambientGroundColor = new Color(.2f, .2f, .2f);

        var demo = new GameObject("Physics Demo").AddComponent<PhysicsDemo>();
        demo.ball = ball; demo.blocks = blocks.ToArray(); demo.wreckingBall = wreck; demo.projectileMaterial = red;
        if (blocks.Count != 59 || ball.GetComponent<Collider>() == null || camera == null) throw new Exception("Scene invariant failed");
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("Scene save failed");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        PlayerSettings.productName = "Unity Chat Sandbox";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true; // GitHub Pages sends no Content-Encoding for .gz
        PlayerSettings.WebGL.dataCaching = true;
        Debug.Log($"UNITY_SANDBOX_SCENE_READY blocks={blocks.Count}");
    }

    public static string[] WebScenes => new[] { FarmBuild.ScenePath, ScenePath, NativeAssetPreviewBuild.ScenePath };

    public static void Build() {
        PrepareScene();
        // Native Unity production pass: URP, terrain, Shader Graph assets, baked GI, VFX, audio, animated agents.
        FarmProductionPass.PrepareUpgradedFarm(true);
        NativeAssetPreviewBuild.PrepareScene();
        UnityNativeSetup.ConvertBuiltinMaterials(); // materials created by the preview/playground builders after the pass
        PlayerSettings.productName = "Orlane - Twaine Farm";
        PlayerSettings.WebGL.nameFilesAsHashes = true;
        PlayerSettings.WebGL.dataCaching = false;
        EditorBuildSettings.scenes = Array.ConvertAll(WebScenes, p => new EditorBuildSettingsScene(p, true));
        string path = "build/WebGL/UnitySandbox";
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i + 1 < args.Length; i++) if (args[i] == "-customBuildPath") path = args[i + 1];
        Directory.CreateDirectory(path);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = WebScenes, locationPathName = path, target = BuildTarget.WebGL, options = BuildOptions.None });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Unity build failed: " + report.summary.result);
        if (File.Exists(FarmProductionPass.ReportPath)) File.Copy(FarmProductionPass.ReportPath, Path.Combine(path, "unity-capabilities.json"), true);
        Debug.Log("UNITY_SANDBOX_BUILD_SUCCESS " + report.summary.totalSize + " bytes; FarmLab startup, Sandbox optional");
    }
}
