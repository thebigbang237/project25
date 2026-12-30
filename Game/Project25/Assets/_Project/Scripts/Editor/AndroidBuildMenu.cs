using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Builds a development APK of the greybox scene into Builds/Android and logs the outcome.</summary>
    public static class AndroidBuildMenu
    {
        private const string LogPath = "Logs/dev-build.txt";
        private const string OutputPath = "../../Builds/Android/p25-greybox.apk";

        [MenuItem("Project/Build Android APK")]
        public static void Build()
        {
            Directory.CreateDirectory("Logs");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                File.WriteAllText(LogPath, "NOT SUPPORTED: Android Build Support is not installed for this editor version.\n");
                Debug.LogWarning("[Build] Android Build Support is not installed.");
                return;
            }

            File.WriteAllText(LogPath, "STARTED " + DateTime.Now.ToString("HH:mm:ss") + "\n");
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            // Online play uses plain sockets, which Unity's automatic detection does not see.
            PlayerSettings.Android.forceInternetPermission = true;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/_Project/Scenes/Sandbox_Greybox.unity" },
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            };

            try
            {
                var report = BuildPipeline.BuildPlayer(options);
                var summary = report.summary;
                File.AppendAllText(LogPath, "RESULT " + summary.result + " errors=" + summary.totalErrors
                    + " sizeMB=" + (summary.totalSize / (1024.0 * 1024.0)).ToString("0.0")
                    + " seconds=" + summary.totalTime.TotalSeconds.ToString("0") + "\n");
                foreach (var step in report.steps)
                {
                    foreach (var message in step.messages)
                    {
                        if (message.type == LogType.Error) File.AppendAllText(LogPath, "ERROR " + message.content + "\n");
                    }
                }
            }
            catch (Exception e)
            {
                File.AppendAllText(LogPath, "EXCEPTION " + e.Message + "\n");
            }
        }
    }
}
