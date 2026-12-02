using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
public class HistoricalSurfaceTests {
 [Test] public void WhiteHouseUsesLimeFinishNotWoodGrain(){
   var d=DetailedFarmBuild.LoadData();
   Assert.IsNotNull(d.historical);
   Assert.Greater(d.historical.limewashPatches,0);
   Assert.AreEqual(d.historical.limewashPatches,d.parts.Where(p=>p.kind=="limewash").Sum(p=>p.pieces));
   Assert.IsTrue(d.parts.Any(p=>p.name=="house_body_wall"),"Original trim retained separately");
   Assert.IsFalse(d.historical.flueVerified,"Source audit must not claim flue construction");
   DetailedFarmBuild.PrepareScene();
   try{
     var walls=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.name.EndsWith("_limewash")).ToArray();
     Assert.Greater(walls.Length,0);
     Assert.IsTrue(walls.All(r=>Mathf.Approximately(r.sharedMaterial.GetFloat("_Style"),9)));
   }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
