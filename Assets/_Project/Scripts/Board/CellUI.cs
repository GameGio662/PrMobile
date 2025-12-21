using UnityEngine;
using UnityEngine.UI;

public class CellUI : MonoBehaviour
{
    public Image baseImage;
    public GameObject jellyOverlay;   
    public GameObject blockedOverlay;

    public void Set(CellType type)
    {
        if (jellyOverlay) jellyOverlay.SetActive(type == CellType.Jelly);
        if (blockedOverlay) blockedOverlay.SetActive(type == CellType.Blocked);

        gameObject.SetActive(type != CellType.Empty);
    }

    public void ClearJelly()
    {
        if (jellyOverlay) jellyOverlay.gameObject.SetActive(false);
    }
}
