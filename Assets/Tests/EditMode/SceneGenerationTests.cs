using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Scene-generation checks (no physics simulated here).</summary>
public class SceneGenerationTests {
    PhysicsDemo demo;

    [OneTimeSetUp]
    public void Generate() {
        SandboxBuild.PrepareScene();
        EditorSceneManager.OpenScene("Assets/Sandbox.unity");
        demo = Object.FindFirstObjectByType<PhysicsDemo>();
    }

    [Test]
    public void PlaygroundHasAllStructures() {
        Assert.IsNotNull(demo, "PhysicsDemo");
        Assert.AreEqual(59, demo.blocks.Length, "30 planks + 15 cubes + 14 dominoes");
        Assert.AreEqual(30, demo.blocks.Count(b => b.name == "Plank"));
        Assert.AreEqual(15, demo.blocks.Count(b => b.name == "Cube"));
        Assert.AreEqual(14, demo.blocks.Count(b => b.name == "Domino"));
        Assert.IsTrue(demo.blocks.All(b => !b.isKinematic && b.GetComponent<Collider>() != null), "dynamic colliding blocks");
    }

    [Test]
    public void WreckingBallIsHingedAndHeldUntilSwing() {
        Assert.IsNotNull(demo.wreckingBall);
        Assert.IsTrue(demo.wreckingBall.isKinematic, "held until Swing");
        Assert.IsNotNull(demo.wreckingBall.GetComponent<HingeJoint>());
        Assert.Greater(demo.wreckingBall.mass, 20f);
    }

    [Test]
    public void SceneIsRenderableAndInBuild() {
        Assert.IsNotNull(demo.ball.GetComponent<SphereCollider>(), "launch ball");
        Assert.IsNotNull(Camera.main, "main camera");
        Assert.AreEqual(LightShadows.Soft, Object.FindFirstObjectByType<Light>().shadows);
        Assert.AreEqual("Assets/Sandbox.unity", EditorBuildSettings.scenes.Single().path);
    }
}
