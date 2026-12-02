using NUnit.Framework;
using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
public class DetailedFarmTests {
 [Test] public void OriginalMeshExportAndFurnishedSceneArePresent(){
  var d=DetailedFarmBuild.LoadData();
  Assert.AreEqual(6.1f,d.houseWidth,.001f);Assert.AreEqual(8.33f,d.houseDepth,.001f);
  Assert.AreEqual(14.22f,d.barnWidth,.001f);Assert.AreEqual(8.13f,d.barnDepth,.001f);
  Assert.AreEqual(6,d.doors.Length);Assert.AreEqual(5,d.rooms.Length);
  Assert.Greater(d.parts.Sum(p=>p.positions.Length/3),8000);
  Assert.IsTrue(d.parts.Any(p=>p.name.StartsWith("house_roof_")));Assert.IsTrue(d.parts.Any(p=>p.name.StartsWith("interior_floor_")));
  DetailedFarmBuild.PrepareScene();
  try{var lab=Object.FindFirstObjectByType<FarmLab>();Assert.IsNotNull(lab);Assert.AreEqual(6,lab.doors.Length);
   foreach(var door in lab.doors){var h=door.GetComponent<FarmHinge>();Assert.IsNotNull(h);Assert.IsFalse(h.IsOpen);h.SetOpen(true);Assert.IsTrue(h.IsOpen);Assert.Greater(Quaternion.Angle(Quaternion.Euler(0,h.closedAngle,0),door.transform.localRotation),80);}
   Assert.IsTrue(lab.roof.GetComponentsInChildren<MeshRenderer>().Length>0);
   Assert.IsTrue(GameObject.Find("Barn").GetComponentsInChildren<MeshRenderer>().Length>0);
  } finally {EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
