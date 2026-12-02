using System;
using UnityEditor;
using UnityEngine;

// Unity's real TextureImporter handles color space, normal maps, mipmaps and mobile compression.
public static class FarmImportedMaterials {
    public static string Id(string role){
        if(role=="limewash"||role=="plaster")return "Plaster001";
        if(role=="stone")return "Bricks087";
        if(role=="cloth")return "Fabric032";
        if(role=="grass")return "Grass004";
        if(role=="earth")return "Ground066";
        if(role=="roof"||role=="roofridge")return "Planks009";
        if(role=="wood"||role=="wall"||role=="windowtrim"||role=="shutters")return "Planks009";
        return null;
    }
    static Texture2D Map(string id,string map,bool linear,bool normal){
        string path="Assets/FarmGenerated/ImportedPBR/"+id+"_"+map+".jpg";
        var importer=AssetImporter.GetAtPath(path) as TextureImporter;
        if(importer==null)throw new Exception("Missing acquired PBR map "+path);
        var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
        bool changed=importer.textureType!=type||importer.sRGBTexture!=!linear||!importer.mipmapEnabled||importer.wrapMode!=TextureWrapMode.Repeat||importer.filterMode!=FilterMode.Trilinear||importer.maxTextureSize!=512||importer.textureCompression!=TextureImporterCompression.Compressed;
        if(changed){
            importer.textureType=type;importer.sRGBTexture=!linear;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Repeat;
            importer.filterMode=FilterMode.Trilinear;importer.maxTextureSize=512;importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();
        }
        var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(tex==null)throw new Exception("Failed Unity import "+path);return tex;
    }
    public static void Apply(Material m,string role){
        var id=Id(role);if(id==null){m.SetFloat("_ImportedPBR",0);return;}
        m.SetTexture("_BaseMap",Map(id,"Color",false,false));
        m.SetTexture("_RoughnessMap",Map(id,"Roughness",true,false));
        m.SetTexture("_NormalMap",Map(id,"NormalGL",true,true));
        m.SetFloat("_ImportedPBR",1);
    }
    // Native Standard shader for yard and route surfaces. Keep roughness matte; color and normal are acquired maps.
    public static void ApplyStandard(Material m,string role,Vector2 scale){
        var id=Id(role);if(id==null)throw new Exception("Missing finish role "+role);
        // Pipeline-aware: URP/Lit draws _BaseMap/_Smoothness; Built-in Standard draws _MainTex/_Glossiness.
        string color=m.HasProperty("_BaseMap")?"_BaseMap":"_MainTex";
        m.SetTexture(color,Map(id,"Color",false,false));m.SetTextureScale(color,scale);
        m.SetTexture("_BumpMap",Map(id,"NormalGL",true,true));m.SetTextureScale("_BumpMap",scale);m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_BumpScale",role=="grass"?.35f:.55f);m.SetFloat(m.HasProperty("_Smoothness")?"_Smoothness":"_Glossiness",.08f);EditorUtility.SetDirty(m);
    }
    public static void MapGeometry(Mesh mesh,string role){
        if(Id(role)==null)return;
        // Roof skins already carry oriented eave-to-ridge UVs from the original generator.
        if(role=="roof"){mesh.RecalculateTangents();return;}
        var v=mesh.vertices;var n=mesh.normals;var uv=new Vector2[v.Length];
        for(int i=0;i<v.Length;i++){
            var a=new Vector3(Mathf.Abs(n[i].x),Mathf.Abs(n[i].y),Mathf.Abs(n[i].z));
            uv[i]=a.y>Mathf.Max(a.x,a.z)?new Vector2(v[i].x,v[i].z):a.x>a.z?new Vector2(v[i].z,v[i].y):new Vector2(v[i].x,v[i].y);
            uv[i]*=role=="cloth"?4f:.65f;
        }
        mesh.uv=uv;mesh.RecalculateTangents();
    }
}
