using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;

public sealed class CottageViewer : MonoBehaviour {
    public GameObject roof;
    public Transform door;
    float yaw=30, pitch=25, distance=14, pinch;
    Vector2 previous;
    bool dragging, inside, opened;
    Text roofLabel, viewLabel, doorLabel;
    Camera inspectionCamera;
    void Start(){
        inspectionCamera=GetComponent<Camera>();
        BuildControls();
        Place();
        Debug.Log("UNITY_COTTAGE_READY");
    }
    void Place(){
        var target=new Vector3(0,1.7f,0);
        if(inside){
            transform.position=new Vector3(0,1.65f,-2.5f);
            transform.rotation=Quaternion.Euler(pitch,yaw,0);
        }else{
            transform.position=target+Quaternion.Euler(pitch,yaw,0)*new Vector3(0,0,-distance);
            transform.LookAt(target);
        }
        inspectionCamera.fieldOfView=Screen.width<Screen.height?65:50;
    }
    void Update(){
        if(Input.touchCount>=2){
            float d=Vector2.Distance(Input.GetTouch(0).position,Input.GetTouch(1).position);
            if(pinch>0&&!inside)distance=Mathf.Clamp(distance-(d-pinch)*.025f,5,24);
            pinch=d;dragging=false;Place();return;
        }
        pinch=0;
        bool touch=Input.touchCount==1;
        Vector2 p=touch?Input.GetTouch(0).position:(Vector2)Input.mousePosition;
        bool down=touch?Input.GetTouch(0).phase==TouchPhase.Began:Input.GetMouseButtonDown(0);
        bool hold=touch?Input.GetTouch(0).phase==TouchPhase.Moved:Input.GetMouseButton(0);
        if(down){previous=p;dragging=p.y<Screen.height*.82f;}
        if(hold&&dragging){var d=p-previous;yaw+=d.x*.27f;pitch=Mathf.Clamp(pitch-d.y*.23f,inside?-65:5,80);previous=p;}
        if(!inside)distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y,5,24);
        Place();
    }
    public void ToggleRoof(){roof.SetActive(!roof.activeSelf);RefreshLabels();Debug.Log("COTTAGE_ROOF_TOGGLED");}
    public void ToggleView(){inside=!inside;yaw=inside?0:30;pitch=inside?0:25;Place();RefreshLabels();Debug.Log("COTTAGE_VIEW_TOGGLED");}
    public void ToggleDoor(){opened=!opened;door.localRotation=Quaternion.Euler(0,opened?105:0,0);RefreshLabels();Debug.Log("COTTAGE_DOOR_TOGGLED");}
    public void ResetView(){inside=false;yaw=30;pitch=25;distance=14;roof.SetActive(true);opened=false;door.localRotation=Quaternion.identity;Place();RefreshLabels();Debug.Log("COTTAGE_RESET");}
    void RefreshLabels(){roofLabel.text=roof.activeSelf?"Cut roof":"Show roof";viewLabel.text=inside?"Orbit":"Interior";doorLabel.text=opened?"Close door":"Open door";}
    void BuildControls(){
        if(EventSystem.current==null)new GameObject("Cottage Touch Events",typeof(EventSystem),typeof(StandaloneInputModule));
        var root=new GameObject("Native Cottage Controls",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=100;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(832,384);scaler.matchWidthOrHeight=.5f;
        var bar=new GameObject("Inspection toolbar",typeof(RectTransform),typeof(Image));bar.transform.SetParent(root.transform,false);
        var rect=bar.GetComponent<RectTransform>();rect.anchorMin=new Vector2(0,.82f);rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        bar.GetComponent<Image>().color=new Color(.08f,.12f,.16f,.96f);
        roofLabel=MakeButton(bar.transform,0,"Cut roof",ToggleRoof);
        viewLabel=MakeButton(bar.transform,1,"Interior",ToggleView);
        doorLabel=MakeButton(bar.transform,2,"Open door",ToggleDoor);
        MakeButton(bar.transform,3,"Reset",ResetView);
        RefreshLabels();
    }
    Text MakeButton(Transform parent,int index,string title,UnityAction action){
        var g=new GameObject(title,typeof(RectTransform),typeof(Image),typeof(Button));g.transform.SetParent(parent,false);
        var r=g.GetComponent<RectTransform>();r.anchorMin=new Vector2(index*.25f,0);r.anchorMax=new Vector2((index+1)*.25f,1);r.offsetMin=new Vector2(4,5);r.offsetMax=new Vector2(-4,-5);
        var image=g.GetComponent<Image>();image.color=new Color(.22f,.32f,.40f,1);
        var button=g.GetComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
        var colors=button.colors;colors.highlightedColor=new Color(.88f,.95f,1,1);colors.pressedColor=new Color(.65f,.78f,.87f,1);button.colors=colors;
        var label=new GameObject("Label",typeof(RectTransform),typeof(Text));label.transform.SetParent(g.transform,false);
        var lr=label.GetComponent<RectTransform>();lr.anchorMin=Vector2.zero;lr.anchorMax=Vector2.one;lr.offsetMin=new Vector2(3,2);lr.offsetMax=new Vector2(-3,-2);
        var text=label.GetComponent<Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.text=title;text.fontSize=20;text.resizeTextForBestFit=true;text.resizeTextMinSize=10;text.resizeTextMaxSize=22;text.alignment=TextAnchor.MiddleCenter;text.color=Color.white;text.raycastTarget=false;
        return text;
    }
}
