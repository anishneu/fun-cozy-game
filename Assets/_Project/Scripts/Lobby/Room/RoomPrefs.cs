using UnityEngine;

namespace CozyGame.Lobby
{
    /// <summary>
    /// The player's choice of weather and time of day for the room (Settings > Room), kept in
    /// PlayerPrefs. -1 = automatic (weather changes every 30 minutes; time follows the real clock).
    /// </summary>
    public static class RoomPrefs
    {
        public static readonly string[] TimeNames = { "Day", "Sunset", "Night" };
        static readonly float[] TimeValues = { 0.3f, 0.62f, 1f };

        /// <summary>-1 automatic, otherwise a <see cref="Weather"/>.</summary>
        public static int WeatherChoice
        {
            get => PlayerPrefs.GetInt("cozy.weather", -1);
            set { PlayerPrefs.SetInt("cozy.weather", value); PlayerPrefs.Save(); }
        }

        /// <summary>-1 automatic (real clock), otherwise an index into <see cref="TimeNames"/>.</summary>
        public static int TimeChoice
        {
            get => PlayerPrefs.GetInt("cozy.timeofday", -1);
            set { PlayerPrefs.SetInt("cozy.timeofday", value); PlayerPrefs.Save(); ApplyTime(); }
        }

        /// <summary>Pin the room's time of day to the choice (or let it follow the clock).</summary>
        public static void ApplyTime()
        {
            int t = TimeChoice;
            RoomLighting.Pin(t >= 0 && t < TimeValues.Length ? TimeValues[t] : (float?)null);
        }
    }
}
