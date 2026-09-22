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

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start() => Open(startScreenId);

    public void Open(string id)
    {
        foreach (var e in screens)
            if (e.panel != null) e.panel.SetActive(e.id == id);
    }
}
