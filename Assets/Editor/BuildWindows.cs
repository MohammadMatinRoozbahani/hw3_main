using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public static class BuildWindows
{
    [MenuItem("Starberry Patrol/Build Windows x64")]
    public static void Build()
    {
        const BuildTarget target = BuildTarget.StandaloneWindows64;
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
            throw new BuildFailedException("Install Windows Build Support in Unity Hub.");

        List<string> scenes = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled)
                scenes.Add(scene.path);
        }

        string folder = Path.Combine("Build", "Windows");
        Directory.CreateDirectory(folder);
        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            target = target,
            targetGroup = BuildTargetGroup.Standalone,
            locationPathName = Path.Combine(folder, "Starberry Patrol.exe")
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Windows build: " + report.summary.result);
    }
}
