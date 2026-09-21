using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Indique si une position écran tombe sur un élément d'interface.</summary>
public static class UiHit
{
    static readonly List<RaycastResult> results = new List<RaycastResult>();

    public static bool IsOver(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return false;
        var data = new PointerEventData(EventSystem.current) { position = screenPosition };
        results.Clear();
        EventSystem.current.RaycastAll(data, results);
        return results.Count > 0;
    }
}
