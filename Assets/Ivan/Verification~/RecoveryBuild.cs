using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Ivan.Recovery.Editor
{
    public static class RecoveryBuild
    {
        public static void Build()
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Ivan/Recovery.unity" },
                target = BuildTarget.StandaloneOSX,
                locationPathName = "Build/Recovery.app"
            });
            if (report == null || report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("The standalone build failed. See the Unity build log.");
        }
    }
}
