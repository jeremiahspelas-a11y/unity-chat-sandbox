using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class NativeWallAuthoringTests
{
    [Test]
    public void UnityEditorAuthorsPersistentPrefabWithClearDoorwayAndTwoSidedSolidWall()
    {
        var prefab = NativeWallAuthoring.Build();
        Assert.IsTrue(PrefabUtility.IsPartOfPrefabAsset(prefab));
        Assert.AreEqual(NativeWallAuthoring.PrefabPath, AssetDatabase.GetAssetPath(prefab));
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            obj.transform.position = new Vector3(1000,1000,1000);
            var meshes = obj.GetComponentsInChildren<MeshFilter>();
            Assert.AreEqual(11,meshes.Length);
            foreach(var f in meshes)
            {
                Assert.IsTrue(AssetDatabase.GetAssetPath(f.sharedMesh).StartsWith(NativeWallAuthoring.Folder));
                Assert.Greater(f.sharedMesh.vertexCount,0);
                Assert.AreEqual(f.sharedMesh.vertexCount,f.sharedMesh.normals.Length);
                Assert.AreEqual(f.sharedMesh.vertexCount,f.sharedMesh.uv.Length);
                Assert.IsNotNull(f.GetComponent<MeshRenderer>().sharedMaterial);
            }
            var colliders = obj.GetComponentsInChildren<BoxCollider>();
            Assert.AreEqual(11,colliders.Length);
            Physics.SyncTransforms();
            foreach(float z in new[]{-1f,1f})
            {
                Vector3 dir = z < 0 ? Vector3.forward : Vector3.back;
                foreach(float y in new[]{.2f,1f,2f})
                    Assert.IsFalse(colliders.Any(c=>c.Raycast(new Ray(obj.transform.position+new Vector3(0,y,z),dir),out _,2f)),
                        "Doorway must be unobstructed from both sides");
                foreach(float x in new[]{-1f,1f})
                    Assert.IsTrue(colliders.Any(c=>c.Raycast(new Ray(obj.transform.position+new Vector3(x,1,z),dir),out _,2f)),
                        "Wall must be solid from both sides");
            }
        }
        finally { Object.DestroyImmediate(obj); }
    }
}
