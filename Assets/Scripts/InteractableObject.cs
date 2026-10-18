using UnityEngine;
using UnityEngine.Events;

/// <summary>Objet cliquable : récupérable (Pickup) ou zone à examiner (ZoomZone).</summary>
public class InteractableObject : MonoBehaviour
{
    public enum InteractionType { Pickup, ZoomZone }

    [SerializeField] InteractionType type = InteractionType.Pickup;
    [SerializeField] string itemId = "";
    [SerializeField] string displayName = "Objet";
    [Tooltip("ZoomZone : identifiant du panneau à ouvrir (voir PuzzlePanels).")]
    [SerializeField] string panelId = "";
    [Tooltip("Optionnel : point de vue depuis lequel basculer en Mode Inspection (voir InspectionController). Si vide, pas d'inspection, juste le panneau.")]
    [SerializeField] Transform inspectFrom;
    [Tooltip("Optionnel : point autour duquel tourne le Mode Inspection (par défaut, cet objet).")]
    [SerializeField] Transform inspectTarget;

    [Tooltip("Appelé à chaque interaction (ex : ouvrir le Mode Inspection).")]
    public UnityEvent<InteractableObject> onInteracted;

    public InteractionType Type => type;
    public string ItemId => itemId;
    public string DisplayName => displayName;

    public void Interact()
    {
        if (type == InteractionType.Pickup)
        {
            if (InventoryManager.Instance != null)
                InventoryManager.Instance.Add(string.IsNullOrEmpty(itemId) ? name : itemId);
            onInteracted?.Invoke(this);
            gameObject.SetActive(false);
            return;
        }

        if (inspectFrom != null && InspectionController.Instance != null)
            InspectionController.Instance.Enter(inspectFrom, inspectTarget != null ? inspectTarget : transform);

        if (!string.IsNullOrEmpty(panelId) && PuzzlePanels.Current != null)
            PuzzlePanels.Current.Open(panelId);
        onInteracted?.Invoke(this);
    }
}
