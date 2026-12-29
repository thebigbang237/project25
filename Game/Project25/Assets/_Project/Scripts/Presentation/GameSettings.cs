using Game.App;
using UnityEngine;

namespace Game.Presentation
{
    /// <summary>Player preferences that persist between sessions on the device.</summary>
    public static class GameSettings
    {
        public static bool MusicOn = true;
        public static bool SoundOn = true;
        public static bool ReducedMotion;
        public static bool Vibration = true;
        /// <summary>0 easy, 1 normal, 2 hard. Matches Game.App.BotLevel.</summary>
        public static int BotLevel = 1;
        /// <summary>Index into BoardTheme.ByIndex. Read when the board is built, so a change shows at the next launch.</summary>
        public static int Theme;

        public static void Load()
        {
            MusicOn = PlayerPrefs.GetInt("settings.music", 1) == 1;
            SoundOn = PlayerPrefs.GetInt("settings.sound", 1) == 1;
            ReducedMotion = PlayerPrefs.GetInt("settings.reducedMotion", 0) == 1;
            BotLevel = PlayerPrefs.GetInt("settings.botLevel", 1);
            Vibration = PlayerPrefs.GetInt("settings.vibration", 1) == 1;
            Game.Presentation.Audio.Haptics.Enabled = Vibration;
            Theme = PlayerPrefs.GetInt("settings.theme", 0);

            // First run: follow the phone's language. Afterwards: whatever the player chose.
            int fallback = Application.systemLanguage == SystemLanguage.French ? Loc.French : Loc.English;
            Loc.Language = PlayerPrefs.GetInt("settings.language", fallback);
        }

        public static void Save()
        {
            PlayerPrefs.SetInt("settings.music", MusicOn ? 1 : 0);
            PlayerPrefs.SetInt("settings.sound", SoundOn ? 1 : 0);
            PlayerPrefs.SetInt("settings.reducedMotion", ReducedMotion ? 1 : 0);
            PlayerPrefs.SetInt("settings.language", Loc.Language);
            PlayerPrefs.SetInt("settings.botLevel", BotLevel);
            PlayerPrefs.SetInt("settings.vibration", Vibration ? 1 : 0);
            Game.Presentation.Audio.Haptics.Enabled = Vibration;
            PlayerPrefs.SetInt("settings.theme", Theme);
            PlayerPrefs.Save();
        }
    }
}
