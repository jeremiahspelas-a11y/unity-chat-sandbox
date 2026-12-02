using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public class FarmLabTests {
    [Test]
    public void FarmUsesOriginalFootprintAndDoorways(){
        FarmBuild.PrepareScene();
        try {
            var lab=Object.FindFirstObjectByType<FarmLab>();Assert.IsNotNull(lab);
            var floor=GameObject.Find("House floor");Assert.IsNotNull(floor);
            Assert.AreEqual(6.1f,floor.transform.localScale.x,.001f);
            Assert.AreEqual(8.33f,floor.transform.localScale.z,.001f);
            Assert.AreEqual(4,lab.doors.Length);Assert.AreEqual(5,lab.roomPoints.Length);
            Assert.IsNotNull(GameObject.Find("Barn"));
            foreach(var door in lab.doors)Assert.IsTrue(door.activeSelf);
            Physics.SyncTransforms();
            Vector3 a=new Vector3(3.05f,1,-.25f),b=new Vector3(3.05f,1,.5f);
            Assert.IsTrue(Physics.Linecast(a,b,out var hit));Assert.AreEqual("Front door",hit.collider.gameObject.name);
            foreach(var door in lab.doors)door.SetActive(false);
            Physics.SyncTransforms();Assert.IsFalse(Physics.Linecast(a,b));
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(3.05f,.12f,-.7f),out var from,.5f,NavMesh.AllAreas));
            Assert.IsTrue(NavMesh.SamplePosition(new Vector3(3.05f,.12f,1.0f),out var to,.5f,NavMesh.AllAreas));
            var path=new NavMeshPath();Assert.IsTrue(NavMesh.CalculatePath(from.position,to.position,NavMesh.AllAreas,path));Assert.AreEqual(NavMeshPathStatus.PathComplete,path.status);
        } finally {EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);}
    }
}
