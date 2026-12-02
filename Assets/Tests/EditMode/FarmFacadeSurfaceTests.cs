using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
public class FarmFacadeSurfaceTests {
 [Test] public void AllSourceWindowsHaveTheSameInsideOutsideAssemblyAndWallsUseTextures(){
  var d=DetailedFarmBuild.LoadData();Assert.IsNotNull(d.facade);
  Assert.AreEqual(4,d.facade.assemblies.Length);
  Assert.Greater(d.facade.removedWindowDecorations,0);
  foreach(var a in d.facade.assemblies){Assert.AreEqual(1,a.innerCasings);Assert.AreEqual(1,a.outerCasings);Assert.AreEqual(2,a.shutters);Assert.AreEqual(.762f,a.width,.002f);Assert.AreEqual(1.0668f,a.height,.002f);}
  Assert.AreEqual(d.facade.limewashPatches,d.parts.Where(p=>p.kind=="limewash").Sum(p=>p.pieces));
  DetailedFarmBuild.PrepareScene();
  try{
   var walls=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.name.EndsWith("_limewash")).ToArray();Assert.Greater(walls.Length,0);
   foreach(var r in walls){Assert.AreEqual(9,r.sharedMaterial.GetFloat("_Style"));Assert.IsNotNull(r.sharedMaterial.GetTexture("_DetailTex"));}
   var f=GameObject.Find("house_body_windowtrim");Assert.IsNotNull(f);Assert.IsNotNull(f.GetComponent<MeshCollider>());
   Assert.IsTrue(Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Any(m=>m.sharedMesh!=null&&m.sharedMesh.colors.Any(c=>c.a<.99f)),"Actual occlusion samples must affect mesh vertex colors");
  }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
