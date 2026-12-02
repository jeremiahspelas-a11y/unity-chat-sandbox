using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// TerrainData and LODGroup are real Unity systems. Only the 18 surveyed sample points are source data;
// all terrain between/beyond them is an explicitly interpolated candidate, not recovered original terrain.
public static class FarmTerrainTools {
    const string Dir="Assets/FarmGenerated";
    public const int Resolution=257;
    public static float Interpolate(DetailedFarmBuild.TerrainSample[] samples,float x,float z){
        double total=0,weight=0;
        foreach(var s in samples){double d=(x-s.x)*(x-s.x)+(z-s.z)*(z-s.z);if(d<1e-8)return s.y;double w=1/Math.Pow(d,2);total+=s.y*w;weight+=w;}
        return (float)(total/weight);
    }
    static T Save<T>(T data,string name) where T:UnityEngine.Object {
        string path=Dir+"/"+name+".asset";var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(old==null){AssetDatabase.CreateAsset(data,path);return data;}
        EditorUtility.CopySerialized(data,old);UnityEngine.Object.DestroyImmediate(data);EditorUtility.SetDirty(old);return old;
    }
    public static Terrain Build(Transform parent,DetailedFarmBuild.TerrainSample[] samples){
        if(samples==null||samples.Length!=18)throw new Exception("Expected 18 original terrain samples");
        var td=new TerrainData();td.heightmapResolution=Resolution;td.size=new Vector3(58,1,44);
        Vector3 origin=new Vector3(-34,-.15f,-15);
        var hs=new float[Resolution,Resolution];
        for(int z=0;z<Resolution;z++)for(int x=0;x<Resolution;x++){
            float wx=origin.x+x*td.size.x/(Resolution-1),wz=origin.z+z*td.size.z/(Resolution-1);
            hs[z,x]=Mathf.Clamp01((Interpolate(samples,wx,wz)-origin.y)/td.size.y);
        }
        td.SetHeights(0,0,hs);td.alphamapResolution=64;
        // Small deterministic tiled texture, no external download or expensive grass geometry.
        var tex=new Texture2D(64,64,TextureFormat.RGB24,true);tex.name="Farm terrain grass";
        for(int z=0;z<64;z++)for(int x=0;x<64;x++){float n=Mathf.PerlinNoise(x*.18f,z*.18f)*.55f+Mathf.PerlinNoise(x*.77f+6,z*.77f+13)*.45f;tex.SetPixel(x,z,Color.Lerp(new Color(.26f,.32f,.15f),new Color(.47f,.51f,.27f),n));}
        tex.Apply(true);tex=Save(tex,"FarmGrassTexture");
        var layer=new TerrainLayer{diffuseTexture=tex,tileSize=new Vector2(2.4f,2.4f)};layer=Save(layer,"FarmGrassLayer");td.terrainLayers=new[]{layer};
        td=Save(td,"FarmTerrainData");var g=Terrain.CreateTerrainGameObject(td);g.name="Source sample terrain";g.transform.SetParent(parent,false);g.transform.localPosition=origin;
        var terrain=g.GetComponent<Terrain>();terrain.heightmapPixelError=6;terrain.basemapDistance=45;terrain.drawInstanced=true;terrain.detailObjectDistance=20;
        return terrain;
    }
    public static float Ground(Terrain t,float x,float z)=>t.SampleHeight(new Vector3(x,0,z))+t.transform.position.y;
    public static float MaxSampleError(Terrain t,DetailedFarmBuild.TerrainSample[] samples){
        float e=0;foreach(var s in samples)e=Mathf.Max(e,Mathf.Abs(Ground(t,s.x,s.z)-s.y));return e;
    }
    // Crop models use authored geometry, shared mesh assets and actual distance-driven LOD groups.
    static Mesh CropMesh(bool low){
        var vs=new List<Vector3>();var ts=new List<int>();var cs=new List<Color>();
        int leaves=low?3:7;var c=new Color(.38f,.47f,.19f);
        for(int i=0;i<leaves;i++){
            float a=i*2.399963f,rad=low?.14f:.16f;var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var side=new Vector3(-dir.z,0,dir.x);float ht=.15f+(i%3)*.035f;int k=vs.Count;
            if(low){vs.Add(Vector3.zero);vs.Add(dir*rad+Vector3.up*ht);vs.Add(dir*rad*.5f+side*.06f+Vector3.up*.09f);ts.AddRange(new[]{k,k+1,k+2,k,k+2,k+1});}
            else{vs.Add(Vector3.zero);vs.Add(dir*rad*.48f+side*.055f+Vector3.up*ht*.65f);vs.Add(dir*rad*.48f-side*.055f+Vector3.up*ht*.65f);vs.Add(dir*rad+Vector3.up*ht);vs.Add(dir*rad*.48f+Vector3.up*ht*.80f);ts.AddRange(new[]{k,k+1,k+4,k,k+4,k+2,k+1,k+3,k+4,k+2,k+4,k+3,k+4,k+1,k,k+2,k+4,k,k+4,k+3,k+1,k+3,k+4,k+2});}
            while(cs.Count<vs.Count)cs.Add(c);
        }
        var mesh=new Mesh{name=low?"Crop LOD1":"Crop LOD0"};mesh.SetVertices(vs);mesh.SetTriangles(ts,0);mesh.SetColors(cs);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    public static void PlantGarden(Transform parent,Terrain terrain,Material earth,Material crop,OrlaneSiteRecipe.Garden spec){
        var detailed=Save(CropMesh(false),"FarmCropLOD0");var coarse=Save(CropMesh(true),"FarmCropLOD1");
        var root=new GameObject(spec.id).transform;root.SetParent(parent,false);
        for(int row=0;row<spec.rows;row++){
            float z=spec.firstZ+row*spec.rowSpacing;var bed=GameObject.CreatePrimitive(PrimitiveType.Cube);bed.name="Raised garden bed";bed.transform.SetParent(root,false);
            bed.transform.position=new Vector3(spec.centerX,Ground(terrain,spec.centerX,z)+.045f,z);bed.transform.localScale=new Vector3(spec.bedWidth,.12f,spec.bedDepth);bed.GetComponent<Renderer>().sharedMaterial=earth;
            for(int i=0;i<spec.plantsPerRow;i++){
                float x=spec.centerX-spec.bedWidth*.5f+spec.bedWidth*(i+.5f)/spec.plantsPerRow;var p=new GameObject("Crop "+row+"-"+i);p.transform.SetParent(root,false);p.transform.position=new Vector3(x,Ground(terrain,spec.centerX,z)+.108f,z);p.transform.localRotation=Quaternion.Euler(0,(i*79+row*17)%360,0);
                var rs=new Renderer[2];for(int j=0;j<2;j++){var g=new GameObject("LOD"+j);g.transform.SetParent(p.transform,false);g.AddComponent<MeshFilter>().sharedMesh=j==0?detailed:coarse;rs[j]=g.AddComponent<MeshRenderer>();rs[j].sharedMaterial=crop;}
                var lod=p.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.025f,new[]{rs[0]}),new LOD(.0035f,new[]{rs[1]})});lod.RecalculateBounds();
            }
        }
    }
}
