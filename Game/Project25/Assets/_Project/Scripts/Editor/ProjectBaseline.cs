using UnityEditor;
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
        static ProjectBaseline()
        {
            // Run once automatically: the template ships with auto-rotation.
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.Portrait)
            {
                EditorApplication.delayCall += Apply;
            }
        }

        [MenuItem("Tools/Project/Apply Baseline Settings")]
        public static void Apply()
        {
            // Approved 2026-12-25: portrait-locked on phones.
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectBaseline] Baseline settings applied (portrait).");
        }
    }
}
