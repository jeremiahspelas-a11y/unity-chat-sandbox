using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor.SceneManagement;
public class FarmEntranceTests {
 [Test] public void BothEntrancesHaveOneRealStaircaseAndNoRamp(){
  var d=DetailedFarmBuild.LoadData();
  Assert.AreEqual(4,d.accessCleanup.legacyFrontStepsRemoved);
  Assert.AreEqual(2,d.accessCleanup.legacyRearStepsRemoved);
  Assert.AreEqual(4,d.accessCleanup.cornerBoardsRemoved);
  DetailedFarmBuild.PrepareScene();
  try{
   var all=Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
   Assert.IsFalse(all.Any(t=>t.name.Contains("timber access ramp")||t.name.Contains("threshold approach")||t.name=="Approach support"));
   var lab=Object.FindFirstObjectByType<FarmLab>();
   foreach(var door in lab.doors)door.SetActive(false);
   Physics.SyncTransforms();
   foreach(var door in d.doors.Where(v=>v.name.StartsWith("source-door-"))){
    var stair=GameObject.Find(door.name+" staircase");Assert.IsNotNull(stair);
    Assert.AreEqual(4,stair.transform.childCount);
    Assert.AreEqual(4,stair.GetComponentsInChildren<BoxCollider>().Length);
    bool north=door.name.EndsWith("north");
    float x=door.pivot[0]+.4572f,z=north?-3.3f:d.houseDepth+1.7f;
    Assert.IsTrue(NavMesh.SamplePosition(new Vector3(x,0,z),out var from,.8f,NavMesh.AllAreas),"Yard approach missing "+door.name);
    Assert.IsTrue(NavMesh.SamplePosition(new Vector3(x,d.houseFloor,north?.6f:d.houseDepth-.65f),out var to,.8f,NavMesh.AllAreas),"Door landing missing "+door.name);
    var path=new NavMeshPath();
    Assert.IsTrue(NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Physical stairs not traversable "+door.name);
   }
  }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
