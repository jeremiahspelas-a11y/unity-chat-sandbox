using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public class FarmImportedAssetTests{
 [Test] public void ImportedLanternsShareMeshesAndIlluminateAtNight(){
    DetailedFarmBuild.PrepareScene();
    try{
        var lab=Object.FindFirstObjectByType<FarmLab>();var l=lab.lighting;
        Assert.IsNotNull(l);Assert.AreEqual(2,l.lamps.Length);
        var a=l.lamps[0].transform.parent.GetComponentsInChildren<MeshFilter>();
        var b=l.lamps[1].transform.parent.GetComponentsInChildren<MeshFilter>();
        Assert.Greater(a.Length,0);CollectionAssert.AreEquivalent(a.Select(x=>x.sharedMesh),b.Select(x=>x.sharedMesh));
        Assert.IsTrue(a.All(x=>AssetDatabase.GetAssetPath(x.sharedMesh)==FarmAssetLibrary.LanternPath));
        l.SetNight(true);Assert.IsTrue(l.IsNight);Assert.IsTrue(l.lamps.All(x=>x.enabled));Assert.Less(l.sun.intensity,.2f);
        l.SetNight(false);Assert.IsFalse(l.IsNight);Assert.IsTrue(l.lamps.All(x=>!x.enabled));Assert.Greater(l.sun.intensity,1f);
    }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
