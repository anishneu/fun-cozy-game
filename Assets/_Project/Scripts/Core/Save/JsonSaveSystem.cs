using System;
using System.IO;
using UnityEngine;

namespace CozyGame.Core
{
    /// <summary>
    /// JSON files under persistentDataPath/saves. Writes go to a .tmp file first,
    /// then replace the real file, so a crash mid-write can't corrupt the save.
    /// </summary>
    public sealed class JsonSaveSystem : ISaveSystem
    {
        readonly string _root;

        public JsonSaveSystem(string rootFolder = null)
        {
            _root = rootFolder ?? Path.Combine(Application.persistentDataPath, "saves");
            Directory.CreateDirectory(_root);
        }

        public string RootFolder => _root;

        string PathFor(string key) => Path.Combine(_root, key + ".json");

        public bool Exists(string key) => File.Exists(PathFor(key));

        public bool TryLoad<T>(string key, out T data) where T : class
        {
            data = null;
            var path = PathFor(key);
            if (!File.Exists(path)) return false;
            try
            {
                data = JsonUtility.FromJson<T>(File.ReadAllText(path));
                return data != null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Could not read '{key}': {e.Message}");
                return false;
            }
        }

        public void Save<T>(string key, T data) where T : class
        {
            var path = PathFor(key);
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }

        public void Delete(string key)
        {
            var path = PathFor(key);
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
