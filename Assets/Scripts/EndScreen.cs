using UnityEngine;
using UnityEngine.UI;

/// <summary>Affiche l'écran de fin (victoire ou défaite). À placer sur un objet toujours actif.</summary>
public class EndScreen : MonoBehaviour
{
    public GameObject panel;
    public Text label;

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || panel == null) return;

        bool over = pm.State != PuzzleManager.GameState.Playing;
        if (panel.activeSelf != over) panel.SetActive(over);
        if (!over) return;

        switch (pm.State)
        {
            case PuzzleManager.GameState.Won:
                label.text = $"BRAQUAGE RÉUSSI !\nTemps restant : {pm.TimerText}";
                break;
            case PuzzleManager.GameState.Aborted:
                label.text = $"PARTIE INTERROMPUE\n{pm.AbortReason}";
                break;
            default:
                label.text = "TEMPS ÉCOULÉ\nLa police est arrivée...";
                break;
        }
        // Réponse du serveur de données (badges), en plus petit pour tenir sous le résultat
        if (pm.State != PuzzleManager.GameState.Aborted && pm.BadgesText.Length > 0)
            label.text += $"\n<size=40>{pm.BadgesText}</size>";
    }
}
