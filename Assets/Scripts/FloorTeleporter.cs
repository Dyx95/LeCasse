using UnityEngine;

/// <summary>
/// Volume de téléportation entre les deux étages de la banque (escalier / ascenseur) :
/// remplace une vraie cage d'escalier ou cabine animée par un simple changement de position.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class FloorTeleporter : MonoBehaviour
{
    [SerializeField] Transform destination;
    [SerializeField] float cooldown = 1f;

    float nextAllowed;

    void Awake() => GetComponent<BoxCollider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {
        if (Time.time < nextAllowed || destination == null) return;
        var cc = other.GetComponent<CharacterController>();
        if (cc == null) return;

        nextAllowed = Time.time + cooldown;
        cc.enabled = false;
        cc.transform.position = destination.position;
        cc.enabled = true;
    }
}
