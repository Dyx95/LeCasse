using UnityEngine;
using UnityEngine.UI;

/// <summary>Bouton "Envoyer" du chat : lit un InputField, l'envoie via ChatManager, le vide. Entrée valide aussi.</summary>
public class ChatSendButton : MonoBehaviour
{
    public InputField input;

    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Send);
        if (input != null) input.onEndEdit.AddListener(_ => Send());
    }

    void Send()
    {
        if (input == null || string.IsNullOrEmpty(input.text) || ChatManager.Instance == null) return;
        ChatManager.Instance.Send(input.text);
        input.text = "";
        input.ActivateInputField();
    }
}
