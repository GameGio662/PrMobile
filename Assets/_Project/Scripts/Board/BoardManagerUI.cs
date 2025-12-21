using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardManagerUI : MonoBehaviour
{
    public enum BoardState { Idle, Swapping, Resolving, Refilling }
    public BoardState State { get; private set; } = BoardState.Idle;
    public bool CanInteract => State == BoardState.Idle;

    [Header("Level")]
    public LevelDefinition level;

    [Header("UI")]
    public RectTransform boardRoot;

    [Header("Prefabs")]
    public CellUI cellPrefab;
    public PieceUI piecePrefab;

    [Header("Pieces (5 colors)")]
    public Color[] pieceColors = new Color[5]
    {
        Color.red,
        Color.blue,
        Color.green,
        Color.yellow,
        new Color(0.7f, 0.3f, 0.9f)
    };

    [Header("Anim")]
    public float moveDuration = 0.12f;

    private int _w, _h;
    private float _cellSize;

    private CellType[,] _cellTypes;
    private CellUI[,] _cells;
    private PieceUI[,] _grid;

    public System.Action SwapTried;
    public System.Action SwapValid;
    public System.Action<int> MatchResolvedPoints;

    private void Start()
    {
        if (!level)
        {
            var catalog = Resources.Load<LevelCatalog>("LevelCatalog");
            if (catalog) level = catalog.GetCurrent();
        }

        if (!boardRoot || !level)
        {
            Debug.LogError("BoardRoot o Level non assegnati");
            return;
        }

        BuildFromLevel(level);
    }

    // BUILD MAP
    public void BuildFromLevel(LevelDefinition lvl)
    {
        lvl.GetLines();
        _w = lvl.width;
        _h = lvl.height;

        for (int i = boardRoot.childCount - 1; i >= 0; i--)
            Destroy(boardRoot.GetChild(i).gameObject);

        boardRoot.anchorMin = boardRoot.anchorMax = new Vector2(0.5f, 0.5f);
        boardRoot.pivot = new Vector2(0.5f, 0.5f);
        boardRoot.anchoredPosition = Vector2.zero;

        _cellSize = Mathf.Min(boardRoot.rect.width / _w, boardRoot.rect.height / _h);

        _cellTypes = new CellType[_w, _h];
        _cells = new CellUI[_w, _h];
        _grid = new PieceUI[_w, _h];

        // CELLS
        for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                var ct = lvl.GetCell(x, y);
                _cellTypes[x, y] = ct;

                if (cellPrefab != null)
                {
                    var cell = Instantiate(cellPrefab, boardRoot);
                    var rt = (RectTransform)cell.transform;

                    rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(_cellSize, _cellSize);
                    rt.anchoredPosition = CellToPos(x, y);

                    cell.Set(ct);
                    _cells[x, y] = cell;
                }
            }

        // PIECES
        for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                if (!IsPlayableCell(x, y)) continue;

                int typeId = lvl.HasInitialPiece(x, y, out var fixedId)
                    ? Mathf.Clamp(fixedId, 0, pieceColors.Length - 1)
                    : GetRandomTypeAvoidingInitialMatch(x, y);

                SpawnPiece(x, y, typeId);
            }

        State = BoardState.Idle;
    }

    // SPAWN
    private PieceUI SpawnPiece(int x, int y, int typeId)
    {
        var p = Instantiate(piecePrefab, boardRoot);

        p.Rect.anchorMin = p.Rect.anchorMax = new Vector2(0.5f, 0.5f);
        p.Rect.pivot = new Vector2(0.5f, 0.5f);
        p.Rect.sizeDelta = new Vector2(_cellSize, _cellSize);
        p.Rect.anchoredPosition = CellToPos(x, y);

        p.Init(this, x, y, typeId, null);
        p.SetColor(pieceColors[typeId]);

        _grid[x, y] = p;
        return p;
    }

    // INPUT / SWAP
    public void TrySwapFrom(PieceUI from, int dx, int dy)
    {
        if (!CanInteract) return;

        int nx = from.x + dx;
        int ny = from.y + dy;

        if (!InBounds(nx, ny)) return;
        if (!IsPlayableCell(nx, ny)) return;

        var other = _grid[nx, ny];
        if (!other) return;

        SwapTried?.Invoke();
        StartCoroutine(SwapRoutine(from, other));
    }

    private IEnumerator SwapRoutine(PieceUI a, PieceUI b)
    {
        State = BoardState.Swapping;

        yield return AnimateSwap(a, b);

        var matches = FindAllMatches();
        if (matches.Count == 0)
        {
            yield return AnimateSwap(a, b);
            State = BoardState.Idle;
            yield break;
        }

        SwapValid?.Invoke();
        yield return ResolveLoop();

        State = BoardState.Idle;
    }

    // RESOLVE
    private IEnumerator ResolveLoop()
    {
        while (true)
        {
            State = BoardState.Resolving;

            var matches = FindAllMatches();
            if (matches.Count == 0) break;

            int points = matches.Count * 10;
            MatchResolvedPoints?.Invoke(points);

            foreach (var p in matches)
            {
                if (_cellTypes[p.x, p.y] == CellType.Jelly)
                {
                    _cellTypes[p.x, p.y] = CellType.Normal;
                    _cells[p.x, p.y]?.ClearJelly();
                }

                _grid[p.x, p.y] = null;
                Destroy(p.gameObject);
            }

            yield return new WaitForSeconds(0.05f);
            yield return ApplyGravityAndRefill();
        }
    }

    // MATCH FINDER
    private HashSet<PieceUI> FindAllMatches()
    {
        var result = new HashSet<PieceUI>();

        for (int y = 0; y < _h; y++)
        {
            int run = 1;
            for (int x = 1; x < _w; x++)
            {
                if (_grid[x, y] && _grid[x - 1, y] &&
                    _grid[x, y].typeId == _grid[x - 1, y].typeId)
                    run++;
                else
                {
                    if (run >= 3)
                        for (int k = 0; k < run; k++)
                            result.Add(_grid[x - 1 - k, y]);
                    run = 1;
                }
            }
            if (run >= 3)
                for (int k = 0; k < run; k++)
                    result.Add(_grid[_w - 1 - k, y]);
        }

        for (int x = 0; x < _w; x++)
        {
            int run = 1;
            for (int y = 1; y < _h; y++)
            {
                if (_grid[x, y] && _grid[x, y - 1] &&
                    _grid[x, y].typeId == _grid[x, y - 1].typeId)
                    run++;
                else
                {
                    if (run >= 3)
                        for (int k = 0; k < run; k++)
                            result.Add(_grid[x, y - 1 - k]);
                    run = 1;
                }
            }
            if (run >= 3)
                for (int k = 0; k < run; k++)
                    result.Add(_grid[x, _h - 1 - k]);
        }

        return result;
    }

    // GRAVITY / REFILL
    private IEnumerator ApplyGravityAndRefill()
    {
        for (int x = 0; x < _w; x++)
        {
            List<int> playableYs = new();
            for (int y = _h - 1; y >= 0; y--)
                if (IsPlayableCell(x, y))
                    playableYs.Add(y);

            List<PieceUI> existing = new();
            foreach (int y in playableYs)
                if (_grid[x, y]) existing.Add(_grid[x, y]);

            foreach (int y in playableYs)
                _grid[x, y] = null;

            for (int i = 0; i < existing.Count; i++)
            {
                var p = existing[i];
                int targetY = playableYs[i];

                p.SetCoords(x, targetY);
                _grid[x, targetY] = p;
                StartCoroutine(MoveOne(p, CellToPos(x, targetY)));
            }

            for (int i = existing.Count; i < playableYs.Count; i++)
            {
                int targetY = playableYs[i];
                int typeId = Random.Range(0, pieceColors.Length);

                var p = SpawnPiece(x, targetY, typeId);
                p.Rect.anchoredPosition = CellToPos(x, playableYs[^1] - 1);
                StartCoroutine(MoveOne(p, CellToPos(x, targetY)));
            }
        }

        yield return new WaitForSeconds(moveDuration);
    }

    // ANIMATION
    private IEnumerator AnimateSwap(PieceUI a, PieceUI b)
    {
        int ax = a.x, ay = a.y;
        int bx = b.x, by = b.y;

        _grid[ax, ay] = b;
        _grid[bx, by] = a;

        a.SetCoords(bx, by);
        b.SetCoords(ax, ay);

        yield return MoveTogether(a, CellToPos(a.x, a.y), b, CellToPos(b.x, b.y));
    }

    private IEnumerator MoveOne(PieceUI p, Vector2 target)
    {
        Vector2 start = p.Rect.anchoredPosition;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / moveDuration;
            p.Rect.anchoredPosition = Vector2.Lerp(start, target, t);
            yield return null;
        }
        p.Rect.anchoredPosition = target;
    }

    private IEnumerator MoveTogether(PieceUI a, Vector2 at, PieceUI b, Vector2 bt)
    {
        Vector2 as0 = a.Rect.anchoredPosition;
        Vector2 bs0 = b.Rect.anchoredPosition;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / moveDuration;
            a.Rect.anchoredPosition = Vector2.Lerp(as0, at, t);
            b.Rect.anchoredPosition = Vector2.Lerp(bs0, bt, t);
            yield return null;
        }
        a.Rect.anchoredPosition = at;
        b.Rect.anchoredPosition = bt;
    }

    // HELPERS
    private Vector2 CellToPos(int x, int y)
    {
        float bw = _w * _cellSize;
        float bh = _h * _cellSize;

        float startX = -bw * 0.5f + _cellSize * 0.5f;
        float startY = bh * 0.5f - _cellSize * 0.5f;

        return new Vector2(startX + x * _cellSize, startY - y * _cellSize);
    }

    private bool InBounds(int x, int y) =>
        x >= 0 && x < _w && y >= 0 && y < _h;

    private bool IsPlayableCell(int x, int y)
    {
        var ct = _cellTypes[x, y];
        return ct == CellType.Normal || ct == CellType.Jelly;
    }

    private int GetRandomTypeAvoidingInitialMatch(int x, int y)
    {
        int tries = 0;
        int t;
        do
        {
            t = Random.Range(0, pieceColors.Length);
            tries++;
        }
        while (CreatesMatchAt(x, y, t) && tries < 50);
        return t;
    }

    private bool CreatesMatchAt(int x, int y, int type)
    {
        if (x >= 2 && _grid[x - 1, y] && _grid[x - 2, y])
            if (_grid[x - 1, y].typeId == type && _grid[x - 2, y].typeId == type)
                return true;

        if (y >= 2 && _grid[x, y - 1] && _grid[x, y - 2])
            if (_grid[x, y - 1].typeId == type && _grid[x, y - 2].typeId == type)
                return true;

        return false;
    }
}