using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;

/// <summary>
/// Construit les scènes Game et Lobby du prototype local.
/// Menu : Le Casse > Construire les scènes (écrase Game.unity et Lobby.unity).
/// </summary>
public static class GameSceneBuilder
{
    static Font font;
    static Sprite circleSprite;
    static Sprite roundedSprite;

    // Palette "braquage" : sombre et chaleureux, accents or/laiton, danger en rouge profond.
    static readonly Color ColorVoid = new Color(0.035f, 0.04f, 0.055f);
    static readonly Color ColorPanelBg = new Color(0.075f, 0.08f, 0.105f, 0.97f);
    static readonly Color ColorFieldBg = new Color(1f, 1f, 1f, 0.10f);
    static readonly Color ColorAccent = new Color(0.80f, 0.63f, 0.28f);   // or/laiton — actions principales
    static readonly Color ColorNeutral = new Color(0.20f, 0.22f, 0.28f); // gris-bleu — navigation/secondaire
    static readonly Color ColorInfo = new Color(0.22f, 0.40f, 0.52f);    // bleu-teal — chat/communication
    static readonly Color ColorDanger = new Color(0.70f, 0.20f, 0.18f);  // rouge profond — alerte/reset
    static readonly Color ColorTextPrimary = new Color(0.95f, 0.94f, 0.90f);
    static readonly Color ColorTextSecondary = new Color(0.68f, 0.69f, 0.75f);

    /// <summary>
    /// Génère (ou réutilise) un disque plein blanc antialiasé et l'importe comme Sprite.
    /// Nécessaire pour le joystick et les petits éléments circulaires : les sprites UI intégrés
    /// "legacy" de Unity (UI/Skin/Knob.psd) n'existent plus dans les versions récentes de l'éditeur.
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

    /// <summary>
    /// Génère (ou réutilise) un rectangle à coins arrondis, importé en Sprite 9-sliced, pour que
    /// boutons, champs et panneaux flottants aient des coins doux à n'importe quelle taille.
    /// </summary>
    static Sprite EnsureRoundedSprite()
    {
        const string path = "Assets/Generated/rounded.png";
        if (!AssetDatabase.IsValidFolder("Assets/Generated"))
            AssetDatabase.CreateFolder("Assets", "Generated");

        const int size = 128;
        const float radius = 26f;
        const float border = 34f; // zone protégée du 9-slice (coins non déformés)
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var half = new Vector2(size / 2f - 2f, size / 2f - 2f);
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f);
                Vector2 q = new Vector2(Mathf.Abs(p.x) - half.x + radius, Mathf.Abs(p.y) - half.y + radius);
                float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
                float inside = Mathf.Min(Mathf.Max(q.x, q.y), 0f);
                float dist = outside + inside - radius;
                float alpha = Mathf.Clamp01(0.5f - dist);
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
        importer.spriteBorder = new Vector4(border, border, border, border);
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
        t.alignment = TextAnchor.MiddleCenter; t.color = ColorTextPrimary;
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
        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.color = color;
        img.sprite = roundedSprite;
        img.type = UnityEngine.UI.Image.Type.Sliced;

        // Texte sombre sur fond clair (or), texte clair sur fond sombre (neutre/danger) : contraste automatique.
        float luminance = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
        var labelColor = luminance > 0.55f ? new Color(0.12f, 0.10f, 0.06f) : ColorTextPrimary;

