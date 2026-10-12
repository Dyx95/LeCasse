using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// Joueur B (Le Support) : rotation libre à 360° au glissé, et tap bref
/// (sans glisser) pour interagir directement avec un objet à l'écran.
/// À placer sur la caméra (ou son parent) de la camionnette.
/// </summary>
public class VanLookController : MonoBehaviour
{
    [SerializeField] Camera vanCamera;
    [SerializeField] float lookSensitivity = 0.15f;
    [SerializeField] float maxPitch = 80f;
    [SerializeField] float tapMaxDuration = 0.3f;
    [SerializeField] float tapMaxMovement = 20f; // pixels
    [SerializeField] float interactRange = 50f;
    [SerializeField] LayerMask interactMask = ~0;
    [Tooltip("Optionnel : chaise pivotante qui suit le regard (sinon son dossier masque ce qui est derrière le joueur).")]
    [SerializeField] Transform swivel;

    float yaw, pitch;
    float startYaw;
    Quaternion swivelStart;
    float touchStartTime;
    Vector2 touchStartPos;
    bool startedOverUI;

    void Awake()
    {
        if (vanCamera == null) vanCamera = GetComponentInChildren<Camera>();
        Vector3 e = transform.eulerAngles;
        yaw = startYaw = e.y;
        pitch = e.x > 180f ? e.x - 360f : e.x;
        if (swivel != null) swivelStart = swivel.rotation;
    }

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
        TouchSimulation.Enable();
#endif
    }

    void OnDisable()
    {
#if UNITY_EDITOR
        TouchSimulation.Disable();
#endif
        EnhancedTouchSupport.Disable();
    }

    void Update()
    {
        // Un seul doigt suivi : le premier actif.
        if (ETouch.activeTouches.Count == 0) return;
        ETouch touch = ETouch.activeTouches[0];

        switch (touch.phase)
        {
            case TouchPhase.Began:
                touchStartTime = Time.time;
                touchStartPos = touch.screenPosition;
                startedOverUI = UiHit.IsOver(touch.screenPosition);
                break;

            case TouchPhase.Moved:
                if (startedOverUI) break;
                Vector2 delta = touch.delta * lookSensitivity;
                yaw += delta.x;
                pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
                transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
                if (swivel != null) swivel.rotation = Quaternion.Euler(0f, yaw - startYaw, 0f) * swivelStart;
                break;

            case TouchPhase.Ended:
                bool isTap = !startedOverUI &&
                             Time.time - touchStartTime <= tapMaxDuration &&
                             (touch.screenPosition - touchStartPos).magnitude <= tapMaxMovement;
                if (isTap) TryInteract(touch.screenPosition);
                break;
        }
    }

    void TryInteract(Vector2 screenPos)
    {
        Ray ray = vanCamera.ScreenPointToRay(screenPos);
        if (!Physics.Raycast(ray, out RaycastHit hit, interactRange, interactMask, QueryTriggerInteraction.Collide))
            return;

        var interactable = hit.collider.GetComponentInParent<InteractableObject>();
        if (interactable != null) interactable.Interact();
    }
}
