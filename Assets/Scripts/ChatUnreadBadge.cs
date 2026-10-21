using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pastille sur le bouton Chat : compte les messages reçus pendant que le panneau est fermé,
/// se remet à zéro dès qu'on l'ouvre. À placer sur un objet toujours actif (le bouton).
/// </summary>
public class ChatUnreadBadge : MonoBehaviour
{
    public GameObject chatPanel;
    public GameObject badge;
    public Text countText;

    int unread;
    bool subscribed;

    void Start() => Show();

    void OnDestroy()
    {
        if (subscribed && ChatManager.Instance != null) ChatManager.Instance.OnHistoryChanged -= OnMessage;
    }

    void Update()
    {
        // Le ChatManager peut s'éveiller après ce bouton : on s'abonne dès qu'il existe.
        if (!subscribed && ChatManager.Instance != null)
        {
            ChatManager.Instance.OnHistoryChanged += OnMessage;
            subscribed = true;
        }
        if (unread > 0 && chatPanel != null && chatPanel.activeSelf)
        {
            unread = 0;
            Show();
        }
    }

    void OnMessage()
    {
        if (chatPanel != null && chatPanel.activeSelf) return;
        unread++;
        Show();
    }

    void Show()
    {
        if (badge != null) badge.SetActive(unread > 0);
        if (countText != null) countText.text = unread > 9 ? "9+" : unread.ToString();
    }
}
