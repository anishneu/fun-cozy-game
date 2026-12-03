using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Player preferences from Settings (kept in PlayerPrefs): display (fullscreen, vsync, frame
    /// cap), audio volumes and gameplay feel (camera shake, hit pause, mouse sensitivity, control hints).
    /// </summary>
    public static class GameSettings
    {
        static bool B(string k, bool d) => PlayerPrefs.GetInt("cozy." + k, d ? 1 : 0) == 1;
        static void SetB(string k, bool v) { PlayerPrefs.SetInt("cozy." + k, v ? 1 : 0); PlayerPrefs.Save(); }
        static float F(string k, float d) => PlayerPrefs.GetFloat("cozy." + k, d);
        static void SetF(string k, float v) { PlayerPrefs.SetFloat("cozy." + k, v); PlayerPrefs.Save(); }

        public static bool Fullscreen { get => B("fullscreen", true); set { SetB("fullscreen", value); Apply(); } }
        public static bool VSync { get => B("vsync", true); set { SetB("vsync", value); Apply(); } }
        /// <summary>0 = no cap, otherwise frames per second.</summary>
        public static int FrameCap { get => PlayerPrefs.GetInt("cozy.framecap", 0); set { PlayerPrefs.SetInt("cozy.framecap", value); PlayerPrefs.Save(); Apply(); } }
        public static bool CameraShake { get => B("shake", true); set => SetB("shake", value); }
        public static bool HitPause { get => B("hitpause", true); set => SetB("hitpause", value); }
        public static bool ControlHints { get => B("hints", true); set => SetB("hints", value); }
        /// <summary>Multiplier on mouse look (0.4 .. 2).</summary>
        public static float MouseSensitivity { get => F("mouse", 1f); set => SetF("mouse", Mathf.Clamp(value, 0.4f, 2f)); }

        /// <summary>Volumes 0..1: everything, the music, the sound effects.</summary>
        public static float MasterVolume { get => F("vol.master", 0.8f); set { SetF("vol.master", Mathf.Clamp01(value)); Audio.ApplyVolumes(); } }
        public static float MusicVolume { get => F("vol.music", 0.55f); set { SetF("vol.music", Mathf.Clamp01(value)); Audio.ApplyVolumes(); } }
        public static float SfxVolume { get => F("vol.sfx", 0.8f); set { SetF("vol.sfx", Mathf.Clamp01(value)); Audio.ApplyVolumes(); } }

        public static readonly int[] FrameCaps = { 0, 30, 60, 120, 144 };

        public static void Apply()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            Application.targetFrameRate = FrameCap > 0 ? FrameCap : -1;
#if !UNITY_EDITOR
            Screen.fullScreen = Fullscreen;
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init() => Apply();
    }
}
