using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class FarmBuild {
    public const string ScenePath = "Assets/FarmLab.unity";
    // Source: original Orlane architecture branch, 08b3249280c7f3f995dab68b1571e24dab0c4deb; footprint metres and reconstructed plan feet.
    const float W=6.1f, D=8.33f, SX=W/20f, SZ=D/28f, F=.3048f, Floor=.12f, H=8*F;
    static readonly float[,] Walls = {
        { 0.0f, 0.0f, 8.5f, 0.5f },
        { 11.5f, 0.0f, 20.0f, 0.5f },
        { 0.0f, 27.5f, 8.5f, 28.0f },
        { 11.5f, 27.5f, 20.0f, 28.0f },
        { 0.0f, 0.5f, 0.5f, 27.5f },
        { 19.5f, 0.5f, 20.0f, 27.5f },
        { 0.5f, 10.0f, 8.5f, 10.25f },
        { 11.5f, 10.0f, 19.5f, 10.25f },
        { 0.5f, 19.75f, 8.5f, 20.0f },
        { 11.5f, 19.75f, 19.5f, 20.0f },
        { 8.25f, 10.25f, 8.5f, 17.0f },
        { 11.5f, 10.25f, 11.75f, 17.0f }
    };
    static Material plaster, timber, roofMat, floorMat, stone, grass, cloth, metal;
    static Material Mat(string name, Color color) {
        string path="Assets/Farm_"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
        m.color=color;m.SetFloat("_Glossiness",.12f);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    static GameObject Cube(Transform root,string name,Vector3 p,Vector3 size,Material m,bool collider=true){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(root,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=m;
        if(!collider)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    static GameObject Box(Transform r,string n,float x,float z,float w,float d,float y,float h,Material m,bool c=true) =>
        Cube(r,n,new Vector3((x+w/2)*SX,y+h/2,(z+d/2)*SZ),new Vector3(w*SX,h,d*SZ),m,c);
    static void Furnish(Transform r,string name,string kind,float x,float z,float w,float d,float h){
        float hm=h*F;
        if(kind=="bed" || kind=="bunk"){
            Box(r,name+" frame",x,z,w,d,Floor,.26f,timber);
            Box(r,name+" mattress",x+.12f,z+.12f,w-.24f,d-.24f,Floor+.26f,.18f,cloth);
            if(kind=="bunk"){Box(r,name+" upper",x,z,w,d,Floor+hm-.24f,.24f,timber);for(int i=0;i<2;i++)for(int j=0;j<2;j++)Box(r,name+" post",x+i*(w-.2f),z+j*(d-.2f),.2f,.2f,Floor,hm,timber);}
        }else if(kind=="table" || kind=="bench" || kind=="counter" || kind=="stool"){
            Box(r,name+" top",x,z,w,d,Floor+hm-.10f,.10f,timber);
            for(int i=0;i<2;i++)for(int j=0;j<2;j++)Box(r,name+" leg",x+.08f+i*(w-.28f),z+.08f+j*(d-.28f),.2f,.2f,Floor,hm-.1f,timber);
        }else if(kind=="hearth"){
            Box(r,name,x,z,w,d,Floor,hm,stone);
            Box(r,"hearth opening",x+w-.09f,z+d*.2f,.1f,d*.6f,Floor+.18f,.6f,metal,false);
        }else if(kind=="barrel"){
            var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=name;g.transform.SetParent(r,false);g.transform.localPosition=new Vector3((x+w/2)*SX,Floor+hm/2,(z+d/2)*SZ);g.transform.localScale=new Vector3(w*SX,hm/2,d*SZ);g.GetComponent<Renderer>().sharedMaterial=timber;
        }else{
            Box(r,name,x,z,w,d,Floor,hm,timber);
            Box(r,name+" band",x,z,w,d,Floor+hm-.12f,.035f,metal,false);
        }
    }
    static void Face(List<Vector3> v,List<int> t,params Vector3[] p){
        int i=v.Count;v.AddRange(p);for(int j=1;j<p.Length-1;j++){t.Add(i);t.Add(i+j);t.Add(i+j+1);}
        int k=v.Count;v.AddRange(p);for(int j=1;j<p.Length-1;j++){t.Add(k);t.Add(k+j+1);t.Add(k+j);}
    }
    static void Roof(Transform r,string id,float x,float z,float w,float d,float y,bool hip){
        float e=.4572f, p=hip?2f/3f:.75f, halfX=w/2+e, halfZ=d/2+e;
        float rise=Mathf.Min(w,d)/2*p, low=y-e*p, high=y+rise;
        bool alongZ=d>=w;float ridge=hip?Mathf.Abs(d-w)/2:(alongZ?halfZ:halfX);
        Vector3 a=new Vector3(-halfX,low,-halfZ),b=new Vector3(halfX,low,-halfZ),c=new Vector3(halfX,low,halfZ),q=new Vector3(-halfX,low,halfZ);
        Vector3 r0=alongZ?new Vector3(0,high,-ridge):new Vector3(-ridge,high,0),r1=alongZ?new Vector3(0,high,ridge):new Vector3(ridge,high,0);
        var v=new List<Vector3>();var t=new List<int>();
        if(alongZ){Face(v,t,a,q,r1,r0);Face(v,t,b,r0,r1,c);if(hip){Face(v,t,a,r0,b);Face(v,t,q,c,r1);}}
        else{Face(v,t,a,r0,r1,b);Face(v,t,q,c,r1,r0);if(hip){Face(v,t,a,q,r0);Face(v,t,b,r1,c);}}
        var mesh=new Mesh{name=id};mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();
        string path="Assets/Farm_"+id+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}
        var g=new GameObject(id);g.transform.SetParent(r,false);g.transform.localPosition=new Vector3(x,0,z);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=roofMat;
    }
    static GameObject Door(Transform r,string name,float x,float z,float w,float d){
        var door=Box(r,name,x,z,w,d,Floor,6.67f*F,timber);
        var obs=door.AddComponent<NavMeshObstacle>();obs.shape=NavMeshObstacleShape.Box;obs.size=Vector3.one;obs.carving=true;return door;
    }
    public static void PrepareScene(){
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        plaster=Mat("Plaster",new Color(.83f,.80f,.69f));timber=Mat("Timber",new Color(.34f,.22f,.12f));roofMat=Mat("Roof",new Color(.31f,.20f,.15f));floorMat=Mat("Floor",new Color(.47f,.33f,.20f));stone=Mat("Stone",new Color(.44f,.43f,.39f));grass=Mat("Grass",new Color(.29f,.40f,.20f));cloth=Mat("Cloth",new Color(.63f,.55f,.40f));metal=Mat("Metal",new Color(.12f,.12f,.11f));
        var root=new GameObject("Twaine Farm").transform;
        Cube(root,"Ground",new Vector3(-5,-.25f,7),new Vector3(48,.5f,38),grass);
        Cube(root,"House foundation",new Vector3(W/2,.04f,D/2),new Vector3(W,.08f,D),stone);
        Cube(root,"House floor",new Vector3(W/2,.10f,D/2),new Vector3(W,.04f,D),floorMat);
        for(int i=0;i<Walls.GetLength(0);i++){
            float x=Walls[i,0],z=Walls[i,1],w=Walls[i,2]-x,d=Walls[i,3]-z;
            Box(root,"Wall "+i,x,z,w,d,Floor,H,i<6?plaster:timber);
        }
        // Door lintels keep the doorway a genuine opening rather than a painted wall.
        float dh=6.67f*F;
        Box(root,"Front lintel",8.5f,0,3,.5f,Floor+dh,H-dh,plaster);
        Box(root,"Rear lintel",8.5f,27.5f,3,.5f,Floor+dh,H-dh,plaster);
        Box(root,"Parents lintel",8.25f,17,.25f,2.75f,Floor+dh,H-dh,timber);
        Box(root,"Children lintel",11.5f,17,.25f,2.75f,Floor+dh,H-dh,timber);
        var doors=new[]{Door(root,"Front door",8.5f,.15f,3,.2f),Door(root,"Rear door",8.5f,27.65f,3,.2f),Door(root,"Parents door",8.3f,17,.15f,2.75f),Door(root,"Children door",11.55f,17,.15f,2.75f)};
        Furnish(root, "dining table", "table", 2.5f, 3.2f, 5.0f, 2.3f, 2.5f);
        Furnish(root, "north bench", "bench", 2.5f, 1.8f, 5.0f, 1.0f, 1.5f);
        Furnish(root, "south bench", "bench", 2.5f, 5.9f, 5.0f, 1.0f, 1.5f);
        Furnish(root, "settle", "bench", 15.5f, 0.5f, 4.0f, 1.7f, 3.0f);
        Furnish(root, "side chest", "chest", 17.5f, 5.0f, 2.0f, 3.0f, 1.8f);
        Furnish(root, "parents bed", "bed", 0.5f, 10.25f, 4.666667f, 6.666667f, 1.8f);
        Furnish(root, "linen chest", "chest", 0.5f, 17.5f, 3.0f, 2.25f, 1.9f);
        Furnish(root, "sons bunk", "bunk", 11.75f, 10.25f, 2.833333f, 6.5f, 5.8f);
        Furnish(root, "daughter bed", "bed", 16.666667f, 10.25f, 2.833333f, 6.5f, 1.8f);
        Furnish(root, "clothes chest", "chest", 17.0f, 17.75f, 2.5f, 2.0f, 1.8f);
        Furnish(root, "hearth", "hearth", 0.5f, 23.5f, 3.0f, 4.0f, 5.5f);
        Furnish(root, "prep counter", "counter", 14.0f, 25.5f, 5.5f, 2.0f, 2.8f);
        Furnish(root, "pantry chest", "chest", 0.5f, 20.0f, 2.0f, 2.0f, 1.8f);
        Furnish(root, "water barrel", "barrel", 17.5f, 20.0f, 2.0f, 2.0f, 3.0f);
        Furnish(root, "stool", "stool", 5.5f, 22.0f, 1.2f, 1.2f, 1.5f);
        var roof=new GameObject("House roof group").transform;roof.SetParent(root,false);
        Roof(roof,"HouseHip",W/2,D/2,W,D,Floor+H,true);
        Cube(root,"Porch deck",new Vector3(W/2,.06f,-.9f),new Vector3(W*.9f,.12f,1.8f),floorMat);
        for(int i=0;i<3;i++)Cube(root,"Porch post",new Vector3(W*(.08f+i*.42f),Floor+H/2,-1.7f),new Vector3(.11f,H,.11f),timber);
        var porch=Cube(roof,"Porch canopy",new Vector3(W/2,Floor+H-.20f,-.95f),new Vector3(W*.94f,.12f,2.05f),roofMat,false);porch.transform.localRotation=Quaternion.Euler(-12,0,0);
        // Barn offset and exact footprint are from the same original world record.
        float bx=W/2+-13.45f,bz=D/2+8.7f,bw=14.22f,bd=8.13f,bh=12*F,by=.12f+0.146566f;
        var barnRoot=new GameObject("Barn").transform;barnRoot.SetParent(root,false);
        Cube(barnRoot,"Barn foundation",new Vector3(bx,by/2,bz),new Vector3(bw,by,bd),stone);
        Cube(barnRoot,"Barn west wall",new Vector3(bx-bw/2+.08f,by+bh/2,bz),new Vector3(.16f,bh,bd),timber);
        Cube(barnRoot,"Barn east wall",new Vector3(bx+bw/2-.08f,by+bh/2,bz),new Vector3(.16f,bh,bd),timber);
        Cube(barnRoot,"Barn rear",new Vector3(bx,by+bh/2,bz+bd/2-.08f),new Vector3(bw,bh,.16f),timber);
        float gap=3.048f, span=(bw-gap)/2;
        for(int sign=-1;sign<=1;sign+=2)Cube(barnRoot,"Barn front panel",new Vector3(bx+sign*(gap/2+span/2),by+bh/2,bz-bd/2+.08f),new Vector3(span,bh,.16f),timber);
        Cube(barnRoot,"Barn header",new Vector3(bx,by+(bh+gap)/2,bz-bd/2+.08f),new Vector3(gap,bh-gap,.16f),timber);
        Roof(barnRoot,"BarnGable",bx,bz,bw,bd,by+bh,false);
        foreach(var door in doors)door.SetActive(false);
        Physics.SyncTransforms();
        var surface=root.gameObject.AddComponent<NavMeshSurface>();
        surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        var sources=new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(root,~0,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
        var settings=NavMesh.GetSettingsByID(0);settings.agentRadius=.22f;settings.agentHeight=1.7f;settings.agentClimb=.25f;settings.overrideVoxelSize=true;settings.voxelSize=.07f;
        var data=NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(new Vector3(-5,1,7),new Vector3(49,8,39)),Vector3.zero,Quaternion.identity);
        if(data==null)throw new Exception("Farm navigation bake returned no data");
        string navPath="Assets/FarmNavMesh.asset";AssetDatabase.DeleteAsset(navPath);AssetDatabase.CreateAsset(data,navPath);surface.navMeshData=data;surface.AddData();
        foreach(var door in doors)door.SetActive(true);
        var camera=new GameObject("Farm Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.48f,.64f,.77f);camera.nearClipPlane=.05f;camera.farClipPlane=100;
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(48,-40,0);sun.shadows=LightShadows.Soft;sun.intensity=1.2f;
        RenderSettings.ambientLight=new Color(.50f,.50f,.50f);
        var player=new GameObject("Farm visitor");player.transform.position=new Vector3(W/2,Floor,-2.6f);
        var agent=player.AddComponent<NavMeshAgent>();agent.radius=.22f;agent.height=1.7f;agent.speed=2.4f;agent.angularSpeed=360;agent.stoppingDistance=.08f;
        var marker=GameObject.CreatePrimitive(PrimitiveType.Capsule);marker.name="Visitor marker";marker.transform.SetParent(player.transform,false);marker.transform.localPosition=new Vector3(0,.85f,0);marker.transform.localScale=new Vector3(.44f,.85f,.44f);UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());marker.GetComponent<Renderer>().sharedMaterial=cloth;
        var lab=new GameObject("Farm Lab Controls").AddComponent<FarmLab>();lab.agent=agent;lab.marker=marker;lab.roof=roof.gameObject;lab.doors=doors;lab.roomPoints=new[]{
            new Vector3(10.0f * SX, .14f, 5.25f * SZ),
            new Vector3(4.375f * SX, .14f, 15.0f * SZ),
            new Vector3(15.625f * SX, .14f, 15.0f * SZ),
            new Vector3(10.0f * SX, .14f, 15.0f * SZ),
            new Vector3(10.0f * SX, .14f, 23.75f * SZ)
        };
        lab.target=new Vector3(W/2,1,D/2);
        if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Farm scene save failed");AssetDatabase.SaveAssets();
    }
}
