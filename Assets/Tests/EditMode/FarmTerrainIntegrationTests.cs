using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
public class FarmTerrainIntegrationTests {
 [Test] public void SourceTerrainAndDistanceLodsAreUsedByFarm(){
    DetailedFarmBuild.PrepareScene();
    try{
        var data=DetailedFarmBuild.LoadData();var terrain=Object.FindFirstObjectByType<Terrain>();
        Assert.IsNotNull(terrain);Assert.AreEqual(18,data.terrainSamples.Length);Assert.AreEqual(257,terrain.terrainData.heightmapResolution);
        Assert.Less(FarmTerrainTools.MaxSampleError(terrain,data.terrainSamples),.025f);
        Assert.IsNotNull(terrain.GetComponent<TerrainCollider>());
        var lods=Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None);
        Assert.AreEqual(70,lods.Length);
        foreach(var lod in lods){var levels=lod.GetLODs();Assert.AreEqual(2,levels.Length);
            int a=levels[0].renderers[0].GetComponent<MeshFilter>().sharedMesh.triangles.Length;
            int b=levels[1].renderers[0].GetComponent<MeshFilter>().sharedMesh.triangles.Length;Assert.Less(b,a);}
    }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
 }
}
