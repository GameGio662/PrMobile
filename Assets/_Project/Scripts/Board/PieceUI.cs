using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class PieceUI : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    [HideInInspector] public int x, y;       
    [HideInInspector] public int typeId;    

    private RectTransform _rt;
    private Image _img;
    private BoardManagerUI _board;

    private Vector2 _pressPos;
    private bool _dragging;

    public RectTransform Rect => _rt;

    private void Awake()
    {
        _rt = GetComponent<RectTransform>();
        _img = GetComponent<Image>();
    }

    public void Init(BoardManagerUI board, int x, int y, int typeId, Sprite sprite)
    {
        _board = board;
        SetCoords(x, y);
        SetType(typeId, sprite);
    }

    public void SetCoords(int nx, int ny)
    {
        x = nx;
        y = ny;
        name = $"Piece_{x}_{y}";
    }

    public void SetType(int id, Sprite sprite)
    {
        typeId = id;
        if (sprite != null) _img.sprite = sprite;
    }

    public void SetColor(Color c)
    {
        var img = GetComponent<Image>();
        if (img != null) img.color = c;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_board == null || !_board.CanInteract) return;

        _pressPos = eventData.position;
        _dragging = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_board == null || !_board.CanInteract) return;
        _dragging = true;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (_board == null || !_board.CanInteract) return;

        Vector2 releasePos = eventData.position;
        Vector2 delta = releasePos - _pressPos;

      
        if (!_dragging || delta.magnitude < 25f) return;

        
        int dx = 0, dy = 0;
        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            dx = (int)Mathf.Sign(delta.x);
        else
            dy = (int)-Mathf.Sign(delta.y); 

        _board.TrySwapFrom(this, dx, dy);
    }
}