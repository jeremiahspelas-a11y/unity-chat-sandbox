using UnityEngine;
public sealed class FarmLighting:MonoBehaviour {
    public Light sun,hearth;public Light[] lamps;public Camera output;public Material sky;
    public bool IsNight {get;private set;}
    public void SetNight(bool night){
        IsNight=night;
        if(sun!=null){sun.transform.rotation=Quaternion.Euler(night?18:42,night?145:-42,0);sun.color=night?new Color(.48f,.58f,1):new Color(1,.92f,.78f);sun.intensity=night?.14f:1.25f;}
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=night?new Color(.095f,.12f,.20f):new Color(.57f,.63f,.70f);
        RenderSettings.ambientEquatorColor=night?new Color(.08f,.075f,.11f):new Color(.39f,.39f,.34f);
        RenderSettings.ambientGroundColor=night?new Color(.045f,.04f,.05f):new Color(.23f,.21f,.18f);
        if(sky!=null){RenderSettings.skybox=sky;sky.SetFloat("_Exposure",night?.15f:1.0f);}
        if(output!=null){output.clearFlags=CameraClearFlags.Skybox;output.backgroundColor=night?new Color(.07f,.09f,.15f):new Color(.61f,.73f,.81f);}
        if(hearth!=null)hearth.intensity=night?1.35f:.8f;
        if(lamps!=null)foreach(var lamp in lamps)if(lamp!=null)lamp.enabled=night;
    }
    void Start(){SetNight(false);}
}
