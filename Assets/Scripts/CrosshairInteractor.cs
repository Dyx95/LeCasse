using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Joueur A : détecte l'objet interactif visé au centre de l'écran et
/// affiche un bouton "Interagir" contextuel.
/// </summary>
public class CrosshairInteractor : MonoBehaviour
{
    [SerializeField] Camera playerCamera;
    [SerializeField] float interactRange = 3f;
    [SerializeField] LayerMask interactMask = ~0;
    [SerializeField] Button interactButton;
    [SerializeField] Text interactLabel; // optionnel

    InteractableObject current;

    void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
    }

    void OnEnable()
    {
        if (interactButton != null) interactButton.onClick.AddListener(OnInteractPressed);
        SetTarget(null);
    }

    void OnDisable()
    {
        if (interactButton != null) interactButton.onClick.RemoveListener(OnInteractPressed);
    }

    void Update()
    {
        InteractableObject found = null;
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactMask, QueryTriggerInteraction.Collide))
            found = hit.collider.GetComponentInParent<InteractableObject>();

        if (found != current) SetTarget(found);
    }

    void SetTarget(InteractableObject target)
    {
        current = target;
        if (interactButton != null) interactButton.gameObject.SetActive(target != null);
        if (interactLabel != null) interactLabel.text = target != null ? target.DisplayName : "";
    }

    void OnInteractPressed()
    {
        if (current == null) return;
        SfxManager.Play("clic");
        current.Interact();
        SetTarget(null);
    }
}
