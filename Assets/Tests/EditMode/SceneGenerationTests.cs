using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Scene-generation checks (no physics simulated here).</summary>
public class SceneGenerationTests {
    [Test]
    public void PrepareSceneCreatesSandboxInvariants() {
        SandboxBuild.PrepareScene();
        EditorSceneManager.OpenScene("Assets/Sandbox.unity");
        var demo = Object.FindFirstObjectByType<PhysicsDemo>();
        Assert.IsNotNull(demo, "PhysicsDemo");
        Assert.IsNotNull(demo.ball, "ball");
        Assert.AreEqual(6, demo.blocks.Length, "six blocks");
        Assert.IsTrue(demo.blocks.All(b => b != null && !b.isKinematic && b.GetComponent<Collider>() != null), "dynamic colliding blocks");
        Assert.IsNotNull(demo.ball.GetComponent<SphereCollider>(), "ball collider");
        Assert.IsNotNull(Camera.main, "main camera");
        Assert.IsNotNull(Object.FindFirstObjectByType<Light>(), "light");
        Assert.AreEqual("Assets/Sandbox.unity", EditorBuildSettings.scenes.Single().path);
    }
}
