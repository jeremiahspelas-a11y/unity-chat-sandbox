using UnityEngine;

public sealed class PhysicsDemo : MonoBehaviour {
    public Rigidbody ball;
    public Rigidbody[] blocks;
    Vector3 ballStart;
    Vector3[] starts;
    void Awake() {
        ballStart = ball.position;
        starts = new Vector3[blocks.Length];
        for(int i=0;i<blocks.Length;i++) starts[i]=blocks[i].position;
    }
    void ResetBody(Rigidbody body, Vector3 start) {
        body.position=start; body.rotation=Quaternion.identity;
        body.linearVelocity=Vector3.zero; body.angularVelocity=Vector3.zero;
    }
    void OnGUI() {
        float scale=Mathf.Max(1f,Screen.width/700f);
        GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
        float w=Screen.width/scale;
        GUI.skin.label.fontSize=20; GUI.skin.button.fontSize=20;
        GUI.Label(new Rect(16,8,w-32,36),"UNITY ENGINE • Physics sandbox");
        if(GUI.Button(new Rect(16,52,150,54),"Launch ball")) {
            ResetBody(ball,ballStart); ball.AddForce(new Vector3(0,0,9),ForceMode.VelocityChange);
        }
        if(GUI.Button(new Rect(180,52,120,54),"Reset")) {
            ResetBody(ball,ballStart);
            for(int i=0;i<blocks.Length;i++) ResetBody(blocks[i],starts[i]);
        }
        GUI.Label(new Rect(16,110,w-32,35),"Tap Launch to knock down the stack.");
    }
}
