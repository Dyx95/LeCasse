using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// Mode Inspection : bascule temporairement la caméra du joueur (Infiltré ou Support, selon le
/// rôle local actuel) sur une vue rapprochée et orientable (glisser pour tourner, pincer pour
/// zoomer) d'un objet, avant de revenir au jeu normal. Un seul manager partagé (comme PuzzleManager,
/// ChatManager...) plutôt qu'un par rig, pour rester correct même en test local avec Changer de rôle.
/// </summary>
public class InspectionController : MonoBehaviour
{
    public static InspectionController Instance { get; private set; }

    [Header("Infiltré")]
    [SerializeField] Transform infiltreCamera;
    [SerializeField] Behaviour[] infiltreDisable;

    [Header("Support")]
    [SerializeField] Transform supportCamera;
    [SerializeField] Behaviour[] supportDisable;

    [Header("Réglages")]
    [SerializeField] float minZoom = 0.6f;
    [SerializeField] float maxZoom = 2.5f;
    [SerializeField] float rotateSensitivity = 0.25f;
    [SerializeField] float zoomSensitivity = 0.004f;
    [SerializeField] float maxPitch = 60f;

    [Tooltip("Plan de coupe proche pendant l'inspection : à 30 cm (valeur du jeu), un petit objet vu de près " +
             "et la table dessous seraient coupés, on verrait à travers.")]
    [SerializeField] float inspectNearClip = 0.02f;

    public bool IsActive { get; private set; }
    /// <summary>Point de vue de l'inspection en cours (pour passer d'un écran de caméra à l'autre).</summary>
    public Transform CurrentInspectPoint { get; private set; }

    Camera cameraComponent;
    float savedNearClip;

    Transform worldCamera;
    Behaviour[] disableWhileInspecting;

    Transform originalParent;
    Vector3 originalLocalPos;
    Quaternion originalLocalRot;

    Transform focusTarget;
    Vector3 initialOffset;
    float baseDistance;
    float yaw, pitch, zoom;

    int dragFingerId = -1;
    float pinchStartDist;
    float pinchStartZoom;
    bool pinching;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>Entre en Mode Inspection : caméra du rôle actuel placée sur inspectPoint, orbite autour de target.</summary>
    public void Enter(Transform inspectPoint, Transform target)
    {
        if (IsActive || inspectPoint == null || target == null) return;

        bool isSupport = GameManager.Instance != null && GameManager.Instance.LocalRole == PlayerRole.Support;
        worldCamera = isSupport ? supportCamera : infiltreCamera;
        disableWhileInspecting = isSupport ? supportDisable : infiltreDisable;
        if (worldCamera == null) return;

        IsActive = true;
        CurrentInspectPoint = inspectPoint;

        originalParent = worldCamera.parent;
        originalLocalPos = worldCamera.localPosition;
        originalLocalRot = worldCamera.localRotation;

        focusTarget = target;
        initialOffset = inspectPoint.position - target.position;
        baseDistance = Mathf.Max(initialOffset.magnitude, 0.01f);
        yaw = 0f; pitch = 0f; zoom = 1f;
        dragFingerId = -1;
        pinching = false;

        worldCamera.SetParent(null, true);
        ApplyTransform();

        cameraComponent = worldCamera.GetComponent<Camera>();
        if (cameraComponent != null)
        {
            savedNearClip = cameraComponent.nearClipPlane;
            cameraComponent.nearClipPlane = Mathf.Min(savedNearClip, inspectNearClip);
        }

        if (disableWhileInspecting != null)
            foreach (var b in disableWhileInspecting) if (b != null) b.enabled = false;

        EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
        TouchSimulation.Enable();
#endif
    }

    /// <summary>Quitte le Mode Inspection et rend la caméra à sa position normale.</summary>
    public void Exit()
    {
        if (!IsActive) return;
        IsActive = false;
        CurrentInspectPoint = null;

        worldCamera.SetParent(originalParent, false);
        worldCamera.localPosition = originalLocalPos;
        worldCamera.localRotation = originalLocalRot;
        if (cameraComponent != null) cameraComponent.nearClipPlane = savedNearClip;

        if (disableWhileInspecting != null)
            foreach (var b in disableWhileInspecting) if (b != null) b.enabled = true;
    }

    void Update()
    {
        if (!IsActive) return;

        int count = ETouch.activeTouches.Count;

        if (count >= 2)
        {
            var t0 = ETouch.activeTouches[0];
            var t1 = ETouch.activeTouches[1];
            float dist = Vector2.Distance(t0.screenPosition, t1.screenPosition);
            if (!pinching)
            {
                pinching = true;
                pinchStartDist = dist;
                pinchStartZoom = zoom;
                dragFingerId = -1;
            }
            else
            {
                zoom = Mathf.Clamp(pinchStartZoom - (dist - pinchStartDist) * zoomSensitivity, minZoom, maxZoom);
            }
        }
        else
        {
            pinching = false;

            if (count == 1)
            {
                var touch = ETouch.activeTouches[0];
                switch (touch.phase)
                {
                    case TouchPhase.Began:
                        if (!UiHit.IsOver(touch.screenPosition)) dragFingerId = touch.finger.index;
                        break;
                    case TouchPhase.Moved:
                        if (touch.finger.index == dragFingerId)
                        {
                            Vector2 delta = touch.delta * rotateSensitivity;
                            yaw += delta.x;
                            pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
                        }
                        break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        dragFingerId = -1;
                        break;
                }
            }
        }

        ApplyTransform();
    }

    void ApplyTransform()
    {
        Quaternion extra = Quaternion.Euler(pitch, yaw, 0);
        Vector3 offset = extra * initialOffset.normalized * (baseDistance * zoom);
        worldCamera.position = focusTarget.position + offset;
        worldCamera.rotation = Quaternion.LookRotation(-offset, Vector3.up);
    }
}
