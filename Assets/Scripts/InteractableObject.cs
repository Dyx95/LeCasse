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

        if (!string.IsNullOrEmpty(panelId) && PuzzlePanels.Current != null)
            PuzzlePanels.Current.Open(panelId);
        onInteracted?.Invoke(this);
    }
}
