using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine.ProBuilder;

public static class CottageStudio {
    const string Dir="Assets/CottageStudioGenerated";
    const string Scene=Dir+"/Cottage.unity";
    static Material timber, plaster, stone, roof, door, floor;
    static GameObject Part(Transform parent,string name,Vector3 p,Vector3 size,Material mat,Quaternion rotation=default) {
        var pb=ShapeGenerator.GenerateCube(PivotLocation.Center,size);
        try {
            pb.ToMesh(); pb.Refresh();
            var mesh=UnityEngine.Object.Instantiate(pb.GetComponent<MeshFilter>().sharedMesh);
            mesh.name=name;
            string path=Dir+"/"+name+".asset";
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(old==null) AssetDatabase.CreateAsset(mesh,path);
            else { EditorUtility.CopySerialized(mesh,old); UnityEngine.Object.DestroyImmediate(mesh); mesh=old; }
            var g=new GameObject(name); g.transform.SetParent(parent,false); g.transform.localPosition=p;
            g.transform.localRotation=rotation==default?Quaternion.identity:rotation;
            g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;
            var c=g.AddComponent<BoxCollider>();c.center=mesh.bounds.center;c.size=mesh.bounds.size;
            return g;
        } finally { UnityEngine.Object.DestroyImmediate(pb.gameObject); }
    }
    static Material Mat(string name,Color c) {
        string path=Dir+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
        m.color=c;m.SetFloat("_Glossiness",.12f);EditorUtility.SetDirty(m);return m;
    }
    static void Wall(Transform root,string id,Vector3 pos,float yaw,float width,float opening,float bottom,float top) {
        var g=new GameObject(id).transform;g.SetParent(root,false);g.localPosition=pos;g.localRotation=Quaternion.Euler(0,yaw,0);
        float side=(width-opening)/2;
        for(int i=0;i<2;i++){
            float x=(i==0?-1:1)*(opening+side)/2;
            Part(g,id+"_infill_"+i,new Vector3(x,1.35f,0),new Vector3(side,2.7f,.20f),plaster);
            Part(g,id+"_post_"+i,new Vector3((i==0?-1:1)*(width/2-.09f),1.35f,0),new Vector3(.18f,2.7f,.30f),timber);
            if(opening>0)Part(g,id+"_jamb_"+i,new Vector3((i==0?-1:1)*(opening/2+.07f),1.35f,0),new Vector3(.14f,2.7f,.30f),timber);
            if(side>.8f)Part(g,id+"_stud_"+i,new Vector3(x,1.35f,0),new Vector3(.13f,2.7f,.27f),timber);
        }
        if(opening>0){
            if(bottom>0)Part(g,id+"_sillPanel",new Vector3(0,bottom/2,0),new Vector3(opening,bottom,.20f),plaster);
            if(top<2.7f)Part(g,id+"_headerPanel",new Vector3(0,(top+2.7f)/2,0),new Vector3(opening,2.7f-top,.20f),plaster);
            Part(g,id+"_lintel",new Vector3(0,top+.07f,0),new Vector3(opening+.28f,.14f,.29f),timber);
            if(bottom>.1f)Part(g,id+"_sill",new Vector3(0,bottom-.07f,0),new Vector3(opening+.28f,.14f,.30f),timber);
        }
        Part(g,id+"_plate",new Vector3(0,2.62f,0),new Vector3(width,.16f,.30f),timber);
        if(bottom>.1f||opening==0)Part(g,id+"_base",new Vector3(0,.08f,0),new Vector3(width,.16f,.30f),timber);
    }
    [MenuItem("Cottage Studio/Generate native cottage")]
    public static void Generate(){
        if(!AssetDatabase.IsValidFolder(Dir))AssetDatabase.CreateFolder("Assets","CottageStudioGenerated");
        timber=Mat("Oak",new Color(.28f,.16f,.085f));plaster=Mat("Lime",new Color(.78f,.70f,.55f));stone=Mat("Stone",new Color(.38f,.38f,.33f));roof=Mat("Thatch",new Color(.50f,.36f,.17f));door=Mat("DoorWood",new Color(.37f,.23f,.12f));floor=Mat("Floor",new Color(.45f,.32f,.19f));
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Native cottage").transform;
        Part(root,"Foundation",new Vector3(0,-.17f,0),new Vector3(6.35f,.34f,8.35f),stone);
        Part(root,"Floor",new Vector3(0,-.04f,0),new Vector3(6,.08f,8),floor);
        Wall(root,"South",new Vector3(0,0,-4),0,6,1.10f,0,2.10f);
        Wall(root,"North",new Vector3(0,0,4),180,6,1.25f,.85f,1.95f);
        Wall(root,"East",new Vector3(3,0,0),90,8,1.25f,.85f,1.95f);
        Wall(root,"West",new Vector3(-3,0,0),-90,8,1.25f,.85f,1.95f);
        var hinge=new GameObject("Door hinge").transform;hinge.SetParent(root,false);hinge.localPosition=new Vector3(-.55f,0,-4);
        for(int i=0;i<6;i++)Part(hinge,"DoorPlank"+i,new Vector3(.09f+i*.18f,1.04f,0),new Vector3(.175f,2.06f,.08f),door);
        for(int i=0;i<2;i++)Part(hinge,"DoorBrace"+i,new Vector3(.54f,.48f+i*1.08f,-.07f),new Vector3(1.08f,.13f,.07f),timber);
        var roofRoot=new GameObject("Roof assembly").transform;roofRoot.SetParent(root,false);
        float angle=35f;float rad=angle*Mathf.Deg2Rad;float half=3.35f;float slope=half/Mathf.Cos(rad);float eave=2.7f;float ridge=eave+half*Mathf.Tan(rad);
        for(int i=0;i<2;i++){
            float sign=i==0?-1:1;
            Part(roofRoot,"RoofSlope"+i,new Vector3(sign*half/2,(ridge+eave)/2,0),new Vector3(slope,.23f,8.75f),roof,Quaternion.Euler(0,0,-sign*angle));
            for(int j=0;j<9;j++)Part(roofRoot,"Rafter"+i+"_"+j,new Vector3(sign*half/2,(ridge+eave)/2-.19f,-4+j),new Vector3(slope,.15f,.14f),timber,Quaternion.Euler(0,0,-sign*angle));
        }
        Part(roofRoot,"Ridge",new Vector3(0,ridge-.13f,0),new Vector3(.20f,.20f,8.7f),timber);
        // Triangular gable meshes authored in Unity, with reversed back faces for solid appearance.
        for(int i=0;i<2;i++){
            float z=i==0?-4:4;var g=new GameObject("Gable"+i);g.transform.SetParent(roofRoot,false);
            var m=new Mesh{name="Gable"+i};m.vertices=new[]{new Vector3(-3,eave,z-.10f),new Vector3(3,eave,z-.10f),new Vector3(0,ridge-.24f,z-.10f),new Vector3(-3,eave,z+.10f),new Vector3(3,eave,z+.10f),new Vector3(0,ridge-.24f,z+.10f)};
            m.triangles=new[]{0,2,1,3,4,5,0,1,4,0,4,3,1,2,5,1,5,4,2,0,3,2,3,5};m.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.zero,Vector2.right,Vector2.up};m.RecalculateNormals();m.RecalculateBounds();
            string path=Dir+"/Gable"+i+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old==null)AssetDatabase.CreateAsset(m,path);else{EditorUtility.CopySerialized(m,old);UnityEngine.Object.DestroyImmediate(m);m=old;}
            g.AddComponent<MeshFilter>().sharedMesh=m;g.AddComponent<MeshRenderer>().sharedMaterial=plaster;g.AddComponent<MeshCollider>().sharedMesh=m;
        }
        // Hearth and chimney, native meshes and clear interior.
        Part(root,"Hearth",new Vector3(1.8f,.10f,2.7f),new Vector3(1.2f,.2f,1.3f),stone);
        Part(root,"Chimney",new Vector3(1.8f,2.6f,3.2f),new Vector3(.75f,5.2f,.75f),stone);
        var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,Dir+"/Cottage.prefab");if(prefab==null)throw new Exception("Prefab not saved");
        var camera=new GameObject("Inspection Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.20f,.26f,.32f);camera.nearClipPlane=.03f;
        var controls=camera.gameObject.AddComponent<CottageViewer>();controls.roof=roofRoot.gameObject;controls.door=hinge;
        var key=new GameObject("Sun").AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.4f;key.shadows=LightShadows.Soft;key.transform.rotation=Quaternion.Euler(45,-35,0);
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.42f,.44f,.47f);
        if(!EditorSceneManager.SaveScene(scene,Scene))throw new Exception("Scene save failed");
        AssetDatabase.SaveAssets();
        // A real editor-generated mesh, prefab, scene and colliders are required.
        if(root.GetComponentsInChildren<MeshFilter>().Length<40||root.GetComponentsInChildren<Collider>().Length<40)throw new Exception("Cottage incomplete");
        Physics.SyncTransforms();
        if(Physics.Raycast(new Vector3(0,1,-6),Vector3.forward,1.7f))throw new Exception("Unexpected obstacle before entrance");
        Debug.Log("COTTAGE_NATIVE_AUTHORED "+Application.unityVersion+" meshes="+root.GetComponentsInChildren<MeshFilter>().Length);
    }
    public static void Build(){
        Generate();
        string outPath="artifacts/webgl";var a=Environment.GetCommandLineArgs();for(int i=0;i<a.Length-1;i++)if(a[i]=="-customBuildPath")outPath=a[i+1];
        PlayerSettings.productName="Unity Cottage Studio";PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;PlayerSettings.WebGL.decompressionFallback=true;PlayerSettings.WebGL.nameFilesAsHashes=true;
        var r=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName=outPath,target=BuildTarget.WebGL,options=BuildOptions.None});
        if(r.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed "+r.summary.result);
    }
}
