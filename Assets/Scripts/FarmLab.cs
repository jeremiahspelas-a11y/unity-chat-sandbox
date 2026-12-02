using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.Runtime.InteropServices;

public sealed class FarmLab : MonoBehaviour {
    public CinemachineCamera inspectionCamera;
    int facadeIndex=-1;
    public NavMeshAgent agent; public GameObject roof,marker; public GameObject[] doors; public Vector3[] roomPoints; public Vector3 target;public Vector3 hearthInspectionTarget;public Renderer[] elevationOccluders;bool elevationIsolated;
    bool firstPerson,closed=true,dragging,wide; float yaw=35,pitch=55,distance=15,lastPinch; Vector2 start;
    string message="Tap ground to walk; doors start closed";
    readonly string[] names={"Common","Parents","Children","Hall","Kitchen"};
    float Scale=>Mathf.Max(1f,Screen.width/850f);
    bool Hud(Vector2 p)=>Screen.height-p.y<160*Scale;
    #if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void OrlaneFarmState(string state);
    #endif
    float nextMetric; int sampleFrames; float sampleSeconds;
    void EmitMetrics(){
        #if UNITY_WEBGL && !UNITY_EDITOR
        string scene=SceneManager.GetActiveScene().name;
        string state="{\"scene\":\""+scene+"\",\"ready\":true,\"roofVisible\":"+ (roof.activeSelf?"true":"false")+",\"eyeView\":"+(firstPerson?"true":"false")+",\"wideView\":"+(wide?"true":"false")+",\"doors\":"+doors.Length+",\"roomCount\":"+roomPoints.Length+",\"agentOnMesh\":"+(agent.isOnNavMesh?"true":"false")+",\"facadeIndex\":"+facadeIndex+",\"fps\":"+(sampleSeconds>0?sampleFrames/sampleSeconds:0).ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"}";
        OrlaneFarmState(state);
        #endif
    }
    void Start(){
        Time.timeScale=1;Time.fixedDeltaTime=.02f;
        if(!agent.isOnNavMesh && NavMesh.SamplePosition(agent.transform.position,out var h,2,NavMesh.AllAreas))agent.Warp(h.position);
        Place();
        Debug.Log("ORLANE_FARM_LAB_READY");
        EmitMetrics();
    }
    public bool Go(Vector3 p){
        if(!agent.isOnNavMesh || !NavMesh.SamplePosition(p,out var h,.7f,NavMesh.AllAreas)){message="No walkable surface";return false;}
        var path=new NavMeshPath();
        if(!agent.CalculatePath(h.position,path)||path.status!=NavMeshPathStatus.PathComplete){message="Route blocked";return false;}
        agent.SetPath(path);message="Walking to destination";return true;
    }
    void Place(){
        var cam=Camera.main;if(cam==null)return;
        bool isolate=facadeIndex>=0&&facadeIndex<4;if(isolate!=elevationIsolated){elevationIsolated=isolate;if(elevationOccluders!=null)foreach(var r in elevationOccluders)if(r!=null)r.forceRenderingOff=isolate;}
        Vector3 pos;Quaternion rot;float fov;
        if(facadeIndex==4){
            fov=65;pos=hearthInspectionTarget+new Vector3(2.15f,.47f,0);rot=Quaternion.LookRotation(hearthInspectionTarget-pos);
        }
        else if(facadeIndex>=0){
            var dirs=new[]{Vector3.back,Vector3.right,Vector3.forward,Vector3.left};
            fov=50;float aspect=Screen.width/(float)Mathf.Max(1,Screen.height);
            float halfWidth=facadeIndex%2==0?4.15f:5.6f;
            float halfV=Mathf.Tan(fov*.5f*Mathf.Deg2Rad);
            float hud=Mathf.Min(.47f,160f*Scale/Screen.height);
            float dist=Mathf.Max(halfWidth/(halfV*Mathf.Max(.25f,aspect)*.88f),3.2f/(halfV*(1-hud)*.86f))+4.3f;
            float lift=dist*halfV*hud;
            var aim=new Vector3(3.05f,3.0f+lift,4.165f);
            pos=aim+dirs[facadeIndex]*dist;rot=Quaternion.LookRotation(aim-pos);
        }
        else if(firstPerson){pos=agent.transform.position+Vector3.up*1.62f;rot=Quaternion.Euler(Mathf.Clamp(pitch,-70,70),yaw,0);fov=65;}
        else{pos=target+Quaternion.Euler(pitch,yaw,0)*new Vector3(0,0,-distance);rot=Quaternion.LookRotation(target-pos,Vector3.up);fov=Screen.height>Screen.width?65:50;}
        if(inspectionCamera!=null){
            inspectionCamera.transform.SetPositionAndRotation(pos,rot);
            var lens=inspectionCamera.Lens;lens.FieldOfView=fov;inspectionCamera.Lens=lens;
            // CinemachineBrain owns the real output camera. Legacy scene has a fallback.
        }else{cam.transform.SetPositionAndRotation(pos,rot);cam.fieldOfView=fov;}
    }
    void SetDoor(GameObject d,bool open){var hinge=d.GetComponent<FarmHinge>();if(hinge!=null)hinge.SetOpen(open);else d.SetActive(!open);}
    void Update(){
        sampleFrames++;sampleSeconds+=Time.unscaledDeltaTime;
        if(Time.unscaledTime>=nextMetric){EmitMetrics();nextMetric=Time.unscaledTime+1;sampleFrames=0;sampleSeconds=0;}
        if(Input.touchCount>=2){float d=Vector2.Distance(Input.GetTouch(0).position,Input.GetTouch(1).position);if(lastPinch>0&&!firstPerson)distance=Mathf.Clamp(distance-(d-lastPinch)*.025f,5,38);lastPinch=d;dragging=true;Place();return;}
        lastPinch=0;
        bool touch=Input.touchCount==1;
        var p=touch?Input.GetTouch(0).position:(Vector2)Input.mousePosition;
        bool down=touch?Input.GetTouch(0).phase==TouchPhase.Began:Input.GetMouseButtonDown(0);
        bool held=touch?Input.GetTouch(0).phase==TouchPhase.Moved:Input.GetMouseButton(0);
        bool up=touch?Input.GetTouch(0).phase==TouchPhase.Ended:Input.GetMouseButtonUp(0);
        if(down){start=p;dragging=false;}
        if(held&&!Hud(start)&&(dragging||Vector2.Distance(p,start)>10*Scale)){
            dragging=true;var delta=touch?Input.GetTouch(0).deltaPosition:(Vector2)Input.mousePositionDelta;yaw+=delta.x*.24f;pitch=Mathf.Clamp(pitch-delta.y*.20f,firstPerson?-70:12,firstPerson?70:86);
        }
        if(up&&!dragging&&!Hud(start)&&Camera.main!=null&&Physics.Raycast(Camera.main.ScreenPointToRay(p),out var hit,100)){
            if(System.Array.IndexOf(doors,hit.collider.gameObject)>=0){var d=hit.collider.gameObject;var h=d.GetComponent<FarmHinge>();SetDoor(d,h==null||!h.IsOpen);message="Door moved";}
            else Go(hit.point);
        }
        if(!firstPerson)distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y,5,38);
        Place();
    }
    void OnGUI(){
        GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));float w=Screen.width/Scale;GUI.skin.button.fontSize=w<500?13:16;GUI.skin.label.fontSize=13;
        GUI.Label(new Rect(8,4,w-16,24),"ORLANE • Twaine Farm");
        float b=(w-24)/5;
        if(GUI.Button(new Rect(4,30,b,44),wide?"House":"Farm view")){facadeIndex=-1;wide=!wide;target=wide?new Vector3(-4.7f,1.5f,8):new Vector3(3.05f,1.6f,4.165f);distance=wide?30:15;firstPerson=false;marker.SetActive(true);pitch=55;Place();}
        if(GUI.Button(new Rect(8+b,30,b,44),firstPerson?"Orbit":"Eye view")){facadeIndex=-1;firstPerson=!firstPerson;pitch=firstPerson?0:55;marker.SetActive(!firstPerson);Place();}
        if(GUI.Button(new Rect(12+2*b,30,b,44),roof.activeSelf?"Cut roof":"Show roof"))roof.SetActive(!roof.activeSelf);
        if(GUI.Button(new Rect(16+3*b,30,b,44),closed?"Open doors":"Close doors")){closed=!closed;foreach(var d in doors)SetDoor(d,!closed);message=closed?"Doors closed":"Doors open";}
        if(GUI.Button(new Rect(20+4*b,30,b,44),"Plan")){facadeIndex=-1;firstPerson=false;wide=false;marker.SetActive(true);roof.SetActive(false);target=new Vector3(3.05f,1.2f,4.165f);pitch=86;distance=12;Place();}
        float room=(w-24)/5;
        for(int i=0;i<names.Length;i++)if(GUI.Button(new Rect(4+i*(room+4),78,room,40),names[i]))Go(roomPoints[i]);
        GUI.Label(new Rect(8,122,w-124,34),facadeIndex>=0?new[]{"North elevation (house isolated)","East elevation (house isolated)","South elevation (house isolated)","West elevation (house isolated)","Kitchen hearth"}[facadeIndex]:message+" • drag to look, pinch to zoom");
        if(GUI.Button(new Rect(w-112,120,108,36),"Inspect "+(facadeIndex+1)+"/5")){facadeIndex=(facadeIndex+1)%5;firstPerson=false;marker.SetActive(false);roof.SetActive(true);Place();}
    }
}
