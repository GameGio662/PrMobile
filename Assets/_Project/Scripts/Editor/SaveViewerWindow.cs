using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public class SaveViewerWindow : EditorWindow
{
    private Vector2 _scroll;
    private string _path;
    private SaveManager.SaveData _data;
    private string _status = "";

    [MenuItem("Tools/Match3/Save Viewer")]
    public static void Open()
    {
        GetWindow<SaveViewerWindow>("Save Viewer");
    }

    private void OnEnable()
    {
        _path = Path.Combine(Application.persistentDataPath, "save.json");
        LoadFromDisk();
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);

        using (new EditorGUILayout.VerticalScope("box"))
        {
            EditorGUILayout.LabelField("Save File", EditorStyles.boldLabel);
            EditorGUILayout.TextField("Path", _path);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Refresh", GUILayout.Width(90)))
                    LoadFromDisk();

                if (GUILayout.Button("Open Folder", GUILayout.Width(100)))
                    EditorUtility.RevealInFinder(_path);

                if (GUILayout.Button("Copy Path", GUILayout.Width(90)))
                {
                    EditorGUIUtility.systemCopyBuffer = _path;
                    _status = "Path copiato negli appunti.";
                }

                GUILayout.FlexibleSpace();

                GUI.backgroundColor = new Color(1f, 0.6f, 0.6f);
                if (GUILayout.Button("Reset Save", GUILayout.Width(100)))
                    ResetSave();
                GUI.backgroundColor = Color.white;
            }

            if (!string.IsNullOrEmpty(_status))
                EditorGUILayout.HelpBox(_status, MessageType.Info);
        }

        EditorGUILayout.Space(6);

        if (_data == null)
        {
            EditorGUILayout.HelpBox("Nessun save caricato. Premi Refresh.", MessageType.Warning);
            return;
        }

        using (new EditorGUILayout.VerticalScope("box"))
        {
            EditorGUILayout.LabelField("Metadata", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Created (UTC)", _data.createdUtc);
            EditorGUILayout.LabelField("Updated (UTC)", _data.updatedUtc);
            EditorGUILayout.LabelField("Levels Count", (_data.levels != null ? _data.levels.Count : 0).ToString());
        }

        EditorGUILayout.Space(6);

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        if (_data.levels == null || _data.levels.Count == 0)
        {
            EditorGUILayout.HelpBox("Non ci sono dati per livelli. Gioca una partita per popolare il save.", MessageType.Info);
        }
        else
        {
            foreach (var lvl in _data.levels)
            {
                using (new EditorGUILayout.VerticalScope("box"))
                {
                    EditorGUILayout.LabelField(lvl.levelId, EditorStyles.boldLabel);

                    DrawInt("Attempts", lvl.attempts);
                    DrawInt("Swaps Tried", lvl.swapsTried);
                    DrawInt("Swaps Valid", lvl.swapsValid);
                    DrawInt("Matches Resolved", lvl.matchesResolved);
                    DrawInt("Score Gained", lvl.scoreGained);
                    DrawInt("Wins", lvl.wins);
                    DrawInt("Losses", lvl.losses);

                    EditorGUILayout.LabelField("Last Session (sec)", lvl.lastSessionSeconds.ToString("0.00"));
                }
            }
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawInt(string label, int value)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(label, GUILayout.Width(140));
            EditorGUILayout.LabelField(value.ToString());
        }
    }

    private void LoadFromDisk()
    {
        try
        {
            if (!File.Exists(_path))
            {
                _data = null;
                _status = "save.json non trovato. Avvia il gioco e fai almeno una mossa, poi premi Refresh.";
                return;
            }

            string json = File.ReadAllText(_path);
            _data = JsonUtility.FromJson<SaveManager.SaveData>(json);

            if (_data == null)
                _status = "Impossibile leggere il save (JSON nullo o formato errato).";
            else
                _status = $"Caricato OK ({DateTime.Now:HH:mm:ss}).";
        }
        catch (Exception e)
        {
            _data = null;
            _status = $"Errore lettura save: {e.Message}";
        }

        Repaint();
    }

    private void ResetSave()
    {
        try
        {
            if (File.Exists(_path))
                File.Delete(_path);

            _data = null;
            _status = "Save cancellato. Avvia il gioco per rigenerarlo, poi Refresh.";
        }
        catch (Exception e)
        {
            _status = $"Errore reset save: {e.Message}";
        }

        Repaint();
    }
}