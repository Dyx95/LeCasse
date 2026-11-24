using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// <summary>
/// État global de la partie : chrono, les étapes du casse, victoire / défaite.
///
/// Déroulé (chaque étape ouvre l'accès à la suivante) :
///   0. Bureau     : le bon tableau du hall cache le code du digicode du bureau du directeur.
///   1. Électricité: couper le bon fil de l'armoire (manuel du Support) coupe caméras et sécurité de la chambre forte.
///   2. Alarme     : le Support tape le code du boîtier sur l'ordi, appuie sur le bouton rouge ; l'Infiltré abaisse
///                   le levier pendant la coupure.
///   3. Coffre     : molette tournée sur les 3 symboles (2 sur le papier taché du Support, 1 sur le post-it du bureau).
///   4. Diamant    : pris dans le coffre. Puis sortie jusqu'à la camionnette = victoire.
///
/// Toutes les valeurs (tableau, codes, ordre des fils, symboles) sont tirées au hasard par le master.
/// Réseau : le master client (l'Infiltré) fait autorité. L'autre joueur lui envoie ses actions (EvAction) et
/// reçoit l'état complet (EvState), diffusé à chaque changement et au moins une fois par seconde.
/// Hors réseau (mode local), le joueur est sa propre autorité.
/// </summary>
public class PuzzleManager : MonoBehaviour, IOnEventCallback
{
    public enum GameState { Playing, Won, Lost, Aborted }

    public const int StepOffice = 0, StepPower = 1, StepAlarm = 2, StepSafe = 3, StepDiamond = 4;
    const int StepCount = 5;

    enum Act { Painting, OfficeCode, Wire, BreakerCode, RedButton, Lever, Symbol, Diamond, Exit }

    const byte EvAction = 10; // client -> master : object[] { Act, param }
    const byte EvState = 12;  // master -> client : voir BroadcastState

    public static PuzzleManager Instance { get; private set; }

    // Remplacés au démarrage par le niveau reçu du serveur de données (ServeurCasse)
    [SerializeField] float totalTime = 900f;
    [SerializeField] float wrongPenalty = 20f;
    [SerializeField] float powerCutDuration = 12f;
    [SerializeField] float localPowerCutDuration = 25f; // en local un seul joueur alterne les rôles
    [SerializeField] float snapshotInterval = 1f;

    /// <summary>Symboles de la porte du coffre, dans l'ordre Coffre_Symbole_1..6 (sens horaire depuis le haut).</summary>
    public static readonly string[] SymbolNames = { "", "LUNE", "SOLEIL", "CLÉ", "ÉTOILE", "COURONNE", "ŒIL" };
    /// <summary>Couleurs des fils, dans l'ordre du modèle de gauche à droite (Fil_Rouge … Fil_Noir).</summary>
    public static readonly string[] WireNames = { "ROUGE", "BLEU", "JAUNE", "VERT", "BLANC", "NOIR" };
    public const int Rouge = 0, Bleu = 1, Jaune = 2, Vert = 3, Blanc = 4, Noir = 5;
    const string WireLetters = "ABCDE";

    // ---- Tirage de la partie (master), envoyé aux clients ----
    int correctPainting = 1;            // 1 à 5
    int officeCode;                     // 4 chiffres
    int wireLetter, wireDigits;         // code LCD : lettre + 2 chiffres
    readonly int[] wireOrder = { 0, 1, 2, 3, 4, 5 }; // couleur par emplacement, de gauche à droite
    readonly int[] safeCode = new int[3];            // index dans SymbolNames
    int stainedIndex;                   // symbole taché sur le papier du Support (0 à 2)
    int breakerCode;                    // 4 chiffres, sur le flanc du boîtier du levier
    bool setupReady;

    // ---- État de la partie ----
    readonly bool[] solved = new bool[StepCount];
    readonly List<int> safeEntry = new List<int>();
    int paintingsRemoved, wiresCut;     // masques de bits
    bool breakerArmed;
    float powerUntil;                   // master : Time.time de fin de coupure
    float powerRemaining;               // clients : reçu du master
    float powerReceivedAt;
    int alarmSeq;

