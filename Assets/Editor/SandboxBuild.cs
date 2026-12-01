using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;

public static class SandboxBuild {
    static Material MaterialAsset(string name, Color color) {
        var path="Assets/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null) { material=new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material,path); }
        material.color=color; EditorUtility.SetDirty(material); return material;
    }
    static GameObject Shape(PrimitiveType type,string name,Vector3 position,Vector3 scale,Material material) {
        var obj=GameObject.CreatePrimitive(type); obj.name=name; obj.transform.position=position;
        obj.transform.localScale=scale; obj.GetComponent<Renderer>().sharedMaterial=material; return obj;
    }
    public static void PrepareScene() {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var ground=MaterialAsset("Ground",new Color(.23f,.31f,.34f));
        var blue=MaterialAsset("Ball",new Color(.1f,.62f,.92f));
        var gold=MaterialAsset("Blocks",new Color(.94f,.63f,.23f));
        Shape(PrimitiveType.Cube,"Ground",new Vector3(0,-.25f,0),new Vector3(12,.5f,12),ground);
        var ball=Shape(PrimitiveType.Sphere,"Ball",new Vector3(0,.6f,-4),Vector3.one,blue).AddComponent<Rigidbody>();
        ball.mass=3; ball.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        var blocks=new Rigidbody[6]; int n=0;
        for(int row=0;row<3;row++) for(int col=0;col<3-row;col++) {
            var p=new Vector3((col-(2-row)/2f)*1.02f,.5f+row*1.01f,2);
            blocks[n++]=Shape(PrimitiveType.Cube,"Block",p,Vector3.one,gold).AddComponent<Rigidbody>();
        }
        var camera=new GameObject("Main Camera").AddComponent<Camera>(); camera.tag="MainCamera";
        camera.transform.position=new Vector3(7,6,-9); camera.transform.LookAt(new Vector3(0,1,0));
        camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(.13f,.19f,.24f);
        var light=new GameObject("Sun").AddComponent<Light>(); light.type=LightType.Directional;
        light.transform.rotation=Quaternion.Euler(45,-30,0); light.intensity=1.4f;
        RenderSettings.ambientLight=new Color(.45f,.45f,.45f);
        var demo=new GameObject("Physics Demo").AddComponent<PhysicsDemo>(); demo.ball=ball; demo.blocks=blocks;
        if(n!=6 || ball.GetComponent<Collider>()==null || camera==null) throw new Exception("Scene invariant failed");
        const string scenePath="Assets/Sandbox.unity";
        if(!EditorSceneManager.SaveScene(scene,scenePath)) throw new Exception("Scene save failed");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
        AssetDatabase.SaveAssets();
        PlayerSettings.productName="Unity Chat Sandbox";
        PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback=true; // GitHub Pages sends no Content-Encoding for .gz
        PlayerSettings.WebGL.dataCaching=true;
        Debug.Log("UNITY_SANDBOX_SCENE_READY");
    }
    public static void Build() {
        PrepareScene();
        const string scenePath="Assets/Sandbox.unity";
        string path="build/WebGL/UnitySandbox";
        var args=Environment.GetCommandLineArgs();
        for(int i=0;i+1<args.Length;i++) if(args[i]=="-customBuildPath") path=args[i+1];
        Directory.CreateDirectory(path);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{scenePath},locationPathName=path,target=BuildTarget.WebGL,options=BuildOptions.None });
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception("Unity build failed: "+report.summary.result);
        Debug.Log("UNITY_SANDBOX_BUILD_SUCCESS "+report.summary.totalSize+" bytes; six dynamic blocks and ball");
    }
}
