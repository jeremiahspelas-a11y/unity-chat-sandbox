using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public static class DetailedFarmBuild {
    [Serializable] public class Part { public string name,kind; public float[] positions,normals,colors,uv;public int[] indices;public int pieces; }
    [Serializable] public class Door { public string name;public float[] pivot;public float closed,open; }
    [Serializable] public class Room {public string name;public float[] point;}
    [Serializable] public class TerrainSample { public float x,y,z; }
    [Serializable] public class StackRecord {public float x,z,height,top;}
    [Serializable] public class Historical {public string wallFinish,wallConstruction,roofStructure;public int limewashPatches;public float[] hearthCenter;public StackRecord[] stacks;public float nearestStackDistance;public bool flueVerified;}
    [Serializable] public class Data {public Historical historical;public OrlaneSiteRecipe site;public TerrainSample[] terrainSamples;public string sourceCommit,sourceBlob; public float houseWidth,houseDepth,barnWidth,barnDepth,houseFloor;public int originalHousePieces,originalBarnPieces,retainedHousePieces,windowApertures,furnishingRecords;public Part[] parts;public Door[] doors;public Room[] rooms;}
    const string Generated="Assets/FarmGenerated";
    public static Data LoadData(){var d=JsonUtility.FromJson<Data>(File.ReadAllText(Generated+"/source.json"));if(d==null||d.parts==null||d.parts.Length<10)throw new Exception("Original mesh export missing");return d;}
    static Dictionary<string,Material> mats=new Dictionary<string,Material>();
    static Vector3 V(float[] a,int i=0)=>new Vector3(a[i],a[i+1],a[i+2]);
    static Material Mat(string kind){
        if(mats.TryGetValue(kind,out var m)&&m!=null)return m;
        var shader=Shader.Find("Orlane/SourceSurface");if(shader==null)throw new Exception("SourceSurface shader missing");
        string path=Generated+"/mat_"+kind+".mat";m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(shader);AssetDatabase.CreateAsset(m,path);}m.shader=shader;
        float style=kind=="roof"?2:kind=="stone"?3:kind=="cloth"?4:kind=="iron"?5:kind.StartsWith("glass")?6:kind=="straw"?7:kind=="plaster"?8:kind=="limewash"?9:kind=="soot"?10:1;
        m.SetFloat("_Style",style);m.SetFloat("_Glossiness",kind.StartsWith("glass")?.65f:.12f);m.enableInstancing=true;EditorUtility.SetDirty(m);mats[kind]=m;return m;
    }
    static Material Plain(string name,Color c){
        string path=Generated+"/plain_"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null){m=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}m.color=c;m.SetFloat("_Glossiness",.08f);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
    }
    static GameObject Cube(Transform r,string name,Vector3 pos,Vector3 size,Material mat,bool collision=true){
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(r,false);g.transform.localPosition=pos;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;
        if(!collision)UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());return g;
    }
    static GameObject MakePart(Part p,Transform parent,bool collision){
        int n=p.positions.Length/3;var vs=new Vector3[n];var ns=new Vector3[n];var cs=new Color[n];var uv=new Vector2[n];
        for(int i=0;i<n;i++){vs[i]=V(p.positions,i*3);ns[i]=V(p.normals,i*3);cs[i]=new Color(p.colors[i*3],p.colors[i*3+1],p.colors[i*3+2],1);uv[i]=new Vector2(p.uv[i*2],p.uv[i*2+1]);}
        var mesh=new Mesh{name=p.name};if(n>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices=vs;mesh.normals=ns;mesh.colors=cs;mesh.uv=uv;mesh.triangles=p.indices;mesh.RecalculateBounds();
        string path=Generated+"/"+p.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}
        var g=new GameObject(p.name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=Mat(p.kind);
        if(collision)g.AddComponent<MeshCollider>().sharedMesh=mesh;
        return g;
    }
    static Transform Group(Transform r,string n){var g=new GameObject(n);g.transform.SetParent(r,false);return g.transform;}
    public static void PrepareScene(){
        mats.Clear();var d=LoadData();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("Twaine original-source farm").transform;var house=Group(root,"Farmhouse");var roof=Group(house,"House roof cutaway");var interior=Group(house,"Furnished interior");var barn=Group(root,"Barn");
        var ground=Plain("grass",new Color(.30f,.39f,.22f));var earth=Plain("earth",new Color(.38f,.29f,.19f));var wood=Plain("fence",new Color(.28f,.18f,.09f));var crop=Plain("crop",new Color(.45f,.50f,.20f));
        var terrain=FarmTerrainTools.Build(root,d.terrainSamples);
        // Yard dressing is reconstructed, not claimed as original terrain geometry.
        if(d.site==null||d.site.budgets==null)throw new Exception("Missing validated site recipe");
        foreach(var track in d.site.tracks)FarmUnityTools.MakeTrack(root,track.id,Array.ConvertAll(track.points,p=>p.Vector),track.width,earth,terrain);
        if(d.site.fences.Length>0){
            var prefab=FarmUnityTools.FenceModule(wood);
            foreach(var fence in d.site.fences){
                Vector3 from=OrlaneSiteRecipe.V(fence.start),to=OrlaneSiteRecipe.V(fence.end),step=(to-from)/fence.segments;
                for(int i=0;i<fence.segments;i++){
                    var segment=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);segment.name=fence.id+" "+i;
                    Vector3 p=from+step*i;p.y=FarmTerrainTools.Ground(terrain,p.x,p.z);segment.transform.localPosition=p;
                    segment.transform.localRotation=Quaternion.Euler(0,-Mathf.Atan2(step.z,step.x)*Mathf.Rad2Deg,0);
                    segment.transform.localScale=new Vector3(step.magnitude/1.7f,1,1);
                }
                Cube(root,fence.id+" terminal post",new Vector3(to.x,FarmTerrainTools.Ground(terrain,to.x,to.z)+.48f,to.z),new Vector3(.12f,.96f,.12f),wood);
            }
        }
        foreach(var garden in d.site.gardens)FarmTerrainTools.PlantGarden(root,terrain,earth,crop,garden);
        var pivots=new Dictionary<string,FarmHinge>();var doorObjects=new List<GameObject>();
        foreach(var door in d.doors){var p=Group(door.name.StartsWith("barn")?barn:house,door.name);p.localPosition=V(door.pivot);var hinge=p.gameObject.AddComponent<FarmHinge>();hinge.closedAngle=door.closed;hinge.openAngle=door.open;pivots[door.name]=hinge;doorObjects.Add(p.gameObject);}
        foreach(var part in d.parts){
            FarmHinge hinge=null;foreach(var pair in pivots)if(part.name.StartsWith(pair.Key+"_")){hinge=pair.Value;break;}
            if(hinge!=null){MakePart(part,hinge.transform,false);continue;}
            bool isRoof=part.name.StartsWith("house_roof_"),isInterior=part.name.StartsWith("interior_"),isBarn=part.name.StartsWith("barn_");
            MakePart(part,isRoof?roof:isInterior?interior:isBarn?barn:house,!isRoof);
        }
        foreach(var pair in pivots){
            var h=pair.Value;var bnd=new Bounds();bool first=true;
            foreach(var mf in h.GetComponentsInChildren<MeshFilter>()){if(first){bnd=mf.sharedMesh.bounds;first=false;}else bnd.Encapsulate(mf.sharedMesh.bounds);}
            var c=h.gameObject.AddComponent<BoxCollider>();c.center=bnd.center;c.size=Vector3.Max(bnd.size,new Vector3(.04f,.04f,.04f));
            var ob=h.gameObject.AddComponent<NavMeshObstacle>();ob.center=c.center;ob.size=c.size;ob.carving=true;h.SetOpen(false);h.gameObject.SetActive(false);
        }
        // Connect the elevated original plinth to the yard with real, collidable wooden approaches.
        // Align with the original door pivots rather than the nominal centre of the house.
        foreach(var door in d.doors){
            if(!door.name.StartsWith("source-door-"))continue;
            var pivot=V(door.pivot);
            bool north=door.name.EndsWith("north");
            float sign=north?-1f:1f;
            float wallZ=north?0f:d.houseDepth;
            float x=pivot.x+.455f;
            float top=d.houseFloor-.015f;
            float deck=north?1.83f:.28f;
            float nearGround=FarmTerrainTools.Ground(terrain,x,wallZ+sign*3.5f);
            float rise=Mathf.Max(.02f,top-nearGround);
            float run=Mathf.Max(1.8f,rise/Mathf.Tan(18f*Mathf.Deg2Rad));
            float near=wallZ+sign*deck;
            // Cover the approach and threshold with a level deck; the original porch stays visible.
            Cube(root,door.name+" threshold approach",new Vector3(x,top-.06f,wallZ+sign*(deck*.5f)),new Vector3(1.04f,.12f,deck+.12f),wood);
            var ramp=Cube(root,door.name+" timber access ramp",new Vector3(x,(top+nearGround)*.5f-.055f,near+sign*run*.5f),new Vector3(1.04f,.11f,Mathf.Sqrt(run*run+rise*rise)),wood);
            ramp.transform.localRotation=Quaternion.Euler(sign*Mathf.Atan2(rise,run)*Mathf.Rad2Deg,0,0);
            // Supporting posts under the ramp are visible construction, not navigation shortcuts.
            for(int side=-1;side<=1;side+=2){Cube(root,"Approach support",new Vector3(x+side*.40f,top*.20f,near+sign*run*.45f),new Vector3(.10f,top*.4f,.10f),wood);}
        }
        Physics.SyncTransforms();
        var surface=root.gameObject.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
        var sources=new List<NavMeshBuildSource>();NavMeshBuilder.CollectSources(root,~0,NavMeshCollectGeometry.PhysicsColliders,0,new List<NavMeshBuildMarkup>(),sources);
        var settings=NavMesh.GetSettingsByID(0);settings.agentRadius=.19f;settings.agentHeight=1.6f;settings.agentClimb=.26f;settings.agentSlope=40f;settings.minRegionArea=.05f;settings.overrideVoxelSize=true;settings.voxelSize=.045f;
        var nav=NavMeshBuilder.BuildNavMeshData(settings,sources,new Bounds(new Vector3(-5,1.5f,7),new Vector3(58,11,44)),Vector3.zero,Quaternion.identity);
        if(nav==null)throw new Exception("Detailed farm NavMesh missing");
        string navPath=Generated+"/nav.asset";AssetDatabase.DeleteAsset(navPath);AssetDatabase.CreateAsset(nav,navPath);surface.navMeshData=nav;surface.AddData();
        // Measure the unobstructed baked routes before enabling any door carving obstacles.
        var camera=new GameObject("Farm Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.61f,.73f,.81f);camera.nearClipPlane=.04f;camera.farClipPlane=100;
        var sun=new GameObject("Late morning sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(42,-42,0);sun.color=new Color(1,.92f,.78f);sun.intensity=1.25f;sun.shadows=LightShadows.Soft;RenderSettings.sun=sun;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.57f,.63f,.70f);RenderSettings.ambientEquatorColor=new Color(.39f,.39f,.34f);RenderSettings.ambientGroundColor=new Color(.23f,.21f,.18f);
        var hearth=new GameObject("Hearth glow").AddComponent<Light>();hearth.type=LightType.Point;hearth.color=new Color(1,.49f,.18f);hearth.range=3.5f;hearth.intensity=.8f;hearth.transform.position=new Vector3(1.0f,d.houseFloor+.6f,7.5f);
        var player=new GameObject("Farm visitor");player.transform.position=new Vector3(3.05f,FarmTerrainTools.Ground(terrain,3.05f,-3.2f),-3.2f);var agent=player.AddComponent<NavMeshAgent>();agent.radius=.19f;agent.height=1.6f;agent.speed=2.4f;agent.stoppingDistance=.08f;
        var marker=GameObject.CreatePrimitive(PrimitiveType.Capsule);marker.transform.SetParent(player.transform,false);marker.transform.localPosition=new Vector3(0,.8f,0);marker.transform.localScale=new Vector3(.38f,.8f,.38f);UnityEngine.Object.DestroyImmediate(marker.GetComponent<Collider>());marker.GetComponent<Renderer>().sharedMaterial=Plain("visitor",new Color(.48f,.30f,.17f));
        var lab=new GameObject("Farm Lab Controls").AddComponent<FarmLab>();lab.inspectionCamera=FarmUnityTools.AddInspectionCamera(camera);lab.lighting=FarmAssetLibrary.Lighting(root,sun,hearth,camera,d.site.props);lab.agent=agent;lab.marker=marker;lab.roof=roof.gameObject;lab.doors=doorObjects.ToArray();lab.roomPoints=Array.ConvertAll(d.rooms,r=>V(r.point));lab.target=new Vector3(3.05f,1.6f,4.165f);
        FarmInspectionViews.Configure(lab,d,terrain);
        RecordMetrics(d,root,lab,terrain);
        if(!EditorSceneManager.SaveScene(scene,FarmBuild.ScenePath))throw new Exception("Detailed scene save failed");
        AssetDatabase.SaveAssets();Debug.Log("ORLANE_DETAILED_MESH_READY source="+d.sourceBlob+" parts="+d.parts.Length+" doors="+d.doors.Length);
    }
    [Serializable] class RoomMetric {public string name;public bool sampled,reachable;public float pathMeters;public Vector3 sampledPoint;public string pathStatus;}
    [Serializable] class Metrics {
        public string sourceCommit,sourceBlob,siteId;
        public Historical historical;
        public int triangleBudget,buildByteBudget;
        public float minimumReachableRoomFraction;
        public bool requireBrowser;
        public float houseWidth,houseDepth,barnWidth,barnDepth;
        public int originalHousePieces,retainedHousePieces,originalBarnPieces,windowApertures,furnishingRecords,meshGroups,vertices,triangles,sourcePieces,hingedDoors,rooms,reachableRooms,renderers,colliders;
        public int terrainSamples,terrainResolution,cropLodGroups,importedLanternInstances,importedLanternMeshInstances,importedLanternUniqueMeshes; public float terrainSampleMaxError; public RoomMetric[] routes;
    }
    static void RecordMetrics(Data d,Transform root,FarmLab lab,Terrain terrain){
        var m=new Metrics{sourceCommit=d.sourceCommit,sourceBlob=d.sourceBlob,houseWidth=d.houseWidth,houseDepth=d.houseDepth,barnWidth=d.barnWidth,barnDepth=d.barnDepth,originalHousePieces=d.originalHousePieces,retainedHousePieces=d.retainedHousePieces,originalBarnPieces=d.originalBarnPieces,windowApertures=d.windowApertures,furnishingRecords=d.furnishingRecords,meshGroups=d.parts.Length,hingedDoors=d.doors.Length,rooms=d.rooms.Length,renderers=root.GetComponentsInChildren<Renderer>().Length,colliders=root.GetComponentsInChildren<Collider>().Length};
        m.historical=d.historical;m.siteId=d.site.siteId;m.triangleBudget=d.site.budgets.maxSourceTriangles;m.buildByteBudget=d.site.budgets.maxBuildBytes;m.minimumReachableRoomFraction=d.site.budgets.minimumReachableRoomFraction;m.requireBrowser=d.site.budgets.requireBrowser;
        m.terrainSamples=d.terrainSamples.Length;m.terrainResolution=terrain.terrainData.heightmapResolution;m.terrainSampleMaxError=FarmTerrainTools.MaxSampleError(terrain,d.terrainSamples);m.cropLodGroups=root.GetComponentsInChildren<LODGroup>().Length;
        var lampMeshes=new HashSet<Mesh>();foreach(var lamp in lab.lighting.lamps){m.importedLanternInstances++;foreach(var mf in lamp.transform.parent.GetComponentsInChildren<MeshFilter>()){m.importedLanternMeshInstances++;lampMeshes.Add(mf.sharedMesh);}}m.importedLanternUniqueMeshes=lampMeshes.Count;
        foreach(var p in d.parts){m.vertices+=p.positions.Length/3;m.triangles+=p.indices.Length/3;m.sourcePieces+=p.pieces;}
        // Static baked routes with doors inactive: diagnostics, not live traversal certification.
        foreach(var door in lab.doors)door.SetActive(false);
        Physics.SyncTransforms();
        var routes=new List<RoomMetric>();
        bool hasStart=NavMesh.SamplePosition(lab.agent.transform.position,out var start,1.0f,NavMesh.AllAreas);
        foreach(var room in d.rooms){
            var point=V(room.point);var route=new RoomMetric{name=room.name};
            route.sampled=NavMesh.SamplePosition(point,out var end,.65f,NavMesh.AllAreas)&&Mathf.Abs(end.position.y-d.houseFloor)<.25f;
            route.sampledPoint=end.position;
            if(hasStart&&route.sampled){
                var path=new NavMeshPath();
                route.reachable=NavMesh.CalculatePath(start.position,end.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
                route.pathStatus=path.status.ToString();
                if(route.reachable){m.reachableRooms++;for(int i=1;i<path.corners.Length;i++)route.pathMeters+=Vector3.Distance(path.corners[i-1],path.corners[i]);}
            }
            routes.Add(route);
        }
        m.routes=routes.ToArray();
        foreach(var door in lab.doors)door.SetActive(true);
        var output=Environment.GetEnvironmentVariable("OUT");
        if(string.IsNullOrEmpty(output))output="artifacts";
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output,"farm-metrics.json"),JsonUtility.ToJson(m,true));
        Debug.Log("ORLANE_FARM_METRICS triangles="+m.triangles+" rooms="+m.reachableRooms+"/"+m.rooms);
    }

}
