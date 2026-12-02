using UnityEngine;
public sealed class CottageViewer:MonoBehaviour {
 public GameObject roof; public Transform door;
 float yaw=30,pitch=25,distance=14,pinch;Vector2 prev;bool drag,inside,open;
 float Scale=>Mathf.Max(1,Screen.width/850f);
 void Start(){Place();Debug.Log("UNITY_COTTAGE_READY");}
 void Place(){var target=new Vector3(0,1.7f,0);if(inside){transform.position=new Vector3(0,1.65f,-2.5f);transform.rotation=Quaternion.Euler(pitch,yaw,0);}else{transform.position=target+Quaternion.Euler(pitch,yaw,0)*new Vector3(0,0,-distance);transform.LookAt(target);}GetComponent<Camera>().fieldOfView=Screen.width<Screen.height?65:50;}
 void Update(){
 if(Input.touchCount>=2){float d=Vector2.Distance(Input.GetTouch(0).position,Input.GetTouch(1).position);if(pinch>0&&!inside)distance=Mathf.Clamp(distance-(d-pinch)*.025f,5,24);pinch=d;drag=false;Place();return;}pinch=0;
 bool t=Input.touchCount==1;Vector2 p=t?Input.GetTouch(0).position:(Vector2)Input.mousePosition;
 bool down=t?Input.GetTouch(0).phase==TouchPhase.Began:Input.GetMouseButtonDown(0);
 bool hold=t?Input.GetTouch(0).phase==TouchPhase.Moved:Input.GetMouseButton(0);
 if(down){prev=p;drag=Screen.height-p.y>90*Scale;}
 if(hold&&drag){var d=p-prev;yaw+=d.x*.27f;pitch=Mathf.Clamp(pitch-d.y*.23f,inside?-65:5,80);prev=p;}
 if(!inside)distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y,5,24);Place();
 }
 void OnGUI(){GUI.matrix=Matrix4x4.Scale(new Vector3(Scale,Scale,1));float w=Screen.width/Scale,b=(w-24)/4;GUI.skin.button.fontSize=14;GUI.skin.label.fontSize=14;
 GUI.Label(new Rect(8,4,w-16,24),"UNITY COTTAGE STUDIO | native geometry");
 if(GUI.Button(new Rect(4,30,b,45),roof.activeSelf?"Cut roof":"Show roof")){roof.SetActive(!roof.activeSelf);Debug.Log("COTTAGE_ROOF_TOGGLED");}
 if(GUI.Button(new Rect(8+b,30,b,45),inside?"Orbit":"Interior")){inside=!inside;yaw=inside?0:30;pitch=inside?0:25;Debug.Log("COTTAGE_VIEW_TOGGLED");}
 if(GUI.Button(new Rect(12+2*b,30,b,45),open?"Close door":"Open door")){open=!open;door.localRotation=Quaternion.Euler(0,open?105:0,0);Debug.Log("COTTAGE_DOOR_TOGGLED");}
 if(GUI.Button(new Rect(16+3*b,30,b,45),"Reset")){inside=false;yaw=30;pitch=25;distance=14;roof.SetActive(true);open=false;door.localRotation=Quaternion.identity;}
 }
}