    string toast = "";
    float toastUntil;
    int toastSeq;
    float nextSnapshot, nextExitSend;
    bool dirty;

    // ---- Serveur de données ----
    ServeurCasse.Config config;         // figée au début de la partie
    string levelName = "";              // nom du niveau, envoyé aux clients pour l'annonce de début
    int errors;                         // envoyé au serveur avec le résultat
    float startedAt;
    bool resultSent;
    string badgesText = "";             // réponse du serveur, affichée sur l'écran de fin

    public GameState State { get; private set; } = GameState.Playing;
    public float TimeLeft { get; private set; }
    public string AbortReason { get; private set; } = "";
    /// <summary>Change à chaque toast d'étape (résolution ou erreur) : sert au SfxManager.</summary>
    public int ToastSeq => toastSeq;
    /// <summary>Change à chaque déclenchement de l'alarme : fait hurler la sirène.</summary>
    public int AlarmSeq => alarmSeq;
    public bool SetupReady => setupReady;

    public int SolvedCount
    {
        get
        {
            int n = 0;
            foreach (bool s in solved) if (s) n++;
            return n;
        }
    }

    bool Networked => PhotonNetwork.InRoom;
    bool Authority => !Networked || PhotonNetwork.IsMasterClient;

    void Awake()
    {
        Instance = this;
        // Seule la config du master compte : il tient le chrono et décide des pénalités et des messages.
        config = ServeurCasse.Actuelle;
        totalTime = config.niveau.chronoSec;
        wrongPenalty = config.niveau.penaliteSec;
        powerCutDuration = config.niveau.coupureSec;
        TimeLeft = totalTime;
        startedAt = Time.time;
        if (Authority)
        {
            levelName = config.niveau.nom;
            Draw();
        }
    }

    void OnEnable() => PhotonNetwork.AddCallbackTarget(this);
    void OnDisable() => PhotonNetwork.RemoveCallbackTarget(this);

    void Start()
    {
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnItemAdded += OnItemAdded;
        if (Authority) AnnounceLevel();
    }

    /// <summary>Annonce locale (pas un toast d'énigme : le SfxManager ne doit pas jouer de son d'erreur).</summary>
    void AnnounceLevel()
    {
        string text = $"Niveau {levelName}";
        // Seul le master sait d'où vient la config qui s'applique (le Support reçoit juste le nom du niveau).
        if (Authority)
            text += ServeurCasse.Provenance switch
            {
                ServeurCasse.Origine.Serveur => " · config du serveur",
                ServeurCasse.Origine.CopieLocale => " · serveur injoignable, dernière config reçue",
                _ => " · serveur injoignable, config par défaut",
            };
        ShowLocal(text, 5f);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (InventoryManager.Instance != null)
            InventoryManager.Instance.OnItemAdded -= OnItemAdded;
    }

    /// <summary>Tire au hasard toutes les solutions de la partie.</summary>
    void Draw()
    {
        correctPainting = Random.Range(1, 6);
        officeCode = Random.Range(1000, 10000);
        breakerCode = Random.Range(1000, 10000);
        wireLetter = Random.Range(0, WireLetters.Length);
        wireDigits = Random.Range(10, 100);
        for (int i = wireOrder.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (wireOrder[i], wireOrder[j]) = (wireOrder[j], wireOrder[i]);
        }
        var symbols = new List<int> { 1, 2, 3, 4, 5, 6 };
        for (int i = 0; i < safeCode.Length; i++)
        {
            int k = Random.Range(0, symbols.Count);
            safeCode[i] = symbols[k];
            symbols.RemoveAt(k);
        }
        stainedIndex = Random.Range(0, safeCode.Length);
        setupReady = true;
    }

