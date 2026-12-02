using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public class ArchitectureFoundationTests {
    [Test]
    public void OfficialPackagesResolve() {
        var registered = UnityEditor.PackageManager.PackageInfo.GetAllRegisteredPackages();
        Assert.IsTrue(registered.Any(p => p.name == "com.unity.ai.navigation"), "com.unity.ai.navigation");
        Assert.IsTrue(registered.Any(p => p.name == "com.unity.probuilder"), "com.unity.probuilder");
        Assert.IsTrue(registered.Any(p => p.name == "com.unity.behavior"), "com.unity.behavior");
        Assert.IsTrue(registered.Any(p => p.name == "com.unity.splines"), "com.unity.splines");
        Assert.IsTrue(registered.Any(p => p.name == "com.unity.cinemachine"), "com.unity.cinemachine");
        Assert.IsTrue(registered.Any(p => p.name == "com.unity.animation.rigging"), "com.unity.animation.rigging");
        Assert.IsTrue(registered.Any(p => p.name == "com.unity.test-framework.performance"), "com.unity.test-framework.performance");
    }
    [Test]
    public void WallOccludesAndNavigationRoutesAroundIt() {
        var root = new GameObject("Synthetic architecture fixture");
        root.transform.position = new Vector3(100, 0, 100);
        NavMeshSurface surface = null;
        NavMeshData data = null;
        try {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.SetParent(root.transform, false);
            floor.transform.localPosition = new Vector3(0, -.5f, 0);
            floor.transform.localScale = new Vector3(12, 1, 12);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.SetParent(root.transform, false);
            wall.transform.localPosition = new Vector3(0, 1.5f, 0);
            wall.transform.localScale = new Vector3(1, 3, 6);
            Physics.SyncTransforms();
            var start = root.transform.position + new Vector3(-4, 0, 0);
            var end = root.transform.position + new Vector3(4, 0, 0);
            Assert.IsTrue(Physics.Linecast(start + Vector3.up, end + Vector3.up, out var hit));
            Assert.AreEqual(wall, hit.collider.gameObject);
            surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            data = surface.navMeshData;
            Assert.IsNotNull(data);
            Assert.IsTrue(NavMesh.SamplePosition(start, out var a, 1f, NavMesh.AllAreas));
            Assert.IsTrue(NavMesh.SamplePosition(end, out var b, 1f, NavMesh.AllAreas));
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path));
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);
            Assert.Greater(path.corners.Length, 2, "Route must bend around wall");
        } finally {
            if (surface != null) surface.RemoveData();
            Object.DestroyImmediate(root);
            if (data != null) Object.DestroyImmediate(data);
        }
    }
}
