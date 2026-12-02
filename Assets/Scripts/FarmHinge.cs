using UnityEngine;
using UnityEngine.AI;
public sealed class FarmHinge : MonoBehaviour {
    public float closedAngle, openAngle;
    public bool IsOpen {get;private set;}
    public void SetOpen(bool open){
        IsOpen=open;transform.localRotation=Quaternion.Euler(0,open?openAngle:closedAngle,0);
        Physics.SyncTransforms();
    }
}
