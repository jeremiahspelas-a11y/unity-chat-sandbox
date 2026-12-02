using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;

// Real Unity Editor authoring; no imported geometry and no external model generator.
public static class NativeWallAuthoring
{
    public const string Folder = "Assets/NativeAssetLab";
    public const string PrefabPath = Folder + "/TimberDoorWall.prefab";

    [MenuItem("Orlane/Native Asset Lab/Build Timber Door Wall")]
    public static void BuildMenu() { Build(); }

    public static GameObject Build()
    {
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets", "NativeAssetLab");
        Material timber = MaterialFor("Timber", new Color(.27f,.15f,.075f));
        Material plaster = MaterialFor("Plaster", new Color(.74f,.68f,.53f));
        var root = new GameObject("TimberDoorWall");
        try
        {
            // 3 m x 2.7 m; clear doorway x = [-.50,.50], y = [0,2.10].
            // One volumetric assembly shared by both faces, not separate facade overlays.
            Part(root, "InfillLeft", new Vector3(-1.0f,1.35f,0), new Vector3(1f,2.7f,.18f), plaster);
            Part(root, "InfillRight", new Vector3(1.0f,1.35f,0), new Vector3(1f,2.7f,.18f), plaster);
            Part(root, "InfillHeader", new Vector3(0,2.4f,0), new Vector3(1f,.6f,.18f), plaster);
            Part(root, "OuterLeft", new Vector3(-1.425f,1.35f,0), new Vector3(.15f,2.7f,.24f), timber);
            Part(root, "OuterRight", new Vector3(1.425f,1.35f,0), new Vector3(.15f,2.7f,.24f), timber);
            Part(root, "JambLeft", new Vector3(-.575f,1.05f,0), new Vector3(.15f,2.1f,.24f), timber);
            Part(root, "JambRight", new Vector3(.575f,1.05f,0), new Vector3(.15f,2.1f,.24f), timber);
            Part(root, "Lintel", new Vector3(0,2.175f,0), new Vector3(1.3f,.15f,.24f), timber);
            Part(root, "TopPlate", new Vector3(0,2.625f,0), new Vector3(3f,.15f,.24f), timber);
            Part(root, "SillLeft", new Vector3(-1f,.075f,0), new Vector3(1f,.15f,.24f), timber);
            Part(root, "SillRight", new Vector3(1f,.075f,0), new Vector3(1f,.15f,.24f), timber);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            if (prefab == null) throw new InvalidOperationException("Native prefab save failed");
            AssetDatabase.SaveAssets();
            Debug.Log("NATIVE_UNITY_ASSET_AUTHORED " + Application.unityVersion + " " + PrefabPath);
            return prefab;
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static Material MaterialFor(string name, Color color)
    {
        string path = Folder + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Standard");
            if (shader == null) throw new InvalidOperationException("Built-in Standard shader not found");
            mat = new Material(shader); AssetDatabase.CreateAsset(mat,path);
        }
        mat.color = color; mat.SetFloat("_Glossiness",.15f); EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Part(GameObject root, string name, Vector3 position, Vector3 dimensions, Material mat)
    {
        var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, dimensions);
        try
        {
            pb.ToMesh(); pb.Refresh();
            var generated = UnityEngine.Object.Instantiate(pb.GetComponent<MeshFilter>().sharedMesh);
            generated.name = name;
            string path = Folder + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null) { AssetDatabase.CreateAsset(generated,path); mesh = generated; }
            else { EditorUtility.CopySerialized(generated,mesh); UnityEngine.Object.DestroyImmediate(generated); }
            var go = new GameObject(name);
            go.transform.SetParent(root.transform,false); go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var c = go.AddComponent<BoxCollider>(); c.center = mesh.bounds.center; c.size = mesh.bounds.size;
        }
        finally { UnityEngine.Object.DestroyImmediate(pb.gameObject); }
    }
}
