using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Splines;
using Unity.Mathematics;
using Unity.Cinemachine;

// Reusable Unity-authored modules: the farm consumes their output, not just the package names.
public static class FarmUnityTools {
    const string Dir="Assets/FarmGenerated";
    static Mesh Persist(Mesh candidate,string name){
        string path=Dir+"/"+name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old==null){AssetDatabase.CreateAsset(candidate,path);return candidate;}
        EditorUtility.CopySerialized(candidate,old);UnityEngine.Object.DestroyImmediate(candidate);return old;
    }
    public static GameObject FenceModule(Material wood){
        // Generate dimensions through ProBuilder, save independent baked meshes for player builds.
        string path=Dir+"/FarmFence.prefab";
        var root=new GameObject("FarmFenceModule");
        try{
            AddProBuilderPart(root.transform,"Post",new Vector3(0,.48f,0),new Vector3(.12f,.96f,.12f),wood);
            AddProBuilderPart(root.transform,"Lower rail",new Vector3(.85f,.35f,0),new Vector3(1.7f,.075f,.08f),wood);
            AddProBuilderPart(root.transform,"Upper rail",new Vector3(.85f,.71f,0),new Vector3(1.7f,.075f,.08f),wood);
            return PrefabUtility.SaveAsPrefabAsset(root,path);
        }finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    static void AddProBuilderPart(Transform parent,string name,Vector3 pos,Vector3 dimensions,Material wood){
        var pb=ShapeGenerator.GenerateCube(PivotLocation.Center,dimensions);
        try{
            pb.ToMesh();pb.Refresh();
            var mesh=Persist(UnityEngine.Object.Instantiate(pb.GetComponent<MeshFilter>().sharedMesh),"PB_"+name.Replace(" ","_"));
            var g=new GameObject(name);g.transform.SetParent(parent,false);g.transform.localPosition=pos;
            g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=wood;
            var c=g.AddComponent<BoxCollider>();c.center=mesh.bounds.center;c.size=mesh.bounds.size;
        }finally{UnityEngine.Object.DestroyImmediate(pb.gameObject);}
    }
    public static SplineContainer MakeTrack(Transform parent,string name,Vector3[] knots,float width,Material earth,Terrain terrain=null){
        var g=new GameObject(name);g.transform.SetParent(parent,false);
        var container=g.AddComponent<SplineContainer>();var spline=new Spline();
        foreach(var p in knots)spline.Add(new BezierKnot(new float3(p.x,p.y,p.z)),TangentMode.AutoSmooth);
        container.Spline=spline;
        const int segments=80;var v=new Vector3[(segments+1)*2];var uv=new Vector2[v.Length];var triangles=new int[segments*6];
        for(int i=0;i<=segments;i++){
            float t=(float)i/segments;Vector3 p=(Vector3)container.EvaluatePosition(t);
            Vector3 a=(Vector3)container.EvaluatePosition(Mathf.Max(0,t-.005f)),b=(Vector3)container.EvaluatePosition(Mathf.Min(1,t+.005f));
            Vector3 side=Vector3.Cross(Vector3.up,(b-a).normalized)*width*.5f;
            Vector3 l=p-side,r=p+side;if(terrain!=null){l.y=FarmTerrainTools.Ground(terrain,l.x,l.z)+.02f;r.y=FarmTerrainTools.Ground(terrain,r.x,r.z)+.02f;}
            v[i*2]=g.transform.InverseTransformPoint(l);v[i*2+1]=g.transform.InverseTransformPoint(r);
            uv[i*2]=new Vector2(0,t*8);uv[i*2+1]=new Vector2(1,t*8);
            if(i==segments)continue;int k=i*6,j=i*2;
            triangles[k]=j;triangles[k+1]=j+2;triangles[k+2]=j+1;triangles[k+3]=j+1;triangles[k+4]=j+2;triangles[k+5]=j+3;
        }
        var mesh=new Mesh{name=name};mesh.vertices=v;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();
        // Ensure the generated road is upward-facing on either spline orientation.
        if(mesh.normals[0].y<0){for(int i=0;i<triangles.Length;i+=3){int temp=triangles[i+1];triangles[i+1]=triangles[i+2];triangles[i+2]=temp;}mesh.triangles=triangles;mesh.RecalculateNormals();}
        mesh=Persist(mesh,"Spline_"+name.Replace(" ","_"));
        g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=earth;
        return container;
    }
    public static CinemachineCamera AddInspectionCamera(Camera output){
        output.gameObject.AddComponent<CinemachineBrain>();
        var g=new GameObject("Cinemachine inspection camera");var v=g.AddComponent<CinemachineCamera>();
        var lens=v.Lens;lens.FieldOfView=50;lens.NearClipPlane=.04f;lens.FarClipPlane=100;v.Lens=lens;
        return v;
    }
}
