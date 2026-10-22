using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Porte à charnière (le pivot du modèle Blender est sur la charnière) : chaque interaction l'ouvre ou la
/// ferme en la faisant pivoter autour de l'axe vertical. Branchée sur InteractableObject.onInteracted.
/// En réseau, l'état est envoyé à l'autre joueur : sinon le Support verrait sur ses caméras des portes restées fermées.
/// </summary>
public class Door : MonoBehaviour, IOnEventCallback
{
    const byte EvDoor = 30; // object[] { clé de la porte, ouverte }

    [SerializeField] float closedYaw;
    [SerializeField] float openYaw = -90f;
    [SerializeField] float speed = 240f; // degrés par seconde

    bool open;
    float currentYaw, targetYaw;
    string key;

    void Awake()
    {
        currentYaw = targetYaw = transform.localEulerAngles.y;
        key = Key(transform);
    }

    void OnEnable() => PhotonNetwork.AddCallbackTarget(this);
    void OnDisable() => PhotonNetwork.RemoveCallbackTarget(this);

    // Chemin par indices de frères : identique chez les deux joueurs (même scène générée) et unique même si deux
    // portes du modèle portent le même nom.
    static string Key(Transform t)
    {
        string k = "";
        for (; t != null; t = t.parent) k = t.GetSiblingIndex() + "/" + k;
        return k;
    }

    public void Toggle(InteractableObject _)
    {
        SetOpen(!open);
        // L'état est envoyé (pas un « bascule ») : les deux joueurs ne peuvent pas diverger.
        if (PhotonNetwork.InRoom)
            PhotonNetwork.RaiseEvent(EvDoor, new object[] { key, open },
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
    }

    void SetOpen(bool value)
    {
        open = value;
        targetYaw = open ? openYaw : closedYaw;
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code != EvDoor) return;
        var data = (object[])photonEvent.CustomData;
        if ((string)data[0] == key) SetOpen((bool)data[1]);
    }

    void Update()
    {
        if (Mathf.Abs(Mathf.DeltaAngle(currentYaw, targetYaw)) < 0.01f) return;
        currentYaw = Mathf.MoveTowardsAngle(currentYaw, targetYaw, speed * Time.deltaTime);
        var e = transform.localEulerAngles;
        transform.localEulerAngles = new Vector3(e.x, currentYaw, e.z);
    }
}
