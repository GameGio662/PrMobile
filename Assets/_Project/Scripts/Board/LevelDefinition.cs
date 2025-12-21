using UnityEngine;

public enum CellType
{
    Normal,   // ci può stare un pezzo
    Empty,    // buco: niente cella/pezzo
    Blocked,  // cella non giocabile (ostacolo)
    Jelly     // cella giocabile con jelly sopra
}

[CreateAssetMenu(menuName = "Match3/Level Definition")]
public class LevelDefinition : ScriptableObject
{
    public string levelId = "Level_01";

    [Header("Board")]
    public int width = 8;
    public int height = 8;

    [Header("Map (usa caratteri)")]
    [TextArea(6, 20)]
    public string map =
@"........
........
........
........
........
........
........
........";

    public int[] initialPieces;

    public int moves = 20;
    public int goalValue = 1000;

    public CellType GetCell(int x, int y)
    {
        var lines = GetLines();
        if (lines == null || lines.Length == 0) return CellType.Normal;

        if (y < 0 || y >= lines.Length) return CellType.Normal;
        var line = lines[y];
        if (x < 0 || x >= line.Length) return CellType.Normal;

        char c = line[x];
        return c switch
        {
            '.' => CellType.Normal,
            '_' => CellType.Empty,
            '#' => CellType.Blocked,
            'J' => CellType.Jelly,
            _ => CellType.Normal
        };
    }

    public bool HasInitialPiece(int x, int y, out int typeId)
    {
        typeId = -1;
        if (initialPieces == null || initialPieces.Length != width * height) return false;
        typeId = initialPieces[y * width + x];
        return typeId >= 0;
    }

    public string[] GetLines()
    {
        if (string.IsNullOrWhiteSpace(map)) return null;

        var normalized = map.Replace("\r", "");
        var lines = normalized.Split('\n');

        height = lines.Length;
        width = 0;
        for (int i = 0; i < lines.Length; i++)
            width = Mathf.Max(width, lines[i].Length);

        if (initialPieces == null || initialPieces.Length != width * height)
        {
            initialPieces = new int[width * height];
            for (int i = 0; i < initialPieces.Length; i++) initialPieces[i] = -1;
        }

        return lines;
    }

    private void OnValidate()
    {
        GetLines(); 
    }
}