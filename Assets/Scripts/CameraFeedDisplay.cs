using UnityEngine;

/// <summary>Affiche le flux d'une des caméras de surveillance sur un écran (matériau du mesh), avec un choix d'angle.</summary>
public class CameraFeedDisplay : MonoBehaviour
{
    [SerializeField] Renderer screenRenderer;
    [SerializeField] RenderTexture[] feeds;

    int index;

    void Start() => Apply();

    public void NextCamera()
    {
        if (feeds == null || feeds.Length == 0) return;
        index = (index + 1) % feeds.Length;
        Apply();
    }

    void Apply()
    {
        if (screenRenderer == null || feeds == null || feeds.Length == 0) return;

        var mat = screenRenderer.material; // instance propre à cet écran
        mat.mainTexture = feeds[index];
        // Une RenderTexture affichée sur un mesh apparaît inversée verticalement (convention UV) : on la retourne.
        mat.mainTextureScale = new Vector2(1f, -1f);
        mat.mainTextureOffset = new Vector2(0f, 1f);
    }
}
