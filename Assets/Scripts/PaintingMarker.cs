using UnityEngine;

/// <summary>
/// Active un indicateur visuel sur le tableau si c'est le bon, d'après PuzzleManager.
/// Le marqueur est sur un layer réservé aux caméras de surveillance (voir GameSceneBuilder) :
/// visible sur l'écran de la camionnette, mais pas depuis la vue normale de l'Infiltré —
/// il doit se le faire dire par le Support, pas le voir lui-même.
/// Mis à jour en continu : chez le Support, le tirage n'arrive du master qu'après le démarrage.
/// Un tableau décroché par l'Infiltré disparaît aussi chez le Support.
/// </summary>
public class PaintingMarker : MonoBehaviour
{
    [SerializeField] int paintingIndex;
    [SerializeField] GameObject marker;

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null) return;
        if (marker != null)
        {
            bool on = paintingIndex == pm.CorrectPaintingIndex;
            if (marker.activeSelf != on) marker.SetActive(on);
        }
        if (pm.IsPaintingRemoved(paintingIndex)) gameObject.SetActive(false);
    }
}
