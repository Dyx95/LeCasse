using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// État global de la partie : chrono, les 4 énigmes, victoire / défaite.
///
/// Réseau : le master client (l'Infiltré) fait autorité. L'autre joueur lui envoie ses
/// actions (EvAction / EvHold) et reçoit en retour l'état complet (EvState), diffusé à
/// chaque changement et au moins une fois par seconde. Hors réseau (mode local),
/// le joueur est sa propre autorité et le comportement est identique à avant.
/// </summary>
public class PuzzleManager : MonoBehaviour, IOnEventCallback
{
    public enum GameState { Playing, Won, Lost, Aborted }

    enum Act { Painting = 0, Wire = 1, Symbol = 2, ClearSafe = 3 }

    const byte EvAction = 10; // client -> master : object[] { Act, param }
    const byte EvHold = 11;   // client -> master : int (0 levier, 1 courant), envoyé en continu
    const byte EvState = 12;  // master -> client : object[] { mask, temps, état, saisieCoffre, toast, toastSeq }

    public static PuzzleManager Instance { get; private set; }

    [SerializeField] float totalTime = 900f;
    [SerializeField] float wrongPenalty = 20f;
    [SerializeField] int correctPainting = 3;                 // 1 à 5
    [SerializeField, Range(0, 2)] int correctWire = 1;        // 0 rouge, 1 bleu, 2 vert
    [SerializeField] int[] safeCode = { 2, 4, 1 };            // index dans SymbolNames
    [SerializeField] float networkGrace = 0.6f;               // tolérance de synchro en réseau
    [SerializeField] float localGrace = 8f;                   // en local un seul joueur alterne les rôles
    [SerializeField] float snapshotInterval = 1f;
    [SerializeField] float holdSendInterval = 0.15f;

    static readonly string[] WireCodes = { "E-17", "E-42", "E-63" };
    public static readonly string[] SymbolNames = { "", "LUNE", "SOLEIL", "CLE", "ETOILE" };
    static readonly string[] PuzzleNames = { "Cameras", "Boitier", "Coffre", "Synchro" };

    readonly bool[] solved = new bool[4];
    readonly List<int> safeEntry = new List<int>();

    float leverUntil, powerUntil, toastUntil, lockedToastAt;
    float nextSnapshot, nextHoldSend;
    string toast = "";
    int toastSeq;
    bool dirty;

    public GameState State { get; private set; } = GameState.Playing;
    public float TimeLeft { get; private set; }
    public string AbortReason { get; private set; } = "";
    public bool Unlocked => solved[0] && solved[1] && solved[2];

    bool Networked => PhotonNetwork.InRoom;
    bool Authority => !Networked || PhotonNetwork.IsMasterClient;
    float Grace => Networked ? networkGrace : localGrace;

    void Awake()
    {
        Instance = this;
        TimeLeft = totalTime;
    }

    void OnEnable() => PhotonNetwork.AddCallbackTarget(this);
    void OnDisable() => PhotonNetwork.RemoveCallbackTarget(this);

