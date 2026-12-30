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
            PlayerPrefs.DeleteKey(GreyboxGame.ScenarioPrefKey);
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

        /// <summary>Bots play two checkpoint duels (tie then win, then a loss); screenshots go to Logs/shots.</summary>
        [MenuItem("Project/Play Duel Test")]
        public static void PlayDuel()
        {
            PlayerPrefs.DeleteKey(GreyboxGame.AutoBotsPrefKey);
            PlayerPrefs.DeleteKey(GreyboxGame.ScriptedRollsPrefKey);
            PlayerPrefs.SetString(GreyboxGame.ScenarioPrefKey, "duel");
            PlayerPrefs.Save();
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Shows a tiles board in every theme in turn; screenshots go to Logs/shots/theme-N.png.</summary>
        [MenuItem("Project/Play Theme Test")]
        public static void PlayThemes()
        {
            PlayerPrefs.DeleteKey(GreyboxGame.AutoBotsPrefKey);
            PlayerPrefs.DeleteKey(GreyboxGame.ScriptedRollsPrefKey);
            PlayerPrefs.SetInt("settings.theme", 0);
            PlayerPrefs.SetString(GreyboxGame.ScenarioPrefKey, "theme0");
            PlayerPrefs.Save();
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Plays a whole match against the game server on this PC (start it first: dotnet run in Server).</summary>
        [MenuItem("Project/Play Online Test")]
        public static void PlayOnline()
        {
            PlayerPrefs.DeleteKey(GreyboxGame.AutoBotsPrefKey);
            PlayerPrefs.DeleteKey(GreyboxGame.ScriptedRollsPrefKey);
            PlayerPrefs.SetString(GreyboxGame.ScenarioPrefKey, "online");
            PlayerPrefs.Save();
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Four bots play a whole knockout series (two pawns each); result in Logs/dev-runtime.txt.</summary>
        [MenuItem("Project/Play Knockout Test")]
        public static void PlayKnockout()
        {
            PlayerPrefs.DeleteKey(GreyboxGame.AutoBotsPrefKey);
            PlayerPrefs.DeleteKey(GreyboxGame.ScriptedRollsPrefKey);
            PlayerPrefs.SetString(GreyboxGame.ScenarioPrefKey, "knockout");
            PlayerPrefs.Save();
            EditorApplication.EnterPlaymode();
        }

        /// <summary>Runs all tutorial lessons automatically; screenshots go to Logs/shots.</summary>
        [MenuItem("Project/Play Tutorial Test")]
        public static void PlayTutorial()
        {
            PlayerPrefs.DeleteKey(GreyboxGame.AutoBotsPrefKey);
            PlayerPrefs.DeleteKey(GreyboxGame.ScriptedRollsPrefKey);
            PlayerPrefs.SetString(GreyboxGame.ScenarioPrefKey, "tutorial");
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
