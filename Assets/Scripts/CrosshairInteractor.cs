using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Joueur A : détecte l'objet interactif visé au centre de l'écran et
/// affiche un bouton "Interagir" contextuel, et "Zoomer" si l'objet porte un texte à lire (ZoomPoint).
/// </summary>
public class CrosshairInteractor : MonoBehaviour
{
    [SerializeField] Camera playerCamera;
    [SerializeField] float interactRange = 3f;
    [SerializeField] LayerMask interactMask = ~0;
    [SerializeField] Button interactButton;
    [SerializeField] Text interactLabel; // optionnel
    [SerializeField] Button zoomButton;  // optionnel

    InteractableObject current;
    ZoomPoint currentZoom;

    void Awake()
    {
        if (playerCamera == null) playerCamera = Camera.main;
    }

    void OnEnable()
    {
        if (interactButton != null) interactButton.onClick.AddListener(OnInteractPressed);
        if (zoomButton != null) zoomButton.onClick.AddListener(OnZoomPressed);
        SetTarget(null, null);
    }

    void OnDisable()
    {
        if (interactButton != null) interactButton.onClick.RemoveListener(OnInteractPressed);
        if (zoomButton != null) zoomButton.onClick.RemoveListener(OnZoomPressed);
        // Désactivé pendant l'inspection : les deux boutons ne doivent pas rester affichés par-dessus
        if (interactButton != null) interactButton.gameObject.SetActive(false);
        if (zoomButton != null) zoomButton.gameObject.SetActive(false);
    }

    void Update()
    {
        InteractableObject found = null;
        ZoomPoint zoom = null;
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactMask, QueryTriggerInteraction.Collide))
        {
            found = hit.collider.GetComponentInParent<InteractableObject>();
            zoom = hit.collider.GetComponentInParent<ZoomPoint>();
            if (zoom != null && !zoom.Available) zoom = null;
        }

        if (found != current || zoom != currentZoom) SetTarget(found, zoom);
    }

    void SetTarget(InteractableObject target, ZoomPoint zoom)
    {
        current = target;
        currentZoom = zoom;
        if (interactButton != null) interactButton.gameObject.SetActive(target != null);
        if (interactLabel != null) interactLabel.text = target != null ? target.DisplayName : "";
        if (zoomButton != null) zoomButton.gameObject.SetActive(zoom != null);
    }

    void OnZoomPressed()
    {
        if (currentZoom == null) return;
        SfxManager.Play("clic");
        var zoom = currentZoom;
        SetTarget(null, null);
        zoom.Zoom();
    }

    void OnInteractPressed()
    {
        if (current == null) return;
        SfxManager.Play("clic");
        current.Interact();
        SetTarget(null, null);
    }
}
