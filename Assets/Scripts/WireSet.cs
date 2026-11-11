using UnityEngine;

/// <summary>
/// Les 6 fils de l'armoire électrique. Au départ de la partie, ils sont réordonnés selon le tirage du master
/// (les fils du modèle ont tous la même forme : on les échange de place). Un fil coupé est remplacé par ses deux
/// moitiés (Fil_X_Coupe_A / _B), chez les deux joueurs.
/// </summary>
public class WireSet : MonoBehaviour
{
    [Tooltip("Fils entiers, dans l'ordre des couleurs de PuzzleManager.WireNames (= de gauche à droite dans le modèle).")]
    public GameObject[] whole;
    public GameObject[] cutA;
    public GameObject[] cutB;

    Vector3[] slots;
    bool ordered;

    void Awake()
    {
        slots = new Vector3[whole.Length];
        for (int i = 0; i < whole.Length; i++) slots[i] = whole[i].transform.position;
    }

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || !pm.SetupReady) return;

        if (!ordered)
        {
            ordered = true;
            var start = new Vector3[whole.Length];
            for (int c = 0; c < whole.Length; c++) start[c] = whole[c].transform.position;
            for (int slot = 0; slot < whole.Length; slot++)
            {
                int color = pm.WireColorAt(slot);
                var delta = slots[slot] - start[color];
                foreach (var go in new[] { whole[color], cutA[color], cutB[color] }) go.transform.position += delta;
            }
        }

        for (int c = 0; c < whole.Length; c++)
        {
            bool cut = pm.IsWireCut(c);
            if (whole[c].activeSelf == cut) whole[c].SetActive(!cut);
            if (cutA[c].activeSelf != cut) { cutA[c].SetActive(cut); cutB[c].SetActive(cut); }
        }
    }
}
