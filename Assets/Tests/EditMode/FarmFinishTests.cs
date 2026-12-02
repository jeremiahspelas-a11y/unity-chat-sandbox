using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public class FarmFinishTests {
 [Test] public void RidgeCapsFollowRoofAndFinishMapsReachActualRenderers(){
  var d=DetailedFarmBuild.LoadData();
  Assert.AreEqual(7,d.roofFinish.houseRidgeCaps);
  Assert.AreEqual(7,d.parts.Single(p=>p.name=="house_roof_roofridge").pieces);
  Assert.IsTrue(d.parts.Single(p=>p.name=="house_body_stone").positions.Where((_,i)=>i%3==1).All(y=>y<d.houseFloor+.01f),"No elevated stone left in permanent foundation group");
  DetailedFarmBuild.PrepareScene();
  try{
   var lab=Object.FindFirstObjectByType<FarmLab>();
   var ridge=GameObject.Find("house_roof_roofridge");
   Assert.IsNotNull(ridge);Assert.IsTrue(ridge.transform.IsChildOf(lab.roof.transform));
   lab.roof.SetActive(false);Assert.IsFalse(ridge.activeInHierarchy);
   lab.roof.SetActive(true);Assert.IsTrue(ridge.activeInHierarchy);
   foreach(var name in new[]{"house_roof_roof","house_roof_roofridge","interior_body_cloth"}){
    var g=GameObject.Find(name);Assert.IsNotNull(g,name);
    var mat=g.GetComponent<MeshRenderer>().sharedMaterial;Assert.AreEqual(1,mat.GetFloat("_ImportedPBR"));
    foreach(var property in new[]{"_BaseMap","_NormalMap","_RoughnessMap"})Assert.IsNotNull(mat.GetTexture(property),name+" "+property);
   }
   foreach(var name in new[]{"Yard terrain","House approach","Barnyard track","Garden bed","Tread 4"}){
    var g=GameObject.Find(name);Assert.IsNotNull(g,name);
    var mat=g.GetComponent<MeshRenderer>().sharedMaterial;
    Assert.IsNotNull(mat.GetTexture(mat.HasProperty("_BaseMap")?"_BaseMap":"_MainTex"),name+" color map (URP _BaseMap / Built-in _MainTex)");Assert.IsNotNull(mat.GetTexture("_BumpMap"));Assert.IsTrue(mat.IsKeywordEnabled("_NORMALMAP"));
   }
  }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
