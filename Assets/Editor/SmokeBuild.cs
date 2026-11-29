using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Rimbara.Editor
{
    /// <summary>
    /// Opt-in smoke players. The runtime smoke driver is compiled only when
    /// RIMBARA_SMOKE is defined, so release builds contain gameplay code only.
    /// </summary>
    public static class SmokeBuild
    {
        private const string Define = "RIMBARA_SMOKE";

        [MenuItem("RIMBARA/Build smoke-test player (Main)")]
        public static void BuildMain() =>
            Build(ProjectBuilder.ScenePath, "Builds/Smoke-Main", "RIMBARA-smoke");

        [MenuItem("RIMBARA/Build smoke-test player (FromAshes)")]
        public static void BuildStoryline() =>
            Build(StorylineBuilder.ScenePath, "Builds/Smoke-Storyline", "RIMBARA-FromAshes-smoke");

        private static void Build(string scene, string folder, string name)
        {
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            NamedBuildTarget named = NamedBuildTarget.FromBuildTargetGroup(
                BuildPipeline.GetBuildTargetGroup(target));
            string before = PlayerSettings.GetScriptingDefineSymbols(named);
            bool added = !before.Split(';').Contains(Define);
            if (added)
                PlayerSettings.SetScriptingDefineSymbols(named,
                    before.Length > 0 ? before + ";" + Define : Define);
            try
            {
                string output = Path.GetFullPath(Path.Combine(folder,
                    name + (target == BuildTarget.StandaloneWindows64 ? ".exe" : "")));
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { scene },
                    locationPathName = output,
                    target = target,
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Smoke build failed: " + report.summary.result);
                Debug.Log("Smoke build: " + output);
            }
            finally
            {
                if (added) PlayerSettings.SetScriptingDefineSymbols(named, before);
            }
        }
    }
}
