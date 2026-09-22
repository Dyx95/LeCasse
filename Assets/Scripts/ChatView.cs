using UnityEngine;
using UnityEngine.UI;

/// <summary>Affiche les derniers messages du ChatManager dans un Text, mis à jour à chaque nouveau message.</summary>
[RequireComponent(typeof(Text))]
public class ChatView : MonoBehaviour
{
    [SerializeField] int visibleLines = 8;

    Text label;

    void Awake() => label = GetComponent<Text>();

    void OnEnable()
    {
        Refresh();
        if (ChatManager.Instance != null) ChatManager.Instance.OnHistoryChanged += Refresh;
    }

    void OnDisable()
    {
        if (ChatManager.Instance != null) ChatManager.Instance.OnHistoryChanged -= Refresh;
    }

    void Refresh()
    {
        label.text = ChatManager.Instance != null ? string.Join("\n", ChatManager.Instance.GetRecent(visibleLines)) : "";
    }
}
