using UnityEngine;

/// <summary>Restreint ce RectTransform à la zone sûre de l'écran (encoches, coins arrondis, barre système).</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    Rect applied;
    Vector2Int screenSize;

    void Start() => Apply();
    void Update()
    {
        if (Screen.safeArea != applied || Screen.width != screenSize.x || Screen.height != screenSize.y) Apply();
    }

    void Apply()
    {
        applied = Screen.safeArea;
        screenSize = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width <= 0 || Screen.height <= 0) return;
        var rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(applied.xMin / Screen.width, applied.yMin / Screen.height);
        rt.anchorMax = new Vector2(applied.xMax / Screen.width, applied.yMax / Screen.height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