        var lbl = MakeText(go.transform, "Label", label, 40, new Vector2(0.5f, 0.5f), Vector2.zero, dim);
        lbl.color = labelColor;
        lbl.fontStyle = FontStyle.Bold;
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
                               ColorNeutral, LobbyButton.Kind.OpenScreen, "main");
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
        var bgImg = go.GetComponent<UnityEngine.UI.Image>();
        bgImg.color = ColorFieldBg;
        bgImg.sprite = roundedSprite;
        bgImg.type = UnityEngine.UI.Image.Type.Sliced;

        var textDim = dim - new Vector2(40, 20);
        var text = MakeText(go.transform, "Text", "", 44, new Vector2(0.5f, 0.5f), Vector2.zero, textDim);
        text.alignment = TextAnchor.MiddleLeft;
        var placeholder = MakeText(go.transform, "Placeholder", placeholderText, 44, new Vector2(0.5f, 0.5f), Vector2.zero, textDim);
        placeholder.alignment = TextAnchor.MiddleLeft;
        placeholder.color = new Color(ColorTextSecondary.r, ColorTextSecondary.g, ColorTextSecondary.b, 0.6f);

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
        var bgImg = bg.GetComponent<UnityEngine.UI.Image>();
        bgImg.color = ColorFieldBg; bgImg.sprite = roundedSprite; bgImg.type = UnityEngine.UI.Image.Type.Sliced;

        var fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(root.transform, false);
        var fart = (RectTransform)fillArea.transform;
        fart.anchorMin = new Vector2(0f, 0.25f); fart.anchorMax = new Vector2(1f, 0.75f);
        fart.offsetMin = new Vector2(10, 0); fart.offsetMax = new Vector2(-10, 0);

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        fill.transform.SetParent(fillArea.transform, false);
        var frt = (RectTransform)fill.transform;
        StretchFull(frt);
        var fillImg = fill.GetComponent<UnityEngine.UI.Image>();
        fillImg.color = ColorAccent; fillImg.sprite = roundedSprite; fillImg.type = UnityEngine.UI.Image.Type.Sliced;

        var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(root.transform, false);
        var hart = (RectTransform)handleArea.transform;
        hart.anchorMin = Vector2.zero; hart.anchorMax = Vector2.one; hart.offsetMin = new Vector2(10, 0); hart.offsetMax = new Vector2(-10, 0);

        var handle = new GameObject("Handle", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        handle.transform.SetParent(handleArea.transform, false);
        var hrt = (RectTransform)handle.transform;
        hrt.sizeDelta = new Vector2(30, dim.y);
        hrt.anchorMin = hrt.anchorMax = new Vector2(0.8f, 0.5f);
        var handleImg = handle.GetComponent<UnityEngine.UI.Image>();
        handleImg.color = ColorTextPrimary; handleImg.sprite = circleSprite;

        var slider = root.GetComponent<Slider>();
        slider.targetGraphic = handleImg;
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
        var bgImg = bg.GetComponent<UnityEngine.UI.Image>();
        bgImg.color = ColorFieldBg; bgImg.sprite = roundedSprite; bgImg.type = UnityEngine.UI.Image.Type.Sliced;

        var check = new GameObject("Checkmark", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        check.transform.SetParent(bg.transform, false);
        var crt = (RectTransform)check.transform;
        crt.anchorMin = new Vector2(0.22f, 0.22f); crt.anchorMax = new Vector2(0.78f, 0.78f); crt.offsetMin = Vector2.zero; crt.offsetMax = Vector2.zero;
        var checkImg = check.GetComponent<UnityEngine.UI.Image>();
        checkImg.color = ColorAccent; checkImg.sprite = circleSprite;

        var toggle = root.GetComponent<Toggle>();
        toggle.targetGraphic = bgImg;
        toggle.graphic = checkImg;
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
        go.GetComponent<UnityEngine.UI.Image>().color = ColorPanelBg; // plein écran : pas d'arrondi, les bords collent à l'écran
        var titre = MakeText(go.transform, "Titre", title, 64, new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(1600, 120));
        titre.color = ColorAccent; titre.fontStyle = FontStyle.Bold;
        MakeButton(go.transform, "Fermer", "Fermer", new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(400, 120), ColorNeutral, PuzzleButton.Kind.Close, 0);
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
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c };
        m.SetFloat("_Smoothness", 0.32f);
        return m;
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
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = ColorTextPrimary;
        go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
    }

    static void SetStr(Object o, string f, string v) { var so = new SerializedObject(o); so.FindProperty(f).stringValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void SetEnum(Object o, string f, int v) { var so = new SerializedObject(o); so.FindProperty(f).enumValueIndex = v; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void SetInt(Object o, string f, int v) { var so = new SerializedObject(o); so.FindProperty(f).intValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void SetRef(Object o, string f, Object v) { var so = new SerializedObject(o); so.FindProperty(f).objectReferenceValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }

    static void SetRefArray(Object o, string f, Object[] values)
    {
        var so = new SerializedObject(o);
        var prop = so.FindProperty(f);
        prop.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Crée le layer s'il n'existe pas déjà (aucun effet s'il est déjà présent).</summary>
    static void EnsureLayer(string layerName)
    {
        var asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        var tagManager = new SerializedObject(asset);
        var layers = tagManager.FindProperty("layers");
        for (int i = 8; i < layers.arraySize; i++) // 0-7 réservés par Unity
            if (layers.GetArrayElementAtIndex(i).stringValue == layerName) return;
        for (int i = 8; i < layers.arraySize; i++)
        {
            var sp = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(sp.stringValue))
            {
                sp.stringValue = layerName;
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                return;
            }
        }
        Debug.LogWarning("[GameSceneBuilder] Aucun emplacement de layer libre pour " + layerName);
    }

    static Material MatEmissive(Color c)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.color = c;
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * 2f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        return m;
    }

    /// <summary>Génère (ou réutilise) une RenderTexture, sauvegardée en asset pour survivre à la sauvegarde de scène.</summary>
    static RenderTexture EnsureRenderTexture(string name)
    {
        string path = $"Assets/Generated/{name}.renderTexture";
        var existing = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
        if (existing != null) return existing;

        var rt = new RenderTexture(512, 288, 16) { name = name };
        AssetDatabase.CreateAsset(rt, path);
        return rt;
    }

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
        MakeButton(p.transform, "Hold", buttonLabel, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(800, 260), ColorAccent, kind, 0);
        return p;
    }

    /// <summary>
    /// Ajoute le bouton et le panneau de chat à un parent. Appelé une seule fois sur le canvas
    /// UI_Partage (ordre de tri au-dessus des HUD) pour qu'il reste toujours cliquable, y compris
    /// quand un panneau d'énigme plein écran est ouvert.
    /// </summary>
    static void AddChatUI(Transform hud)
    {
        var half = new Vector2(0.5f, 0.5f);

        // Coin bas-droit d'UI_Partage : libre (Chrono en haut-centre, Statut en haut-droite,
        // Changer de rôle en haut-gauche, Toast en bas-centre).
        var toggle = MakeButtonBase(hud, "BoutonChat", "Chat", new Vector2(1, 0), new Vector2(-150, 70), new Vector2(240, 100), ColorInfo);

        var panelGo = new GameObject("ChatPanel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        panelGo.transform.SetParent(hud, false);
        var prt = (RectTransform)panelGo.transform;
        prt.anchorMin = prt.anchorMax = new Vector2(1, 0);
        prt.anchoredPosition = new Vector2(-480, 400);
        prt.sizeDelta = new Vector2(900, 560);
        var panelImg = panelGo.GetComponent<UnityEngine.UI.Image>();
        panelImg.color = ColorPanelBg; panelImg.sprite = roundedSprite; panelImg.type = UnityEngine.UI.Image.Type.Sliced;
        panelGo.SetActive(false);

        var titre = MakeText(panelGo.transform, "Titre", "CHAT", 44, half, new Vector2(0, 230), new Vector2(840, 80));
        titre.color = ColorAccent; titre.fontStyle = FontStyle.Bold;

        var view = MakeText(panelGo.transform, "Historique", "", 32, half, new Vector2(0, 40), new Vector2(840, 300));
        view.alignment = TextAnchor.LowerLeft;
        view.gameObject.AddComponent<ChatView>();

        var input = MakeInput(panelGo.transform, "Champ", "Message...", half, new Vector2(-150, -220), new Vector2(560, 100), 120);

        var sendBtn = MakeButtonBase(panelGo.transform, "BoutonEnvoyer", "Envoyer", half, new Vector2(310, -220), new Vector2(220, 100), ColorInfo);
        var sendComp = sendBtn.AddComponent<ChatSendButton>();
        sendComp.input = input;

        var pt = toggle.AddComponent<PanelToggle>();
        pt.panel = panelGo;
    }

    // ========================================================================================
    // ========= BANQUE : génération de l'agence à partir de Assets/Data/banque_unity_spec.json =========
    // ========================================================================================

    struct BankOpening { public float start, end, yLow, yHigh; public string kind; }

    static BankSpec LoadBankSpec()
    {
        string json = File.ReadAllText("Assets/Data/banque_unity_spec.json");
        return JsonUtility.FromJson<BankSpec>(json);
    }

    static string LineKey(char axis, float coord) => axis + "|" + Mathf.RoundToInt(coord * 100f);

    static List<Vector2> MergeIntervals(List<Vector2> input)
    {
        var sorted = new List<Vector2>(input);
        sorted.Sort((a, b) => a.x.CompareTo(b.x));
        var result = new List<Vector2>();
        foreach (var iv in sorted)
        {
            if (result.Count > 0 && iv.x <= result[result.Count - 1].y + 0.01f)
            {
                var last = result[result.Count - 1];
                result[result.Count - 1] = new Vector2(last.x, Mathf.Max(last.y, iv.y));
            }
            else result.Add(iv);
        }
        return result;
    }

    static Color RoomFloorColor(string kind)
    {
        switch (kind)
        {
            case "office": return new Color(0.62f, 0.50f, 0.34f);     // parquet clair
            case "lobby": return new Color(0.68f, 0.62f, 0.50f);      // carrelage beige
            case "corridor": return new Color(0.52f, 0.52f, 0.55f);   // carrelage gris
            case "vault": return new Color(0.24f, 0.24f, 0.26f);      // béton armé
            case "teller": return new Color(0.52f, 0.66f, 0.54f);     // carrelage vert clair
            case "security": return new Color(0.32f, 0.38f, 0.46f);   // sol bleu-gris
            case "meeting": return new Color(0.58f, 0.48f, 0.36f);
            case "staff": return new Color(0.55f, 0.53f, 0.48f);
            case "stairs": case "elevator": case "landing": return new Color(0.40f, 0.40f, 0.42f);
            case "toilets": return new Color(0.60f, 0.64f, 0.66f);
            case "technical": return new Color(0.30f, 0.30f, 0.32f);
            case "airlock": return new Color(0.36f, 0.40f, 0.44f);
            case "counting": return new Color(0.58f, 0.55f, 0.40f);
            case "archive": return new Color(0.42f, 0.36f, 0.30f);
            default: return new Color(0.5f, 0.5f, 0.5f);
        }
    }

    static Color FurnitureColor(string type)
    {
        switch (type)
        {
            case "desk": case "table": case "reception_desk": case "cabinet": return new Color(0.35f, 0.22f, 0.12f);
            case "chair": case "seat": return new Color(0.22f, 0.20f, 0.19f);
            case "screen": case "monitor_wall": return new Color(0.05f, 0.05f, 0.06f);
            case "atm": return new Color(0.55f, 0.12f, 0.14f);
            case "teller_desk": return new Color(0.30f, 0.45f, 0.38f);
            case "deposit_box": return new Color(0.58f, 0.52f, 0.30f);
            case "consult_booth": return new Color(0.45f, 0.40f, 0.30f);
            default: return new Color(0.4f, 0.4f, 0.4f);
        }
    }

    static void BuildLevelRooms(BankLevel level, Transform parent)
    {
        foreach (var r in level.rooms)
        {
            float cx = r.x + r.width / 2f;
            float cz = r.z + r.depth / 2f;
            Box("Sol_" + r.id, parent, new Vector3(cx, level.floorY - level.floorThickness / 2f, cz),
                new Vector3(r.width, level.floorThickness, r.depth), RoomFloorColor(r.kind));
            Box("Plafond_" + r.id, parent, new Vector3(cx, level.floorY + level.ceilingHeight + 0.05f, cz),
                new Vector3(r.width, 0.1f, r.depth), new Color(0.12f, 0.12f, 0.14f));
        }
    }

    static void EmitWall(Transform parent, char axis, float coord, float start, float end, float yLow, float yHigh,
                          float floorY, float thickness, Color color, ref int count)
    {
        if (end - start < 0.01f || yHigh - yLow < 0.01f) return;
        count++;
        float mid = (start + end) / 2f;
        float yMid = floorY + (yLow + yHigh) / 2f;
        float h = yHigh - yLow;
        Vector3 pos, size;
        if (axis == 'x') { pos = new Vector3(mid, yMid, coord); size = new Vector3(end - start, h, thickness); }
        else { pos = new Vector3(coord, yMid, mid); size = new Vector3(thickness, h, end - start); }
        Box("Mur_" + count, parent, pos, size, color);
    }

    static void EmitGlass(Transform parent, char axis, float coord, float start, float end, float yLow, float yHigh,
                           float floorY, float thickness, bool walkable, ref int count)
    {
        count++;
        float mid = (start + end) / 2f;
        float yMid = floorY + (yLow + yHigh) / 2f;
        float h = Mathf.Max(yHigh - yLow, 0.05f);
        float t = thickness * 0.4f;
        Vector3 pos, size;
        if (axis == 'x') { pos = new Vector3(mid, yMid, coord); size = new Vector3(end - start, h, t); }
        else { pos = new Vector3(coord, yMid, mid); size = new Vector3(t, h, end - start); }
        var glass = Box("Vitre_" + count, parent, pos, size, new Color(0.65f, 0.82f, 0.88f));
        glass.GetComponent<Renderer>().sharedMaterial.SetFloat("_Smoothness", 0.85f);
        if (walkable) Object.DestroyImmediate(glass.GetComponent<Collider>());
    }

    /// <summary>
    /// Construit tous les murs d'un niveau à partir des contours de pièces (mur partagé = un seul mur,
    /// fusionné) et perce les ouvertures (portes = trou simple avec linteau si height &lt; plafond ;
    /// fenêtres = allège + linteau + vitre). Algorithme générique : un "mur" est une ligne (axe fixe,
    /// coordonnée fixe) ; chaque pièce contribue 4 segments (un par côté) fusionnés par recouvrement.
    /// </summary>
    static void BuildLevelWalls(BankLevel level, Transform parent, Color wallColor, BankFootprint footprint)
    {
        const float thicknessDefault = 0.2f;
        const float thicknessExterior = 0.3f;

        var lineRanges = new Dictionary<string, List<Vector2>>();
        var lineThickness = new Dictionary<string, float>();
        var lineOpenings = new Dictionary<string, List<BankOpening>>();

        void AddRange(char axis, float coord, float a, float b, float thickness)
        {
            string key = LineKey(axis, coord);
            if (!lineRanges.TryGetValue(key, out var list)) { list = new List<Vector2>(); lineRanges[key] = list; }
            list.Add(new Vector2(Mathf.Min(a, b), Mathf.Max(a, b)));

            bool exterior = axis == 'x'
                ? (Mathf.Abs(coord - footprint.z) < 0.01f || Mathf.Abs(coord - (footprint.z + footprint.depth)) < 0.01f)
                : (Mathf.Abs(coord - footprint.x) < 0.01f || Mathf.Abs(coord - (footprint.x + footprint.width)) < 0.01f);
            float t = exterior ? Mathf.Max(thickness, thicknessExterior) : thickness;
            if (!lineThickness.TryGetValue(key, out var cur) || t > cur) lineThickness[key] = t;
        }

        foreach (var r in level.rooms)
        {
            float th = r.wallThickness > 0f ? r.wallThickness : thicknessDefault;
            AddRange('x', r.z, r.x, r.x + r.width, th);
            AddRange('x', r.z + r.depth, r.x, r.x + r.width, th);
            AddRange('z', r.x, r.z, r.z + r.depth, th);
            AddRange('z', r.x + r.width, r.z, r.z + r.depth, th);
        }

        void AddOpening(char axis, float coord, float center, float width, float yLow, float yHigh, string kind)
        {
            string key = LineKey(axis, coord);
            if (!lineOpenings.TryGetValue(key, out var list)) { list = new List<BankOpening>(); lineOpenings[key] = list; }
            list.Add(new BankOpening { start = center - width / 2f, end = center + width / 2f, yLow = yLow, yHigh = yHigh, kind = kind });
        }

        if (level.doors != null)
            foreach (var d in level.doors)
            {
                char axis = d.axis == "x" ? 'x' : 'z';
                float coord = axis == 'x' ? d.center[1] : d.center[0];
                float center = axis == 'x' ? d.center[0] : d.center[1];
                AddOpening(axis, coord, center, d.width, 0f, d.height, d.type);
            }
        if (level.windows != null)
            foreach (var w in level.windows)
            {
                char axis = w.axis == "x" ? 'x' : 'z';
                float coord = axis == 'x' ? w.center[1] : w.center[0];
                float center = axis == 'x' ? w.center[0] : w.center[1];
                AddOpening(axis, coord, center, w.width, w.sill, w.sill + w.height, w.type);
            }

        int wallCount = 0;
        foreach (var kvp in lineRanges)
        {
            var parts = kvp.Key.Split('|');
            char axis = parts[0][0];
            float coord = float.Parse(parts[1]) / 100f;
            float thickness = lineThickness[kvp.Key];

            var merged = MergeIntervals(kvp.Value);
            lineOpenings.TryGetValue(kvp.Key, out var opens);
            if (opens != null) opens.Sort((a, b) => a.start.CompareTo(b.start));

            foreach (var seg in merged)
            {
                float cursor = seg.x;
                if (opens != null)
                    foreach (var op in opens)
                    {
                        if (op.end <= seg.x || op.start >= seg.y) continue;
                        float opStart = Mathf.Max(op.start, seg.x);
                        float opEnd = Mathf.Min(op.end, seg.y);

                        if (opStart > cursor)
                            EmitWall(parent, axis, coord, cursor, opStart, 0f, level.ceilingHeight, level.floorY, thickness, wallColor, ref wallCount);

                        if (op.yLow > 0.01f)
                            EmitWall(parent, axis, coord, opStart, opEnd, 0f, op.yLow, level.floorY, thickness, wallColor, ref wallCount);
                        if (op.yHigh < level.ceilingHeight - 0.01f)
                            EmitWall(parent, axis, coord, opStart, opEnd, op.yHigh, level.ceilingHeight, level.floorY, thickness, wallColor, ref wallCount);

                        if (op.kind == "teller_window")
                            EmitGlass(parent, axis, coord, opStart, opEnd, op.yLow, op.yHigh, level.floorY, thickness, false, ref wallCount);
                        else if (op.kind == "entrance_glass")
                            EmitGlass(parent, axis, coord, opStart, opEnd, op.yLow, op.yHigh, level.floorY, thickness, true, ref wallCount);
                        // "single", "vault_door", "elevator_sliding" : ouverture simple, praticable, sans remplissage.

                        cursor = opEnd;
                    }
                if (cursor < seg.y - 0.001f)
                    EmitWall(parent, axis, coord, cursor, seg.y, 0f, level.ceilingHeight, level.floorY, thickness, wallColor, ref wallCount);
            }
        }
    }

    static void BuildLevelFurniture(BankLevel level, Transform parent, string[] skipIds)
    {
        if (level.furniture == null) return;
        foreach (var f in level.furniture)
        {
            bool skip = false;
            foreach (var s in skipIds) if (s == f.id) { skip = true; break; }
            if (skip) continue;

            float x = f.center[0], z = f.center[1];
            float y = level.floorY + f.height / 2f;
            var color = FurnitureColor(f.type);

            if (f.radius > 0f)
            {
                var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                cyl.name = f.id;
                cyl.transform.SetParent(parent, false);
                cyl.transform.position = new Vector3(x, y, z);
                cyl.transform.localScale = new Vector3(f.radius * 2f, f.height / 2f, f.radius * 2f);
                cyl.GetComponent<Renderer>().sharedMaterial = Mat(color);
            }
            else if (f.size != null && f.size.Length == 2)
            {
                Box(f.id, parent, new Vector3(x, y, z), new Vector3(f.size[0], f.height, f.size[1]), color);
            }
        }
    }

    /// <summary>Volume de téléportation bidirectionnel entre un point du rdc et un point du sous-sol (escalier/ascenseur).</summary>
    static void BuildFloorLink(Transform rdcParent, Transform sousParent, string name,
                               Vector3 downTriggerPos, Vector3 downArrivalPos,
                               Vector3 upTriggerPos, Vector3 upArrivalPos)
    {
        var downArrival = new GameObject(name + "_ArriveeBas");
        downArrival.transform.SetParent(sousParent, false);
        downArrival.transform.position = downArrivalPos;

        var upArrival = new GameObject(name + "_ArriveeHaut");
        upArrival.transform.SetParent(rdcParent, false);
        upArrival.transform.position = upArrivalPos;

        var downTrigger = new GameObject(name + "_Descente", typeof(BoxCollider));
        downTrigger.transform.SetParent(rdcParent, false);
        downTrigger.transform.position = downTriggerPos;
        downTrigger.GetComponent<BoxCollider>().size = new Vector3(2f, 2.5f, 2f);
        var ft1 = downTrigger.AddComponent<FloorTeleporter>();
        SetRef(ft1, "destination", downArrival.transform);
        Label(name.ToUpperInvariant() + " ▼", downTriggerPos + new Vector3(0, 1.4f, 0), Quaternion.identity, downTrigger.transform, 0.05f);

        var upTrigger = new GameObject(name + "_Montee", typeof(BoxCollider));
        upTrigger.transform.SetParent(sousParent, false);
        upTrigger.transform.position = upTriggerPos;
        upTrigger.GetComponent<BoxCollider>().size = new Vector3(2f, 2.5f, 2f);
        var ft2 = upTrigger.AddComponent<FloorTeleporter>();
        SetRef(ft2, "destination", upArrival.transform);
        Label(name.ToUpperInvariant() + " ▲", upTriggerPos + new Vector3(0, 1.4f, 0), Quaternion.identity, upTrigger.transform, 0.05f);
    }

    /// <summary>
    /// Construit l'agence bancaire complète (rdc + sous-sol) à partir de banque_unity_spec.json,
    /// y relocalise les 4 énigmes existantes (Tableaux->Hall, Boîtier->Local technique sous-sol,
    /// Coffre->Chambre forte, Levier->Local sécurité sous-sol) et relie les 2 niveaux par
    /// escalier/ascenseur (téléportation). Retourne les flux caméra pour l'écran de la camionnette.
    /// </summary>
    static RenderTexture[] BuildBanque(Transform env, Transform interactables, int camOnlyLayer, out Vector3 spawnPoint)
    {
        var spec = LoadBankSpec();
        var rdc = spec.FindLevel("rdc");
        var sous = spec.FindLevel("sous_sol");

        var banque = new GameObject("Banque"); banque.transform.SetParent(env, false);
        var wallColorRdc = new Color(0.72f, 0.68f, 0.60f);
        var wallColorSous = new Color(0.34f, 0.34f, 0.36f);

        var rdcGo = new GameObject("RDC"); rdcGo.transform.SetParent(banque.transform, false);
        var sousGo = new GameObject("SousSol"); sousGo.transform.SetParent(banque.transform, false);

        BuildLevelRooms(rdc, rdcGo.transform);
        BuildLevelWalls(rdc, rdcGo.transform, wallColorRdc, spec.footprint);
        BuildLevelFurniture(rdc, rdcGo.transform, System.Array.Empty<string>());

        BuildLevelRooms(sous, sousGo.transform);
        BuildLevelWalls(sous, sousGo.transform, wallColorSous, spec.footprint);
        BuildLevelFurniture(sous, sousGo.transform, new[] { "caisson_principal" }); // coffre : interactable dédié plus bas

        // ---- Énigme Tableaux : Hall (rdc), mur est (section pleine côté "personnel", sans porte ni fenêtre) ----
        var hall = rdc.FindRoom("hall");
        Color[] paintCols = { new Color(0.7f, 0.2f, 0.2f), new Color(0.2f, 0.5f, 0.7f), new Color(0.3f, 0.6f, 0.3f), new Color(0.8f, 0.7f, 0.2f), new Color(0.6f, 0.3f, 0.7f) };
        // Le mur est (x=17) a une épaisseur intérieure de 0.2 (centré sur 17 => face intérieure côté hall à 16.9) :
        // les tableaux doivent être nettement à l'intérieur de cette face pour ne pas être enfouis dans le mur.
        float wallX = hall.x + hall.width - 0.25f;
        for (int i = 1; i <= 5; i++)
        {
            float z = hall.z + 0.75f + (i - 1) * 1.0f;
            var p = Interactable("Tableau_" + i, interactables, new Vector3(wallX, rdc.floorY + 1.6f, z), new Vector3(0.1f, 1.0f, 1.0f), paintCols[i - 1],
                                 0, "tableau_" + i, "Tableau n°" + i, "");
            Label(i.ToString(), new Vector3(wallX - 0.1f, rdc.floorY + 1.6f, z), Quaternion.Euler(0, 90, 0), p.transform, 0.08f);

            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Marqueur";
            marker.transform.SetParent(p.transform, false);
            marker.transform.position = new Vector3(wallX + 0.02f, rdc.floorY + 1.6f, z);
            marker.transform.localScale = new Vector3(0.04f, 1.5f, 1.5f);
            marker.GetComponent<Renderer>().sharedMaterial = MatEmissive(new Color(0.9f, 0.15f, 0.1f));
            if (camOnlyLayer >= 0) marker.layer = camOnlyLayer;
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            marker.SetActive(false);

            var paintingMarker = p.AddComponent<PaintingMarker>();
            SetInt(paintingMarker, "paintingIndex", i);
            SetRef(paintingMarker, "marker", marker);
        }

        // Caméra de surveillance du Hall : positionnée côté intérieur, regarde vers le mur est (+X).
        var camTableauxGo = new GameObject("Camera_Tableaux", typeof(Camera));
        camTableauxGo.transform.SetParent(rdcGo.transform, false);
        camTableauxGo.transform.position = new Vector3(hall.x + 10f, rdc.floorY + 2.9f, hall.z + 2.75f);
        camTableauxGo.transform.rotation = Quaternion.LookRotation(new Vector3(1f, -0.15f, 0f).normalized);
        var camTableaux = camTableauxGo.GetComponent<Camera>();
        camTableaux.fieldOfView = 70f;
        camTableaux.farClipPlane = 20f;
        var rtTableaux = EnsureRenderTexture("RT_Tableaux");
        camTableaux.targetTexture = rtTableaux;

        // ---- Énigme Boîtier électrique : Local technique (sous-sol) ----
        var technique = sous.FindRoom("technique_sb");
        var boxPos = new Vector3(technique.x + technique.width / 2f, sous.floorY + 1.5f, technique.z + 0.3f);
        var box = Interactable("Boitier_Electrique", interactables, boxPos, new Vector3(0.7f, 0.9f, 0.2f), new Color(0.30f, 0.34f, 0.30f), 1, "", "Boîtier électrique", "wire");
        Label("BOITIER\nELECTRIQUE", boxPos + new Vector3(0f, 0.9f, 0.1f), Quaternion.identity, box.transform, 0.04f);
        var boxInspect = new GameObject("InspectPoint");
        boxInspect.transform.SetParent(box.transform, false);
        boxInspect.transform.position = boxPos + new Vector3(0f, 0.1f, 1.3f);
        boxInspect.transform.rotation = Quaternion.Euler(0, 180, 0);
        SetRef(box.GetComponent<InteractableObject>(), "inspectFrom", boxInspect.transform);

        // ---- Énigme Coffre : Chambre forte (sous-sol), à l'emplacement du caisson principal du plan ----
        var safeSpec = System.Array.Find(sous.furniture, f => f.id == "caisson_principal");
        float safeFrontX = safeSpec.center[0] + safeSpec.size[0] / 2f;
        var safePos = new Vector3(safeSpec.center[0], sous.floorY + safeSpec.height / 2f, safeSpec.center[1]);
        var safe = Interactable("Coffre", interactables, safePos, new Vector3(safeSpec.size[0], safeSpec.height, safeSpec.size[1]), new Color(0.12f, 0.11f, 0.10f), 1, "", "Coffre-fort", "safe");
        Label("COFFRE", safePos + new Vector3(0f, safeSpec.height / 2f + 0.4f, 0f), Quaternion.identity, safe.transform, 0.05f);
        var safeInspect = new GameObject("InspectPoint");
        safeInspect.transform.SetParent(safe.transform, false);
        safeInspect.transform.position = new Vector3(safeFrontX + 1.3f, sous.floorY + 1.0f, safeSpec.center[1]);
        safeInspect.transform.rotation = Quaternion.Euler(0, -90, 0);
        SetRef(safe.GetComponent<InteractableObject>(), "inspectFrom", safeInspect.transform);
        var safeLightGo = new GameObject("Lumiere_Coffre", typeof(Light));
        safeLightGo.transform.SetParent(safe.transform, false);
        safeLightGo.transform.position = new Vector3(safeFrontX + 0.8f, sous.floorY + safeSpec.height / 2f + 0.6f, safeSpec.center[1]);
        var safeLight = safeLightGo.GetComponent<Light>();
        safeLight.type = LightType.Point; safeLight.color = ColorAccent; safeLight.intensity = 2.4f; safeLight.range = 4f;

        // ---- Levier : Local sécurité / vidéosurveillance (sous-sol) ----
        var securite = sous.FindRoom("securite");
        var leverPos = new Vector3(securite.x + 0.5f, sous.floorY + 1.2f, securite.z + 2.5f);
        var lever = Interactable("Levier", interactables, leverPos, new Vector3(0.3f, 0.8f, 0.4f), new Color(0.62f, 0.14f, 0.12f), 1, "", "Levier", "lever");
        Label("LEVIER", leverPos + new Vector3(0.2f, 0.7f, 0f), Quaternion.Euler(0, 90, 0), lever.transform, 0.05f);

        // ---- Caméras de vidéosurveillance du sous-sol (flaveur, pilotables depuis l'écran de la camionnette) ----
        var feeds = new List<RenderTexture> { rtTableaux };
        if (sous.cameras != null)
        {
            int ci = 0;
            foreach (var c in sous.cameras)
            {
                ci++;
                var camGo = new GameObject("Camera_" + c.id, typeof(Camera));
                camGo.transform.SetParent(sousGo.transform, false);
                camGo.transform.position = new Vector3(c.center[0], sous.floorY + c.height, c.center[1]);
                camGo.transform.rotation = Quaternion.Euler(55f, 0f, 0f);
                var cam = camGo.GetComponent<Camera>();
                cam.fieldOfView = 65f;
                cam.farClipPlane = 20f;
                var rt = EnsureRenderTexture("RT_Cam" + ci);
                cam.targetTexture = rt;
                feeds.Add(rt);
            }
        }

        // ---- Escalier / ascenseur : volumes de téléportation entre rdc et sous-sol ----
        BuildFloorLink(rdcGo.transform, sousGo.transform, "Escalier",
            new Vector3(25.5f, rdc.floorY + 1.25f, 8f), new Vector3(25.5f, sous.floorY, 7.8f),
            new Vector3(25.5f, sous.floorY + 1.25f, 10f), new Vector3(25.5f, rdc.floorY, 10f));

        BuildFloorLink(rdcGo.transform, sousGo.transform, "Ascenseur",
            new Vector3(28.5f, rdc.floorY + 1.25f, 8f), new Vector3(28.5f, sous.floorY, 7.8f),
            new Vector3(28.5f, sous.floorY + 1.25f, 10f), new Vector3(28.5f, rdc.floorY, 10f));

        spawnPoint = new Vector3(hall.x + 8.5f, rdc.floorY, hall.z + 1.5f);
        return feeds.ToArray();
    }

    // ========================================================================================
    // ===== CAMIONNETTE : génération depuis Assets/Data/camionnette_unity_spec.json =====
    // ========================================================================================

    static VehicleSpec LoadVehicleSpec()
    {
        string json = File.ReadAllText("Assets/Data/camionnette_unity_spec.json");
        return JsonUtility.FromJson<VehicleSpec>(json);
    }

    static Color VehiclePartColor(string material)
    {
        switch (material)
        {
            case "rubber_black": return new Color(0.05f, 0.05f, 0.05f);
            case "metal_dark": return new Color(0.16f, 0.17f, 0.19f);
            case "metal_light": return new Color(0.55f, 0.57f, 0.60f);
            case "wood_light": return new Color(0.55f, 0.42f, 0.28f);
            case "screen_blue_emissive": return new Color(0.25f, 0.55f, 0.85f);
            case "plastic_dark": return new Color(0.10f, 0.10f, 0.11f);
            case "fabric_grey": return new Color(0.35f, 0.35f, 0.37f);
            case "rack_dark": return new Color(0.12f, 0.12f, 0.13f);
            case "shelf_tan": return new Color(0.45f, 0.38f, 0.28f);
            case "folder_manila": return new Color(0.75f, 0.62f, 0.35f);
            case "metal_grey": return new Color(0.40f, 0.41f, 0.43f);
            case "red_plastic": return new Color(0.65f, 0.15f, 0.12f);
            case "blue_plastic": return new Color(0.15f, 0.30f, 0.65f);
            case "black_plastic": return new Color(0.08f, 0.08f, 0.09f);
            case "cables_red": return new Color(0.55f, 0.12f, 0.10f);
            case "black_metal": return new Color(0.10f, 0.10f, 0.11f);
            case "white_metal": return new Color(0.80f, 0.80f, 0.82f);
            case "fabric_blue": return new Color(0.20f, 0.28f, 0.45f);
            case "plastic_black": return new Color(0.06f, 0.06f, 0.07f);
            case "plastic_grey": return new Color(0.30f, 0.30f, 0.32f);
            default: return new Color(0.4f, 0.4f, 0.4f);
        }
    }

    /// <summary>
    /// Génère la coque de la camionnette par extrusion du profil (z,y) sur toute la largeur (axe X).
    /// Le culling est désactivé sur son matériau : évite de dépendre du sens d'enroulement exact des
    /// triangles générés (le profil n'est pas garanti strictement convexe), sans impact notable vu la
    /// taille de l'objet.
    /// </summary>
    static void BuildVehicleBody(string name, Transform parent, ProfilePoint[] profile, float xMin, float xMax, float worldXOffset, Color color)
    {
        int n = profile.Length;
        var verts = new Vector3[n * 2];
        for (int i = 0; i < n; i++)
        {
            verts[i] = new Vector3(xMin, profile[i].y, profile[i].z);
            verts[n + i] = new Vector3(xMax, profile[i].y, profile[i].z);
        }

        var tris = new List<int>();
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            int a = i, b = j, c = n + j, d = n + i;
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }
        for (int i = 1; i < n - 1; i++)
        {
            tris.Add(0); tris.Add(i + 1); tris.Add(i);           // capuchon x=xMin
            tris.Add(n); tris.Add(n + i); tris.Add(n + i + 1);   // capuchon x=xMax
        }

        var mesh = new Mesh { name = name };
        mesh.vertices = verts;
        mesh.triangles = tris.ToArray();
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(worldXOffset, 0f, 0f);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var mat = Mat(color);
        mat.SetFloat("_Cull", 0f);
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
    }

    static void BuildVehiclePart(VehiclePart part, Transform parent, float worldXOffset, HashSet<string> skipIds)
    {
        if (skipIds.Contains(part.id)) return;
        float x = worldXOffset + part.center[0], y = part.center[1], z = part.center[2];
        var color = VehiclePartColor(part.material);

        if (part.type == "box")
        {
            var b = Box(part.id, parent, new Vector3(x, y, z), new Vector3(part.size[0], part.size[1], part.size[2]), color);
            if (part.material == "screen_blue_emissive") b.GetComponent<Renderer>().sharedMaterial = MatEmissive(color);
        }
        else if (part.type == "cylinder")
        {
            var cyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl.name = part.id;
            cyl.transform.SetParent(parent, false);
            cyl.transform.position = new Vector3(x, y, z);
            if (part.rotation != null)
            {
                // Orientation explicite (roues, volant) : size[1] = diamètre, size[0] = épaisseur le long de l'axe tourné.
                cyl.transform.rotation = Quaternion.Euler(part.rotation[0], part.rotation[1], part.rotation[2]);
                cyl.transform.localScale = new Vector3(part.size[1], part.size[0] / 2f, part.size[1]);
            }
            else
            {
                // Cylindre debout standard (antennes, chaises) : size[1] = hauteur, size[0] = diamètre.
                cyl.transform.localScale = new Vector3(part.size[0], part.size[1] / 2f, part.size[0]);
            }
            cyl.GetComponent<Renderer>().sharedMaterial = Mat(color);
        }
        else if (part.type == "dish")
        {
            var dish = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dish.name = part.id;
            dish.transform.SetParent(parent, false);
            dish.transform.position = new Vector3(x, y, z);
            dish.transform.localScale = new Vector3(part.size[0], part.size[1], part.size[2]);
            dish.GetComponent<Renderer>().sharedMaterial = Mat(color);
        }
    }

    /// <summary>Panneaux de portes décoratifs (position fermée) — purement visuels, pas d'ouverture praticable requise ici.</summary>
    static void BuildVehicleDoors(VehicleDoor[] doors, Transform parent, float worldXOffset)
    {
        if (doors == null) return;
        var color = new Color(0.30f, 0.32f, 0.35f);
        foreach (var d in doors)
        {
            float hx = worldXOffset + d.hinge[0], hy = d.hinge[1], hz = d.hinge[2];
            if (d.type == "rear_double")
            {
                float dir = d.hinge[0] < 0f ? 1f : -1f; // vers le centre du véhicule
                float cx = hx + dir * d.width / 2f;
                Box(d.id, parent, new Vector3(cx, hy + d.height / 2f, hz), new Vector3(d.width, d.height, 0.05f), color);
            }
            else
            {
                float cz = hz + d.width / 2f;
                Box(d.id, parent, new Vector3(hx, hy + d.height / 2f, cz), new Vector3(0.05f, d.height, d.width), color);
            }
        }
    }

    static void BuildVehicleWindows(VehicleWindow[] windows, Transform parent, float worldXOffset)
    {
        if (windows == null) return;
        foreach (var w in windows)
        {
            var go = Box(w.id, parent, new Vector3(worldXOffset + w.center[0], w.center[1], w.center[2]),
                         new Vector3(w.size[0], w.size[1], w.size[2]), new Color(0.55f, 0.70f, 0.78f));
            if (w.rotation != null) go.transform.rotation = Quaternion.Euler(w.rotation[0], w.rotation[1], w.rotation[2]);
            go.GetComponent<Renderer>().sharedMaterial.SetFloat("_Smoothness", 0.85f);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
    }

    static void BuildVehicleLights(VehicleLight[] lights, Transform parent, float worldXOffset)
    {
        if (lights == null) return;
        foreach (var l in lights)
        {
            var color = l.color == "red" ? new Color(0.9f, 0.1f, 0.08f) : new Color(0.95f, 0.93f, 0.85f);
            var go = Box(l.id, parent, new Vector3(worldXOffset + l.center[0], l.center[1], l.center[2]), new Vector3(0.15f, 0.12f, 0.05f), color);
            go.GetComponent<Renderer>().sharedMaterial = MatEmissive(color);
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
    }

    /// <summary>
    /// Construit la camionnette (poste de piratage mobile) depuis camionnette_unity_spec.json et y
    /// relocalise les 4 objets d'énigme du Support : Ecran_Cameras = écran central du mur d'écrans,
    /// Plan_Electrique / Note_Coffre = deux dossiers de l'étagère, Interrupteur = la baie serveurs.
    /// Retourne le CameraFeedDisplay pour le bouton "Caméra suivante" câblé plus tard dans BuildGame.
    /// </summary>
    static CameraFeedDisplay BuildCamionnette(Transform env, Transform interactables, RenderTexture[] feeds)
    {
        var spec = LoadVehicleSpec();
        const float worldX = 100f;

        var van = new GameObject("Camionnette"); van.transform.SetParent(env, false);

        BuildVehicleBody("Carrosserie", van.transform, spec.body_profile_side, -1.025f, 1.025f, worldX, new Color(0.22f, 0.24f, 0.28f));

        var skip = new HashSet<string> { "ecran_3", "dossier_1", "dossier_2", "baie_serveurs" }; // remplacés par des Interactable ci-dessous
        foreach (var part in spec.parts) BuildVehiclePart(part, van.transform, worldX, skip);

        BuildVehicleDoors(spec.doors, van.transform, worldX);
        BuildVehicleWindows(spec.windows, van.transform, worldX);
        BuildVehicleLights(spec.lights, van.transform, worldX);

        var vanLightGo = new GameObject("Lumiere_Camionnette", typeof(Light));
        vanLightGo.transform.SetParent(van.transform, false);
        vanLightGo.transform.position = new Vector3(worldX, 2.0f, -1f);
        var vanLight = vanLightGo.GetComponent<Light>();
        vanLight.type = LightType.Point; vanLight.color = new Color(0.55f, 0.78f, 0.95f); vanLight.intensity = 1.8f; vanLight.range = 4f;

        // ---- Ecran_Cameras : remplace le part décoratif "ecran_3" (écran central du mur d'écrans) ----
        var ecran3 = spec.FindPart("ecran_3");
        var ecranPos = new Vector3(worldX + ecran3.center[0], ecran3.center[1], ecran3.center[2]);
        var scr = Interactable("Ecran_Cameras", interactables, ecranPos, new Vector3(ecran3.size[0], ecran3.size[1], ecran3.size[2]), new Color(0.15f, 0.55f, 0.65f), 1, "", "Caméras", "cameras");
        var scrRenderer = scr.transform.Find("Visuel").GetComponent<Renderer>();
        var feedDisplay = scr.AddComponent<CameraFeedDisplay>();
        SetRef(feedDisplay, "screenRenderer", scrRenderer);
        SetRefArray(feedDisplay, "feeds", System.Array.ConvertAll(feeds, f => (Object)f));
        var camScreenInspect = new GameObject("InspectPoint");
        camScreenInspect.transform.SetParent(scr.transform, false);
        camScreenInspect.transform.position = ecranPos + new Vector3(0.5f, 0f, 0f);
        camScreenInspect.transform.rotation = Quaternion.Euler(0, -90, 0); // face à l'écran (-X)
        SetRef(scr.GetComponent<InteractableObject>(), "inspectFrom", camScreenInspect.transform);

        // ---- Plan_Electrique : remplace le dossier "dossier_1", décalé devant la face avant de l'étagère
        //      (bloc plein jusqu'à z=-0.05 ; le dossier d'origine du plan était enfoui dedans) ----
        var d1 = spec.FindPart("dossier_1");
        var planPos = new Vector3(worldX + d1.center[0], d1.center[1], 0.05f);
        var plan = Interactable("Plan_Electrique", interactables, planPos, new Vector3(d1.size[0], d1.size[1], d1.size[2]), VehiclePartColor(d1.material), 1, "", "Plan électrique", "plan");
        Label("PLAN\nELECTRIQUE", planPos + new Vector3(0.15f, 0f, 0f), Quaternion.Euler(0, -90, 0), plan.transform, 0.02f);

        // ---- Note_Coffre : remplace le dossier "dossier_2", même correction ----
        var d2 = spec.FindPart("dossier_2");
        var cipPos = new Vector3(worldX + d2.center[0], d2.center[1] + 0.1f, 0.05f);
        var cip = Interactable("Note_Coffre", interactables, cipPos, new Vector3(d2.size[0], d2.size[1], d2.size[2]), VehiclePartColor(d2.material), 1, "", "Note du coffre", "cipher");
        Label("NOTE\nCOFFRE", cipPos + new Vector3(0.15f, 0.05f, 0f), Quaternion.Euler(0, -90, 0), cip.transform, 0.02f);

        // ---- Interrupteur : la baie serveurs fait aussi office de coupe-circuit ----
        var rack = spec.FindPart("baie_serveurs");
        var rackPos = new Vector3(worldX + rack.center[0], rack.center[1], rack.center[2]);
        var pw = Interactable("Interrupteur", interactables, rackPos, new Vector3(rack.size[0], rack.size[1], rack.size[2]), VehiclePartColor(rack.material), 1, "", "Alimentation", "power");
        Label("ALIMENTATION", rackPos + new Vector3(0f, rack.size[1] / 2f + 0.15f, 0f), Quaternion.identity, pw.transform, 0.03f);

        return feedDisplay;
    }

    [MenuItem("Le Casse/Construire les scènes")]
    public static void BuildAll()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        circleSprite = EnsureCircleSprite();
        roundedSprite = EnsureRoundedSprite();
        EnsureLayer("CameraOnly"); // marqueurs visibles seulement par les caméras de surveillance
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

        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        var c = cam.GetComponent<Camera>();
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = ColorVoid;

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
        var mainTitle = MakeText(main.transform, "Title", "LE CASSE", 130, half, new Vector2(0, 250), new Vector2(1400, 220));
        mainTitle.color = ColorAccent; mainTitle.fontStyle = FontStyle.Bold;
        MakeLobbyButton(main.transform, "BoutonRejoindre", "Rejoindre partie", half, new Vector2(0, -60), new Vector2(600, 130), ColorAccent, LobbyButton.Kind.OpenScreen, "join");
        MakeLobbyButton(main.transform, "BoutonCreer", "Créer partie", half, new Vector2(0, -220), new Vector2(600, 130), ColorAccent, LobbyButton.Kind.OpenScreen, "create");
        MakeLobbyButton(main.transform, "BoutonOptions", "Options", half, new Vector2(0, -380), new Vector2(600, 130), ColorNeutral, LobbyButton.Kind.OpenScreen, "options");

        // ===== Écran Rejoindre =====
        var join = new GameObject("Screen_join", typeof(RectTransform));
        join.transform.SetParent(screensRoot.transform, false);
        StretchFull((RectTransform)join.transform);
        MakeBackButton(join.transform);
        var joinTitle = MakeText(join.transform, "Title", "REJOINDRE UNE PARTIE", 70, half, new Vector2(0, 320), new Vector2(1400, 140));
        joinTitle.color = ColorAccent; joinTitle.fontStyle = FontStyle.Bold;
        var joinName = MakeInput(join.transform, "NomJoueur", "Nom du joueur", half, new Vector2(0, 120), new Vector2(700, 110), 20);
        var joinCode = MakeInput(join.transform, "CodeSalle", "Code de la salle", half, new Vector2(0, -20), new Vector2(700, 110), 5);
        MakeLobbyButton(join.transform, "BoutonConfirmerRejoindre", "Rejoindre", half, new Vector2(0, -170), new Vector2(500, 130), ColorAccent, LobbyButton.Kind.ConfirmJoin, "");
        var joinStatus = MakeText(join.transform, "Statut", "", 36, half, new Vector2(0, -330), new Vector2(1400, 100));

        // ===== Écran Créer =====
        var create = new GameObject("Screen_create", typeof(RectTransform));
        create.transform.SetParent(screensRoot.transform, false);
        StretchFull((RectTransform)create.transform);
        MakeBackButton(create.transform);
        var createTitle = MakeText(create.transform, "Title", "CRÉER UNE PARTIE", 70, half, new Vector2(0, 320), new Vector2(1400, 140));
        createTitle.color = ColorAccent; createTitle.fontStyle = FontStyle.Bold;
        var codeLabel = MakeText(create.transform, "CodeLabel", "Code de la salle :", 34, half, new Vector2(0, 190), new Vector2(700, 60));
        codeLabel.color = ColorTextSecondary;
        var codeText = MakeText(create.transform, "Code", "-----", 90, half, new Vector2(0, 90), new Vector2(700, 140));
        codeText.color = ColorAccent; codeText.fontStyle = FontStyle.Bold;
        MakeLobbyButton(create.transform, "BoutonRegenerer", "Regénérer le code", half, new Vector2(0, 0), new Vector2(500, 90), ColorNeutral, LobbyButton.Kind.RegenerateCode, "");
        var createName = MakeInput(create.transform, "NomJoueur", "Nom du joueur", half, new Vector2(0, -110), new Vector2(700, 110), 20);
        MakeLobbyButton(create.transform, "BoutonConfirmerCreer", "Créer la salle", half, new Vector2(0, -250), new Vector2(500, 130), ColorAccent, LobbyButton.Kind.ConfirmCreate, "");
        var createStatus = MakeText(create.transform, "Statut", "", 36, half, new Vector2(0, -380), new Vector2(1400, 100));

        // ===== Écran Options =====
        var options = new GameObject("Screen_options", typeof(RectTransform));
        options.transform.SetParent(screensRoot.transform, false);
        StretchFull((RectTransform)options.transform);
        MakeBackButton(options.transform);
        var optionsTitle = MakeText(options.transform, "Title", "OPTIONS", 70, half, new Vector2(0, 320), new Vector2(1400, 140));
        optionsTitle.color = ColorAccent; optionsTitle.fontStyle = FontStyle.Bold;
        var musicLabel = MakeText(options.transform, "MusicLabel", "Musique", 40, half, new Vector2(-500, 150), new Vector2(400, 60));
        musicLabel.color = ColorTextSecondary; musicLabel.alignment = TextAnchor.MiddleLeft;
        MakeSlider(options.transform, "MusicSlider", half, new Vector2(150, 150), new Vector2(700, 60), VolumeSlider.Target.Music);
        var sfxLabel = MakeText(options.transform, "SfxLabel", "Effets sonores", 40, half, new Vector2(-500, 30), new Vector2(400, 60));
        sfxLabel.color = ColorTextSecondary; sfxLabel.alignment = TextAnchor.MiddleLeft;
        MakeSlider(options.transform, "SfxSlider", half, new Vector2(150, 30), new Vector2(700, 60), VolumeSlider.Target.Sfx);
        var muteLabel = MakeText(options.transform, "MuteLabel", "Muet", 40, half, new Vector2(-500, -90), new Vector2(400, 60));
        muteLabel.color = ColorTextSecondary; muteLabel.alignment = TextAnchor.MiddleLeft;
        MakeToggle(options.transform, "MuteToggle", half, new Vector2(150, -90));
        MakeLobbyButton(options.transform, "BoutonTestLocal", "Mode test local (sans réseau)", half, new Vector2(0, -320), new Vector2(700, 100), ColorNeutral, LobbyButton.Kind.PlayLocal, "");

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

        // Lumière + ambiance
        var lightGo = new GameObject("Directional Light", typeof(Light));
        var dirLight = lightGo.GetComponent<Light>();
        dirLight.type = LightType.Directional;
        dirLight.color = new Color(1f, 0.93f, 0.80f); // lumière chaude
        dirLight.intensity = 0.85f;
        lightGo.transform.rotation = Quaternion.Euler(50, -30, 0);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = ColorVoid;
        RenderSettings.fogStartDistance = 34f; // la banque fait jusqu'à ~36 m de diagonale (emprise 30x20)
        RenderSettings.fogEndDistance = 58f; // s'estompe juste avant le far clip des caméras (60 m)
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.21f, 0.24f);

        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var env = new GameObject("Environment");
        var interactables = new GameObject("Interactables");
        int camOnlyLayer = LayerMask.NameToLayer("CameraOnly");

        // ================= BANQUE (Joueur A) — agence bancaire sur 2 niveaux, générée depuis banque_unity_spec.json =================
        var feeds = BuildBanque(env.transform, interactables.transform, camOnlyLayer, out Vector3 spawnPoint);

        // ================= CAMIONNETTE (Joueur B) — à 100 m sur X, générée depuis camionnette_unity_spec.json =================
        var feedDisplay = BuildCamionnette(env.transform, interactables.transform, feeds);

        // ================= RIG A : Infiltré =================
        var rigA = new GameObject("RigInfiltre", typeof(CharacterController));
        rigA.transform.position = spawnPoint;
        var cc = rigA.GetComponent<CharacterController>();
        cc.height = 1.8f; cc.center = new Vector3(0, 0.9f, 0); cc.radius = 0.3f;
        var pivotA = new GameObject("CameraPivot"); pivotA.transform.SetParent(rigA.transform, false);
        pivotA.transform.localPosition = new Vector3(0, 1.6f, 0);
        var camA = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
        camA.transform.SetParent(pivotA.transform, false);
        camA.tag = "MainCamera";
        var camAComp = camA.GetComponent<Camera>();
        camAComp.farClipPlane = 60f; // les salles sont à 100 m l'une de l'autre : on ne doit pas voir l'autre depuis ici
        if (camOnlyLayer >= 0) camAComp.cullingMask = ~(1 << camOnlyLayer); // ne voit pas les marqueurs réservés aux caméras de surveillance
        camAComp.clearFlags = CameraClearFlags.SolidColor;
        camAComp.backgroundColor = ColorVoid; // se fond avec le brouillard au-delà du far clip
        var fps = rigA.AddComponent<FirstPersonPlayerController>();
        var xhair = rigA.AddComponent<CrosshairInteractor>();

        var hudA = MakeCanvas("HUD_Infiltre", rigA.transform, 10);
        var joyBg = MakeImage(hudA.transform, "Joystick", new Color(1, 1, 1, 0.12f), new Vector2(0, 0), new Vector2(300, 300), new Vector2(360, 360), true);
        joyBg.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var joyHandle = MakeImage(joyBg, "Handle", new Color(ColorAccent.r, ColorAccent.g, ColorAccent.b, 0.85f), half, Vector2.zero, new Vector2(140, 140), false);
        joyHandle.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var joy = joyBg.gameObject.AddComponent<VirtualJoystick>();
        SetRef(joy, "background", joyBg); SetRef(joy, "handle", joyHandle);
        var reticule = MakeImage(hudA.transform, "Reticule", ColorAccent, half, Vector2.zero, new Vector2(12, 12), false);
        reticule.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var interactBtn = MakeButton(hudA.transform, "BoutonInteragir", "Interagir", new Vector2(1, 0), new Vector2(-260, 260), new Vector2(340, 150), ColorAccent, PuzzleButton.Kind.Close, 0);
        Object.DestroyImmediate(interactBtn.GetComponent<PuzzleButton>());
        var interactLabel = interactBtn.transform.Find("Label").GetComponent<Text>();

        SetRef(fps, "joystick", joy); SetRef(fps, "cameraPivot", pivotA.transform);
        SetRef(xhair, "playerCamera", camA.GetComponent<Camera>());
        SetRef(xhair, "interactButton", interactBtn.GetComponent<Button>());
        SetRef(xhair, "interactLabel", interactLabel);

        // Panneaux de A
        var pWire = MakePanel(hudA.transform, "wire", "BOÎTIER ÉLECTRIQUE");
        MakeLive(pWire.transform, "LCD", LiveText.Source.WireCode, "ÉCRAN LCD :\nERREUR {0}\n\nDécrivez le code à votre partenaire.\nIl a le plan : il vous dit quel fil couper.", 46, half, new Vector2(0, 200), new Vector2(1500, 400));
        MakeButton(pWire.transform, "Rouge", "Fil ROUGE", half, new Vector2(-420, -160), new Vector2(360, 170), new Color(0.72f, 0.16f, 0.14f), PuzzleButton.Kind.CutWire, 0);
        MakeButton(pWire.transform, "Bleu", "Fil BLEU", half, new Vector2(0, -160), new Vector2(360, 170), new Color(0.15f, 0.3f, 0.8f), PuzzleButton.Kind.CutWire, 1);
        MakeButton(pWire.transform, "Vert", "Fil VERT", half, new Vector2(420, -160), new Vector2(360, 170), new Color(0.15f, 0.6f, 0.2f), PuzzleButton.Kind.CutWire, 2);

        var pSafe = MakePanel(hudA.transform, "safe", "COFFRE-FORT");
        MakeText(pSafe.transform, "Aide", "Entrez les 3 symboles dans l'ordre.\nVotre partenaire a la séquence.", 42, half, new Vector2(0, 300), new Vector2(1500, 160));
        MakeLive(pSafe.transform, "Entree", LiveText.Source.SafeEntry, "{0}", 56, half, new Vector2(0, 150), new Vector2(1500, 100));
        for (int s = 1; s <= 4; s++)
            MakeButton(pSafe.transform, "Sym" + s, PuzzleManager.SymbolNames[s], half, new Vector2(-600 + (s - 1) * 400, -40), new Vector2(360, 170), ColorNeutral, PuzzleButton.Kind.SafeSymbol, s);
        MakeButton(pSafe.transform, "Effacer", "Effacer", half, new Vector2(0, -260), new Vector2(360, 120), ColorDanger, PuzzleButton.Kind.SafeClear, 0);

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
        rigB.transform.position = new Vector3(100f - 0.3f, 1.05f, -1.2f); // assis face à ecran_3 (même hauteur/profondeur)
        rigB.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // face aux écrans (-X)
        var camB = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
        camB.transform.SetParent(rigB.transform, false);
        camB.tag = "MainCamera";
        var camBComp = camB.GetComponent<Camera>();
        camBComp.farClipPlane = 60f; // idem : ne pas voir la banque depuis la camionnette
        camBComp.clearFlags = CameraClearFlags.SolidColor;
        camBComp.backgroundColor = ColorVoid;
        var look = rigB.AddComponent<VanLookController>();
        SetRef(look, "vanCamera", camB.GetComponent<Camera>());

        var hudB = MakeCanvas("HUD_Support", rigB.transform, 10);
        var aide = MakeText(hudB.transform, "Aide", "Glissez pour tourner la tête — touchez un objet pour l'examiner", 32, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1500, 60));
        aide.color = ColorTextSecondary;

        // Pas de panneau plein écran ici : on inspecte l'écran en vrai (via inspectFrom sur Ecran_Cameras),
        // juste deux petits boutons flottants pour changer d'angle et sortir, sans cacher la vue.
        var pCam = new GameObject("Panel_cameras", typeof(RectTransform));
        pCam.transform.SetParent(hudB.transform, false);
        StretchFull((RectTransform)pCam.transform);
        pCam.SetActive(false);

        var camSwitchBtn = MakeButtonBase(pCam.transform, "BoutonCameraSuivante", "Caméra suivante", new Vector2(0.5f, 0), new Vector2(-260, 110), new Vector2(440, 110), ColorInfo);
        var camSwitchComp = camSwitchBtn.AddComponent<CameraFeedButton>();
        camSwitchComp.display = feedDisplay;
        MakeButton(pCam.transform, "BoutonQuitter", "Quitter", new Vector2(0.5f, 0), new Vector2(260, 110), new Vector2(300, 110), ColorNeutral, PuzzleButton.Kind.Close, 0);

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

        // Partagé entre les deux rôles (et non un par rig) pour rester correct même en test local
        // avec Changer de rôle : détermine la caméra/les comportements à figer selon le rôle actuel.
        var inspectionGo = new GameObject("InspectionController"); inspectionGo.transform.SetParent(managersGame.transform, false);
        var inspection = inspectionGo.AddComponent<InspectionController>();
        SetRef(inspection, "infiltreCamera", camA.transform);
        SetRefArray(inspection, "infiltreDisable", new Object[] { fps, xhair });
        SetRef(inspection, "supportCamera", camB.transform);
        SetRefArray(inspection, "supportDisable", new Object[] { look });

        // ================= UI partagée =================
        var ui = MakeCanvas("UI_Partage", null, 20);
        var chrono = MakeLive(ui.transform, "Chrono", LiveText.Source.Timer, "{0}", 80, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(500, 110));
        chrono.GetComponent<Text>().color = ColorAccent; chrono.GetComponent<Text>().fontStyle = FontStyle.Bold;
        var toast = MakeLive(ui.transform, "Toast", LiveText.Source.Toast, "{0}", 48, new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(1500, 100));
        toast.GetComponent<Text>().color = new Color(1f, 0.82f, 0.35f);
        toast.GetComponent<Text>().fontStyle = FontStyle.Bold;
        MakeButton(ui.transform, "ChangerRole", "Changer de rôle", new Vector2(0, 1), new Vector2(220, -70), new Vector2(380, 100), ColorInfo, PuzzleButton.Kind.SwitchRole, 0);
        AddChatUI(ui.transform); // sur UI_Partage (ordre de tri 20) : reste au-dessus des panneaux d'énigme des HUD (10)

        var endPanel = MakePanel(ui.transform, "fin", "");
        Object.DestroyImmediate(endPanel.transform.Find("Fermer").gameObject);
        var endText = MakeText(endPanel.transform, "Resultat", "", 80, half, new Vector2(0, 100), new Vector2(1600, 400));
        endText.color = ColorAccent; endText.fontStyle = FontStyle.Bold;
        MakeButton(endPanel.transform, "RetourLobby", "Retour au lobby", half, new Vector2(0, -200), new Vector2(600, 150), ColorAccent, PuzzleButton.Kind.Restart, 0);
        var end = ui.gameObject.AddComponent<EndScreen>();
        end.panel = endPanel; end.label = endText;

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Game.unity");
    }
}
