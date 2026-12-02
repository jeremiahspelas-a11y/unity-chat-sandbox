using System;
using UnityEditor;
using UnityEngine;

// One native collidable staircase at each original door; no visual or collision ramps.
// Four risers from yard to porch/threshold, continuous tread surface, source doors retained.
public static class FarmStairBuilder {
 public const int Risers=4;
 public const float Tread=.29f, Width=1.22f, Ground=-.02f;
 public static GameObject Build(Transform root,DetailedFarmBuild.Door door,float houseDepth,float floor,Material material){
  bool north=door.name.EndsWith("north");float sign=north?-1:1;
  float edge=north?-1.8288f:houseDepth+.10f;
  float top=north?floor-.035f:floor;
  float rise=(top-Ground)/Risers;
  if(rise>.20f||rise<.10f)throw new Exception("Entrance riser out of range "+rise);
  var g=new GameObject(door.name+" staircase");g.transform.SetParent(root,false);
  float x=door.pivot[0]+.4572f;
  for(int i=0;i<Risers;i++){
   float y=Ground+rise*(Risers-i);
   var step=GameObject.CreatePrimitive(PrimitiveType.Cube);
   step.name="Tread "+(Risers-i);step.transform.SetParent(g.transform,false);
   step.transform.localPosition=new Vector3(x,(Ground+y)/2,edge+sign*(i+.5f)*Tread);
   step.transform.localScale=new Vector3(Width,y-Ground,Tread);
   step.GetComponent<MeshRenderer>().sharedMaterial=material;
  }
  return g;
 }
}