    void Start()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnItemAdded += OnItemAdded;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnItemAdded -= OnItemAdded;
    }

    void Update()
    {
        if (State == GameState.Playing)
        {
            TimeLeft -= Time.deltaTime;

            if (Authority)
            {
                if (TimeLeft <= 0f) EndGame(GameState.Lost);
                else if (!solved[3] && Unlocked && Time.time < leverUntil && Time.time < powerUntil)
                    Solve(3);
            }
            else if (TimeLeft < 0f)
            {
                TimeLeft = 0f; // le master décidera de la défaite
            }
        }

        if (Networked && Authority && (dirty || Time.time >= nextSnapshot))
            BroadcastState();
    }

    // ---------- Entrées des joueurs (routées vers l'autorité) ----------

    void OnItemAdded(string itemId)
    {
        if (!itemId.StartsWith("tableau_")) return;
        if (int.TryParse(itemId.Substring("tableau_".Length), out int n)) ChoosePainting(n);
    }

    public void ChoosePainting(int n) => Route(Act.Painting, n);
    public void CutWire(int color) => Route(Act.Wire, color);
    public void EnterSymbol(int symbol) => Route(Act.Symbol, symbol);
    public void ClearSafe() => Route(Act.ClearSafe, 0);

    public void SetLeverHeld() => Hold(0);
    public void SetPowerHeld() => Hold(1);

    void Route(Act act, int param)
    {
        if (Authority) Apply(act, param);
        else SendToMaster(EvAction, new object[] { (int)act, param }, true);
    }

    void Hold(int which)
    {
        if (State != GameState.Playing) return;

        if (Authority)
        {
            if (which == 0) leverUntil = Time.time + Grace;
            else powerUntil = Time.time + Grace;
        }
        else if (Time.time >= nextHoldSend)
        {
            nextHoldSend = Time.time + holdSendInterval;
            SendToMaster(EvHold, which, false);
        }
    }

    public void NotifyLocked()
    {
        if (Time.time - lockedToastAt < 1f) return;
        lockedToastAt = Time.time;
        toast = "Verrouillé : résolvez d'abord les 3 premières énigmes.";
        toastUntil = Time.time + 3f;
    }

    /// <summary>Interrompt la partie (partenaire parti, connexion perdue).</summary>
    public void Abort(string reason)
    {
        if (State != GameState.Playing) return;
        State = GameState.Aborted;
        AbortReason = reason;
    }

    // ---------- Logique (exécutée uniquement par l'autorité) ----------

    void Apply(Act act, int param)
    {
        if (State != GameState.Playing) return;

        switch (act)
        {
            case Act.Painting:
                if (solved[0]) return;
                if (param == correctPainting) Solve(0);
                else Penalty("Mauvais tableau !");
                break;

            case Act.Wire:
                if (solved[1]) return;
                if (param == correctWire) Solve(1);
                else Penalty("Mauvais fil !");
                break;

            case Act.Symbol:
                if (solved[2]) return;
                safeEntry.Add(param);
                dirty = true;
                if (safeEntry.Count < safeCode.Length) return;

                bool ok = true;
                for (int i = 0; i < safeCode.Length; i++) ok &= safeEntry[i] == safeCode[i];
                safeEntry.Clear();
                if (ok) Solve(2);
                else Penalty("Mauvaise combinaison !");
                break;

            case Act.ClearSafe:
                safeEntry.Clear();
                dirty = true;
                break;
        }
    }

    void Solve(int index)
    {
        solved[index] = true;
        ShowToast($"Énigme {index + 1}/4 résolue !");
        if (GameManager.Instance != null) GameManager.Instance.NotifyPuzzleSolved(index + 1);

        foreach (bool s in solved) if (!s) return;
        EndGame(GameState.Won);
    }

    void Penalty(string message)
    {
        TimeLeft -= wrongPenalty;
        ShowToast($"{message} -{wrongPenalty:0} s");
        if (TimeLeft <= 0f) EndGame(GameState.Lost);
    }

    void EndGame(GameState result)
    {
        if (result == GameState.Lost) TimeLeft = 0f;
        State = result;
        dirty = true;
    }

    void ShowToast(string message)
    {
        toast = message;
        toastUntil = Time.time + 3f;
        toastSeq++;
        dirty = true;
    }

    // ---------- Réseau ----------

    void SendToMaster(byte code, object content, bool reliable)
    {
        if (!Networked) return;
        PhotonNetwork.RaiseEvent(code, content,
            new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient },
            reliable ? SendOptions.SendReliable : SendOptions.SendUnreliable);
    }

    void BroadcastState()
    {
        dirty = false;
        nextSnapshot = Time.time + snapshotInterval;

        int mask = 0;
        for (int i = 0; i < solved.Length; i++) if (solved[i]) mask |= 1 << i;

        object[] data = { mask, TimeLeft, (int)State, safeEntry.ToArray(), toast, toastSeq };
        PhotonNetwork.RaiseEvent(EvState, data,
            new RaiseEventOptions { Receivers = ReceiverGroup.Others }, SendOptions.SendReliable);
    }

    public void OnEvent(EventData photonEvent)
    {
        switch (photonEvent.Code)
        {
            case EvAction:
                if (!Authority) return;
                var a = (object[])photonEvent.CustomData;
                Apply((Act)(int)a[0], (int)a[1]);
                break;

            case EvHold:
                if (!Authority || State != GameState.Playing) return;
                if ((int)photonEvent.CustomData == 0) leverUntil = Time.time + Grace;
                else powerUntil = Time.time + Grace;
                break;

            case EvState:
                if (Authority || State == GameState.Aborted) return;
                ReceiveState((object[])photonEvent.CustomData);
                break;
        }
    }

    void ReceiveState(object[] d)
    {
        int mask = (int)d[0];
        for (int i = 0; i < solved.Length; i++) solved[i] = (mask & (1 << i)) != 0;

        TimeLeft = (float)d[1];
        State = (GameState)(int)d[2];

        safeEntry.Clear();
        safeEntry.AddRange((int[])d[3]);

        int seq = (int)d[5];
        if (seq != toastSeq)
        {
            toastSeq = seq;
            toast = (string)d[4];
            toastUntil = Time.time + 3f;
        }
    }

    // ---------- Textes pour l'interface ----------

    public string TimerText => $"{(int)(TimeLeft / 60):00}:{(int)(TimeLeft % 60):00}";
    public string ToastText => Time.time < toastUntil ? toast : "";
    public string WireCodeText => WireCodes[correctWire];
    public string PaintingHintText => correctPainting.ToString();
    /// <summary>Numéro (1 à 5) du tableau à décrocher. Utilisé pour le marqueur visible par les caméras de surveillance.</summary>
    public int CorrectPaintingIndex => correctPainting;
    public string SafeCipherText => string.Join(" - ", safeCode);

    public string SafeEntryText
    {
        get
        {
            var parts = new List<string>();
            foreach (int s in safeEntry) parts.Add(SymbolNames[s]);
            for (int i = safeEntry.Count; i < safeCode.Length; i++) parts.Add("...");
            return string.Join(" - ", parts);
        }
    }

    public string StatusText
    {
        get
        {
            var lines = new List<string>();
            for (int i = 0; i < 4; i++) lines.Add($"{i + 1}. {PuzzleNames[i]} : {(solved[i] ? "OK" : "--")}");
            return string.Join("\n", lines);
        }
    }
}
