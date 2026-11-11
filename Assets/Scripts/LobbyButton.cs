using UnityEngine;
using UnityEngine.UI;

/// <summary>Bouton d'interface du lobby : change d'écran ou déclenche une action du LobbyManager.</summary>
[RequireComponent(typeof(Button))]
public class LobbyButton : MonoBehaviour
{
    public enum Kind { OpenScreen, ConfirmJoin, ConfirmCreate, RegenerateCode, PlayLocal }

    public Kind kind;
    [Tooltip("Pour OpenScreen : l'identifiant de l'écran à afficher (voir LobbyScreens).")]
    public string screenId;

    void Awake() => GetComponent<Button>().onClick.AddListener(Click);

    void Click()
    {
        SfxManager.Play("clic");
        switch (kind)
        {
            case Kind.OpenScreen:
                if (LobbyScreens.Instance != null) LobbyScreens.Instance.Open(screenId);
                break;
            case Kind.ConfirmJoin:
                if (LobbyManager.Instance != null) LobbyManager.Instance.ConfirmJoin();
                break;
            case Kind.ConfirmCreate:
                if (LobbyManager.Instance != null) LobbyManager.Instance.ConfirmCreate();
                break;
            case Kind.RegenerateCode:
                if (LobbyManager.Instance != null) LobbyManager.Instance.RegenerateCode();
                break;
            case Kind.PlayLocal:
                if (LobbyManager.Instance != null) LobbyManager.Instance.PlayLocal();
                break;
        }
    }
}
