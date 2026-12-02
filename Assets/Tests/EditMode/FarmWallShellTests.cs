using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.Linq;
public class FarmWallShellTests {
 [Test] public void NativeWallShellContainsOnlyExposedSurfacesAndRetainsSourceBounds(){
   var d=DetailedFarmBuild.LoadData();
   Assert.IsNotNull(d.wallShell);
   Assert.AreEqual(36,d.wallShell.internalFacePairsRemoved);
   Assert.AreEqual(144,d.wallShell.exposedQuadsPreserved);
   Assert.AreEqual(288,d.wallShell.trianglesAfter);
   DetailedFarmBuild.PrepareScene();
   try{
     var wall=GameObject.Find("house_body_limewash");
     Assert.IsNotNull(wall);
     var mesh=wall.GetComponent<MeshFilter>().sharedMesh;
     Assert.AreEqual(288,mesh.triangles.Length/3);
     Assert.AreEqual(864,mesh.vertexCount);
     Assert.AreEqual(d.houseWidth,mesh.bounds.size.x,.001f);
     Assert.AreEqual(d.houseDepth,mesh.bounds.size.z,.001f);
     Assert.AreEqual(mesh,wall.GetComponent<MeshCollider>().sharedMesh);
     var lab=Object.FindFirstObjectByType<FarmLab>();
     Assert.AreEqual(d.hearth.x,lab.hearthInspectionTarget.x,.001f);
     Assert.AreEqual(d.hearth.z,lab.hearthInspectionTarget.z,.001f);
     Assert.IsTrue(GameObject.Find("Hearth chimney flue").transform.IsChildOf(lab.roof.transform));
   }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
