using System;
using System.IO;
using UnityEngine;

namespace ButterflyGarden.Core
{
    public interface ISaveStorage
    {
        string Load();
        void Save(string json);
    }

    public sealed class MemoryStorage : ISaveStorage
    {
        public string Json;
        public int Writes;
        public string Load() => Json;
        public void Save(string json) { Json = json; Writes++; }
    }

    /// <summary>
    /// Local JSON file with write-to-temp-then-replace, so a crash mid-write never corrupts the save.
    /// NOTE: local storage can be edited by the player; this is not a secure, cross-device economy.
    /// </summary>
    public sealed class FileStorage : ISaveStorage
    {
        readonly string _path;
        public FileStorage(string path) { _path = path; }
        public string Path => _path;

        public string Load()
        {
            try
            {
                if (File.Exists(_path)) return File.ReadAllText(_path);
                string bak = _path + ".bak";
                if (File.Exists(bak)) return File.ReadAllText(bak);
            }
            catch (Exception e) { Debug.LogWarning("Save load failed: " + e.Message); }
            return null;
        }

        public void Save(string json)
        {
            string tmp = _path + ".tmp";
            File.WriteAllText(tmp, json);
            if (File.Exists(_path)) File.Replace(tmp, _path, _path + ".bak");
            else File.Move(tmp, _path);
        }
    }

    public sealed class SaveSystem
    {
        readonly ISaveStorage _storage;
        public GameData Data { get; private set; }
        public event Action Saved;

        public SaveSystem(ISaveStorage storage)
        {
            _storage = storage;
            Load();
        }

        public void Load()
        {
            GameData d = null;
            string json = _storage.Load();
            if (!string.IsNullOrEmpty(json))
            {
                try { d = JsonUtility.FromJson<GameData>(json); }
                catch (Exception e) { Debug.LogWarning("Save parse failed, starting fresh: " + e.Message); }
            }
            Data = d ?? new GameData();
            Data.Normalize();
        }

        public void Save()
        {
            _storage.Save(JsonUtility.ToJson(Data));
            Saved?.Invoke();
        }

        public void ResetAll()
        {
            Data = new GameData();
            Data.Normalize();
            Save();
        }
    }
}
