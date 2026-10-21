using System.Collections;
using UnityEngine;

/// <summary>Bascule entre les écrans du lobby (accueil, rejoindre, créer, options) : un seul actif à la fois.</summary>
public class LobbyScreens : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public string id;
        public GameObject panel;
    }

    public static LobbyScreens Instance { get; private set; }

    public Entry[] screens;
    public string startScreenId = "main";
    [Tooltip("Durée du fondu + glissement d'entrée d'un écran, en secondes.")]
    public float transitionTime = 0.22f;
    public float slideDistance = 40f;

    Coroutine running;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start() => Open(startScreenId);

    public void Open(string id)
    {
        GameObject shown = null;
        foreach (var e in screens)
        {
            if (e.panel == null) continue;
            e.panel.SetActive(e.id == id);
            if (e.id == id) shown = e.panel;
        }
        if (shown == null) return;
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(EnterRoutine(shown));
    }

    IEnumerator EnterRoutine(GameObject panel)
    {
        var group = panel.GetComponent<CanvasGroup>();
        if (group == null) group = panel.AddComponent<CanvasGroup>();
        var rt = (RectTransform)panel.transform;

        for (float t = 0f; t < transitionTime; t += Time.unscaledDeltaTime)
        {
            float k = 1f - Mathf.Pow(1f - t / transitionTime, 3f); // ease-out cubique
            group.alpha = k;
            rt.anchoredPosition = new Vector2(0f, -slideDistance * (1f - k));
            yield return null;
        }
        group.alpha = 1f;
        rt.anchoredPosition = Vector2.zero;
        running = null;
    }
}
