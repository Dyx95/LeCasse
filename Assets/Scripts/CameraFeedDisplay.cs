using UnityEngine;

/// <summary>
/// Affiche en continu le flux d'une caméra de surveillance sur un écran (matériau du mesh).
/// Une fois l'électricité de la banque coupée, l'écran passe au noir avec « SIGNAL PERDU ».
/// </summary>
public class CameraFeedDisplay : MonoBehaviour
{
    [SerializeField] Renderer screenRenderer;
    [SerializeField] RenderTexture feed;
    [SerializeField] GameObject signalLost;

    bool lost;

    void Start()
    {
        if (signalLost != null) signalLost.SetActive(false);
        if (screenRenderer == null || feed == null) return;
        screenRenderer.material.mainTexture = feed; // instance de matériau propre à cet écran
    }

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (lost || pm == null || !pm.IsSolved(PuzzleManager.StepPower) || screenRenderer == null) return;
        lost = true;
        screenRenderer.material.mainTexture = null;
        screenRenderer.material.color = new Color(0.02f, 0.02f, 0.03f);
        if (signalLost != null) signalLost.SetActive(true);
    }
}
