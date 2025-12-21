using UnityEditor;
using UnityEngine;

public class Match3LevelEditorWindow : EditorWindow
{
    private LevelDefinition level;
    private LevelCatalog catalog;

    private int paintIndex = 0; 
    private readonly string[] paintLabels = { "Normal (.)", "Empty (_)", "Blocked (#)", "Jelly (J)" };

    private Vector2 scroll;

    [MenuItem("Tools/Match3/Level Editor")]
    public static void Open()
    {
        GetWindow<Match3LevelEditorWindow>("Match3 Level Editor");
    }

    private void OnEnable()
    {
        catalog = Resources.Load<LevelCatalog>("LevelCatalog");
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);

        using (new EditorGUILayout.VerticalScope("box"))
        {
            catalog = (LevelCatalog)EditorGUILayout.ObjectField("Level Catalog (Resources)", catalog, typeof(LevelCatalog), false);
            level = (LevelDefinition)EditorGUILayout.ObjectField("Level", level, typeof(LevelDefinition), false);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Create New Level"))
                    CreateNewLevelAsset();

                GUI.enabled = level != null;
                if (GUILayout.Button("Save"))
                    SaveLevel();
                GUI.enabled = true;
            }
        }

        if (level == null)
        {
            EditorGUILayout.HelpBox("Seleziona un LevelDefinition oppure creane uno nuovo.", MessageType.Info);
            return;
        }

        level.GetLines();

        using (new EditorGUILayout.VerticalScope("box"))
        {
            EditorGUILayout.LabelField("Paint", EditorStyles.boldLabel);
            paintIndex = GUILayout.Toolbar(paintIndex, paintLabels);

            EditorGUILayout.Space(6);

            using (new EditorGUILayout.HorizontalScope())
            {
                level.width = EditorGUILayout.IntField("Width", Mathf.Max(1, level.width));
                level.height = EditorGUILayout.IntField("Height", Mathf.Max(1, level.height));

                if (GUILayout.Button("Apply Resize", GUILayout.Width(110)))
                {
                    ResizeMap(level.width, level.height);
                }
            }
        }

        EditorGUILayout.Space(6);

        DrawGrid();

        EditorGUILayout.Space(8);

        using (new EditorGUILayout.VerticalScope("box"))
        {
            EditorGUILayout.LabelField("Quick Test", EditorStyles.boldLabel);

            if (catalog == null)
            {
                EditorGUILayout.HelpBox("Per usare Play This Level crea/assegna un LevelCatalog in Resources/LevelCatalog.asset", MessageType.Warning);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Set As Current Override"))
                {
                    Undo.RecordObject(catalog, "Set Current Override");
                    catalog.currentOverride = level;
                    EditorUtility.SetDirty(catalog);
                    AssetDatabase.SaveAssets();
                }

                if (GUILayout.Button("Clear Override"))
                {
                    Undo.RecordObject(catalog, "Clear Current Override");
                    catalog.currentOverride = null;
                    EditorUtility.SetDirty(catalog);
                    AssetDatabase.SaveAssets();
                }

                if (GUILayout.Button("Play This Level"))
                {
                    Undo.RecordObject(catalog, "Play This Level");
                    catalog.currentOverride = level;
                    EditorUtility.SetDirty(catalog);
                    AssetDatabase.SaveAssets();

                    EditorApplication.isPlaying = true;
                }
            }
        }
    }

    private void DrawGrid()
    {
        var lines = GetLinesExact(level.width, level.height);

        const float cellSize = 24f;

        scroll = EditorGUILayout.BeginScrollView(scroll);

        for (int y = 0; y < level.height; y++)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(y.ToString("00"), GUILayout.Width(24));

                for (int x = 0; x < level.width; x++)
                {
                    char c = lines[y][x];

                    string label = c.ToString();
                    if (GUILayout.Button(label, GUILayout.Width(cellSize), GUILayout.Height(cellSize)))
                    {
                        char newChar = PaintChar();
                        lines[y] = ReplaceChar(lines[y], x, newChar);
                        ApplyLines(lines);
                    }
                }
            }
        }

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Map (raw)", EditorStyles.boldLabel);
        level.map = EditorGUILayout.TextArea(level.map, GUILayout.MinHeight(120));
    }

    private char PaintChar()
    {
        return paintIndex switch
        {
            0 => '.',
            1 => '_',
            2 => '#',
            3 => 'J',
            _ => '.'
        };
    }

    private void SaveLevel()
    {
        EditorUtility.SetDirty(level);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private void CreateNewLevelAsset()
    {
        var asset = CreateInstance<LevelDefinition>();
        asset.map =
@"........
........
........
........
........
........
........
........";

        string path = EditorUtility.SaveFilePanelInProject(
            "Create LevelDefinition",
            "Level_01",
            "asset",
            "Scegli dove salvare il livello");

        if (string.IsNullOrEmpty(path)) return;

        AssetDatabase.CreateAsset(asset, path);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        level = asset;
        Selection.activeObject = level;
        EditorGUIUtility.PingObject(level);
    }

    private void ResizeMap(int newW, int newH)
    {
        newW = Mathf.Max(1, newW);
        newH = Mathf.Max(1, newH);

        var oldLines = GetLinesExact(level.width, level.height);

       
        string[] newLines = new string[newH];
        for (int y = 0; y < newH; y++)
        {
            char[] row = new char[newW];
            for (int x = 0; x < newW; x++) row[x] = '.';
            newLines[y] = new string(row);
        }

       
        int copyW = Mathf.Min(level.width, newW);
        int copyH = Mathf.Min(level.height, newH);

        for (int y = 0; y < copyH; y++)
        {
            for (int x = 0; x < copyW; x++)
            {
                newLines[y] = ReplaceChar(newLines[y], x, oldLines[y][x]);
            }
        }

        level.width = newW;
        level.height = newH;
        ApplyLines(newLines);
    }

    private string[] GetLinesExact(int w, int h)
    {
        
        string normalized = (level.map ?? "").Replace("\r", "");
        string[] src = normalized.Split('\n');

        string[] lines = new string[h];
        for (int y = 0; y < h; y++)
        {
            string line = y < src.Length ? src[y] : "";
            if (line.Length < w) line = line.PadRight(w, '.');
            if (line.Length > w) line = line.Substring(0, w);
            lines[y] = line;
        }
        return lines;
    }

    private void ApplyLines(string[] lines)
    {
        level.map = string.Join("\n", lines);
        EditorUtility.SetDirty(level);
    }

    private string ReplaceChar(string s, int index, char c)
    {
        char[] arr = s.ToCharArray();
        arr[index] = c;
        return new string(arr);
    }
}