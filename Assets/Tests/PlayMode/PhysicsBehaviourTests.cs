using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Executed physics: runs the real generated playground scene in Play Mode.</summary>
public class PhysicsBehaviourTests {
    PhysicsDemo demo;

    IEnumerator Load() {
        Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f;
#if UNITY_EDITOR
        yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            "Assets/Sandbox.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
        yield return SceneManager.LoadSceneAsync("Sandbox");
#endif
        yield return new WaitForSeconds(0.5f);
        demo = Object.FindFirstObjectByType<PhysicsDemo>();
        Assert.IsNotNull(demo);
    }

    int Moved(float metres, string name = null) =>
        Enumerable.Range(0, demo.blocks.Length).Count(i => (name == null || demo.blocks[i].name == name)
            && Vector3.Distance(demo.blocks[i].position, demo.BlockStart(i)) > metres);

    [UnityTest]
    public IEnumerator StructuresAreStableAtRest() {
        yield return Load();
        yield return new WaitForSeconds(1.5f);
        Assert.AreEqual(0, Moved(0.1f), "nothing drifts without input");
        Assert.AreEqual(0, demo.Knocked);
    }

    [UnityTest]
    public IEnumerator LaunchGivesBallForwardVelocity() {
        yield return Load();
        demo.Launch();
        yield return new WaitForFixedUpdate();
        Assert.Greater(demo.ball.linearVelocity.z, 8f);
    }

    [UnityTest]
    public IEnumerator LaunchKnocksTheTower() {
        yield return Load();
        demo.Launch();
        yield return new WaitForSeconds(2.5f);
        Assert.GreaterOrEqual(Moved(0.5f, "Plank"), 2, "launch ball topples tower planks");
    }

    [UnityTest]
    public IEnumerator WreckingBallSmashesPyramid() {
        yield return Load();
        demo.Swing();
        yield return new WaitForSeconds(3f);
        Assert.IsFalse(demo.wreckingBall.isKinematic);
        Assert.GreaterOrEqual(Moved(0.5f, "Cube"), 3, "pyramid cubes displaced by the swing");
    }

    [UnityTest]
    public IEnumerator TapFiresProjectileThatHitsSomething() {
        yield return Load();
        var cam = Camera.main;
        Vector3 target = demo.blocks.First(b => b.name == "Plank").position + Vector3.up * 1.5f;
        var p = demo.FireAt(cam.WorldToScreenPoint(target));
        Assert.IsNotNull(p);
        Assert.Greater(p.linearVelocity.magnitude + 0.001f, 0f);
        yield return new WaitForSeconds(2.5f);
        Assert.AreEqual(1, demo.ProjectileCount);
        Assert.GreaterOrEqual(Moved(0.3f, "Plank"), 1, "projectile aimed at the tower moves planks");
    }

    [UnityTest]
    public IEnumerator BlastScattersAndCounterCounts() {
        yield return Load();
        demo.Blast();
        yield return new WaitForSeconds(3f);
        Assert.GreaterOrEqual(Moved(0.5f), 20, "explosion displaces most blocks");
        Assert.Greater(demo.Knocked, 0, "knocked counter increments");
    }

    [UnityTest]
    public IEnumerator ResetRestoresEverything() {
        yield return Load();
        demo.Blast(); demo.Swing(); demo.FireAt(new Vector2(Screen.width / 2f, Screen.height / 2f));
        yield return new WaitForSeconds(1.5f);
        demo.ResetAll();
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(0, Moved(0.05f), "all blocks back in place");
        Assert.IsTrue(demo.wreckingBall.isKinematic, "wrecking ball re-armed");
        Assert.AreEqual(0, demo.ProjectileCount, "projectiles cleared");
        Assert.Less(Vector3.Distance(demo.ball.position, demo.BallStart), 0.05f);
    }

    [UnityTest]
    public IEnumerator SlowMoTogglesTimeScale() {
        yield return Load();
        demo.ToggleSlowMo();
        Assert.AreEqual(0.3f, Time.timeScale, 1e-4f);
        demo.ToggleSlowMo();
        Assert.AreEqual(1f, Time.timeScale, 1e-4f);
    }
}
