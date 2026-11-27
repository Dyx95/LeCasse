using UnityEngine;

/// <summary>
/// Sortie : l'Infiltré qui quitte la banque avec le diamant gagne la partie. La banque est son emprise (dalle du
/// rez-de-chaussée, sous-sol compris, un peu élargie) : en sortir, c'est forcément passer par les portes d'entrée,
/// verrouillées jusqu'à la prise du diamant.
/// </summary>
public class ExitZone : MonoBehaviour
{
    public Transform infiltre;
    [Tooltip("Emprise de la banque (monde) : l'Infiltré est dehors dès qu'il n'est plus dedans.")]
    public Bounds bank;

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || infiltre == null || !infiltre.gameObject.activeInHierarchy) return; // rig actif = rôle Infiltré
        if (!bank.Contains(infiltre.position)) pm.ReachExit(); // ignoré tant que le diamant n'est pas pris
    }
}
