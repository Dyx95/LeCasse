using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>
/// Construit les scènes Game et Lobby du prototype local.
/// Menu : Le Casse > Construire les scènes (écrase Game.unity et Lobby.unity).
/// </summary>
public static class GameSceneBuilder
{
    static Font font;
    static Sprite circleSprite;
    static readonly Color Red = new Color(0.8f, 0.15f, 0.15f);

    /// <summary>
    /// Génère (ou réutilise) un disque plein blanc antialiasé et l'importe comme Sprite.
    /// Nécessaire pour le joystick circulaire : les sprites UI intégrés "legacy" de Unity
    /// (UI/Skin/Knob.psd) n'existent plus dans les versions récentes de l'éditeur.
    /// </summary>
    static Sprite EnsureCircleSprite()
    {
        const string path = "Assets/Generated/circle.png";
        if (!AssetDatabase.IsValidFolder("Assets/Generated"))
            AssetDatabase.CreateFolder("Assets", "Generated");

        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var center = new Vector2(size / 2f, size / 2f);
        float radius = size / 2f - 2f; // petite marge pour l'antialiasing du bord
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha = Mathf.Clamp01(radius - dist + 1f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();

        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ---------- Helpers UI ----------
    static Text MakeText(Transform parent, string name, string content, int size, Vector2 anchor, Vector2 pos, Vector2 dim)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = dim;
        var t = go.GetComponent<Text>();
        t.font = font; t.text = content; t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter; t.color = Color.white;
        t.raycastTarget = false;
        return t;
    }

    static RectTransform MakeImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 dim, bool raycast)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = dim;
        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.color = color; img.raycastTarget = raycast;
        return rt;
    }

    static Canvas MakeCanvas(string name, Transform parent, int order)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    static GameObject MakeButtonBase(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 dim, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = dim;
        go.GetComponent<UnityEngine.UI.Image>().color = color;
        MakeText(go.transform, "Label", label, 40, new Vector2(0.5f, 0.5f), Vector2.zero, dim);
        return go;
    }

    static GameObject MakeButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 dim, Color color, PuzzleButton.Kind kind, int param)
    {
        var go = MakeButtonBase(parent, name, label, anchor, pos, dim, color);
        var pb = go.AddComponent<PuzzleButton>();
        pb.kind = kind; pb.param = param;
        return go;
    }

    static GameObject MakeLobbyButton(Transform parent, string name, string label, Vector2 anchor, Vector2 pos, Vector2 dim, Color color, LobbyButton.Kind kind, string screenId)
    {
        var go = MakeButtonBase(parent, name, label, anchor, pos, dim, color);
        var lb = go.AddComponent<LobbyButton>();
        lb.kind = kind; lb.screenId = screenId;
        return go;
    }

    static GameObject MakeBackButton(Transform parent)
    {
        return MakeLobbyButton(parent, "BoutonRetour", "Retour", new Vector2(0, 1), new Vector2(170, -80), new Vector2(280, 100),
                               new Color(0.3f, 0.3f, 0.35f), LobbyButton.Kind.OpenScreen, "main");
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static InputField MakeInput(Transform parent, string name, string placeholderText, Vector2 anchor, Vector2 pos, Vector2 dim, int charLimit)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(InputField));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = dim;
        go.GetComponent<UnityEngine.UI.Image>().color = new Color(1, 1, 1, 0.15f);

        var textDim = dim - new Vector2(40, 20);
        var text = MakeText(go.transform, "Text", "", 44, new Vector2(0.5f, 0.5f), Vector2.zero, textDim);
        text.alignment = TextAnchor.MiddleLeft;
        var placeholder = MakeText(go.transform, "Placeholder", placeholderText, 44, new Vector2(0.5f, 0.5f), Vector2.zero, textDim);
        placeholder.alignment = TextAnchor.MiddleLeft;
        placeholder.color = new Color(1, 1, 1, 0.4f);

        var input = go.GetComponent<InputField>();
        input.textComponent = text;
        input.placeholder = placeholder;
        input.characterLimit = charLimit;
        return input;
    }

    static Slider MakeSlider(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 dim, VolumeSlider.Target target)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Slider));
        root.transform.SetParent(parent, false);
        var rt = (RectTransform)root.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = dim;

        var bg = new GameObject("Background", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bg.transform.SetParent(root.transform, false);
        StretchFull((RectTransform)bg.transform);
        bg.GetComponent<UnityEngine.UI.Image>().color = new Color(1, 1, 1, 0.15f);

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        var fart = (RectTransform)fillArea.transform;
        fart.anchorMin = new Vector2(0f, 0.25f); fart.anchorMax = new Vector2(1f, 0.75f);
        fart.offsetMin = new Vector2(10, 0); fart.offsetMax = new Vector2(-10, 0);

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        fill.transform.SetParent(fillArea.transform, false);
        var frt = (RectTransform)fill.transform;
        StretchFull(frt);
        fill.GetComponent<UnityEngine.UI.Image>().color = Red;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        var hart = (RectTransform)handleArea.transform;
        hart.anchorMin = Vector2.zero; hart.anchorMax = Vector2.one; hart.offsetMin = new Vector2(10, 0); hart.offsetMax = new Vector2(-10, 0);

        var handle = new GameObject("Handle", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        handle.transform.SetParent(handleArea.transform, false);
        var hrt = (RectTransform)handle.transform;
        hrt.sizeDelta = new Vector2(30, dim.y);
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.8f, 0.5f);
        handle.GetComponent<UnityEngine.UI.Image>().color = Color.white;

        var slider = root.GetComponent<Slider>();
        slider.targetGraphic = handle.GetComponent<UnityEngine.UI.Image>();
        slider.fillRect = frt;
        slider.handleRect = hrt;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0.8f;

        var vs = root.AddComponent<VolumeSlider>();
        vs.target = target;
        return slider;
    }

    static Toggle MakeToggle(Transform parent, string name, Vector2 anchor, Vector2 pos)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Toggle));
        root.transform.SetParent(parent, false);
        var rt = (RectTransform)root.transform;
        rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(80, 80);

        var bg = new GameObject("Background", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        bg.transform.SetParent(root.transform, false);
        StretchFull((RectTransform)bg.transform);
        bg.GetComponent<UnityEngine.UI.Image>().color = new Color(1, 1, 1, 0.15f);

        var check = new GameObject("Checkmark", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        check.transform.SetParent(bg.transform, false);
        var crt = (RectTransform)check.transform;
        crt.anchorMin = new Vector2(0.2f, 0.2f); crt.anchorMax = new Vector2(0.8f, 0.8f); crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
        check.GetComponent<UnityEngine.UI.Image>().color = Red;

        var toggle = root.GetComponent<Toggle>();
        toggle.targetGraphic = bg.GetComponent<UnityEngine.UI.Image>();
        toggle.graphic = check.GetComponent<UnityEngine.UI.Image>();
        toggle.isOn = false;

        root.AddComponent<MuteToggle>();
        return toggle;
    }

    static GameObject MakePanel(Transform parent, string id, string title)
    {
        var go = new GameObject("Panel_" + id, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        go.GetComponent<UnityEngine.UI.Image>().color = new Color(0.03f, 0.03f, 0.06f, 0.94f);
        MakeText(go.transform, "Titre", title, 64, new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(1600, 120));
        MakeButton(go.transform, "Fermer", "Fermer", new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(400, 120), new Color(0.3f, 0.3f, 0.35f), PuzzleButton.Kind.Close, 0);
        go.SetActive(false);
        return go;
    }

    static LiveText MakeLive(Transform parent, string name, LiveText.Source src, string format, int size, Vector2 anchor, Vector2 pos, Vector2 dim)
    {
        var t = MakeText(parent, name, "", size, anchor, pos, dim);
        var lt = t.gameObject.AddComponent<LiveText>();
        lt.source = src; lt.format = format;
        return lt;
    }

    // ---------- Helpers 3D ----------
    static Material Mat(Color c)
    {
        return new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c };
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Color color)
    {
        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        b.name = name;
        b.transform.SetParent(parent, false);
        b.transform.position = pos;
        b.transform.localScale = size;
        b.GetComponent<Renderer>().sharedMaterial = Mat(color);
        return b;
    }

    static void Label(string text, Vector3 pos, Quaternion rot, Transform parent, float charSize)
    {
        var go = new GameObject("Label_" + text.Replace("\n", " "), typeof(TextMesh));
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = rot;
        var tm = go.GetComponent<TextMesh>();
        tm.text = text; tm.font = font; tm.fontSize = 100; tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = Color.white;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    static void SetStr(Object o, string f, string v) { var so = new SerializedObject(o); so.FindProperty(f).stringValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void SetEnum(Object o, string f, int v) { var so = new SerializedObject(o); so.FindProperty(f).enumValueIndex = v; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void SetRef(Object o, string f, Object v) { var so = new SerializedObject(o); so.FindProperty(f).objectReferenceValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }

    // type: 0 = Pickup, 1 = ZoomZone
    static GameObject Interactable(string name, Transform parent, Vector3 pos, Vector3 size, Color color,
                                   int type, string itemId, string display, string panelId)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        var col = root.AddComponent<BoxCollider>();
        col.size = size;
        var vis = Box("Visuel", root.transform, pos, size, color);
        Object.DestroyImmediate(vis.GetComponent<Collider>());
        var io = root.AddComponent<InteractableObject>();
        SetEnum(io, "type", type);
        SetStr(io, "itemId", itemId);
        SetStr(io, "displayName", display);
        SetStr(io, "panelId", panelId);
        return root;
    }

    static GameObject Hold(Transform parent, string id, string title, string body, string buttonLabel, PuzzleButton.Kind kind)
    {
        var p = MakePanel(parent, id, title);
        MakeText(p.transform, "Texte", body, 44, new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1500, 300));
        MakeButton(p.transform, "Hold", buttonLabel, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(800, 260), Red, kind, 0);
        return p;
    }

    /// <summary>Ajoute le chat (bouton + panneau) à un HUD. Ajouté après les panneaux d'énigmes pour rester au-dessus.</summary>
    /// <summary>
    /// Ajoute le bouton et le panneau de chat à un parent. Appelé une seule fois sur le canvas
    /// UI_Partage (ordre de tri au-dessus des HUD) pour qu'il reste toujours cliquable, y compris
    /// quand un panneau d'énigme plein écran est ouvert.
    /// </summary>
    static void AddChatUI(Transform hud)
    {
        var half = new Vector2(0.5f, 0.5f);
        var blue = new Color(0.2f, 0.35f, 0.55f);

        // Coin bas-droit d'UI_Partage : libre (Chrono en haut-centre, Statut en haut-droite,
        // Changer de rôle en haut-gauche, Toast en bas-centre).
        var toggle = MakeButtonBase(hud, "BoutonChat", "Chat", new Vector2(1, 0), new Vector2(-150, 70), new Vector2(240, 100), blue);

        var panelGo = new GameObject("ChatPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        panelGo.transform.SetParent(hud, false);
        var prt = (RectTransform)panelGo.transform;
        prt.anchorMin = prt.anchorMax = new Vector2(1, 0);
        prt.anchoredPosition = new Vector2(-480, 400);
        prt.sizeDelta = new Vector2(900, 560);
        panelGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0.03f, 0.03f, 0.06f, 0.9f);
        panelGo.SetActive(false);

        MakeText(panelGo.transform, "Titre", "CHAT", 44, half, new Vector2(0, 230), new Vector2(840, 80));

        var view = MakeText(panelGo.transform, "Historique", "", 32, half, new Vector2(0, 40), new Vector2(840, 300));
        view.alignment = TextAnchor.LowerLeft;
        view.gameObject.AddComponent<ChatView>();

        var input = MakeInput(panelGo.transform, "Champ", "Message...", half, new Vector2(-150, -220), new Vector2(560, 100), 120);

        var sendBtn = MakeButtonBase(panelGo.transform, "BoutonEnvoyer", "Envoyer", half, new Vector2(310, -220), new Vector2(220, 100), Red);
        var sendComp = sendBtn.AddComponent<ChatSendButton>();
        sendComp.input = input;

        var pt = toggle.AddComponent<PanelToggle>();
        pt.panel = panelGo;
    }

    [MenuItem("Le Casse/Construire les scènes")]
    public static void BuildAll()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        circleSprite = EnsureCircleSprite();
        BuildGame();
        BuildLobby();
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity");
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/Lobby.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Game.unity", true),
        };
        Debug.Log("[GameSceneBuilder] Scènes Lobby et Game construites.");
    }

    static void BuildLobby()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var half = new Vector2(0.5f, 0.5f);
        var grey = new Color(0.3f, 0.3f, 0.35f);

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        var c = cam.GetComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.05f, 0.05f, 0.08f);

        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        // Regroupe les managers de logique (pas d'affichage) pour une hiérarchie lisible.
        var managersLobby = new GameObject("_Managers");

        // Musique persistante (aucun clip par défaut : glissez-en un plus tard sur son AudioSource)
        var musicGo = new GameObject("MusicManager", typeof(AudioSource), typeof(MusicManager));
        musicGo.transform.SetParent(managersLobby.transform, false);

        var root = MakeCanvas("Canvas", null, 0);

        var screensRoot = new GameObject("Screens", typeof(RectTransform));
        screensRoot.transform.SetParent(root.transform, false);
        StretchFull((RectTransform)screensRoot.transform);

        // ===== Écran principal =====
        var main = new GameObject("Screen_main", typeof(RectTransform));
        main.transform.SetParent(screensRoot.transform, false);
        StretchFull((RectTransform)main.transform);
        MakeText(main.transform, "Title", "LE CASSE", 130, half, new Vector2(0, 250), new Vector2(1400, 220));
        MakeLobbyButton(main.transform, "BoutonRejoindre", "Rejoindre partie", half, new Vector2(0, -60), new Vector2(600, 130), Red, LobbyButton.Kind.OpenScreen, "join");
        MakeLobbyButton(main.transform, "BoutonCreer", "Créer partie", half, new Vector2(0, -220), new Vector2(600, 130), Red, LobbyButton.Kind.OpenScreen, "create");
        MakeLobbyButton(main.transform, "BoutonOptions", "Options", half, new Vector2(0, -380), new Vector2(600, 130), grey, LobbyButton.Kind.OpenScreen, "options");

        // ===== Écran Rejoindre =====
        var join = new GameObject("Screen_join", typeof(RectTransform));
        join.transform.SetParent(screensRoot.transform, false);
        StretchFull((RectTransform)join.transform);
        MakeBackButton(join.transform);
        MakeText(join.transform, "Title", "REJOINDRE UNE PARTIE", 70, half, new Vector2(0, 320), new Vector2(1400, 140));
        var joinName = MakeInput(join.transform, "NomJoueur", "Nom du joueur", half, new Vector2(0, 120), new Vector2(700, 110), 20);
        var joinCode = MakeInput(join.transform, "CodeSalle", "Code de la salle", half, new Vector2(0, -20), new Vector2(700, 110), 5);
        MakeLobbyButton(join.transform, "BoutonConfirmerRejoindre", "Rejoindre", half, new Vector2(0, -170), new Vector2(500, 130), Red, LobbyButton.Kind.ConfirmJoin, "");
        var joinStatus = MakeText(join.transform, "Statut", "", 36, half, new Vector2(0, -330), new Vector2(1400, 100));

        // ===== Écran Créer =====
        var create = new GameObject("Screen_create", typeof(RectTransform));
        create.transform.SetParent(screensRoot.transform, false);
        StretchFull((RectTransform)create.transform);
        MakeBackButton(create.transform);
        MakeText(create.transform, "Title", "CRÉER UNE PARTIE", 70, half, new Vector2(0, 320), new Vector2(1400, 140));
        MakeText(create.transform, "CodeLabel", "Code de la salle :", 34, half, new Vector2(0, 190), new Vector2(700, 60));
        var codeText = MakeText(create.transform, "Code", "-----", 90, half, new Vector2(0, 90), new Vector2(700, 140));
        MakeLobbyButton(create.transform, "BoutonRegenerer", "Regénérer le code", half, new Vector2(0, 0), new Vector2(500, 90), grey, LobbyButton.Kind.RegenerateCode, "");
        var createName = MakeInput(create.transform, "NomJoueur", "Nom du joueur", half, new Vector2(0, -110), new Vector2(700, 110), 20);
        MakeLobbyButton(create.transform, "BoutonConfirmerCreer", "Créer la salle", half, new Vector2(0, -250), new Vector2(500, 130), Red, LobbyButton.Kind.ConfirmCreate, "");
        var createStatus = MakeText(create.transform, "Statut", "", 36, half, new Vector2(0, -380), new Vector2(1400, 100));

        // ===== Écran Options =====
        var options = new GameObject("Screen_options", typeof(RectTransform));
        options.transform.SetParent(screensRoot.transform, false);
        StretchFull((RectTransform)options.transform);
        MakeBackButton(options.transform);
        MakeText(options.transform, "Title", "OPTIONS", 70, half, new Vector2(0, 320), new Vector2(1400, 140));
        MakeText(options.transform, "MusicLabel", "Musique", 40, half, new Vector2(-500, 150), new Vector2(400, 60));
        MakeSlider(options.transform, "MusicSlider", half, new Vector2(150, 150), new Vector2(700, 60), VolumeSlider.Target.Music);
        MakeText(options.transform, "SfxLabel", "Effets sonores", 40, half, new Vector2(-500, 30), new Vector2(400, 60));
        MakeSlider(options.transform, "SfxSlider", half, new Vector2(150, 30), new Vector2(700, 60), VolumeSlider.Target.Sfx);
        MakeText(options.transform, "MuteLabel", "Muet", 40, half, new Vector2(-500, -90), new Vector2(400, 60));
        MakeToggle(options.transform, "MuteToggle", half, new Vector2(150, -90));
        MakeLobbyButton(options.transform, "BoutonTestLocal", "Mode test local (sans réseau)", half, new Vector2(0, -320), new Vector2(700, 100), grey, LobbyButton.Kind.PlayLocal, "");

        // Un seul écran actif par défaut (LobbyScreens.Start() referait de toute façon ce tri au runtime,
        // mais autant que la scène sauvegardée soit déjà cohérente en édition).
        join.SetActive(false);
        create.SetActive(false);
        options.SetActive(false);

        // ===== Managers =====
        var lobbyGo = new GameObject("LobbyManager");
        lobbyGo.transform.SetParent(managersLobby.transform, false);
        var lobby = lobbyGo.AddComponent<LobbyManager>();
        lobby.joinNameInput = joinName; lobby.joinCodeInput = joinCode; lobby.joinStatusText = joinStatus;
        lobby.createNameInput = createName; lobby.createdCodeText = codeText; lobby.createStatusText = createStatus;

        var screens = screensRoot.AddComponent<LobbyScreens>();
        screens.screens = new[]
        {
            new LobbyScreens.Entry { id = "main", panel = main },
            new LobbyScreens.Entry { id = "join", panel = join },
            new LobbyScreens.Entry { id = "create", panel = create },
            new LobbyScreens.Entry { id = "options", panel = options },
        };

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Lobby.unity");
    }

    static void BuildGame()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var half = new Vector2(0.5f, 0.5f);

        // Lumière + EventSystem
        var lightGo = new GameObject("Directional Light", typeof(Light));
        lightGo.GetComponent<Light>().type = LightType.Directional;
        lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);
        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var env = new GameObject("Environment");
        var interactables = new GameObject("Interactables");

        // ================= BIJOUTERIE (Joueur A) — 12x12 m autour de l'origine =================
        var bij = new GameObject("Bijouterie"); bij.transform.SetParent(env.transform, false);
        Box("Sol", bij.transform, new Vector3(0, -0.05f, 0), new Vector3(12, 0.1f, 12), new Color(0.35f, 0.35f, 0.38f));
        var wallCol = new Color(0.6f, 0.58f, 0.55f);
        Box("Mur_N", bij.transform, new Vector3(0, 1.5f, 6), new Vector3(12, 3, 0.2f), wallCol);
        Box("Mur_S", bij.transform, new Vector3(0, 1.5f, -6), new Vector3(12, 3, 0.2f), wallCol);
        Box("Mur_E", bij.transform, new Vector3(6, 1.5f, 0), new Vector3(0.2f, 3, 12), wallCol);
        Box("Mur_O", bij.transform, new Vector3(-6, 1.5f, 0), new Vector3(0.2f, 3, 12), wallCol);

        // 5 tableaux sur le mur nord (ramassables)
        Color[] paintCols = { new Color(0.7f,0.2f,0.2f), new Color(0.2f,0.5f,0.7f), new Color(0.3f,0.6f,0.3f), new Color(0.8f,0.7f,0.2f), new Color(0.6f,0.3f,0.7f) };
        for (int i = 1; i <= 5; i++)
        {
            float x = -4 + (i - 1) * 2f;
            var p = Interactable("Tableau_" + i, interactables.transform, new Vector3(x, 1.6f, 5.8f), new Vector3(1.2f, 1.2f, 0.1f), paintCols[i - 1],
                                 0, "tableau_" + i, "Tableau n°" + i, "");
            Label(i.ToString(), new Vector3(x, 1.6f, 5.7f), Quaternion.identity, p.transform, 0.08f);
        }

        // Boîtier électrique (mur est) — Mode Inspection : vue rapprochée depuis un peu plus loin dans la pièce
        var box = Interactable("Boitier_Electrique", interactables.transform, new Vector3(5.8f, 1.5f, 0), new Vector3(0.2f, 0.9f, 0.7f), new Color(0.4f, 0.45f, 0.4f), 1, "", "Boîtier électrique", "wire");
        Label("BOITIER\nELECTRIQUE", new Vector3(5.6f, 2.4f, 0), Quaternion.Euler(0, 90, 0), box.transform, 0.04f);
        var boxInspect = new GameObject("InspectPoint");
        boxInspect.transform.SetParent(box.transform, false);
        boxInspect.transform.position = new Vector3(4.6f, 1.6f, 0f);
        boxInspect.transform.rotation = Quaternion.Euler(0, 90, 0); // face au boîtier (+X)
        SetRef(box.GetComponent<InteractableObject>(), "inspectFrom", boxInspect.transform);

        // Coffre (mur ouest) — idem
        var safe = Interactable("Coffre", interactables.transform, new Vector3(-5.7f, 0.6f, 0), new Vector3(0.6f, 1.2f, 1.1f), new Color(0.15f, 0.15f, 0.18f), 1, "", "Coffre-fort", "safe");
        Label("COFFRE", new Vector3(-5.5f, 1.6f, 0), Quaternion.Euler(0, -90, 0), safe.transform, 0.05f);
        var safeInspect = new GameObject("InspectPoint");
        safeInspect.transform.SetParent(safe.transform, false);
        safeInspect.transform.position = new Vector3(-4.7f, 0.9f, 0f);
        safeInspect.transform.rotation = Quaternion.Euler(0, -90, 0); // face au coffre (-X)
        SetRef(safe.GetComponent<InteractableObject>(), "inspectFrom", safeInspect.transform);
        // Levier (mur sud)
        var lever = Interactable("Levier", interactables.transform, new Vector3(0, 1.2f, -5.8f), new Vector3(0.4f, 0.8f, 0.3f), new Color(0.7f, 0.1f, 0.1f), 1, "", "Levier", "lever");
        Label("LEVIER", new Vector3(0, 1.9f, -5.6f), Quaternion.Euler(0, 180, 0), lever.transform, 0.05f);

        // ================= CAMIONNETTE (Joueur B) — à 100 m sur X =================
        var van = new GameObject("Camionnette"); van.transform.SetParent(env.transform, false);
        var vanCol = new Color(0.25f, 0.28f, 0.33f);
        Box("Sol", van.transform, new Vector3(100, -0.05f, 0), new Vector3(4, 0.1f, 6), new Color(0.2f, 0.2f, 0.22f));
        Box("Mur_N", van.transform, new Vector3(100, 1.25f, 3), new Vector3(4, 2.5f, 0.2f), vanCol);
        Box("Mur_S", van.transform, new Vector3(100, 1.25f, -3), new Vector3(4, 2.5f, 0.2f), vanCol);
        Box("Mur_E", van.transform, new Vector3(102, 1.25f, 0), new Vector3(0.2f, 2.5f, 6), vanCol);
        Box("Mur_O", van.transform, new Vector3(98, 1.25f, 0), new Vector3(0.2f, 2.5f, 6), vanCol);
        Box("Plafond", van.transform, new Vector3(100, 2.55f, 0), new Vector3(4, 0.1f, 6), vanCol);

        var scr = Interactable("Ecran_Cameras", interactables.transform, new Vector3(100, 1.4f, 2.85f), new Vector3(1.6f, 0.9f, 0.1f), new Color(0.1f, 0.5f, 0.6f), 1, "", "Caméras", "cameras");
        Label("CAMERAS", new Vector3(100, 2.1f, 2.7f), Quaternion.identity, scr.transform, 0.05f);
        var plan = Interactable("Plan_Electrique", interactables.transform, new Vector3(101.85f, 1.4f, 0), new Vector3(0.1f, 1f, 1.3f), new Color(0.2f, 0.4f, 0.75f), 1, "", "Plan électrique", "plan");
        Label("PLAN\nELECTRIQUE", new Vector3(101.7f, 2.2f, 0), Quaternion.Euler(0, 90, 0), plan.transform, 0.04f);
        var cip = Interactable("Note_Coffre", interactables.transform, new Vector3(98.15f, 1.4f, 0), new Vector3(0.1f, 1f, 1f), new Color(0.75f, 0.7f, 0.5f), 1, "", "Note du coffre", "cipher");
        Label("NOTE\nCOFFRE", new Vector3(98.3f, 2.2f, 0), Quaternion.Euler(0, -90, 0), cip.transform, 0.04f);
        var pw = Interactable("Interrupteur", interactables.transform, new Vector3(100, 1.4f, -2.85f), new Vector3(0.6f, 0.6f, 0.1f), new Color(0.8f, 0.15f, 0.15f), 1, "", "Alimentation", "power");
        Label("ALIMENTATION", new Vector3(100, 2.0f, -2.7f), Quaternion.Euler(0, 180, 0), pw.transform, 0.04f);

        // ================= RIG A : Infiltré =================
        var rigA = new GameObject("RigInfiltre", typeof(CharacterController));
        rigA.transform.position = new Vector3(0, 0, -3);
        var cc = rigA.GetComponent<CharacterController>();
        cc.height = 1.8f; cc.center = new Vector3(0, 0.9f, 0); cc.radius = 0.3f;
        var pivotA = new GameObject("CameraPivot"); pivotA.transform.SetParent(rigA.transform, false);
        pivotA.transform.localPosition = new Vector3(0, 1.6f, 0);
        var camA = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
        camA.transform.SetParent(pivotA.transform, false);
        camA.tag = "MainCamera";
        camA.GetComponent<Camera>().farClipPlane = 50f; // les salles sont à 100 m l'une de l'autre : on ne doit pas voir l'autre depuis ici
        var fps = rigA.AddComponent<FirstPersonPlayerController>();
        var xhair = rigA.AddComponent<CrosshairInteractor>();
        var inspection = rigA.AddComponent<InspectionController>();
        SetRef(inspection, "worldCamera", camA.transform);
        SetRef(inspection, "playerController", fps);
        SetRef(inspection, "crosshair", xhair);

        var hudA = MakeCanvas("HUD_Infiltre", rigA.transform, 10);
        var joyBg = MakeImage(hudA.transform, "Joystick", new Color(1, 1, 1, 0.15f), new Vector2(0, 0), new Vector2(300, 300), new Vector2(360, 360), true);
        joyBg.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var joyHandle = MakeImage(joyBg, "Handle", new Color(1, 1, 1, 0.5f), half, Vector2.zero, new Vector2(140, 140), false);
        joyHandle.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var joy = joyBg.gameObject.AddComponent<VirtualJoystick>();
        SetRef(joy, "background", joyBg); SetRef(joy, "handle", joyHandle);
        MakeImage(hudA.transform, "Reticule", new Color(1, 1, 1, 0.8f), half, Vector2.zero, new Vector2(12, 12), false);
        var interactBtn = MakeButton(hudA.transform, "BoutonInteragir", "Interagir", new Vector2(1, 0), new Vector2(-260, 260), new Vector2(340, 150), Red, PuzzleButton.Kind.Close, 0);
        Object.DestroyImmediate(interactBtn.GetComponent<PuzzleButton>());
        var interactLabel = interactBtn.transform.Find("Label").GetComponent<Text>();

        SetRef(fps, "joystick", joy); SetRef(fps, "cameraPivot", pivotA.transform);
        SetRef(xhair, "playerCamera", camA.GetComponent<Camera>());
        SetRef(xhair, "interactButton", interactBtn.GetComponent<Button>());
        SetRef(xhair, "interactLabel", interactLabel);

        // Panneaux de A
        var pWire = MakePanel(hudA.transform, "wire", "BOÎTIER ÉLECTRIQUE");
        MakeLive(pWire.transform, "LCD", LiveText.Source.WireCode, "ÉCRAN LCD :\nERREUR {0}\n\nDécrivez le code à votre partenaire.\nIl a le plan : il vous dit quel fil couper.", 46, half, new Vector2(0, 200), new Vector2(1500, 400));
        MakeButton(pWire.transform, "Rouge", "Fil ROUGE", half, new Vector2(-420, -160), new Vector2(360, 170), new Color(0.75f, 0.15f, 0.15f), PuzzleButton.Kind.CutWire, 0);
        MakeButton(pWire.transform, "Bleu", "Fil BLEU", half, new Vector2(0, -160), new Vector2(360, 170), new Color(0.15f, 0.3f, 0.8f), PuzzleButton.Kind.CutWire, 1);
        MakeButton(pWire.transform, "Vert", "Fil VERT", half, new Vector2(420, -160), new Vector2(360, 170), new Color(0.15f, 0.6f, 0.2f), PuzzleButton.Kind.CutWire, 2);

        var pSafe = MakePanel(hudA.transform, "safe", "COFFRE-FORT");
        MakeText(pSafe.transform, "Aide", "Entrez les 3 symboles dans l'ordre.\nVotre partenaire a la séquence.", 42, half, new Vector2(0, 300), new Vector2(1500, 160));
        MakeLive(pSafe.transform, "Entree", LiveText.Source.SafeEntry, "{0}", 56, half, new Vector2(0, 150), new Vector2(1500, 100));
        for (int s = 1; s <= 4; s++)
            MakeButton(pSafe.transform, "Sym" + s, PuzzleManager.SymbolNames[s], half, new Vector2(-600 + (s - 1) * 400, -40), new Vector2(360, 170), new Color(0.25f, 0.25f, 0.3f), PuzzleButton.Kind.SafeSymbol, s);
        MakeButton(pSafe.transform, "Effacer", "Effacer", half, new Vector2(0, -260), new Vector2(360, 120), new Color(0.5f, 0.3f, 0.1f), PuzzleButton.Kind.SafeClear, 0);

        var pLever = Hold(hudA.transform, "lever", "LEVIER", "Maintenez le levier enfoncé pendant que votre partenaire coupe l'alimentation.\nLes deux actions doivent avoir lieu en même temps.", "MAINTENIR LE LEVIER", PuzzleButton.Kind.LeverHold);

        var panelsA = hudA.gameObject.AddComponent<PuzzlePanels>();
        panelsA.panels = new[]
        {
            new PuzzlePanels.Entry { id = "wire", panel = pWire },
            new PuzzlePanels.Entry { id = "safe", panel = pSafe },
            new PuzzlePanels.Entry { id = "lever", panel = pLever },
        };

        rigA.SetActive(false);

        // ================= RIG B : Support =================
        var rigB = new GameObject("RigSupport");
        rigB.transform.position = new Vector3(100, 1.4f, 0);
        var camB = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
        camB.transform.SetParent(rigB.transform, false);
        camB.tag = "MainCamera";
        camB.GetComponent<Camera>().farClipPlane = 50f; // idem : ne pas voir la bijouterie depuis la camionnette
        var look = rigB.AddComponent<VanLookController>();
        SetRef(look, "vanCamera", camB.GetComponent<Camera>());

        var hudB = MakeCanvas("HUD_Support", rigB.transform, 10);
        MakeText(hudB.transform, "Aide", "Glissez pour tourner la tête — touchez un objet pour l'examiner", 32, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1500, 60));

        var pCam = MakePanel(hudB.transform, "cameras", "CAMÉRAS DE SURVEILLANCE");
        MakeLive(pCam.transform, "Texte", LiveText.Source.PaintingHint, "Salle d'exposition :\nle tableau n°{0} est entouré en rouge.\n\nDites-le à l'Infiltré : il doit décrocher CE tableau.", 50, half, new Vector2(0, 100), new Vector2(1500, 500));

        var pPlan = MakePanel(hudB.transform, "plan", "PLAN ÉLECTRIQUE");
        MakeText(pPlan.transform, "Texte", "Code E-17  →  couper le fil ROUGE\nCode E-42  →  couper le fil BLEU\nCode E-63  →  couper le fil VERT\n\nDemandez à l'Infiltré quel code affiche l'écran du boîtier.", 50, half, new Vector2(0, 100), new Vector2(1500, 500));

        var pCip = MakePanel(hudB.transform, "cipher", "ÉNIGME DU COFFRE");
        MakeLive(pCip.transform, "Texte", LiveText.Source.SafeCipher, "Séquence : {0}\n\nClé des symboles :\n1 = LUNE     2 = SOLEIL\n3 = CLE     4 = ETOILE\n\nDictez les symboles dans l'ordre à l'Infiltré.", 50, half, new Vector2(0, 100), new Vector2(1500, 550));

        var pPow = Hold(hudB.transform, "power", "COUPURE D'ALIMENTATION", "Maintenez le bouton enfoncé pendant que l'Infiltré maintient le levier.\nLes deux actions doivent avoir lieu en même temps.", "COUPER LE COURANT", PuzzleButton.Kind.PowerHold);

        var panelsB = hudB.gameObject.AddComponent<PuzzlePanels>();
        panelsB.panels = new[]
        {
            new PuzzlePanels.Entry { id = "cameras", panel = pCam },
            new PuzzlePanels.Entry { id = "plan", panel = pPlan },
            new PuzzlePanels.Entry { id = "cipher", panel = pCip },
            new PuzzlePanels.Entry { id = "power", panel = pPow },
        };

        rigB.SetActive(false);

        // ================= Managers =================
        var managersGame = new GameObject("_Managers");

        var gmGo = new GameObject("GameManager"); gmGo.transform.SetParent(managersGame.transform, false);
        var gm = gmGo.AddComponent<GameManager>();
        SetRef(gm, "infiltreRig", rigA); SetRef(gm, "supportRig", rigB);

        var invGo = new GameObject("InventoryManager"); invGo.transform.SetParent(managersGame.transform, false);
        invGo.AddComponent<InventoryManager>();

        var puzzleGo = new GameObject("PuzzleManager"); puzzleGo.transform.SetParent(managersGame.transform, false);
        puzzleGo.AddComponent<PuzzleManager>();

        var chatGo = new GameObject("ChatManager"); chatGo.transform.SetParent(managersGame.transform, false);
        chatGo.AddComponent<ChatManager>();

        // ================= UI partagée =================
        var ui = MakeCanvas("UI_Partage", null, 20);
        MakeLive(ui.transform, "Chrono", LiveText.Source.Timer, "{0}", 80, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(500, 110));
        var toast = MakeLive(ui.transform, "Toast", LiveText.Source.Toast, "{0}", 48, new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(1500, 100));
        toast.GetComponent<Text>().color = new Color(1f, 0.85f, 0.2f);
        MakeButton(ui.transform, "ChangerRole", "Changer de rôle", new Vector2(0, 1), new Vector2(220, -70), new Vector2(380, 100), new Color(0.2f, 0.35f, 0.55f), PuzzleButton.Kind.SwitchRole, 0);
        AddChatUI(ui.transform); // sur UI_Partage (ordre de tri 20) : reste au-dessus des panneaux d'énigme des HUD (10)

        var endPanel = MakePanel(ui.transform, "fin", "");
        Object.DestroyImmediate(endPanel.transform.Find("Fermer").gameObject);
        var endText = MakeText(endPanel.transform, "Resultat", "", 80, half, new Vector2(0, 100), new Vector2(1600, 400));
        MakeButton(endPanel.transform, "RetourLobby", "Retour au lobby", half, new Vector2(0, -200), new Vector2(600, 150), Red, PuzzleButton.Kind.Restart, 0);
        var end = ui.gameObject.AddComponent<EndScreen>();
        end.panel = endPanel; end.label = endText;

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Game.unity");
    }
}
