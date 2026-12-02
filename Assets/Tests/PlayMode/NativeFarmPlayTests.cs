using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Runs the upgraded farm: characters really walk and animate; particles and audio really play.
/// The scene is prepared by the pipeline step FarmProductionPass.PrepareForTestsCli before PlayMode tests
/// (an IPrebuildSetup that rewrote assets while entering Play Mode stalled the run).
/// </summary>
public class NativeFarmPlayTests {

    IEnumerator Load() {
#if UNITY_EDITOR
        yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/FarmLab.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
        yield return SceneManager.LoadSceneAsync("FarmLab");
#endif
        yield return new WaitForSeconds(.5f);
    }

    [UnityTest] public IEnumerator CharactersWalkTheNavMeshAndAnimate() {
        yield return Load();
        var walkers = Object.FindObjectsByType<FarmVillager>(FindObjectsSortMode.None);
        Assert.GreaterOrEqual(walkers.Length, 2);
        yield return new WaitForSeconds(9f);
        foreach (var w in walkers) Assert.Greater(w.Travelled, 2f, w.name + " walked");
        var animator = walkers.Select(w => w.GetComponentInChildren<Animator>()).FirstOrDefault(a => a != null && a.runtimeAnimatorController != null);
        Assert.IsNotNull(animator, "Mecanim villager");
        Assert.IsTrue(animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"));
    }

    [UnityTest] public IEnumerator FireSmokeAndAudioPlay() {
        yield return Load();
        yield return new WaitForSeconds(2f);
        var ps = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        Assert.GreaterOrEqual(ps.Count(p => p.isPlaying && p.particleCount > 0), 2, "fire + smoke emitting");
        Assert.GreaterOrEqual(Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Count(a => a.isPlaying), 1);
    }
}
