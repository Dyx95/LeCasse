using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// Chat textuel entre les deux joueurs, diffusé par Photon (RaiseEvent, fiable).
/// Fonctionne aussi hors réseau (écho local uniquement) pour pouvoir tester l'interface seul.
/// </summary>
public class ChatManager : MonoBehaviour, IOnEventCallback
{
    const byte EvChat = 20;

    public static ChatManager Instance { get; private set; }

    [SerializeField] int maxMessages = 50;

    readonly List<string> history = new List<string>();
    public event Action OnHistoryChanged;

    void Awake() => Instance = this;
    void OnEnable() => PhotonNetwork.AddCallbackTarget(this);
    void OnDisable() => PhotonNetwork.RemoveCallbackTarget(this);
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Send(string text)
    {
        text = text.Trim();
        if (string.IsNullOrEmpty(text)) return;

        string sender = SenderName();
        Append($"{sender} : {text}");

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.RaiseEvent(EvChat, new object[] { sender, text },
                new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
        }
    }

    string SenderName()
    {
        if (!string.IsNullOrEmpty(PhotonNetwork.NickName)) return PhotonNetwork.NickName;
        return GameManager.Instance != null ? GameManager.Instance.LocalRole.ToString() : "Moi";
    }

    void Append(string line)
    {
        history.Add(line);
        while (history.Count > maxMessages) history.RemoveAt(0);
        OnHistoryChanged?.Invoke();
    }

    /// <summary>Les n derniers messages, du plus ancien au plus récent.</summary>
    public string[] GetRecent(int n)
    {
        int start = Mathf.Max(0, history.Count - n);
        return history.GetRange(start, history.Count - start).ToArray();
    }

    public void OnEvent(EventData photonEvent)
    {
        if (photonEvent.Code != EvChat) return;
        var data = (object[])photonEvent.CustomData;
        Append($"{(string)data[0]} : {(string)data[1]}");
        // Le Support a les yeux sur ses caméras : sans son, il rate le message.
        SfxManager.Play("bip");
        SfxManager.Vibrate();
    }
}
