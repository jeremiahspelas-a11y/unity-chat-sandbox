using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEditor.SceneManagement;
public class FarmRenderCorrectionTests {
 [Test] public void RoofSurfaceNormalsAndMaterialsAreCorrectedInNativeScene(){
  var data=DetailedFarmBuild.LoadData();
  Assert.IsNotNull(data.roofOrientation);
  Assert.AreEqual(37,data.roofOrientation.topCorrections);
  Assert.AreEqual(37,data.roofOrientation.undersideCorrections);
  DetailedFarmBuild.PrepareScene();
  try{
   var skin=GameObject.Find("house_roof_roof");Assert.IsNotNull(skin);
   Assert.IsTrue(skin.GetComponent<MeshFilter>().sharedMesh.normals.All(n=>n.y>=-.001f),"Roof skin must face sky");
   var fill=GameObject.Find("Diffuse sky bounce approximation");Assert.IsNotNull(fill);
   Assert.Greater(fill.GetComponent<Light>().intensity,0);
   var walls=GameObject.Find("house_body_limewash");Assert.IsNotNull(walls);
   var mat=walls.GetComponent<MeshRenderer>().sharedMaterial;
   Assert.AreEqual(1,mat.GetFloat("_ImportedPBR"));
   Assert.IsTrue(mat.shader.isSupported,"Actual farmhouse material shader unsupported");
   Assert.IsNotNull(mat.GetTexture("_NormalMap"));
  }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
