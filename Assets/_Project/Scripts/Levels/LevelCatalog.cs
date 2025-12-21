using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Match3/Level Catalog")]
public class LevelCatalog : ScriptableObject
{
    public List<LevelDefinition> levels = new List<LevelDefinition>();

    [Tooltip("Se assegnato, il gioco carica questo livello")]
    public LevelDefinition currentOverride;

    public LevelDefinition GetCurrent()
    {
        if (currentOverride != null) return currentOverride;
        if (levels != null && levels.Count > 0) return levels[0];
        return null;
    }
}