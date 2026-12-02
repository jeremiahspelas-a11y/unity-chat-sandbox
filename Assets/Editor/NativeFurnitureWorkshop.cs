using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;

public static class NativeFurnitureWorkshop {
 const string Dir="Assets/NativeFurnitureGenerated";
 static Material timber,linen,iron,stone;
 static Material Surface(string name,Color tint,bool grain){
  var shader=Shader.Find(GraphicsSettings.currentRenderPipeline==null?"Standard":"Universal Render Pipeline/Lit");
  if(shader==null)throw new Exception("Native material shader missing");
  var m=new Material(shader){name=name,color=tint};
  if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.13f);
  if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",.13f);
  if(grain){var tex=new Texture2D(128,128,TextureFormat.RGBA32,true){name=name+" texture",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
   var data=new Color32[128*128];var rng=new System.Random(47);
   for(int y=0;y<128;y++)for(int x=0;x<128;x++){float a=.76f+.09f*Mathf.Sin(x*.49f+3*Mathf.Sin(y*.055f))+.13f*(float)rng.NextDouble();byte v=(byte)(Mathf.Clamp01(a)*255);data[y*128+x]=new Color32(v,v,v,255);}
   tex.SetPixels32(data);tex.Apply(true);AssetDatabase.CreateAsset(tex,Dir+"/"+name+"-texture.asset");m.mainTexture=tex;}
  AssetDatabase.CreateAsset(m,Dir+"/"+name+".mat");return m;
 }
 static GameObject Group(string name,Transform p){var o=new GameObject(name);if(p!=null)o.transform.SetParent(p,false);return o;}
 static GameObject Box(Transform p,string name,Vector3 pos,Vector3 size,Material mat){
  var pb=ShapeGenerator.GenerateCube(PivotLocation.Center,size);var o=pb.gameObject;o.name=name;o.transform.SetParent(p,false);o.transform.localPosition=pos;
  pb.ToMesh();pb.Refresh();o.GetComponent<MeshRenderer>().sharedMaterial=mat;
  var mesh=UnityEngine.Object.Instantiate(o.GetComponent<MeshFilter>().sharedMesh);mesh.name=name;
  AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Dir+"/"+name+".asset"));o.GetComponent<MeshFilter>().sharedMesh=mesh;
  return o;
 }
 static void B(Transform p,string n,float x,float y,float z,float w,float h,float d,Material m){Box(p,n,new Vector3(x,y,z),new Vector3(w,h,d),m);}
 static void Lathe(Transform p,string name,Vector2[] profile,Material m){const int N=24;var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();for(int j=0;j<profile.Length;j++)for(int i=0;i<=N;i++){float a=i*2*Mathf.PI/N;v.Add(new Vector3(profile[j].x*Mathf.Cos(a),profile[j].y,profile[j].x*Mathf.Sin(a)));uv.Add(new Vector2((float)i/N,(float)j/(profile.Length-1)));}for(int j=0;j<profile.Length-1;j++)for(int i=0;i<N;i++){int a=j*(N+1)+i;t.AddRange(new[]{a,a+N+1,a+N+2,a,a+N+2,a+1});}var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,AssetDatabase.GenerateUniqueAssetPath(Dir+"/"+name+".asset"));var o=Group(name,p);o.AddComponent<MeshFilter>().sharedMesh=mesh;o.AddComponent<MeshRenderer>().sharedMaterial=m;}
 static GameObject Bench(){var g=Group("Rest platform",null);for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2)B(g.transform,"leg",x*.36f,.17f,z*.87f,.075f,.34f,.075f,timber);B(g.transform,"frame",0,.30f,0,.85f,.10f,1.90f,timber);B(g.transform,"mattress",0,.41f,0,.79f,.12f,1.83f,linen);B(g.transform,"pillow",0,.49f,-.64f,.45f,.10f,.28f,linen);return g;}
 static GameObject Shelf(){var g=Group("Pantry shelf",null);for(int x=-1;x<=1;x+=2)B(g.transform,"upright",x*.54f,.82f,0,.06f,1.64f,.38f,timber);foreach(float y in new[]{.10f,.52f,.94f,1.36f,1.61f})B(g.transform,"shelf",0,y,0,1.14f,.05f,.38f,timber);return g;}
 static GameObject Cask(){var g=Group("Water cask",null);Lathe(g.transform,"stave body",new[]{new Vector2(.22f,0),new Vector2(.25f,.06f),new Vector2(.29f,.35f),new Vector2(.25f,.65f),new Vector2(.22f,.72f),new Vector2(0,.72f)},timber);foreach(var a in new[]{new Vector2(.26f,.11f),new Vector2(.295f,.35f),new Vector2(.26f,.61f)})Lathe(g.transform,"hoop",new[]{new Vector2(a.x,a.y-.024f),new Vector2(a.x,a.y+.024f)},iron);return g;}
 static GameObject Hearth(){var g=Group("Cooking hearth",null);B(g.transform,"slab",0,.07f,0,1.15f,.14f,.86f,stone);B(g.transform,"back",0,.68f,-.34f,1.15f,1.36f,.18f,stone);foreach(int s in new[]{-1,1})B(g.transform,"cheek",s*.47f,.44f,0,.21f,.88f,.84f,stone);B(g.transform,"lintel",0,1.08f,0,1.15f,.40f,.84f,stone);var pot=Group("iron pot",g.transform);pot.transform.localPosition=new Vector3(0,.17f,0);Lathe(pot.transform,"pot",new[]{new Vector2(.10f,0),new Vector2(.20f,.10f),new Vector2(.19f,.24f),new Vector2(.17f,.24f),new Vector2(.17f,.09f),new Vector2(.08f,.02f)},iron);return g;}
 public static void Build(){
  if(AssetDatabase.IsValidFolder(Dir))AssetDatabase.DeleteAsset(Dir);AssetDatabase.CreateFolder("Assets","NativeFurnitureGenerated");
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  timber=Surface("Timber",new Color(.52f,.36f,.22f),true);linen=Surface("Linen",new Color(.75f,.69f,.56f),true);iron=Surface("Iron",new Color(.24f,.25f,.24f),false);stone=Surface("Stone",new Color(.54f,.52f,.48f),true);
  var objects=new[]{Bench(),Shelf(),Cask(),Hearth()};int renderers=0;
  for(int i=0;i<objects.Length;i++){var o=objects[i];o.transform.position=new Vector3((i-1.5f)*2.1f,0,0);var rs=o.GetComponentsInChildren<MeshRenderer>();renderers+=rs.Length;foreach(var r in rs){if(r.sharedMaterial==null||r.sharedMaterial.shader==null||!r.sharedMaterial.shader.isSupported)throw new Exception("Unsupported material on "+r.name);var f=r.GetComponent<MeshFilter>();if(f==null||f.sharedMesh==null||f.sharedMesh.vertexCount==0)throw new Exception("Missing mesh");}var prefab=PrefabUtility.SaveAsPrefabAsset(o,Dir+"/"+o.name+".prefab");if(prefab==null)throw new Exception("Prefab failed");}
  var stage=Group("Stage",null);B(stage.transform,"floor",0,-.10f,0,10,.20f,5,stone);
  var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(48,-35,0);sun.intensity=1.4f;sun.shadows=LightShadows.Soft;
  RenderSettings.ambientLight=new Color(.58f,.58f,.58f);
  var camera=new GameObject("Camera").AddComponent<Camera>();camera.tag="MainCamera";camera.transform.position=new Vector3(6,5,-9);camera.transform.LookAt(new Vector3(0,.65f,0));camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.63f,.74f,.80f);
  camera.gameObject.AddComponent<NativeFurnitureOrbit>();
  string scenePath=Dir+"/Workshop.unity";if(!EditorSceneManager.SaveScene(scene,scenePath))throw new Exception("Save failed");AssetDatabase.SaveAssets();
  Directory.CreateDirectory("artifacts");AssetDatabase.ExportPackage(Dir,"artifacts/native-furniture.unitypackage",ExportPackageOptions.Recurse);
  PlayerSettings.WebGL.compressionFormat=WebGLCompressionFormat.Gzip;PlayerSettings.WebGL.decompressionFallback=true;
  var report=BuildPipeline.BuildPlayer(new[]{scenePath},"artifacts/webgl",BuildTarget.WebGL,BuildOptions.None);if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Native WebGL build failed");
  File.WriteAllText("artifacts/native-workshop.json","{\"engine\":\""+Application.unityVersion+"\",\"prefabs\":4,\"meshRenderers\":"+renderers+",\"build\":\"success\"}");
 }
}