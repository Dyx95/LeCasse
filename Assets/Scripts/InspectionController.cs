using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// Mode Inspection : bascule temporairement la caméra du joueur sur une vue rapprochée et
/// orientable (glisser pour tourner, pincer pour zoomer) d'un objet mécanique complexe
/// (coffre, boîtier électrique), avant de revenir au jeu normal. Une seule caméra est déplacée
/// plutôt que d'en ajouter une seconde, pour rester simple.
/// </summary>
public class InspectionController : MonoBehaviour
{
    public static InspectionController Instance { get; private set; }

    [SerializeField] Transform worldCamera;
    [SerializeField] FirstPersonPlayerController playerController;
    [SerializeField] CrosshairInteractor crosshair;
    [SerializeField] float minZoom = 0.6f;
    [SerializeField] float maxZoom = 2.5f;
    [SerializeField] float rotateSensitivity = 0.25f;
    [SerializeField] float zoomSensitivity = 0.004f;
    [SerializeField] float maxPitch = 60f;

    public bool IsActive { get; private set; }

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

    /// <summary>Entre en Mode Inspection : caméra placée sur inspectPoint, orbite autour de target.</summary>
    public void Enter(Transform inspectPoint, Transform target)
    {
        if (IsActive || worldCamera == null || inspectPoint == null || target == null) return;
        IsActive = true;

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

        if (playerController != null) playerController.enabled = false;
        if (crosshair != null) crosshair.enabled = false;

        EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
        TouchSimulation.Enable();
#endif
    }

    /// <summary>Quitte le Mode Inspection et rend la caméra à sa position normale sur le joueur.</summary>
    public void Exit()
    {
        if (!IsActive) return;
        IsActive = false;

        worldCamera.SetParent(originalParent, false);
        worldCamera.localPosition = originalLocalPos;
        worldCamera.localRotation = originalLocalRot;

        if (playerController != null) playerController.enabled = true;
        if (crosshair != null) crosshair.enabled = true;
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
