using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Lobby : connexion à Photon, création/entrée dans une room à 2 joueurs identifiée par un code,
/// attente du partenaire, puis chargement de la scène Game chez les deux joueurs.
/// Un bouton permet aussi de lancer la partie en local (un seul appareil, pour tester).
/// </summary>
public class LobbyManager : MonoBehaviourPunCallbacks
{
    public Button joinButton;
    public Text joinLabel;
    public Button localButton;
    public InputField codeInput;
    public Text statusText;

    public string gameScene = "Game";
    [Tooltip("Région fixe : évite que deux joueurs tombent sur des régions différentes et ne se voient pas.")]
    public string fixedRegion = "eu";

    const string RoomPrefix = "LeCasse_";

    void Start()
    {
        joinButton.onClick.AddListener(OnJoinPressed);
        if (localButton != null) localButton.onClick.AddListener(() => SceneManager.LoadScene(gameScene));

        if (string.IsNullOrEmpty(PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime))
        {
            SetStatus("App ID Photon manquant.\nRenseignez-le dans Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings.");
            joinButton.interactable = false;
            return;
        }

        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.GameVersion = "1";

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom(); // retour depuis une partie : OnConnectedToMaster suivra
            SetStatus("Retour au lobby...");
            joinButton.interactable = false;
        }
        else if (PhotonNetwork.IsConnectedAndReady)
        {
            SetReady();
        }
        else
        {
            SetStatus("Connexion...");
            joinButton.interactable = false;
            var settings = PhotonNetwork.PhotonServerSettings.AppSettings.CopyTo(new AppSettings());
            settings.FixedRegion = fixedRegion;
            PhotonNetwork.ConnectUsingSettings(settings);
        }
    }

    void OnJoinPressed()
    {
        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom();
            return;
        }

        string code = codeInput != null ? codeInput.text.Trim().ToUpperInvariant() : "";
        if (code.Length == 0) code = "DEFAUT";

        joinButton.interactable = false;
        SetStatus($"Connexion à la partie {code}...");
        PhotonNetwork.JoinOrCreateRoom(RoomPrefix + code, new RoomOptions { MaxPlayers = 2 }, TypedLobby.Default);
    }

    void SetReady()
    {
        joinButton.interactable = true;
        if (joinLabel != null) joinLabel.text = "JOUER EN LIGNE";
        SetStatus("Connecté. Entrez un code de partie identique sur les deux appareils.");
    }

    void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }

    // ---------- Callbacks Photon ----------

    public override void OnConnectedToMaster() => SetReady();

    public override void OnJoinedRoom()
    {
        joinButton.interactable = true;
        if (joinLabel != null) joinLabel.text = "ANNULER";

        if (PhotonNetwork.CurrentRoom.PlayerCount < 2)
            SetStatus("En attente du 2e joueur...");
        else
            SetStatus("Partenaire trouvé, lancement...");
        // Si la room est déjà pleine, c'est le master qui lance via OnPlayerEnteredRoom (déclenché chez lui).
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        if (PhotonNetwork.CurrentRoom.PlayerCount < 2) return;

        SetStatus("Partenaire trouvé, lancement...");
        joinButton.interactable = false;
        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.CurrentRoom.IsOpen = false; // plus personne ne peut entrer
            PhotonNetwork.LoadLevel(gameScene);
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        SetStatus("Le partenaire est parti. En attente du 2e joueur...");
        joinButton.interactable = true;
    }

    public override void OnLeftRoom()
    {
        if (joinLabel != null) joinLabel.text = "JOUER EN LIGNE";
        SetStatus("Partie quittée.");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        SetStatus($"Impossible de rejoindre : {message}");
        joinButton.interactable = true;
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        SetStatus($"Déconnecté ({cause}).");
        joinButton.interactable = false;
    }
}
