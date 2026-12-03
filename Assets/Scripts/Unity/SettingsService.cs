using UnityEngine;

namespace BlockBlast.Unity
{
    public enum NeonTheme
    {
        NeonCyber = 0,
        Synthwave = 1,
        EmeraldMatrix = 2,
        ClassicBlue = 3
    }

    public static class SettingsService
    {
        private const string SfxKey = "BB_Setting_Sfx";
        private const string MusicKey = "BB_Setting_Music";
        private const string VoiceKey = "BB_Setting_Voice";
        private const string HapticsKey = "BB_Setting_Haptics";
        private const string ShakeKey = "BB_Setting_Shake";
        private const string ThemeKey = "BB_Setting_Theme";

        public static bool SfxEnabled
        {
            get => PlayerPrefs.GetInt(SfxKey, 1) == 1;
            set { PlayerPrefs.SetInt(SfxKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool MusicEnabled
        {
            get => PlayerPrefs.GetInt(MusicKey, 1) == 1;
            set { PlayerPrefs.SetInt(MusicKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool VoiceEnabled
        {
            get => PlayerPrefs.GetInt(VoiceKey, 1) == 1;
            set { PlayerPrefs.SetInt(VoiceKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool HapticsEnabled
        {
            get => PlayerPrefs.GetInt(HapticsKey, 1) == 1;
            set { PlayerPrefs.SetInt(HapticsKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool ScreenShakeEnabled
        {
            get => PlayerPrefs.GetInt(ShakeKey, 1) == 1;
            set { PlayerPrefs.SetInt(ShakeKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static NeonTheme Theme
        {
            get => (NeonTheme)Mathf.Clamp(PlayerPrefs.GetInt(ThemeKey, (int)NeonTheme.ClassicBlue), 0, 3);
            set { PlayerPrefs.SetInt(ThemeKey, (int)value); PlayerPrefs.Save(); }
        }

        public static string GetThemeDisplayName(NeonTheme theme)
        {
            switch (theme)
            {
                case NeonTheme.Synthwave: return "SYNTHWAVE";
                case NeonTheme.ClassicBlue: return "CLASSIC BLUE";
                case NeonTheme.EmeraldMatrix: return "MATRIX";
                case NeonTheme.NeonCyber:
                default: return "NEON CYBER";
            }
        }
    }
}
