using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// glTFast's registered ScriptedImporter converts the GLB into native Unity assets.
// Import once, instance the same imported mesh/material assets in multiple rooms.
public static class FarmAssetLibrary {
    public const string LanternPath="Assets/FarmGenerated/Lantern.glb";
    public static GameObject ImportLantern(){
        AssetDatabase.ImportAsset(LanternPath,ImportAssetOptions.ForceSynchronousImport);
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(LanternPath);
        if(model==null||model.GetComponentsInChildren<MeshFilter>(true).Length==0)throw new Exception("glTFast lantern import did not produce a mesh");
        if(!model.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Any(m=>m!=null&&(m.mainTexture!=null||m.GetTexturePropertyNames().Any(n=>m.GetTexture(n)!=null))))throw new Exception("Lantern texture import missing");
        return model;
    }
    public static Light PlaceLantern(GameObject model,Transform parent,string name,Vector3 basePosition,float height){
        var holder=new GameObject(name);holder.transform.SetParent(parent,false);holder.transform.localPosition=basePosition;
        var visual=UnityEngine.Object.Instantiate(model,holder.transform);visual.name="Imported lantern visual";visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;visual.transform.localScale=Vector3.one;
        var renderers=visual.GetComponentsInChildren<Renderer>();
        var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
        if(bounds.size.y<.0001f)throw new Exception("Invalid lantern bounds");
        float scale=height/bounds.size.y;visual.transform.localScale=Vector3.one*scale;
        Vector3 offset=new Vector3(bounds.center.x-holder.transform.position.x,bounds.min.y-holder.transform.position.y,bounds.center.z-holder.transform.position.z);
        visual.transform.localPosition=-offset*scale;
        var lamp=new GameObject("Warm lamp light").AddComponent<Light>();lamp.transform.SetParent(holder.transform,false);lamp.transform.localPosition=new Vector3(0,height*.62f,0);
        lamp.type=LightType.Point;lamp.color=new Color(1f,.63f,.28f);lamp.range=2.9f;lamp.intensity=.85f;lamp.shadows=LightShadows.None;lamp.enabled=false;
        return lamp;
    }
    public static FarmLighting Lighting(Transform parent,Light sun,Light hearth,Camera camera,float floor){
        var model=ImportLantern();var controller=new GameObject("Farm lighting").AddComponent<FarmLighting>();controller.transform.SetParent(parent,false);
        // Source plan: dining table centre (5ft, 4.35ft), counter centre (16.75ft,26.5ft).
        controller.lamps=new[]{PlaceLantern(model,parent,"Dining table lantern",new Vector3(1.525f,floor+.762f,1.294f),.29f),PlaceLantern(model,parent,"Kitchen counter lantern",new Vector3(5.109f,floor+.8534f,7.884f),.30f)};
        controller.sun=sun;controller.hearth=hearth;controller.output=camera;
        string path="Assets/FarmGenerated/FarmSky.mat";var sky=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(sky==null){sky=new Material(Shader.Find("Skybox/Procedural"));AssetDatabase.CreateAsset(sky,path);}
        sky.SetFloat("_AtmosphereThickness",.85f);sky.SetFloat("_Exposure",1.0f);sky.SetColor("_GroundColor",new Color(.38f,.38f,.27f));EditorUtility.SetDirty(sky);
        controller.sky=sky;controller.SetNight(false);
        return controller;
    }
}
