using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Applies owner-approved project settings through the Unity API, so they
    /// are not lost to hand-edited settings files. Safe to run repeatedly.
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectBaseline
    {
        // Approved 2026-12-25. The product name stays a placeholder until the game is named.
        private const string CompanyName = "Hoops&Codes";
        private const string PlaceholderBundleId = "com.hoopsandcodes.p25";

        static ProjectBaseline()
        {
            // Run once automatically while template values are still present.
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait
                || PlayerSettings.companyName != CompanyName)
            {
                EditorApplication.delayCall += Apply;
            }
        }

        [MenuItem("Project/Apply Baseline Settings")]
        public static void Apply()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.companyName = CompanyName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PlaceholderBundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, PlaceholderBundleId);

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBaseline] Baseline settings applied.");
        }
    }
}
