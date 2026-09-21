using UnityEngine;

/// <summary>
/// Panneaux plein écran d'un joueur (fiches d'info, boîtier, coffre...).
/// C'est le "mode inspection" version simple : une fiche par objet examiné.
/// </summary>
public class PuzzlePanels : MonoBehaviour
{
    [System.Serializable]
    public class Entry
    {
        public string id;
        public GameObject panel;
    }

    public static PuzzlePanels Current { get; private set; }

    public Entry[] panels;

    void OnEnable()
    {
        Current = this;
        CloseAll();
    }

    void OnDisable()
    {
        if (Current == this) Current = null;
    }

    public void Open(string id)
    {
        CloseAll();
        foreach (var e in panels)
            if (e.id == id && e.panel != null) e.panel.SetActive(true);
    }

    public void CloseAll()
    {
        foreach (var e in panels)
            if (e.panel != null) e.panel.SetActive(false);
    }
}
