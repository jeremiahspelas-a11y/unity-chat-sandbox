using NUnit.Framework;
public class FarmStartupTests {
    [Test] public void PublishedBuildStartsInFarmNotPhysicsPlayground() {
        Assert.AreEqual("Assets/FarmLab.unity", SandboxBuild.WebScenes[0]);
        Assert.AreEqual("Assets/Sandbox.unity", SandboxBuild.WebScenes[1]);
    }
}
