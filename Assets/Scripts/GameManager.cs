using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum PlayerRole { None, Infiltre, Support }

/// <summary>
/// Assigne le rôle du joueur local et active son rig.
/// - En réseau (on arrive du lobby, déjà dans une room) : le master client est l'Infiltré,
///   l'autre joueur est le Support.
/// - Hors réseau (bouton "local" du lobby ou scène lancée directement) : un seul appareil,
///   le rôle se choisit dans l'inspecteur et on peut alterner avec le bouton de changement de rôle.
/// Gère aussi le départ du partenaire et le retour au lobby.
/// </summary>
public class GameManager : MonoBehaviourPunCallbacks
{
    public static GameManager Instance { get; private set; }

    [SerializeField] PlayerRole soloRole = PlayerRole.Infiltre;
    [SerializeField] GameObject infiltreRig;
    [SerializeField] GameObject supportRig;
    [SerializeField] string lobbyScene = "Lobby";

    public PlayerRole LocalRole { get; private set; } = PlayerRole.None;
    public bool IsNetworked => PhotonNetwork.InRoom;
    public bool CanSwitchRole => !IsNetworked;

    public event Action<PlayerRole> OnRoleAssigned;
    public event Action<int> OnPuzzleSolved;

    void Awake()
    {
        Instance = this;
        if (infiltreRig != null) infiltreRig.SetActive(false);
        if (supportRig != null) supportRig.SetActive(false);
    }

    void Start()
    {
        PlayerRole role = soloRole;
        if (IsNetworked) role = PhotonNetwork.IsMasterClient ? PlayerRole.Infiltre : PlayerRole.Support;
        ApplyRole(role);
        Debug.Log($"[GameManager] Rôle : {role} ({(IsNetworked ? "réseau" : "local")})");
    }

    public void SwitchRole()
    {
        if (IsNetworked) return;
        ApplyRole(LocalRole == PlayerRole.Infiltre ? PlayerRole.Support : PlayerRole.Infiltre);
    }

    void ApplyRole(PlayerRole role)
    {
        // Quitter d'abord l'inspection / le document tenu : sinon la caméra reste détachée et le regard figé,
        // et le rôle quitté est bloqué sur cette action quand on y revient (Changer de rôle en test local).
        if (InspectionController.Instance != null) InspectionController.Instance.Exit();
        if (HeldItemViewer.Instance != null) HeldItemViewer.Instance.Release();
        if (PuzzlePanels.Current != null) PuzzlePanels.Current.CloseAll();

        // On désactive l'ancien rig avant d'activer le nouveau (une seule caméra / un seul AudioListener).
        if (role == PlayerRole.Infiltre)
        {
            if (supportRig != null) supportRig.SetActive(false);
            if (infiltreRig != null) infiltreRig.SetActive(true);
        }
        else
        {
            if (infiltreRig != null) infiltreRig.SetActive(false);
            if (supportRig != null) supportRig.SetActive(true);
        }
        LocalRole = role;
        OnRoleAssigned?.Invoke(role);
    }

    /// <summary>Signale une énigme résolue (pour d'éventuels effets locaux : sons, animations...).</summary>
    public void NotifyPuzzleSolved(int puzzleId) => OnPuzzleSolved?.Invoke(puzzleId);

    public void ReturnToLobby()
    {
        if (PhotonNetwork.InRoom) PhotonNetwork.LeaveRoom(); // OnLeftRoom charge le lobby
        else SceneManager.LoadScene(lobbyScene);
    }

    public override void OnLeftRoom() => SceneManager.LoadScene(lobbyScene);

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        if (PuzzleManager.Instance != null) PuzzleManager.Instance.Abort("Ton partenaire s'est déconnecté.");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        if (PuzzleManager.Instance != null) PuzzleManager.Instance.Abort("Connexion perdue.");
    }
}
