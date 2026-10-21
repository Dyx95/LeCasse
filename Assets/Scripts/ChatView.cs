using UnityEngine;
using UnityEngine.UI;

/// <summary>Affiche les derniers messages du ChatManager dans un Text, mis à jour à chaque nouveau message.</summary>
[RequireComponent(typeof(Text))]
public class ChatView : MonoBehaviour
{
    [SerializeField] int visibleLines = 8;
    [Tooltip("Couleur du nom de l'expéditeur (texte riche). Vide = pas de mise en forme.")]
    [SerializeField] string senderColor = "";
    [Tooltip("Texte affiché tant qu'aucun message n'a été envoyé.")]
    [SerializeField] string emptyText = "";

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
        var lines = ChatManager.Instance != null ? ChatManager.Instance.GetRecent(visibleLines) : new string[0];
        if (lines.Length == 0) { label.text = emptyText; return; }
        if (!string.IsNullOrEmpty(senderColor))
        {
            for (int i = 0; i < lines.Length; i++)
            {
                int sep = lines[i].IndexOf(" : ");
                if (sep > 0) lines[i] = $"<color={senderColor}><b>{lines[i].Substring(0, sep)}</b></color>  {lines[i].Substring(sep + 3)}";
            }
        }
        label.text = string.Join("\n", lines);
    }
}
