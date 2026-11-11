using UnityEngine;

/// <summary>Zone derrière la camionnette (Zone_Sortie) : l'Infiltré qui y arrive avec le diamant gagne la partie.</summary>
public class ExitZone : MonoBehaviour
{
    public Transform infiltre;
    public Bounds zone;

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || infiltre == null || !infiltre.gameObject.activeInHierarchy) return; // rig actif = rôle Infiltré
        if (zone.Contains(infiltre.position)) pm.ReachExit();
    }
}
