using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Deterministic, shared material textures; alpha stores local roughness. No external unlicensed scans.
public static class FarmSurfacePipeline {
    const string Dir="Assets/FarmGenerated";
    public static Texture2D TextureFor(string kind){
        string path=Dir+"/surface_"+kind+".asset";
        var existing=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(existing!=null)return existing;
        const int n=128;var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true);tex.name=kind+" tile";tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=2;
        bool stone=kind=="stone",plaster=kind=="plaster"||kind=="limewash",roof=kind=="roof",wood=kind=="wood"||kind=="wall"||kind=="windowtrim"||kind=="shutters";
        for(int y=0;y<n;y++)for(int x=0;x<n;x++){
            float u=x/(float)n,v=y/(float)n;
            // Periodic noise: opposite edges sample the same continuous function, including grain.
            float a=Mathf.Sin(2*Mathf.PI*(u*3+v*2)),b=Mathf.Sin(2*Mathf.PI*(u*11-v*7)),c=Mathf.Sin(2*Mathf.PI*(u*29+v*19));
            float v0=.91f+.035f*a+.028f*b+.015f*c,rough=.9f;
            if(wood){v0=.89f+.065f*Mathf.Sin(2*Mathf.PI*(u*15+.15f*a))+.035f*Mathf.Sin(2*Mathf.PI*(u*31+v*2));rough=.84f;}
            if(stone){v0=.85f+.06f*a+.045f*b+.025f*c;rough=.96f;}
            if(roof){v0=.87f+.055f*a+.04f*b+.025f*c;rough=.92f;}
            if(plaster){v0=.94f+.018f*a+.018f*b+.012f*c;rough=.96f;}
            if(kind=="cloth"){v0=.92f+.035f*Mathf.Sin(2*Mathf.PI*u*32)*Mathf.Sin(2*Mathf.PI*v*32);rough=.98f;}
            if(kind=="iron"){v0=.78f+.07f*b+.045f*c;rough=.69f;}
            if(kind.StartsWith("glass")){v0=.97f;rough=.32f;}
            if(kind=="soot"){v0=.56f+.04f*b;rough=.99f;}
            tex.SetPixel(x,y,new Color(v0,v0,v0,rough));
        }
        tex.Apply(true);AssetDatabase.CreateAsset(tex,path);return tex;
    }
    public static int BakeOcclusion(Transform house,Transform barn){
        var renderers=new List<MeshFilter>();renderers.AddRange(house.GetComponentsInChildren<MeshFilter>());renderers.AddRange(barn.GetComponentsInChildren<MeshFilter>());
        var temporary=new List<MeshCollider>();int count=0;
        // Use real mesh geometry for occlusion, even on roofs that are not navigation collision surfaces.
        try{
            foreach(var mf in renderers)if(mf.sharedMesh!=null&&mf.GetComponentInParent<FarmHinge>()==null&&mf.GetComponent<Collider>()==null){var c=mf.gameObject.AddComponent<MeshCollider>();c.sharedMesh=mf.sharedMesh;temporary.Add(c);}
            Physics.SyncTransforms();
            foreach(var mf in renderers){
                var mesh=mf.sharedMesh;if(mesh==null||mf.GetComponentInParent<FarmHinge>()!=null)continue;
                var v=mesh.vertices;var n=mesh.normals;var colors=mesh.colors;if(n.Length!=v.Length||colors.Length!=v.Length)continue;
                for(int i=0;i<v.Length;i++){
                    Vector3 normal=mf.transform.TransformDirection(n[i]).normalized;
                    if(normal.sqrMagnitude<.5f)continue;
                    Vector3 tangent=Vector3.Cross(normal,Mathf.Abs(normal.y)>.8f?Vector3.right:Vector3.up).normalized,bitangent=Vector3.Cross(normal,tangent);
                    Vector3 p=mf.transform.TransformPoint(v[i])+normal*.035f;
                    int blocked=0;const int rays=8;
                    for(int k=0;k<rays;k++){
                        float a=k*2.39996323f,rad=Mathf.Sqrt((k+.5f)/rays),up=Mathf.Sqrt(1-rad*rad);
                        Vector3 dir=(normal*up+tangent*(Mathf.Cos(a)*rad)+bitangent*(Mathf.Sin(a)*rad)).normalized;
                        if(Physics.Raycast(p,dir,1.2f,~0,QueryTriggerInteraction.Ignore))blocked++;
                    }
                    colors[i].a=Mathf.Lerp(1,.50f,blocked/(float)rays);count++;
                }
                mesh.colors=colors;EditorUtility.SetDirty(mesh);
            }
        }finally{foreach(var c in temporary)UnityEngine.Object.DestroyImmediate(c);Physics.SyncTransforms();}
        return count;
    }
}
