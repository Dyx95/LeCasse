using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Corps de l'Infiltré vu par les caméras de surveillance (layer CameraOnly : sa propre caméra ne le voit pas).
/// Chez l'Infiltré, il suit le rig et envoie sa position ; chez le Support, où le rig de l'Infiltré est désactivé,
/// il rejoue la position reçue en la lissant.
/// </summary>
public class InfiltreAvatar : MonoBehaviour, IOnEventCallback
{
    const byte EvAvatar = 40; // object[] { position, lacet }
    const float SendInterval = 0.1f; // 10 envois/s suffisent pour des caméras de surveillance

    [SerializeField] Transform source; // RigInfiltre
    [SerializeField] Animator animator;
    [SerializeField] float smoothing = 10f;

    Vector3 targetPos, lastPos, lastSentPos;
    float targetYaw, lastSentYaw, nextSend;

    void Awake()
    {
        targetPos = lastPos = transform.position;
        targetYaw = transform.eulerAngles.y;
    }

    void OnEnable() => PhotonNetwork.AddCallbackTarget(this);
    void OnDisable() => PhotonNetwork.RemoveCallbackTarget(this);

    // Le rig n'est actif que chez le joueur qui incarne l'Infiltré (voir GameManager).
    bool IsLocal => source != null && source.gameObject.activeInHierarchy;

    void Update()
    {
        if (IsLocal)
        {
            targetPos = source.position;
            targetYaw = source.eulerAngles.y;
            transform.SetPositionAndRotation(targetPos, Quaternion.Euler(0f, targetYaw, 0f));
            bool moved = (targetPos - lastSentPos).sqrMagnitude > 0.0004f || Mathf.Abs(Mathf.DeltaAngle(targetYaw, lastSentYaw)) > 1f;
            if (PhotonNetwork.InRoom && moved && Time.time >= nextSend)
            {
                nextSend = Time.time + SendInterval;
                lastSentPos = targetPos;
                lastSentYaw = targetYaw;
                // Fiable : la dernière position avant un arrêt ne doit pas se perdre.
                PhotonNetwork.RaiseEvent(EvAvatar, new object[] { targetPos, targetYaw },
                    new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
            }
        }
        else
        {
            // Ascenseur : on saute à l'autre étage plutôt que de traverser la dalle.
            if ((targetPos - transform.position).sqrMagnitude > 9f) transform.position = targetPos;
            float k = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, targetPos, k),
                Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, targetYaw, 0f), k));
        }

        var delta = transform.position - lastPos;
        delta.y = 0f;
        lastPos = transform.position;
        if (animator != null && Time.deltaTime > 0f)
            animator.SetFloat("Vitesse", delta.magnitude / Time.deltaTime, 0.15f, Time.deltaTime);
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code != EvAvatar) return;
        var data = (object[])photonEvent.CustomData;
        targetPos = (Vector3)data[0];
        targetYaw = (float)data[1];
    }
}
