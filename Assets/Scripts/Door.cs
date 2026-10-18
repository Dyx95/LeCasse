using UnityEngine;

/// <summary>
/// Porte à charnière (le pivot du modèle Blender est sur la charnière) : chaque interaction l'ouvre ou la
/// ferme en la faisant pivoter autour de l'axe vertical. Branchée sur InteractableObject.onInteracted.
/// </summary>
public class Door : MonoBehaviour
{
    [SerializeField] float closedYaw;
    [SerializeField] float openYaw = -90f;
    [SerializeField] float speed = 240f; // degrés par seconde

    bool open;
    float currentYaw, targetYaw;

    void Awake() => currentYaw = targetYaw = transform.localEulerAngles.y;

    public void Toggle(InteractableObject _)
    {
        open = !open;
        targetYaw = open ? openYaw : closedYaw;
    }

    void Update()
    {
        if (Mathf.Abs(Mathf.DeltaAngle(currentYaw, targetYaw)) < 0.01f) return;
        currentYaw = Mathf.MoveTowardsAngle(currentYaw, targetYaw, speed * Time.deltaTime);
        var e = transform.localEulerAngles;
        transform.localEulerAngles = new Vector3(e.x, currentYaw, e.z);
    }
}
