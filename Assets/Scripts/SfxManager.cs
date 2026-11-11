using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Effets sonores (clips dans Resources/sound, appelés par leur nom de fichier).
/// Se crée tout seul au lancement : rien à placer dans les scènes, donc rien de perdu
/// quand le builder les reconstruit.
///
/// Les sons de résultat (énigme résolue, erreur, fin de partie, tic-tac) sont déduits des
/// changements d'état de PuzzleManager : ils se jouent ainsi chez les deux joueurs, que
/// l'état soit calculé ici (master) ou reçu par l'event 12. Les sons d'action (fil, coffre,
/// levier, clics) sont joués en local par les boutons eux-mêmes.
/// </summary>
public class SfxManager : MonoBehaviour
{
    public static SfxManager Instance { get; private set; }

    const float ClockFrom = 60f;     // tic-tac sur la dernière minute
    const float PitchStep = 0.08f;   // le « correct » monte d'un cran à chaque énigme

    readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    AudioSource oneShot, tone, clock;

    PuzzleManager watched;
    int lastToastSeq, lastSolved;
    PuzzleManager.GameState lastState;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null) return;
        var go = new GameObject("SfxManager");
        DontDestroyOnLoad(go);
        go.AddComponent<SfxManager>();
    }

    void Awake()
    {
        Instance = this;
        foreach (var clip in Resources.LoadAll<AudioClip>("sound")) clips[clip.name] = clip;

        oneShot = NewSource();
        tone = NewSource(); // source à part : changer son pitch ne déforme pas les autres sons
        clock = NewSource();
        clock.loop = true;
        clock.clip = Get("clock");
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    AudioSource NewSource()
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        return s;
    }

    static float Volume => MusicManager.Instance != null ? MusicManager.Instance.SfxVolume : 0.8f;
    static bool Muted => MusicManager.Instance != null && MusicManager.Instance.Muted;

    AudioClip Get(string name)
    {
        if (clips.TryGetValue(name, out var clip)) return clip;
        Debug.LogWarning($"[SfxManager] Son introuvable : Resources/sound/{name}");
        return null;
    }

    /// <summary>Joue un son par son nom de fichier (sans extension).</summary>
    public static void Play(string name)
    {
        if (Instance == null || Muted) return;
        var clip = Instance.Get(name);
        if (clip != null) Instance.oneShot.PlayOneShot(clip, Volume);
    }

    void PlayTone(string name, float pitch)
    {
        if (Muted) return;
        var clip = Get(name);
        if (clip == null) return;
        tone.pitch = pitch;
        tone.PlayOneShot(clip, Volume);
    }

    /// <summary>Doublure tactile des sons importants : passe même téléphone en silencieux.</summary>
    public static void Vibrate()
    {
#if UNITY_ANDROID || UNITY_IOS
        if (!Application.isEditor) Handheld.Vibrate();
#endif
    }

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm != watched)
        {
            // Nouvelle partie : on part de l'état actuel sans rejouer ce qui s'est déjà passé.
            watched = pm;
            if (pm != null)
            {
                lastToastSeq = pm.ToastSeq;
                lastSolved = pm.SolvedCount;
                lastState = pm.State;
            }
        }

        UpdateClock(pm);
        if (pm == null) return;

        bool ended = false;
        if (pm.State != lastState)
        {
            lastState = pm.State;
            if (pm.State == PuzzleManager.GameState.Won) { Play("jingle_win"); ended = true; }
            else if (pm.State == PuzzleManager.GameState.Lost) { Play("jingle_lose"); ended = true; }
        }

        // Chaque toast d'énigme correspond à une résolution ou à une erreur.
        if (pm.ToastSeq != lastToastSeq)
        {
            lastToastSeq = pm.ToastSeq;
            if (pm.SolvedCount > lastSolved)
            {
                if (!ended) PlayTone("correct", 1f + PitchStep * (pm.SolvedCount - 1));
            }
            else
            {
                Play("buzzer");
                Vibrate();
            }
        }
        lastSolved = pm.SolvedCount;
    }

    void UpdateClock(PuzzleManager pm)
    {
        bool ticking = pm != null && !Muted
            && pm.State == PuzzleManager.GameState.Playing
            && pm.TimeLeft > 0f && pm.TimeLeft < ClockFrom;

        clock.volume = Volume;
        if (ticking && !clock.isPlaying && clock.clip != null) clock.Play();
        else if (!ticking && clock.isPlaying) clock.Stop();
    }
}
