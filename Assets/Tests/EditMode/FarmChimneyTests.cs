using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
public class FarmChimneyTests {
 [Test] public void ChimneyAlignedAndOpenFromHearthThroughRoof(){
  var d=DetailedFarmBuild.LoadData();var h=d.hearth;Assert.IsNotNull(h);
  Assert.AreEqual(.61f,h.x,.003f);Assert.AreEqual(7.58625f,h.z,.003f);
  DetailedFarmBuild.PrepareScene();
  try{
   var hood=GameObject.Find("Hearth smoke hood");var stack=GameObject.Find("Hearth chimney flue");var crown=GameObject.Find("Hearth chimney crown");
   Assert.IsNotNull(hood);Assert.IsNotNull(stack);Assert.IsNotNull(crown);
   var b=stack.GetComponent<MeshFilter>().sharedMesh.bounds;Assert.AreEqual(h.x,b.center.x,.001f);Assert.AreEqual(h.z,b.center.z,.001f);
   Assert.AreEqual(FarmChimneyBuilder.StackWidth,b.size.x,.001f);Assert.AreEqual(hood.GetComponent<MeshFilter>().sharedMesh.bounds.max.y,b.min.y,.001f);
   var roof=Object.FindFirstObjectByType<FarmLab>().roof;
   foreach(var m in roof.GetComponentsInChildren<MeshFilter>())if(m.GetComponent<Collider>()==null)m.gameObject.AddComponent<MeshCollider>().sharedMesh=m.sharedMesh;
   Physics.SyncTransforms();
   bool old=Physics.queriesHitBackfaces;Physics.queriesHitBackfaces=true;
   try{
     foreach(var offset in new[]{Vector3.zero,Vector3.right*.10f,Vector3.left*.10f,Vector3.forward*.10f,Vector3.back*.10f}){
       var p=new Vector3(h.x,h.floor+.19f,h.z)+offset;var hits=Physics.RaycastAll(p,Vector3.up,10,~0,QueryTriggerInteraction.Ignore);
       Assert.IsFalse(hits.Any(),"Blocked smoke path at "+p+": "+string.Join(", ",hits.Select(q=>q.collider.name)));
     }
   }finally{Physics.queriesHitBackfaces=old;}
  }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
