using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Executed physics: runs the real generated scene in Play Mode.</summary>
public class PhysicsBehaviourTests {
    PhysicsDemo demo;

    IEnumerator Load() {
#if UNITY_EDITOR
        yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Sandbox.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
        yield return SceneManager.LoadSceneAsync("Sandbox");
#endif
        yield return new WaitForSeconds(0.5f); // let the stack settle
        demo = Object.FindFirstObjectByType<PhysicsDemo>();
        Assert.IsNotNull(demo);
    }

    [UnityTest]
    public IEnumerator StackIsStableAtRest() {
        yield return Load();
        yield return new WaitForSeconds(1f);
        for (int i = 0; i < demo.blocks.Length; i++)
            Assert.Less(Vector3.Distance(demo.blocks[i].position, demo.BlockStart(i)), 0.1f, $"block {i} stayed put");
    }

    [UnityTest]
    public IEnumerator LaunchGivesBallForwardVelocity() {
        yield return Load();
        demo.Launch();
        yield return new WaitForFixedUpdate();
        Assert.Greater(demo.ball.linearVelocity.z, 8f);
    }

    [UnityTest]
    public IEnumerator BallCollisionDisplacesBlocks() {
        yield return Load();
        demo.Launch();
        yield return new WaitForSeconds(2f);
        int knocked = 0;
        for (int i = 0; i < demo.blocks.Length; i++)
            if (Vector3.Distance(demo.blocks[i].position, demo.BlockStart(i)) > 0.5f) knocked++;
        Assert.GreaterOrEqual(knocked, 2, "launch knocks down the stack (>=2 blocks moved > 0.5 m)");
    }

    [UnityTest]
    public IEnumerator ResetRestoresPoseAndZeroVelocity() {
        yield return Load();
        demo.Launch();
        yield return new WaitForSeconds(1.5f);
        demo.ResetAll();
        yield return new WaitForFixedUpdate();
        Assert.Less(Vector3.Distance(demo.ball.position, demo.BallStart), 0.05f);
        Assert.Less(demo.ball.linearVelocity.magnitude, 0.5f);
        for (int i = 0; i < demo.blocks.Length; i++)
            Assert.Less(Vector3.Distance(demo.blocks[i].position, demo.BlockStart(i)), 0.05f, $"block {i}");
    }
}
