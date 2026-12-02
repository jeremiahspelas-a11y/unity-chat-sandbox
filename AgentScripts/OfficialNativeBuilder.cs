public static class OfficialNativeBuilder {
    public static string All() {
        var prefab = NativeWallAuthoring.Build();
        return UnityEditor.AssetDatabase.GetAssetPath(prefab);
    }
}
