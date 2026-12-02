using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Native Unity Mesh assets, generated from the actual source hearth position.
public static class FarmChimneyBuilder {
    public const float ClearFlue=.30f, StackWidth=.62f;
    struct V {
        public Vector3 p,n;public Vector2 uv;public Color c;
        public V(Vector3 p,Vector3 n,Vector2 uv,Color c){this.p=p;this.n=n;this.uv=uv;this.c=c;}
        public static V Mix(V a,V b,float t)=>new V(Vector3.Lerp(a.p,b.p,t),Vector3.Lerp(a.n,b.n,t).normalized,Vector2.Lerp(a.uv,b.uv,t),Color.Lerp(a.c,b.c,t));
    }
    static List<V> Clip(List<V> input,int axis,float limit,bool greater){
        var output=new List<V>();if(input.Count==0)return output;
        V a=input[input.Count-1];float da=(a.p[axis]-limit)*(greater?1:-1);
        foreach(var b in input){float db=(b.p[axis]-limit)*(greater?1:-1);bool ai=da>=0,bi=db>=0;
            if(ai!=bi)output.Add(V.Mix(a,b,da/(da-db)));
            if(bi)output.Add(b);a=b;da=db;
        }return output;
    }
    static int Cut(MeshFilter mf,float x,float z){
        var mesh=mf.sharedMesh;var p=mesh.vertices;var n=mesh.normals;var u=mesh.uv;var c=mesh.colors;var ix=mesh.triangles;
        var vs=new List<Vector3>();var ns=new List<Vector3>();var us=new List<Vector2>();var cs=new List<Color>();var ts=new List<int>();int cuts=0;float h=ClearFlue*.5f+.005f;
        void Emit(List<V> poly){for(int i=1;i<poly.Count-1;i++){
            if(Vector3.Cross(poly[i].p-poly[0].p,poly[i+1].p-poly[0].p).sqrMagnitude<1e-12f)continue;
            foreach(var v in new[]{poly[0],poly[i],poly[i+1]}){ts.Add(vs.Count);vs.Add(v.p);ns.Add(v.n);us.Add(v.uv);cs.Add(v.c);}
        }}
        for(int i=0;i<ix.Length;i+=3){
            var tri=new List<V>();for(int j=0;j<3;j++){int k=ix[i+j];tri.Add(new V(p[k],n[k],u[k],c[k]));}
            var mid=Clip(Clip(tri,0,x-h,true),0,x+h,false);
            if(Clip(Clip(mid,2,z-h,true),2,z+h,false).Count<3){Emit(tri);continue;}
            cuts++;Emit(Clip(tri,0,x-h,false));Emit(Clip(tri,0,x+h,true));Emit(Clip(mid,2,z-h,false));Emit(Clip(mid,2,z+h,true));
        }
        if(cuts==0)return 0;
        mesh.Clear();mesh.SetVertices(vs);mesh.SetNormals(ns);mesh.SetUVs(0,us);mesh.SetColors(cs);mesh.SetTriangles(ts,0);mesh.RecalculateTangents();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
        var col=mf.GetComponent<MeshCollider>();if(col!=null){col.sharedMesh=null;col.sharedMesh=mesh;}return cuts;
    }
    static Vector3[] Ring(float x,float z,float y,float w,float d)=>new[]{new Vector3(x-w/2,y,z-d/2),new Vector3(x+w/2,y,z-d/2),new Vector3(x+w/2,y,z+d/2),new Vector3(x-w/2,y,z+d/2)};
    static void Hollow(Transform parent,string name,float x,float z,float y0,float y1,float w0,float d0,float w1,float d1,float iw0,float id0,float iw1,float id1,Material mat){
        var v=new List<Vector3>();var t=new List<int>();var uv=new List<Vector2>();var colors=new List<Color>();
        var a=Ring(x,z,y0,w0,d0);var b=Ring(x,z,y1,w1,d1);var c=Ring(x,z,y0,iw0,id0);var d=Ring(x,z,y1,iw1,id1);
        void Quad(Vector3 p,Vector3 q,Vector3 r,Vector3 s){
            int k=v.Count;v.AddRange(new[]{p,q,r,s});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
            for(int i=0;i<4;i++)colors.Add(new Color(.45f,.425f,.38f,1));t.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        for(int i=0;i<4;i++){int j=(i+1)%4;Quad(a[i],a[j],b[j],b[i]);Quad(c[j],c[i],d[i],d[j]);Quad(a[j],a[i],c[i],c[j]);Quad(b[i],b[j],d[j],d[i]);}
        var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetColors(colors);mesh.SetTriangles(t,0);mesh.RecalculateNormals();FarmImportedMaterials.MapGeometry(mesh,"stone");mesh.RecalculateBounds();
        string path="Assets/FarmGenerated/"+name.Replace(" ","_")+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;EditorUtility.SetDirty(old);}
        var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;g.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    public static int Build(DetailedFarmBuild.Data data,Transform house,Transform roof,Material stone){
        var h=data.hearth;if(h==null||h.width<.5f||h.depth<.5f)throw new Exception("Missing source hearth");
        float top=0;var roofs=roof.GetComponentsInChildren<MeshFilter>();
        foreach(var mf in roofs)top=Mathf.Max(top,mf.sharedMesh.bounds.max.y);
        int cuts=0;foreach(var mf in roofs)cuts+=Cut(mf,h.x,h.z);
        if(cuts==0||top<h.floor+h.height)throw new Exception("Hearth roof penetration missing");
        float bottom=h.floor+h.height*.52f,neck=h.floor+h.height+.30f,stackTop=top+.65f;
        Hollow(house,"Hearth smoke hood",h.x,h.z,bottom,neck,h.width,h.depth,StackWidth,StackWidth,h.width-.28f,h.depth-.28f,ClearFlue,ClearFlue,stone);
        Hollow(house,"Hearth chimney flue",h.x,h.z,neck,stackTop,StackWidth,StackWidth,StackWidth,StackWidth,ClearFlue,ClearFlue,ClearFlue,ClearFlue,stone);
        Hollow(house,"Hearth chimney crown",h.x,h.z,stackTop,stackTop+.105f,.79f,.79f,.79f,.79f,ClearFlue,ClearFlue,ClearFlue,ClearFlue,stone);
        return cuts;
    }
}
