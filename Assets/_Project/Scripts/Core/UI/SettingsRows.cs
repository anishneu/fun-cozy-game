using System;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Settings rows shared by the lobby's Settings window and the games' own menus: a heading,
    /// an on/off switch, the volume sliders, and the "game feel" switches.
    /// </summary>
    public static class SettingsRows
    {
        public static void Heading(Transform parent, string text, IconKind icon)
        {
            var row = UiKit.HStack(parent, text, 8, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            UiKit.Icon(row.transform, icon, 22, UiKit.AccentColor);
            var t = UiKit.Label(row.transform, text, 22, TextAnchor.MiddleLeft, UiKit.TextColor);
            t.fontStyle = FontStyle.Bold;
            row.Size(height: 28);
        }

        public static void Switch(Transform parent, string label, bool on, Action<bool> changed)
        {
            var row = UiKit.HStack(parent, label, 14, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            row.Size(height: 42);
            UiKit.Switch(row.transform, on, changed);
            UiKit.Label(row.transform, label, 19, TextAnchor.MiddleLeft, UiKit.TextColor).Size(width: 340, height: 34);
        }

        /// <summary>Master / Music / Sound effects sliders.</summary>
        public static void AudioSliders(Transform parent)
        {
            Heading(parent, "Audio", IconKind.Bolt);
            Volume(parent, "Master", () => GameSettings.MasterVolume, v => GameSettings.MasterVolume = v, false);
            Volume(parent, "Music", () => GameSettings.MusicVolume, v => GameSettings.MusicVolume = v, false);
            Volume(parent, "Sound effects", () => GameSettings.SfxVolume, v => GameSettings.SfxVolume = v, true);
        }

        /// <summary>Camera shake, hit pause, control hints, fullscreen.</summary>
        public static void GameFeel(Transform parent)
        {
            Heading(parent, "In the game", IconKind.Sword);
            Switch(parent, "Camera shake", GameSettings.CameraShake, v => GameSettings.CameraShake = v);
            Switch(parent, "Hit pause on big hits", GameSettings.HitPause, v => GameSettings.HitPause = v);
            Switch(parent, "Show control hints", GameSettings.ControlHints, v => GameSettings.ControlHints = v);
            Switch(parent, "Fullscreen", GameSettings.Fullscreen, v => GameSettings.Fullscreen = v);
        }

        public static void Volume(Transform parent, string label, Func<float> get, Action<float> set, bool blip)
        {
            var row = UiKit.HStack(parent, label, 12, 0, TextAnchor.MiddleLeft);
            row.childForceExpandWidth = false;
            row.Size(height: 46);
            UiKit.Label(row.transform, label, 19, TextAnchor.MiddleLeft, UiKit.TextColor).Size(width: 150, height: 34);
            var val = UiKit.Label(row.transform, "", 18, TextAnchor.MiddleLeft, UiKit.MutedText);
            float lastBlip = 0f;
            UiKit.MakeSlider(row.transform, get(), v =>
            {
                set(v);
                val.text = Mathf.RoundToInt(v * 100f) + "%";
                if (blip && Time.unscaledTime - lastBlip > 0.12f) { lastBlip = Time.unscaledTime; Audio.Play(Sfx.UiHover); }
            }, 220f);
            val.text = Mathf.RoundToInt(get() * 100f) + "%";
            val.Size(width: 60, height: 34);
            val.transform.SetAsLastSibling();
        }
    }
}
