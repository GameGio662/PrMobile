using TMPro;
using UnityEngine;

public class GameFlowManager : MonoBehaviour
{
    [Header("Refs")]
    public BoardManagerUI board;
    public LevelDefinition level;

    [Header("UI (TMP)")]
    public TextMeshProUGUI movesText;
    public TextMeshProUGUI scoreText;
    public TextMeshProUGUI goalText;

    [Header("Panels")]
    public GameObject winPanel;
    public GameObject losePanel;

    [Header("Rules")]
    public bool consumeMoveOnlyOnValidSwap = true; 

    private int _movesLeft;
    private int _score;
    private int _targetScore;
    private bool _ended;

    private string _levelId;

    private void Start()
    {
        if (!level)
        {
            var catalog = Resources.Load<LevelCatalog>("LevelCatalog");
            if (catalog != null)
                level = catalog.GetCurrent();
        }

        if (!level)
        {
            Debug.LogError("GameFlowManager: LevelDefinition mancante");
            return;
        }

        _levelId = !string.IsNullOrEmpty(level.levelId) ? level.levelId : level.name;

        _movesLeft = Mathf.Max(1, level.moves);
        _targetScore = Mathf.Max(1, level.goalValue);
        _score = 0;
        _ended = false;

        if (winPanel) winPanel.SetActive(false);
        if (losePanel) losePanel.SetActive(false);

        SaveManager.Instance?.BeginLevel(_levelId);

        if (board != null)
        {
            board.SwapValid += OnSwapValid;

            board.MatchResolvedPoints += OnMatchPoints;

            board.SwapTried += () => SaveManager.Instance?.AddSwapTried();
            board.SwapValid += () => SaveManager.Instance?.AddSwapValid();
            board.MatchResolvedPoints += (pts) => SaveManager.Instance?.AddMatchResolved(pts);
        }
        else
        {
            Debug.LogWarning("GameFlowManager: board non assegnato");
        }

        UpdateUI();
    }

    private void OnDestroy()
    {
        if (board != null)
        {
            board.SwapValid -= OnSwapValid;
            board.MatchResolvedPoints -= OnMatchPoints;

        }
    }

    private void OnSwapValid()
    {
        if (_ended) return;
        ConsumeMove();
    }

    private void OnMatchPoints(int points)
    {
        if (_ended) return;
        _score += Mathf.Max(0, points);
        CheckEndConditions();
        UpdateUI();
    }
    private void ConsumeMove()
    {
        _movesLeft--;

        CheckEndConditions();
        UpdateUI();
    }

    private void CheckEndConditions()
    {
        if (_ended) return;

        if (_score >= _targetScore)
        {
            EndLevel(win: true);
            return;
        }

        if (_movesLeft <= 0)
        {
            EndLevel(win: false);
        }
    }

    private void EndLevel(bool win)
    {
        _ended = true;

        if (winPanel) winPanel.SetActive(win);
        if (losePanel) losePanel.SetActive(!win);

        SaveManager.Instance?.EndLevel(win);

        if (board != null) board.enabled = false;

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (movesText) movesText.text = $"Moves: {_movesLeft}";
        if (scoreText) scoreText.text = $"Score: {_score}";
        if (goalText) goalText.text = $"Target: {_targetScore}";
    }

    public bool IsEnded => _ended;

    public void ForceWin()
    {
        if (!_ended) EndLevel(true);
    }

    public void ForceLose()
    {
        if (!_ended) EndLevel(false);
    }
}