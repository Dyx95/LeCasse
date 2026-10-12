using UnityEngine;

/// <summary>Affiche en continu le flux d'une caméra de surveillance sur un écran (matériau du mesh).</summary>
public class CameraFeedDisplay : MonoBehaviour
{
    [SerializeField] Renderer screenRenderer;
    [SerializeField] RenderTexture feed;

    void Start()
    {
        if (screenRenderer == null || feed == null) return;
        screenRenderer.material.mainTexture = feed; // instance de matériau propre à cet écran
    }
}
