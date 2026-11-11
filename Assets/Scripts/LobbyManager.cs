using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Écran d'accueil : connexion à Photon, création ou entrée dans une room à 2 joueurs
/// identifiée par un code à 5 caractères, saisie du nom du joueur, puis chargement de la
/// scène Game chez les deux joueurs une fois la room pleine. Voir aussi LobbyScreens (écrans)
/// et LobbyButton (boutons).
/// </summary>
public class LobbyManager : MonoBehaviourPunCallbacks
{
    public static LobbyManager Instance { get; private set; }

    enum PendingAction { None, Join, Create }

    [Header("Rejoindre")]
    public InputField joinNameInput;
    public InputField joinCodeInput;
    public Text joinStatusText;

    [Header("Créer")]
    public InputField createNameInput;
    public Text createdCodeText;
    public Text createStatusText;

    [Header("Commun")]
    public Text connectionStatusText;
    public string gameScene = "Game";
    [Tooltip("Région fixe : évite que deux joueurs tombent sur des régions différentes et ne se voient pas.")]
    public string fixedRegion = "eu";
    [Tooltip("Police du bouton « Passer » de la vidéo d'intro.")]
    public Font introFont;

    const string RoomPrefix = "LeCasse_";
    const string NameKey = "Options.PlayerName";
    const string CodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // sans O/0 ni I/1, pour éviter les confusions

    PendingAction pending = PendingAction.None;
    string pendingCode = "";

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    void Start()
    {
        string savedName = PlayerPrefs.GetString(NameKey, "");
        if (joinNameInput != null) joinNameInput.text = savedName;
        if (createNameInput != null) createNameInput.text = savedName;
        RegenerateCode();

        if (string.IsNullOrEmpty(PhotonNetwork.PhotonServerSettings.AppSettings.AppIdRealtime))
        {
            SetConnectionStatus("App ID Photon manquant.");
            return;
        }

        // Chaque joueur charge la scène Game lui-même derrière la vidéo d'intro (IntroLoader) :
        // la synchro de scène de Photon activerait la scène sans attendre la fin de la vidéo.
        PhotonNetwork.AutomaticallySyncScene = false;
        PhotonNetwork.GameVersion = "1";

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.LeaveRoom(); // retour depuis une partie : la connexion au master reste active
        }
        else if (PhotonNetwork.IsConnectedAndReady)
        {
            SetConnectionStatus("Connecté");
        }
        else
        {
            SetConnectionStatus("Connexion...");
            var settings = PhotonNetwork.PhotonServerSettings.AppSettings.CopyTo(new AppSettings());
            settings.FixedRegion = fixedRegion;
            PhotonNetwork.ConnectUsingSettings(settings);
        }
    }

    public void RegenerateCode()
    {
        var chars = new char[5];
        for (int i = 0; i < chars.Length; i++) chars[i] = CodeChars[Random.Range(0, CodeChars.Length)];
        if (createdCodeText != null) createdCodeText.text = new string(chars);
    }

    public void PlayLocal() => IntroLoader.Play(gameScene, introFont);

    public void ConfirmJoin()
    {
        string name = SavePlayerName(joinNameInput);
        string code = joinCodeInput != null ? joinCodeInput.text.Trim().ToUpperInvariant() : "";

        if (string.IsNullOrEmpty(name)) { SetJoinStatus("Entrez un nom de joueur."); return; }
        if (string.IsNullOrEmpty(code)) { SetJoinStatus("Entrez le code de la salle."); return; }

        PhotonNetwork.NickName = name;
        pending = PendingAction.Join;
        pendingCode = code;
        SetJoinStatus("Connexion...");
        TryRunPending();
    }

    public void ConfirmCreate()
    {
        string name = SavePlayerName(createNameInput);
        string code = createdCodeText != null ? createdCodeText.text : "";

        if (string.IsNullOrEmpty(name)) { SetCreateStatus("Entrez un nom de joueur."); return; }

        PhotonNetwork.NickName = name;
        pending = PendingAction.Create;
        pendingCode = code;
        SetCreateStatus("Connexion...");
        TryRunPending();
    }

    string SavePlayerName(InputField field)
    {
        string name = field != null ? field.text.Trim() : "";
        if (!string.IsNullOrEmpty(name)) PlayerPrefs.SetString(NameKey, name);
        return name;
    }

    void TryRunPending()
    {
        if (pending == PendingAction.None) return;
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            SetConnectionStatus("Connexion...");
            return; // OnConnectedToMaster relaiera
        }

        if (pending == PendingAction.Join)
            PhotonNetwork.JoinRoom(RoomPrefix + pendingCode);
        else if (pending == PendingAction.Create)
            PhotonNetwork.CreateRoom(RoomPrefix + pendingCode, new RoomOptions { MaxPlayers = 2 });

        pending = PendingAction.None;
    }

    void SetConnectionStatus(string s) { if (connectionStatusText != null) connectionStatusText.text = s; }
    void SetJoinStatus(string s) { if (joinStatusText != null) joinStatusText.text = s; }
    void SetCreateStatus(string s) { if (createStatusText != null) createStatusText.text = s; }

    // ---------- Callbacks Photon ----------

    public override void OnConnectedToMaster()
    {
        SetConnectionStatus("Connecté");
        TryRunPending();
    }

    public override void OnJoinedRoom() => UpdateRoomStatus();
    public override void OnPlayerEnteredRoom(Player newPlayer) => UpdateRoomStatus();

    void UpdateRoomStatus()
    {
        bool full = PhotonNetwork.CurrentRoom.PlayerCount >= 2;
        string msg = full ? "Partenaire trouvé, lancement..." : "En attente du 2e joueur...";
        SetJoinStatus(msg);
        SetCreateStatus(PhotonNetwork.IsMasterClient && !full ? "Salle créée. " + msg : msg);

        if (!full) return;
        if (PhotonNetwork.IsMasterClient) PhotonNetwork.CurrentRoom.IsOpen = false; // plus personne ne peut entrer
        IntroLoader.Play(gameScene, introFont); // chez les deux joueurs, chacun de son côté
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        SetJoinStatus("Le partenaire est parti. En attente...");
        SetCreateStatus("Le partenaire est parti. En attente...");
    }

    public override void OnLeftRoom()
    {
        SetConnectionStatus(PhotonNetwork.IsConnectedAndReady ? "Connecté" : "Connexion...");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        SetJoinStatus("Salle introuvable. Vérifiez le code.");
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        SetCreateStatus("Ce code est déjà utilisé, réessayez.");
        RegenerateCode();
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        SetConnectionStatus($"Déconnecté ({cause})");
    }
}
