using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class NativeAssetPreviewBuild {
    public const string ScenePath = "Assets/NativeAssetPreview.unity";
    public static void PrepareScene() {
        var prefab = NativeWallAuthoring.Build();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PrefabUtility.InstantiatePrefab(prefab, scene);
        var camera = new GameObject("Inspection Camera").AddComponent<Camera>();
        camera.tag="MainCamera";
        camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=new Color(.12f,.15f,.18f);
        camera.nearClipPlane=.03f;
        camera.farClipPlane=50;
        camera.transform.position=new Vector3(4,2.7f,-5);
        camera.transform.LookAt(new Vector3(0,1.35f,0));
        camera.gameObject.AddComponent<NativeAssetPreview>();
        var key=new GameObject("Key Light").AddComponent<Light>();
        key.type=LightType.Directional;key.intensity=1.25f;key.shadows=LightShadows.Soft;key.transform.rotation=Quaternion.Euler(45,-35,0);
        var fill=new GameObject("Fill Light").AddComponent<Light>();
        fill.type=LightType.Directional;fill.intensity=.55f;fill.transform.rotation=Quaternion.Euler(30,145,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.44f,.46f,.5f);
        if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new System.Exception("Native asset preview scene save failed");
        AssetDatabase.SaveAssets();
    }
}
