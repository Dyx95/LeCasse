using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Recto de la feuille du coffre tenue par le Support. Elle est encombrée : une ancienne combinaison barrée et une
/// combinaison « de maintenance » à ne pas utiliser, tirées au hasard (propres à ce joueur, rien à synchroniser),
/// puis la combinaison actuelle dont un symbole est couvert par une tache de café.
/// </summary>
public class HeldPaperView : MonoBehaviour
{
    public Text[] lines;
    public RectTransform stain;
    public Text oldCombo;
    public RectTransform oldStrike;
    public Text maintenanceCombo;

    bool decoysDrawn;

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.SetupReady) return;

        if (!decoysDrawn)
        {
            decoysDrawn = true;
            var real = new[] { pm.SafeSymbolAt(0), pm.SafeSymbolAt(1), pm.SafeSymbolAt(2) };
            oldCombo.text = Decoy(real);
            maintenanceCombo.text = Decoy(real);
            // Trait qui barre exactement le texte de l'ancienne combinaison
            oldStrike.sizeDelta = new Vector2(oldCombo.preferredWidth + 16f, oldStrike.sizeDelta.y);
        }

        for (int i = 0; i < lines.Length; i++)
        {
            bool stained = i == pm.StainedIndex;
            lines[i].text = $"{i + 1}.  {(stained ? "" : pm.SafeSymbolAt(i))}";
            if (stained && stain != null)
                stain.anchoredPosition = new Vector2(stain.anchoredPosition.x, ((RectTransform)lines[i].transform).anchoredPosition.y);
        }
    }

    /// <summary>Trois symboles au hasard, jamais la vraie combinaison.</summary>
    static string Decoy(string[] real)
    {
        var pool = new List<string>();
        for (int i = 1; i < PuzzleManager.SymbolNames.Length; i++) pool.Add(PuzzleManager.SymbolNames[i]);
        string[] pick;
        do
        {
            pick = new string[3];
            var left = new List<string>(pool);
            for (int i = 0; i < 3; i++) { int k = Random.Range(0, left.Count); pick[i] = left[k]; left.RemoveAt(k); }
        } while (pick[0] == real[0] && pick[1] == real[1] && pick[2] == real[2]);
        return string.Join(" – ", pick);
    }
}
