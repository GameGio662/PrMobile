using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardManagerUI : MonoBehaviour
{
    public enum BoardState { Idle, Swapping, Resolving, Refilling }
    public BoardState State { get; private set; } = BoardState.Idle;
    public bool CanInteract => State == BoardState.Idle;

    [Header("Level / Map")]
    public LevelDefinition level; 

    [Header("UI Board")]
    public RectTransform boardRoot;

    [Header("Prefabs")]
    public CellUI cellPrefab;    
    public PieceUI piecePrefab;  

    [Header("Pieces Look")]
    public Sprite basePieceSprite; 
    public Color[] pieceColors = new Color[5]
    {
        new Color(0.95f, 0.25f, 0.25f), // rosso
        new Color(0.25f, 0.55f, 0.95f), // blu
        new Color(0.25f, 0.85f, 0.45f), // verde
        new Color(0.95f, 0.85f, 0.25f), // giallo
        new Color(0.75f, 0.35f, 0.95f), // viola
    };
    private CellUI[,] _cells;


    [Header("Anim")]
    public float moveDuration = 0.12f;

    private int _w, _h;
    private float _cellSize;

    private CellType[,] _cellTypes; 
    private PieceUI[,] _grid;

    public System.Action MoveUsed;
    public System.Action<int> ScoreAdded;

    private void Start()
    {
        if (!boardRoot)
        {
            Debug.LogError("BoardRoot non assegnato!");
            return;
        }

        BuildFromLevel(level);
    }

    // BUILD MAP + INITIAL SPAWN
    public void BuildFromLevel(LevelDefinition lvl)
    {
        if (!lvl)
        {
            Debug.LogError("LevelDefinition mancante!");
            return;
        }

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
        _grid = new PieceUI[_w, _h];
        _cells = new CellUI[_w, _h];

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

        for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                if (!IsPlayableCell(x, y)) continue;

                int typeId;
                if (lvl.HasInitialPiece(x, y, out var fixedId))
                    typeId = Mathf.Clamp(fixedId, 0, pieceColors.Length - 1);
                else
                    typeId = GetRandomTypeAvoidingInitialMatch(x, y);

                SpawnPiece(x, y, typeId, instant: true);
            }

        State = BoardState.Idle;
    }

    private bool IsPlayableCell(int x, int y)
    {
        var ct = _cellTypes[x, y];
        return ct == CellType.Normal || ct == CellType.Jelly;
    }

    private int GetRandomTypeAvoidingInitialMatch(int x, int y)
    {
        int tries = 0;
        int type;
        do
        {
            type = Random.Range(0, pieceColors.Length);
            tries++;
        }
        while (CreatesMatchAt(x, y, type) && tries < 50);

        return type;
    }

    private bool CreatesMatchAt(int x, int y, int type)
    {
        if (x >= 2 && IsPlayableCell(x, y) && IsPlayableCell(x - 1, y) && IsPlayableCell(x - 2, y))
        {
            var a = _grid[x - 1, y];
            var b = _grid[x - 2, y];
            if (a && b && a.typeId == type && b.typeId == type) return true;
        }

        if (y >= 2 && IsPlayableCell(x, y) && IsPlayableCell(x, y - 1) && IsPlayableCell(x, y - 2))
        {
            var a = _grid[x, y - 1];
            var b = _grid[x, y - 2];
            if (a && b && a.typeId == type && b.typeId == type) return true;
        }

        return false;
    }

    private PieceUI SpawnPiece(int x, int y, int typeId, bool instant)
    {
        var p = Instantiate(piecePrefab, boardRoot);

        p.Rect.anchorMin = p.Rect.anchorMax = new Vector2(0.5f, 0.5f);
        p.Rect.pivot = new Vector2(0.5f, 0.5f);

        p.Init(this, x, y, typeId, basePieceSprite);
        p.SetColor(pieceColors[typeId]);

        p.Rect.sizeDelta = new Vector2(_cellSize, _cellSize);

        p.Rect.anchoredPosition = CellToPos(x, y);

        _grid[x, y] = p;
        return p;
    }

    private Vector2 CellToPos(int x, int y)
    {
        float boardW = _w * _cellSize;
        float boardH = _h * _cellSize;

        float startX = -boardW * 0.5f + _cellSize * 0.5f;
        float startY = boardH * 0.5f - _cellSize * 0.5f;

        return new Vector2(startX + x * _cellSize, startY - y * _cellSize);
    }

    private bool InBounds(int x, int y) => x >= 0 && x < _w && y >= 0 && y < _h;

    // (OPTIONAL) SWAP + MATCH LOOP
    public void TrySwapFrom(PieceUI from, int dx, int dy)
    {
        if (!CanInteract) return;

        int nx = from.x + dx;
        int ny = from.y + dy;

        if (!InBounds(nx, ny)) return;
        if (!IsPlayableCell(nx, ny) || !IsPlayableCell(from.x, from.y)) return;

        var other = _grid[nx, ny];
        if (!other) return;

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

        MoveUsed?.Invoke();

        yield return ResolveLoop();
        State = BoardState.Idle;
    }

    private IEnumerator AnimateSwap(PieceUI a, PieceUI b)
    {
        int ax = a.x; int ay = a.y;
        int bx = b.x; int by = b.y;

        _grid[ax, ay] = b;
        _grid[bx, by] = a;

        a.SetCoords(bx, by);
        b.SetCoords(ax, ay);

        Vector2 aTarget = CellToPos(a.x, a.y);
        Vector2 bTarget = CellToPos(b.x, b.y);

        yield return MoveTogether(a, aTarget, b, bTarget, moveDuration);
    }

    private IEnumerator ResolveLoop()
    {
        while (true)
        {
            State = BoardState.Resolving;

            var matches = FindAllMatches();
            if (matches.Count == 0) break;

            int points = matches.Count * 10;
            ScoreAdded?.Invoke(points);

            foreach (var p in matches)
            {
                _grid[p.x, p.y] = null;
                Destroy(p.gameObject);
            }

            yield return new WaitForSeconds(0.05f);

            State = BoardState.Refilling;
            yield return ApplyGravityAndRefill();
        }
    }

    private HashSet<PieceUI> FindAllMatches()
    {
        var result = new HashSet<PieceUI>();

        for (int y = 0; y < _h; y++)
        {
            int run = 0;
            int lastType = -999;

            for (int x = 0; x < _w; x++)
            {
                if (!IsPlayableCell(x, y) || _grid[x, y] == null)
                {
                    if (run >= 3)
                        for (int k = 1; k <= run; k++) result.Add(_grid[x - k, y]);
                    run = 0;
                    lastType = -999;
                    continue;
                }

                int t = _grid[x, y].typeId;
                if (t == lastType) run++;
                else
                {
                    if (run >= 3)
                        for (int k = 1; k <= run; k++) result.Add(_grid[x - k, y]);
                    run = 1;
                    lastType = t;
                }
            }

            if (run >= 3)
                for (int k = 1; k <= run; k++) result.Add(_grid[_w - k, y]);
        }

        for (int x = 0; x < _w; x++)
        {
            int run = 0;
            int lastType = -999;

            for (int y = 0; y < _h; y++)
            {
                if (!IsPlayableCell(x, y) || _grid[x, y] == null)
                {
                    if (run >= 3)
                        for (int k = 1; k <= run; k++) result.Add(_grid[x, y - k]);
                    run = 0;
                    lastType = -999;
                    continue;
                }

                int t = _grid[x, y].typeId;
                if (t == lastType) run++;
                else
                {
                    if (run >= 3)
                        for (int k = 1; k <= run; k++) result.Add(_grid[x, y - k]);
                    run = 1;
                    lastType = t;
                }
            }

            if (run >= 3)
                for (int k = 1; k <= run; k++) result.Add(_grid[x, _h - k]);
        }

        return result;
    }

    private IEnumerator ApplyGravityAndRefill()
    {
        
        for (int x = 0; x < _w; x++)
        {
            
            List<int> playableYs = new List<int>();
            for (int y = _h - 1; y >= 0; y--)
                if (IsPlayableCell(x, y)) playableYs.Add(y);

      
            List<PieceUI> existing = new List<PieceUI>();
            foreach (int y in playableYs)
            {
                if (_grid[x, y] != null) existing.Add(_grid[x, y]);
            }

            foreach (int y in playableYs) _grid[x, y] = null;

           
            for (int i = 0; i < existing.Count; i++)
            {
                int targetY = playableYs[i]; 
                var p = existing[i];

                p.SetCoords(x, targetY);
                _grid[x, targetY] = p;

                Vector2 targetPos = CellToPos(x, targetY);
                StartCoroutine(MoveOne(p, targetPos, moveDuration));
            }

            
            int missing = playableYs.Count - existing.Count;
            if (missing > 0)
            {
                int topPlayableY = playableYs[playableYs.Count - 1];
                for (int i = existing.Count; i < playableYs.Count; i++)
                {
                    int targetY = playableYs[i];
                    int typeId = Random.Range(0, pieceColors.Length);

                    var p = SpawnPiece(x, targetY, typeId, instant: true);

                    // spawn offscreen sopra la colonna
                    Vector2 off = CellToPos(x, topPlayableY - 1);
                    p.Rect.anchoredPosition = off;

                    Vector2 targetPos = CellToPos(x, targetY);
                    StartCoroutine(MoveOne(p, targetPos, moveDuration));
                }
            }
        }

        yield return new WaitForSeconds(moveDuration);
    }

    private IEnumerator MoveOne(PieceUI p, Vector2 target, float duration)
    {
        Vector2 start = p.Rect.anchoredPosition;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.0001f, duration);
            p.Rect.anchoredPosition = Vector2.Lerp(start, target, t);
            yield return null;
        }
        p.Rect.anchoredPosition = target;
    }

    private IEnumerator MoveTogether(PieceUI a, Vector2 aTarget, PieceUI b, Vector2 bTarget, float duration)
    {
        Vector2 aStart = a.Rect.anchoredPosition;
        Vector2 bStart = b.Rect.anchoredPosition;

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.0001f, duration);
            a.Rect.anchoredPosition = Vector2.Lerp(aStart, aTarget, t);
            b.Rect.anchoredPosition = Vector2.Lerp(bStart, bTarget, t);
            yield return null;
        }
        a.Rect.anchoredPosition = aTarget;
        b.Rect.anchoredPosition = bTarget;
    }
}