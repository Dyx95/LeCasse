using UnityEngine;

/// <summary>
/// Infiltré : objet sur lequel on peut zoomer (papier derrière le tableau, code sur le flanc du boîtier du levier).
/// Viser l'objet fait apparaître le bouton « Zoomer » du CrosshairInteractor, à côté d'Interagir : on lit le texte
/// en Mode Inspection sans déclencher l'action de l'objet (abaisser le levier...).
/// </summary>
public class ZoomPoint : MonoBehaviour
{
    [Tooltip("Point de vue de l'inspection.")]
    public Transform inspectFrom;
    [Tooltip("Point autour duquel tourne l'inspection (le texte à lire).")]
    public Transform inspectTarget;
    [Tooltip("Optionnel : zoom proposé seulement si ce rendu est affiché (papier présent derrière le seul bon tableau).")]
    public Renderer requireVisible;

    public bool Available => inspectFrom != null && inspectTarget != null
                             && (requireVisible == null || requireVisible.enabled);

    public void Zoom()
    {
        if (!Available || InspectionController.Instance == null) return;
        InspectionController.Instance.Enter(inspectFrom, inspectTarget);
        if (PuzzlePanels.Current != null) PuzzlePanels.Current.Open("inspect"); // bouton Quitter
    }
}
