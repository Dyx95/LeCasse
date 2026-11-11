using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

/// <summary>
/// Support : prendre un document en main (manuel des fils, feuille du coffre). L'objet 3D apparaît devant la
/// caméra ; glisser le fait tourner dans tous les sens (on lit le recto et le verso), pincer le rapproche.
/// Les objets tenus sont préparés par le builder, enfants de la caméra du Support et masqués.
/// </summary>
public class HeldItemViewer : MonoBehaviour
{
    public static HeldItemViewer Instance { get; private set; }

    [SerializeField] Camera viewCamera;
    [SerializeField] GameObject[] items;
    [SerializeField] Behaviour[] disableWhileHolding; // regard de la camionnette (et ses touchers)
    [Tooltip("Boutons ‹ › pour tourner les pages, affichés seulement pour un livret (HeldBook).")]
    [SerializeField] GameObject pageButtons;
    [SerializeField] float distance = 0.27f;
    [SerializeField] float minDistance = 0.15f;
    [SerializeField] float maxDistance = 0.5f;
    [SerializeField] float rotateSensitivity = 0.35f;
    [SerializeField] float zoomSensitivity = 0.0005f;

    GameObject current;
    float currentDistance, savedNearClip;
    int dragFinger = -1;
    float pinchStartDist, pinchStartDistance;
    bool pinching;

    public bool IsHolding => current != null;

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Hold(int index)
    {
        if (index < 0 || index >= items.Length || items[index] == null) return;
        Release();
        current = items[index];
        currentDistance = distance;
        current.transform.localRotation = Quaternion.identity; // recto face à la caméra
        current.SetActive(true);
        Place();
        if (pageButtons != null) pageButtons.SetActive(current.GetComponent<HeldBook>() != null);

        // À 30 cm (valeur du jeu), le document tenu serait coupé par le plan proche
        savedNearClip = viewCamera.nearClipPlane;
        viewCamera.nearClipPlane = 0.02f;
        foreach (var b in disableWhileHolding) if (b != null) b.enabled = false;
        dragFinger = -1;
        pinching = false;
        EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
        TouchSimulation.Enable();
#endif
        SfxManager.Play("clic");
    }

    public void Release()
    {
        if (current == null) return;
        current.SetActive(false);
        current = null;
        if (pageButtons != null) pageButtons.SetActive(false);
        viewCamera.nearClipPlane = savedNearClip;
        foreach (var b in disableWhileHolding) if (b != null) b.enabled = true;
    }

    void Place() => current.transform.localPosition = new Vector3(0f, 0f, currentDistance);

    void Update()
    {
        if (current == null) return;

        int count = ETouch.activeTouches.Count;
        if (count >= 2)
        {
            float dist = Vector2.Distance(ETouch.activeTouches[0].screenPosition, ETouch.activeTouches[1].screenPosition);
            if (!pinching)
            {
                pinching = true;
                pinchStartDist = dist;
                pinchStartDistance = currentDistance;
                dragFinger = -1;
            }
            currentDistance = Mathf.Clamp(pinchStartDistance - (dist - pinchStartDist) * zoomSensitivity, minDistance, maxDistance);
            Place();
            return;
        }

        pinching = false;
        if (count != 1) return;
        var touch = ETouch.activeTouches[0];
        switch (touch.phase)
        {
            case TouchPhase.Began:
                if (!UiHit.IsOver(touch.screenPosition)) dragFinger = touch.finger.index;
                break;
            case TouchPhase.Moved:
                if (touch.finger.index != dragFinger) break;
                // Rotation libre autour des axes de la caméra : on « retourne » le document comme dans la main
                var cam = viewCamera.transform;
                current.transform.Rotate(cam.up, -touch.delta.x * rotateSensitivity, Space.World);
                current.transform.Rotate(cam.right, touch.delta.y * rotateSensitivity, Space.World);
                break;
            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                dragFinger = -1;
                break;
        }
    }
}
