using System.Collections;
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Écran de chargement de la partie : la vidéo d'intro (Resources/intro_le_casse) est jouée
/// pendant que la scène Game se charge en arrière-plan. La scène n'est activée qu'à la fin de
/// la vidéo (ou sur « Passer »), pour que le chrono ne démarre pas pendant l'intro et que le
/// gel d'activation (gros modèle .glb) tombe sur la dernière image plutôt qu'au milieu.
/// Créé à la volée et persistant d'une scène à l'autre, puis détruit après un fondu.
/// </summary>
public class IntroLoader : MonoBehaviour
{
    const string VideoResource = "intro_le_casse";
    const float FadeDuration = 0.6f;

    static IntroLoader running;

    string sceneName;
    Font font;
    VideoPlayer player;
    RenderTexture target;
    CanvasGroup group;
    GameObject skipButton;
    bool videoDone;
    bool skipRequested;

    public static bool IsRunning => running != null;

    /// <summary>Lance l'intro puis la scène. Sans effet si une intro est déjà en cours.</summary>
    public static void Play(string sceneName, Font font)
    {
        if (running != null) return;
        var go = new GameObject("IntroLoader");
        DontDestroyOnLoad(go);
        running = go.AddComponent<IntroLoader>();
        running.sceneName = sceneName;
        running.font = font;
    }

    void OnDestroy()
    {
        if (running == this) running = null;
        if (target != null) target.Release();
    }

    IEnumerator Start()
    {
        BuildOverlay();

        // Comme PhotonNetwork.LoadLevel : on met les messages réseau en attente jusqu'à ce que
        // la scène Game existe, sinon les événements du partenaire arrivés pendant l'intro seraient perdus.
        bool pausedNetwork = PhotonNetwork.InRoom;
        if (pausedNetwork) PhotonNetwork.IsMessageQueueRunning = false;

        var op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        op.allowSceneActivation = false;

        var clip = Resources.Load<VideoClip>(VideoResource);
        if (clip != null) StartVideo(clip);
        else { Debug.LogWarning("[IntroLoader] Vidéo introuvable : Resources/" + VideoResource); videoDone = true; }

        // progress plafonne à 0.9 tant que l'activation est bloquée : 0.9 = chargement terminé
        while (op.progress < 0.9f) yield return null;
        if (skipButton != null) skipButton.SetActive(true);
        while (!videoDone && !skipRequested) yield return null;

        if (skipButton != null) skipButton.SetActive(false);
        if (player != null) player.Pause(); // garde la dernière image affichée pendant l'activation
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;
        if (pausedNetwork) PhotonNetwork.IsMessageQueueRunning = true;

        for (float t = 0f; t < FadeDuration; t += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - t / FadeDuration;
            yield return null;
        }
        Destroy(gameObject);
    }

    void StartVideo(VideoClip clip)
    {
        target = new RenderTexture((int)clip.width, (int)clip.height, 0);
        player.clip = clip;
        player.targetTexture = target;
        player.loopPointReached += _ => videoDone = true;
        player.errorReceived += (_, msg) => { Debug.LogWarning("[IntroLoader] " + msg); videoDone = true; };
        player.Play();

        var raw = transform.Find("Canvas/Video").GetComponent<RawImage>();
        raw.texture = target;
        raw.color = Color.white;
        raw.GetComponent<AspectRatioFitter>().aspectRatio = (float)clip.width / clip.height;
    }

    void BuildOverlay()
    {
        player = gameObject.AddComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.isLooping = false;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.audioOutputMode = VideoAudioOutputMode.None; // la vidéo n'a pas de piste son

        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // au-dessus de tout, lobby comme HUD
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>(); // bloque les clics vers le lobby en dessous
        group = canvasGo.AddComponent<CanvasGroup>();

        // Fond noir plein écran (bandes autour de la vidéo si le ratio diffère)
        var bg = MakeRect("Fond", canvasGo.transform);
        Stretch(bg);
        bg.gameObject.AddComponent<Image>().color = Color.black;

        var video = MakeRect("Video", canvasGo.transform);
        Stretch(video);
        var raw = video.gameObject.AddComponent<RawImage>();
        raw.color = Color.black; // noir tant que la vidéo n'a pas démarré
        raw.raycastTarget = false;
        var fitter = video.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 16f / 9f;

        // Bouton « Passer », affiché seulement une fois la carte chargée
        var skip = MakeRect("BoutonPasser", canvasGo.transform);
        skip.anchorMin = skip.anchorMax = skip.pivot = new Vector2(1f, 0f);
        skip.anchoredPosition = new Vector2(-48f, 48f);
        skip.sizeDelta = new Vector2(260f, 90f);
        var img = skip.gameObject.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0.55f);
        skip.gameObject.AddComponent<Button>().onClick.AddListener(() => skipRequested = true);

        var label = MakeRect("Texte", skip);
        Stretch(label);
        var text = label.gameObject.AddComponent<Text>();
        text.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = "PASSER  ›";
        text.fontSize = 34;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color(0.80f, 0.63f, 0.28f); // ColorAccent du builder
        text.raycastTarget = false;

        skipButton = skip.gameObject;
        skipButton.SetActive(false);
    }

    static RectTransform MakeRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
