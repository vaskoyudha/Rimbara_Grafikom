using System.Reflection;
using Rimbara.Editor;
using UnityEditor;

public static class Step3RefreshFirePrefab
{
    public static string Main()
    {
        MethodInfo method = typeof(ProjectBuilder).GetMethod("CreateFirePrefab", BindingFlags.NonPublic | BindingFlags.Static);
        if (method == null) return "ERROR: CreateFirePrefab not found.";
        method.Invoke(null, null);
        AssetDatabase.SaveAssets();
        return "OK: RemainingFire.prefab refreshed with larger particles, glow and collider.";
    }
}
