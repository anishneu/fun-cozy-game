using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Loads ScriptableObject data from Resources (Assets/_Project/Resources/Data/...).
    /// If an asset is missing, the in-code default is used, so the game always runs.
    /// Edit the assets in the Inspector to tune the game.
    /// </summary>
    public static class DataLoader
    {
        static readonly Dictionary<string, ScriptableObject> Cache = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Cache.Clear();

        public static T Load<T>(string resourcesPath, Func<T> fallback) where T : ScriptableObject
        {
            if (Cache.TryGetValue(resourcesPath, out var cached) && cached != null) return (T)cached;
            var asset = Resources.Load<T>(resourcesPath);
            if (asset == null) asset = fallback();
            Cache[resourcesPath] = asset;
            return asset;
        }
    }
}
