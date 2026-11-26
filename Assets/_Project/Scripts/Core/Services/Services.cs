using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// Minimal service locator. Services are registered once by <see cref="GameBootstrapper"/>
    /// and live for the whole session.
    /// </summary>
    public static class Services
    {
        static readonly Dictionary<Type, object> Map = new();

        // Clears the map when play mode starts, even with Domain Reload disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Map.Clear();

        public static void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            Map[typeof(T)] = service;
        }

        public static T Get<T>() where T : class
        {
            if (Map.TryGetValue(typeof(T), out var s)) return (T)s;
            throw new InvalidOperationException(
                $"Service '{typeof(T).Name}' is not registered. Did GameBootstrapper run?");
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Map.TryGetValue(typeof(T), out var s)) { service = (T)s; return true; }
            service = null;
            return false;
        }
    }
}
