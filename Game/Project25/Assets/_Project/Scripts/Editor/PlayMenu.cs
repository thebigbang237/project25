using Game.Presentation.Greybox;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Shortcuts for starting the greybox prototype from the menu bar.</summary>
    public static class PlayMenu
    {
        [MenuItem("Project/Play Greybox")]
        public static void Play()
        {
            PlayerPrefs.DeleteKey(GreyboxGame.AutoBotsPrefKey);
            PlayerPrefs.DeleteKey(GreyboxGame.ScriptedRollsPrefKey);
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Four bots at high speed: a quick end-to-end check that a full match completes.</summary>
        [MenuItem("Project/Play Bot Match")]
        public static void PlayBots()
        {
            PlayerPrefs.DeleteKey(GreyboxGame.ScriptedRollsPrefKey);
            PlayerPrefs.SetInt(GreyboxGame.AutoBotsPrefKey, 1);
            PlayerPrefs.Save();
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Red (human) opens with 6, 6, 2 so that pawn selection can be tried straight away.</summary>
        [MenuItem("Project/Play Scripted Test")]
        public static void PlayScripted()
        {
            PlayerPrefs.DeleteKey(GreyboxGame.AutoBotsPrefKey);
            PlayerPrefs.SetString(GreyboxGame.ScriptedRollsPrefKey, "6,6,2");
            PlayerPrefs.Save();
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Project/Stop Play")]
        public static void Stop()
        {
            EditorApplication.ExitPlaymode();
        }
    }
}
