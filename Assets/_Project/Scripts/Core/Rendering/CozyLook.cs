using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyGame.Core
{
    public enum LookPreset { CozyInterior, Daylight, Dusk, LofiRoom }

    /// <summary>Handles to tweak the mood at runtime (e.g. weather tint in the lobby).</summary>
    public sealed class CozyLookHandle
    {
        public Light Sun;
        public VolumeProfile Profile;
        public ColorAdjustments Color;
        public Vignette Vignette;

        /// <summary>The color filter the grading puts over the whole picture right now.</summary>
        public UnityEngine.Color Filter => Color != null ? Color.colorFilter.value : UnityEngine.Color.white;

        /// <summary>Overall color tint + exposure (used for weather moods).</summary>
        public void SetTint(UnityEngine.Color filter, float exposure)
        {
            if (Color == null) return;
            Color.colorFilter.Override(filter);
            Color.postExposure.Override(exposure);
        }
    }

    /// <summary>
    /// Scene mood in one call: ambient light, fog, sun, and post-processing
    /// (bloom, tonemapping, color grading, vignette).
    /// </summary>
    public static class CozyLook
    {
        public static CozyLookHandle Apply(Camera cam, LookPreset preset, Transform parent = null)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.renderShadows = true;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            Color sunColor; float sunIntensity; Vector3 sunEuler; Color filter; float exposure, saturation;

            switch (preset)
            {
                case LookPreset.CozyInterior:
                    RenderSettings.ambientSkyColor = new Color(0.55f, 0.47f, 0.42f);
                    RenderSettings.ambientEquatorColor = new Color(0.42f, 0.33f, 0.28f);
                    RenderSettings.ambientGroundColor = new Color(0.22f, 0.16f, 0.13f);
                    RenderSettings.fog = false;
                    sunColor = new Color(1f, 0.85f, 0.68f); sunIntensity = 0.9f; sunEuler = new Vector3(40, 150, 0);
                    filter = new Color(1f, 0.95f, 0.88f); exposure = 0.15f; saturation = 10f;
                    break;
                case LookPreset.LofiRoom:
                    RenderSettings.ambientSkyColor = new Color(0.7f, 0.62f, 0.66f);
                    RenderSettings.ambientEquatorColor = new Color(0.6f, 0.5f, 0.52f);
                    RenderSettings.ambientGroundColor = new Color(0.4f, 0.32f, 0.36f);
                    RenderSettings.fog = false;
                    sunColor = new Color(1f, 0.88f, 0.75f); sunIntensity = 0.6f; sunEuler = new Vector3(40, 150, 0);
                    filter = new Color(1f, 0.97f, 0.93f); exposure = 0.05f; saturation = 8f;
                    break;
                case LookPreset.Dusk:
                    RenderSettings.ambientSkyColor = new Color(0.55f, 0.45f, 0.55f);
                    RenderSettings.ambientEquatorColor = new Color(0.55f, 0.38f, 0.30f);
                    RenderSettings.ambientGroundColor = new Color(0.20f, 0.15f, 0.14f);
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.Linear;
                    RenderSettings.fogColor = new Color(0.62f, 0.48f, 0.45f);
                    RenderSettings.fogStartDistance = 25f;
                    RenderSettings.fogEndDistance = 90f;
                    sunColor = new Color(1f, 0.68f, 0.45f); sunIntensity = 1.3f; sunEuler = new Vector3(28, -40, 0);
                    filter = new Color(1f, 0.92f, 0.86f); exposure = 0.1f; saturation = 12f;
                    break;
                default:
                    RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
                    RenderSettings.ambientEquatorColor = new Color(0.55f, 0.58f, 0.55f);
                    RenderSettings.ambientGroundColor = new Color(0.25f, 0.24f, 0.20f);
                    RenderSettings.fog = true;
                    RenderSettings.fogMode = FogMode.Linear;
                    RenderSettings.fogColor = new Color(0.72f, 0.82f, 0.92f);
                    RenderSettings.fogStartDistance = 90f;
                    RenderSettings.fogEndDistance = 560f;
                    sunColor = new Color(1f, 0.95f, 0.85f); sunIntensity = 1.35f; sunEuler = new Vector3(50, -30, 0);
                    filter = Color.white; exposure = 0.05f; saturation = 15f;
                    break;
            }

            var sunGo = new GameObject("Sun");
            if (parent != null) sunGo.transform.SetParent(parent, false);
            sunGo.transform.rotation = Quaternion.Euler(sunEuler);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = sunColor;
            sun.intensity = sunIntensity;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            RenderSettings.sun = sun;

            var volGo = new GameObject("PostFX");
            if (parent != null) volGo.transform.SetParent(parent, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.sharedProfile = profile;

            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.55f);
            bloom.threshold.Override(0.95f);
            bloom.scatter.Override(0.7f);

            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.Neutral);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(exposure);
            color.saturation.Override(saturation);
            color.contrast.Override(6f);
            color.colorFilter.Override(filter);

            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.45f);

            // Lofi film grain on everything; stronger in the 2D room.
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium1);
            grain.intensity.Override(preset == LookPreset.LofiRoom ? 0.07f : 0.15f);
            grain.response.Override(0.7f);

            if (preset == LookPreset.LofiRoom)
            {
                // Rich, contrasty lofi color: deep shadows, saturated lamp light, no milky haze.
                bloom.intensity.Override(0.35f);
                bloom.threshold.Override(1f);
                vignette.intensity.Override(0.16f);
                color.contrast.Override(20f);
                color.saturation.Override(22f);
            }

            return new CozyLookHandle { Sun = sun, Profile = profile, Color = color, Vignette = vignette };
        }
    }
}
