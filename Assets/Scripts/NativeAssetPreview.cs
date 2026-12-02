using UnityEngine;
using UnityEngine.SceneManagement;
public sealed class NativeAssetPreview : MonoBehaviour {
    float yaw=30,pitch=12,distance=5.6f,pinch;
    Vector2 previous;
    bool dragging;
    bool framingOnly;
    float Scale=>Mathf.Max(1f,Screen.width/850f);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Route() {
        if(Application.absoluteURL.IndexOf("asset=wall",System.StringComparison.Ordinal)>=0 &&
           SceneManager.GetActiveScene().name!="NativeAssetPreview" &&
           SceneUtility.GetBuildIndexByScenePath("Assets/NativeAssetPreview.unity")>=0)
            SceneManager.LoadScene("NativeAssetPreview");
    }
    void Start(){Place();Debug.Log("NATIVE_WALL_PREVIEW_READY");}
    void Place(){
        var target=new Vector3(0,1.35f,0);
        transform.position=target+Quaternion.Euler(pitch,yaw,0)*new Vector3(0,0,-distance);
        transform.LookAt(target);
        GetComponent<Camera>().fieldOfView=Screen.width<Screen.height?55:44;
    }
    void Update(){
        if(Input.touchCount>=2){
            float d=Vector2.Distance(Input.GetTouch(0).position,Input.GetTouch(1).position);
            if(pinch>0)distance=Mathf.Clamp(distance-(d-pinch)*.018f,2.5f,12f);
            pinch=d;dragging=false;Place();return;
        }
        pinch=0;
        bool touch=Input.touchCount==1;
        Vector2 p=touch?Input.GetTouch(0).position:(Vector2)Input.mousePosition;
        bool down=touch?Input.GetTouch(0).phase==TouchPhase.Began:Input.GetMouseButtonDown(0);
        bool held=touch?Input.GetTouch(0).phase==TouchPhase.Moved:Input.GetMouseButton(0);
        if(down){previous=p;dragging=Screen.height-p.y>95*Scale;}
        if(held&&dragging){Vector2 d=p-previous;yaw+=d.x*.35f;pitch=Mathf.Clamp(pitch-d.y*.3f,-65,75);previous=p;}
        distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*.5f,2.5f,12f);
        Place();
    }
    void OnGUI(){
        GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));
        float w=Screen.width/Scale,b=(w-24)/4;GUI.skin.label.fontSize=14;GUI.skin.button.fontSize=14;
        GUI.Label(new Rect(8,4,w-16,24),"UNITY • Timber doorway module | 3 × 2.7 m");
        if(GUI.Button(new Rect(4,30,b,48),"Front")){yaw=0;pitch=0;Debug.Log("NATIVE_WALL_FRONT");}
        if(GUI.Button(new Rect(8+b,30,b,48),"Back")){yaw=180;pitch=0;Debug.Log("NATIVE_WALL_BACK");}
        if(GUI.Button(new Rect(12+2*b,30,b,48),framingOnly?"Show infill":"Frame only")){
            framingOnly=!framingOnly;
            foreach(var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if(r.name.StartsWith("Infill"))r.enabled=!framingOnly;
            Debug.Log("NATIVE_WALL_FRAME_TOGGLE");
        }
        if(GUI.Button(new Rect(16+3*b,30,b,48),"Reset")){yaw=30;pitch=12;distance=5.6f;}
        GUI.Label(new Rect(8,80,w-16,24),"Drag to rotate • pinch to zoom");
    }
}
