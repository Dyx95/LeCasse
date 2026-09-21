using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;
using ETouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Joueur A (L'Infiltré) : déplacement au joystick virtuel, regard au glissé
/// sur la moitié droite de l'écran (yaw sur le corps, pitch sur la caméra).
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonPlayerController : MonoBehaviour
{
    [SerializeField] VirtualJoystick joystick;
    [SerializeField] Transform cameraPivot;
    [SerializeField] float moveSpeed = 3f;
    [SerializeField] float lookSensitivity = 0.15f; // degrés par pixel
    [SerializeField] float maxPitch = 80f;
    [SerializeField] float gravity = -20f;

    CharacterController controller;
    float pitch;
    float verticalVelocity;
    int lookFingerId = -1;

    void Awake() => controller = GetComponent<CharacterController>();

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
        TouchSimulation.Enable(); // souris = doigt dans l'éditeur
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
        UpdateLook();
        UpdateMove();
    }

    void UpdateLook()
    {
        foreach (var touch in ETouch.activeTouches)
        {
            int id = touch.finger.index;

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Began)
            {
                bool rightHalf = touch.screenPosition.x > Screen.width * 0.5f;
                bool overUI = UiHit.IsOver(touch.screenPosition);
                if (lookFingerId == -1 && rightHalf && !overUI) lookFingerId = id;
                continue;
            }

            if (id != lookFingerId) continue;

            if (touch.phase == UnityEngine.InputSystem.TouchPhase.Moved)
            {
                Vector2 delta = touch.delta * lookSensitivity;
                transform.Rotate(0f, delta.x, 0f);
                pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);
                if (cameraPivot != null) cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }
            else if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended ||
                     touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
            {
                lookFingerId = -1;
            }
        }
    }

    void UpdateMove()
    {
        Vector2 input = joystick != null ? joystick.Value : Vector2.zero;
        Vector3 move = (transform.right * input.x + transform.forward * input.y) * moveSpeed;

        verticalVelocity = controller.isGrounded ? -1f : verticalVelocity + gravity * Time.deltaTime;
        move.y = verticalVelocity;

        controller.Move(move * Time.deltaTime);
    }
}
