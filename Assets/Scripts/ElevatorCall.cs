using UnityEngine;

/// <summary>Ascenseur de la banque : transporte l'Infiltré devant les portes de l'autre niveau.</summary>
public class ElevatorCall : MonoBehaviour
{
    [SerializeField] Transform destination;

    public void Use(InteractableObject _)
    {
        var player = FindFirstObjectByType<CharacterController>(); // seul l'Infiltré en possède un
        if (player == null || destination == null) return;

        // Le CharacterController réimposerait son ancienne position s'il restait actif pendant le déplacement.
        player.enabled = false;
        player.transform.SetPositionAndRotation(destination.position, destination.rotation);
        player.enabled = true;
    }
}
