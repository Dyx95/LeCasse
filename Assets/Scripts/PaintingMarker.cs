using UnityEngine;

/// <summary>
/// Active un indicateur visuel sur le tableau si c'est le bon, d'après PuzzleManager.
/// Le marqueur est sur un layer réservé aux caméras de surveillance (voir GameSceneBuilder) :
/// visible sur l'écran de la camionnette, mais pas depuis la vue normale de l'Infiltré —
/// il doit se le faire dire par le Support, pas le voir lui-même.
/// </summary>
public class PaintingMarker : MonoBehaviour
{
    [SerializeField] int paintingIndex;
    [SerializeField] GameObject marker;

    void Start()
    {
        if (marker != null && PuzzleManager.Instance != null)
            marker.SetActive(paintingIndex == PuzzleManager.Instance.CorrectPaintingIndex);
    }
}
