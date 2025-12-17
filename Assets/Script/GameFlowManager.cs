using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameFlowManager : MonoBehaviour
{
    [Header("Refs")]
    public BoardManagerUI board;
    public LevelDefinition level;

    [Header("UI")]
    public TMP_Text movesText;
    public TMP_Text goalText;
    public TMP_Text scoreText;
    public GameObject winPanel;
    public GameObject losePanel;

    private int _movesLeft;
    private int _score;
    private int _targetScore;
    private bool _ended;

    private void Start()
    {
        // init
        _movesLeft = 20;
        _targetScore = 1000;

        if (level != null)
        {
            // se vuoi, metti moves/goalValue dentro LevelDefinition più avanti
            _movesLeft = Mathf.Max(1, level.moves);
            _targetScore = Mathf.Max(1, level.goalValue);
        }

        _score = 0;
        _ended = false;

        if (winPanel) winPanel.SetActive(false);
        if (losePanel) losePanel.SetActive(false);

        // subscribe
        if (board != null)
        {
            board.MoveUsed += OnMoveUsed;
            board.ScoreAdded += OnScoreAdded;
        }

        UpdateUI();
    }

    private void OnDestroy()
    {
        if (board != null)
        {
            board.MoveUsed -= OnMoveUsed;
            board.ScoreAdded -= OnScoreAdded;
        }
    }

    private void OnMoveUsed()
    {
        if (_ended) return;

        _movesLeft--;
        CheckEnd();
        UpdateUI();
    }

    private void OnScoreAdded(int points)
    {
        if (_ended) return;

        _score += points;
        CheckEnd();
        UpdateUI();
    }

    private void CheckEnd()
    {
        if (_ended) return;

        if (_score >= _targetScore)
        {
            _ended = true;
            if (winPanel) winPanel.SetActive(true);
            return;
        }

        if (_movesLeft <= 0)
        {
            _ended = true;
            if (losePanel) losePanel.SetActive(true);
        }
    }

    private void UpdateUI()
    {
        if (movesText) movesText.text = $"Moves: {_movesLeft}";
        if (goalText) goalText.text = $"Target: {_targetScore}";
        if (scoreText) scoreText.text = $"Score: {_score}";
    }
}