using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight stealth state read by enemy AI.
/// It does not control movement or player stances.
/// </summary>
[DisallowMultipleComponent]
public sealed class PlayerVisibility : MonoBehaviour
{
    private readonly HashSet<Component> activeHideAreas =
        new HashSet<Component>();

    public bool IsHidden => activeHideAreas.Count > 0;
    public int ActiveHideAreaCount => activeHideAreas.Count;

    public void EnterHideArea(Component area)
    {
        if (area == null)
            return;

        activeHideAreas.Add(area);
    }

    public void ExitHideArea(Component area)
    {
        if (area == null)
            return;

        activeHideAreas.Remove(area);
    }

    public void ClearHideAreas()
    {
        activeHideAreas.Clear();
    }
}