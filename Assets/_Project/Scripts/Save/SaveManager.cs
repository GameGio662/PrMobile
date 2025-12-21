using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    [Serializable]
    public class LevelSaveData
    {
        public string levelId;

        public int attempts;
        public int swapsTried;
        public int swapsValid;
        public int matchesResolved;
        public int scoreGained;
        public int wins;
        public int losses;

        public float lastSessionSeconds;
    }

    [Serializable]
    public class SaveData
    {
        public string createdUtc = DateTime.UtcNow.ToString("o");
        public string updatedUtc = DateTime.UtcNow.ToString("o");
        public List<LevelSaveData> levels = new List<LevelSaveData>();
    }

    public SaveData Data { get; private set; } = new SaveData();

    private string _path;
    private LevelSaveData _current;
    private float _sessionStartTime;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        _path = Path.Combine(Application.persistentDataPath, "save.json");
        Load();
    }

    // LEVEL SESSION
    public void BeginLevel(string levelId)
    {
        _current = GetOrCreate(levelId);
        _current.attempts++;
        _sessionStartTime = Time.realtimeSinceStartup;
        Save();
    }

    public void EndLevel(bool win)
    {
        if (_current == null) return;

        _current.lastSessionSeconds = Time.realtimeSinceStartup - _sessionStartTime;
        if (win) _current.wins++;
        else _current.losses++;

        Save();
    }

    // EVENTS
    public void AddSwapTried()
    {
        if (_current == null) return;
        _current.swapsTried++;
        Save();
    }

    public void AddSwapValid()
    {
        if (_current == null) return;
        _current.swapsValid++;
        Save();
    }

    public void AddMatchResolved(int points)
    {
        if (_current == null) return;
        _current.matchesResolved++;
        _current.scoreGained += Mathf.Max(0, points);
        Save();
    }

    // SAVE / LOAD
    private LevelSaveData GetOrCreate(string levelId)
    {
        var ls = Data.levels.Find(x => x.levelId == levelId);
        if (ls == null)
        {
            ls = new LevelSaveData { levelId = levelId };
            Data.levels.Add(ls);
        }
        return ls;
    }

    public void Save()
    {
        try
        {
            Data.updatedUtc = DateTime.UtcNow.ToString("o");
            string json = JsonUtility.ToJson(Data, true);
            File.WriteAllText(_path, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Save failed: {e.Message}");
        }
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                Save();
                return;
            }

            string json = File.ReadAllText(_path);
            Data = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Load failed: {e.Message}");
            Data = new SaveData();
        }
    }

    // Debug
    public string GetSavePath() => _path;
}