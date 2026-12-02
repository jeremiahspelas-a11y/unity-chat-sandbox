using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;
using Unity.Cinemachine;
using Unity.PerformanceTesting;

public class FarmPackageIntegrationTests {
    [Test]
    public void FarmActuallyConsumesProBuilderSplineAndCinemachineOutputs(){
        DetailedFarmBuild.PrepareScene();
        try{
            var tracks=Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None);
            Assert.AreEqual(2,tracks.Length);
            foreach(var t in tracks){
                Assert.GreaterOrEqual(t.Spline.Count,3);
                Assert.Greater(Vector3.Distance((Vector3)t.EvaluatePosition(0),(Vector3)t.EvaluatePosition(1)),3f);
                Assert.AreEqual(162,t.GetComponent<MeshFilter>().sharedMesh.vertexCount);
            }
            var fences=Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(f=>f.sharedMesh!=null&&AssetDatabase.GetAssetPath(f.sharedMesh).Contains("/PB_")).ToArray();
            Assert.AreEqual(24,fences.Length,"8 reusable ProBuilder fence modules, each three meshes");
            Assert.AreEqual(3,fences.Select(f=>f.sharedMesh).Distinct().Count(),"Mesh asset reuse");
            foreach(var f in fences)Assert.IsNotNull(f.GetComponent<BoxCollider>());
            var lab=Object.FindFirstObjectByType<FarmLab>();Assert.IsNotNull(lab.inspectionCamera);
            Assert.IsNotNull(Camera.main.GetComponent<CinemachineBrain>());
        }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
    }
    [Test,Performance]
    public void MeasureSplineSamplingCost(){
        DetailedFarmBuild.PrepareScene();
        try{
            var track=Object.FindFirstObjectByType<SplineContainer>();Assert.IsNotNull(track);
            Measure.Method(()=>{for(int i=0;i<81;i++)track.EvaluatePosition(i/80f);}).WarmupCount(5).MeasurementCount(20).Run();
        }finally{EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
    }
}
