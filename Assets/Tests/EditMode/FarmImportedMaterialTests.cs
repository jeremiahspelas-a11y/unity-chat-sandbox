using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public class FarmImportedMaterialTests {
 [Test] public void ImportedMapsActuallyReachSceneRenderers(){
   DetailedFarmBuild.PrepareScene();
   try{
      var renderers=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r=>r.sharedMaterial!=null&&r.sharedMaterial.HasProperty("_ImportedPBR")&&r.sharedMaterial.GetFloat("_ImportedPBR")>.5f).ToArray();
      Assert.Greater(renderers.Length,0);
      Assert.IsTrue(renderers.Any(r=>r.name=="Hearth chimney flue"),"Native chimney must receive imported stone maps");
      foreach(var r in renderers){var mesh=r.GetComponent<MeshFilter>().sharedMesh;Assert.AreEqual(mesh.vertexCount,mesh.tangents.Length,"Normal map requires tangent basis: "+r.name);}
      foreach(var r in renderers)foreach(var p in new[]{"_BaseMap","_RoughnessMap","_NormalMap"}){
         var tex=r.sharedMaterial.GetTexture(p);Assert.IsNotNull(tex);
         var importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;Assert.IsNotNull(importer);Assert.AreEqual(512,importer.maxTextureSize);
         Assert.AreEqual(p=="_NormalMap"?TextureImporterType.NormalMap:TextureImporterType.Default,importer.textureType);
      }
      Assert.IsTrue(renderers.Any(r=>r.name.EndsWith("_limewash")));
   }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