    void Update()
    {
        if (State == GameState.Playing)
        {
            TimeLeft -= Time.deltaTime;
            if (Authority)
            {
                if (TimeLeft <= 0f) EndGame(GameState.Lost);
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
        if (int.TryParse(itemId.Substring("tableau_".Length), out int n)) Route(Act.Painting, n);
    }

    public void SubmitOfficeCode(int code) => Route(Act.OfficeCode, code);
    public void CutWire(int color) => Route(Act.Wire, color);
    public void SubmitBreakerCode(int code) => Route(Act.BreakerCode, code);
    public void PullLever() => Route(Act.Lever, 0);
    public void EnterSymbol(int symbol) => Route(Act.Symbol, symbol);
    public void TakeDiamond() => Route(Act.Diamond, 0);

    public void PressRedButton()
    {
        // Vérifié aussi côté client : le Support a l'état « code accepté » et doit savoir tout de suite pourquoi rien ne se passe.
        if (!breakerArmed) { ShowLocal("Tapez d'abord le code de coupure sur l'ordinateur."); return; }
        if (solved[StepAlarm]) { ShowLocal("L'alarme est déjà désactivée."); return; }
        Route(Act.RedButton, 0);
    }

    /// <summary>Appelé en continu tant que l'Infiltré est dans la zone de sortie.</summary>
    public void ReachExit()
    {
        if (State != GameState.Playing || !solved[StepDiamond]) return;
        if (!Authority && Time.time < nextExitSend) return;
        nextExitSend = Time.time + 0.5f;
        Route(Act.Exit, 0);
    }

    void Route(Act act, int param)
    {
        if (State != GameState.Playing) return;
        if (Authority) Apply(act, param);
        else SendToMaster(EvAction, new object[] { (int)act, param }, true);
    }

    /// <summary>Message affiché seulement chez ce joueur (porte verrouillée, rappel).</summary>
    public void ShowLocal(string message, float duration = 3f)
    {
        toast = message;
        toastUntil = Time.time + duration;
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
        dirty = true;

        switch (act)
        {
            case Act.Painting:
                paintingsRemoved |= 1 << param;
                if (param != correctPainting && !solved[StepOffice]) Penalty("Rien derrière ce tableau !");
                break;

            case Act.OfficeCode:
                if (solved[StepOffice]) return;
                if (param == officeCode) Solve(StepOffice, config.messages.bureau);
                else Penalty("Code refusé !");
                break;

            case Act.Wire:
                if (solved[StepPower] || (wiresCut & (1 << param)) != 0) return;
                wiresCut |= 1 << param;
                if (param == CorrectWire()) Solve(StepPower, config.messages.electricite);
                else Penalty("Mauvais fil !");
                break;

            case Act.BreakerCode:
                if (breakerArmed) return;
                if (param == breakerCode) breakerArmed = true;
                else Penalty("Code de coupure refusé !");
                break;

            case Act.RedButton:
                if (!breakerArmed || solved[StepAlarm]) return;
                powerUntil = Time.time + (Networked ? powerCutDuration : localPowerCutDuration);
                break;

            case Act.Lever:
                if (solved[StepAlarm]) return;
                if (PowerCutActive) Solve(StepAlarm, config.messages.alarme);
                else Alarm("Alarme ! Le courant n'était pas coupé.");
                break;

            case Act.Symbol:
                if (solved[StepSafe]) return;
                if (!solved[StepAlarm])
                {
                    safeEntry.Clear();
                    Alarm("Alarme ! Le coffre est encore sous surveillance.");
                    return;
                }
                safeEntry.Add(param);
                if (safeEntry.Count < safeCode.Length) return;

                bool ok = true;
                for (int i = 0; i < safeCode.Length; i++) ok &= safeEntry[i] == safeCode[i];
                safeEntry.Clear();
                if (ok) Solve(StepSafe, config.messages.coffre);
                else Penalty("Mauvaise combinaison !");
                break;

            case Act.Diamond:
                if (!solved[StepSafe] || solved[StepDiamond]) return;
                Solve(StepDiamond, config.messages.diamant);
                break;

            case Act.Exit:
                if (solved[StepDiamond]) EndGame(GameState.Won);
                break;
        }
    }

    /// <summary>
    /// Règles du manuel du Support (voir ManualText), appliquées dans l'ordre : la première qui s'applique décide.
    /// Retourne la couleur du fil à couper.
    /// </summary>
    int CorrectWire()
    {
        int Slot(int color) => System.Array.IndexOf(wireOrder, color);
        char letter = WireLetters[wireLetter];
        int tens = wireDigits / 10, units = wireDigits % 10;

        if (wireOrder[0] == Noir) return wireOrder[1];
        if ((letter == 'A' || letter == 'E') && units % 2 == 0) return Rouge;
        if (Mathf.Abs(Slot(Jaune) - Slot(Bleu)) == 1) return Vert;
        if (tens + units >= 10) return wireOrder[wireOrder.Length - 1];
        if (Slot(Blanc) > Slot(Rouge)) return Blanc;
        return wireOrder[2];
    }

    public const string ManualText =
        "Appliquez les règles DANS L'ORDRE : la première qui est vraie indique le fil à couper.\n" +
        "Les fils se comptent de GAUCHE à DROITE, face à l'armoire.\n\n" +
        "1.  Le 1er fil est NOIR  →  coupez le 2e fil.\n" +
        "2.  La lettre du code est A ou E et le dernier chiffre est pair  →  coupez le fil ROUGE.\n" +
        "3.  Le fil JAUNE est juste à côté du fil BLEU  →  coupez le fil VERT.\n" +
        "4.  La somme des deux chiffres du code vaut 10 ou plus  →  coupez le dernier fil (à droite).\n" +
        "5.  Le fil BLANC est quelque part à droite du fil ROUGE  →  coupez le fil BLANC.\n" +
        "6.  Sinon  →  coupez le 3e fil.";

    void Solve(int step, string message)
    {
        solved[step] = true;
        ShowToast(message);
        if (GameManager.Instance != null) GameManager.Instance.NotifyPuzzleSolved(step + 1);
    }

    void Penalty(string message)
    {
        errors++;
        TimeLeft -= wrongPenalty;
        ShowToast($"{message} -{wrongPenalty:0} s");
        if (TimeLeft <= 0f) EndGame(GameState.Lost);
    }

    void Alarm(string message)
    {
        alarmSeq++;
        Penalty(message);
    }

    void EndGame(GameState result)
    {
        if (result == GameState.Lost) TimeLeft = 0f;
        State = result;
        dirty = true;
        SendResult();
    }

    /// <summary>Le master enregistre la partie sur le serveur ; les badges reviennent aux deux joueurs via l'état.</summary>
    void SendResult()
    {
        if (!Authority || resultSent) return;
        resultSent = true;
        badgesText = "Enregistrement du résultat…";
        var partie = new ServeurCasse.Partie
        {
            resultat = State == GameState.Won ? "victoire" : "defaite",
            difficulte = config.niveau.id,
            tempsRestantSec = Mathf.Max(0, Mathf.FloorToInt(TimeLeft)),
            dureeSec = Mathf.Max(0, Mathf.RoundToInt(Time.time - startedAt)),
            erreurs = errors,
            etapes = SolvedCount,
            reseau = Networked,
        };
        ServeurCasse.SendResult(partie, text =>
        {
            badgesText = text;
            dirty = true;
        });
    }

    void ShowToast(string message)
    {
        toast = message;
        toastUntil = Time.time + 3.5f;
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

    int[] SetupArray()
    {
        var s = new List<int> { correctPainting, officeCode, wireLetter, wireDigits, stainedIndex, breakerCode };
        s.AddRange(wireOrder);
        s.AddRange(safeCode);
        return s.ToArray();
    }

    void ReadSetup(int[] s)
    {
        correctPainting = s[0]; officeCode = s[1]; wireLetter = s[2]; wireDigits = s[3]; stainedIndex = s[4]; breakerCode = s[5];
        for (int i = 0; i < wireOrder.Length; i++) wireOrder[i] = s[6 + i];
        for (int i = 0; i < safeCode.Length; i++) safeCode[i] = s[6 + wireOrder.Length + i];
        setupReady = true;
    }

    void BroadcastState()
    {
        dirty = false;
        nextSnapshot = Time.time + snapshotInterval;

        int mask = 0;
        for (int i = 0; i < solved.Length; i++) if (solved[i]) mask |= 1 << i;

        object[] data =
        {
            mask, TimeLeft, (int)State, safeEntry.Count, toast, toastSeq,
            paintingsRemoved, wiresCut, breakerArmed, PowerCutRemaining, alarmSeq, SetupArray(),
            badgesText, levelName,
        };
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

        // Seul le nombre de symboles validés est affiché côté client
        int count = (int)d[3];
        safeEntry.Clear();
        for (int i = 0; i < count; i++) safeEntry.Add(0);

        int seq = (int)d[5];
        if (seq != toastSeq)
        {
            toastSeq = seq;
            toast = (string)d[4];
            toastUntil = Time.time + 3.5f;
        }

        paintingsRemoved = (int)d[6];
        wiresCut = (int)d[7];
        breakerArmed = (bool)d[8];
        powerRemaining = (float)d[9];
        powerReceivedAt = Time.time;
        alarmSeq = (int)d[10];
        ReadSetup((int[])d[11]);
        badgesText = (string)d[12];

        // Premier état reçu : le Support découvre le niveau choisi sur le serveur
        string level = (string)d[13];
        if (levelName.Length == 0 && level.Length > 0)
        {
            levelName = level;
            AnnounceLevel();
        }
    }

    // ---------- Lecture de l'état (visuels, interface) ----------

    public bool IsSolved(int step) => step < 0 || (step < solved.Length && solved[step]);
    public bool IsPaintingRemoved(int n) => (paintingsRemoved & (1 << n)) != 0;
    public bool IsWireCut(int color) => (wiresCut & (1 << color)) != 0;
    public int CorrectPaintingIndex => setupReady ? correctPainting : 0;
    public int WireColorAt(int slot) => wireOrder[slot];
    public bool BreakerArmed => breakerArmed;
    public int SafeEntryCount => safeEntry.Count;
    /// <summary>Feuille du coffre du Support : rang (0 à 2) du symbole couvert par la tache.</summary>
    public int StainedIndex => setupReady ? stainedIndex : -1;
    public string SafeSymbolAt(int i) => setupReady ? SymbolNames[safeCode[i]] : "";

    float PowerCutRemaining => Authority ? Mathf.Max(0f, powerUntil - Time.time) : Mathf.Max(0f, powerRemaining - (Time.time - powerReceivedAt));
    public bool PowerCutActive => !solved[StepAlarm] && PowerCutRemaining > 0f;

    /// <summary>Badges débloqués (réponse du serveur), affichés sur l'écran de fin.</summary>
    public string BadgesText => badgesText;

    public string TimerText => $"{(int)(TimeLeft / 60):00}:{(int)(TimeLeft % 60):00}";
    public string ToastText => Time.time < toastUntil ? toast : "";

    // Textes affichés dans le décor (plans _Etiquette / _Ecran du modèle)
    public string OfficeCodeText => setupReady ? officeCode.ToString() : "";
    public string WireCodeText => setupReady ? $"{WireLetters[wireLetter]}{wireDigits:00}" : "";
    public string BreakerCodeText => setupReady ? breakerCode.ToString() : "";
    public string PostItText => setupReady ? $"N°{stainedIndex + 1}\n{SymbolNames[safeCode[stainedIndex]]}" : "";

    /// <summary>Papier taché du Support : les 3 symboles, sauf celui couvert par la tache.</summary>
    public string SafePaperText
    {
        get
        {
            if (!setupReady) return "";
            var lines = new List<string>();
            for (int i = 0; i < safeCode.Length; i++)
                lines.Add(i == stainedIndex
                    ? $"{i + 1}.  <color=#6B4A2B><i>(une tache de café a tout effacé)</i></color>"
                    : $"{i + 1}.  {SymbolNames[safeCode[i]]}");
            return string.Join("\n\n", lines);
        }
    }

    public string SafeProgressText
    {
        get
        {
            string dots = "";
            for (int i = 0; i < safeCode.Length; i++) dots += i < safeEntry.Count ? "●  " : "○  ";
            return dots.TrimEnd();
        }
    }

    /// <summary>Compte à rebours de la coupure de courant, vide le reste du temps.</summary>
    public string PowerCutText =>
        State == GameState.Playing && PowerCutActive ? $"COURANT COUPÉ : {Mathf.CeilToInt(PowerCutRemaining)} s" : "";
}
