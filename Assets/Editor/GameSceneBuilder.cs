using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.Events;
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
    static Material textMaterial;
    static Sprite circleSprite;
    static Sprite roundedSprite;
    // Menu (lobby), chat et joystick
    static Sprite strokeSprite;
    static Sprite glowSprite;
    static Sprite ringSprite;
    static Sprite vignetteSprite;
    static Texture2D gridTexture;
    static Font displayFont; // Orbitron : titres et gros boutons, ton "jeu"
    static Font bodyFont;
    static Font bodyBoldFont;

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
    /// stroke > 0 : seulement le contour (liseré), de cette épaisseur en pixels.
    /// </summary>
    static Sprite EnsureRoundedSprite(string path = "Assets/Generated/rounded.png", float stroke = 0f)
    {
        const int size = 128;
        const float radius = 26f;
        const float border = 34f; // zone protégée du 9-slice (coins non déformés)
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
                if (stroke > 0f) alpha *= Mathf.Clamp01(dist + stroke + 0.5f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        SaveGenerated(path, size, pixels, TextureImporterType.Sprite, TextureWrapMode.Clamp, border);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Halo radial blanc (opaque au centre, transparent au bord) : lueurs, faisceaux laser étirés.</summary>
    static Sprite EnsureGlowSprite()
    {
        const string path = "Assets/Generated/glow.png";
        const int size = 128;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                float a = Mathf.Clamp01(1f - d);
                pixels[y * size + x] = new Color(1f, 1f, 1f, a * a);
            }
        SaveGenerated(path, size, pixels, TextureImporterType.Sprite, TextureWrapMode.Clamp, 0f);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Anneau fin antialiasé (contour du joystick, cerclage de la poignée).</summary>
    static Sprite EnsureRingSprite()
    {
        const string path = "Assets/Generated/ring.png";
        const int size = 256;
        const float radius = 124f, width = 6f;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f));
                float a = Mathf.Clamp01(width / 2f + 0.5f - Mathf.Abs(d - (radius - width / 2f)));
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        SaveGenerated(path, size, pixels, TextureImporterType.Sprite, TextureWrapMode.Clamp, 0f);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Vignette : transparente au centre, sombre sur les bords, pour concentrer le regard sur le menu.</summary>
    static Sprite EnsureVignetteSprite()
    {
        const string path = "Assets/Generated/vignette.png";
        const int size = 256;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.35f, d)));
            }
        SaveGenerated(path, size, pixels, TextureImporterType.Sprite, TextureWrapMode.Clamp, 0f);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>Tuile de quadrillage façon plan d'architecte (répétable), pour le fond du menu.</summary>
    static Texture2D EnsureGridTexture()
    {
        const string path = "Assets/Generated/grid.png";
        const int size = 128;
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool major = x < 2 || y < 2;                                  // trait principal
                bool minor = (x % 32 == 0 || y % 32 == 0);                     // sous-division
                bool cross = (x == 64 && y > 58 && y < 70) || (y == 64 && x > 58 && x < 70); // repère central
                float a = major ? 1f : (cross ? 0.8f : (minor ? 0.35f : 0f));
                pixels[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        SaveGenerated(path, size, pixels, TextureImporterType.Default, TextureWrapMode.Repeat, 0f);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// <summary>
    /// Écrit des pixels générés en PNG dans Assets/Generated et règle l'import. Un vrai asset est
    /// nécessaire : une texture purement en mémoire ne survit pas à la sauvegarde de la scène.
    /// </summary>
    static void SaveGenerated(string path, int size, Color[] pixels, TextureImporterType type, TextureWrapMode wrap, float border)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Generated"))
            AssetDatabase.CreateFolder("Assets", "Generated");

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = type;
        if (type == TextureImporterType.Sprite) importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = wrap;
        importer.spriteBorder = new Vector4(border, border, border, border);
        importer.SaveAndReimport();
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
        go.AddComponent<UiPressScale>(); // le bouton s'enfonce sous le doigt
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

    static TextMesh Label(string text, Vector3 pos, Quaternion rot, Transform parent, float charSize)
    {
        var go = new GameObject("Label_" + text.Replace("\n", " "), typeof(TextMesh));
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = rot;
        var tm = go.GetComponent<TextMesh>();
        tm.text = text; tm.font = font; tm.fontSize = 100; tm.characterSize = charSize;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = ColorTextPrimary;
        go.GetComponent<MeshRenderer>().sharedMaterial = textMaterial;
        return tm;
    }

    /// <summary>Matériau de texte 3D testé en profondeur (shader LeCasse/Text3D), sauvegardé en asset.</summary>
    static Material EnsureTextMaterial()
    {
        const string path = "Assets/Generated/Text3D.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("LeCasse/Text3D"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.mainTexture = font.material.mainTexture;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void SetStr(Object o, string f, string v) { var so = new SerializedObject(o); so.FindProperty(f).stringValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void SetEnum(Object o, string f, int v) { var so = new SerializedObject(o); so.FindProperty(f).enumValueIndex = v; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void SetFloat(Object o, string f, float v) { var so = new SerializedObject(o); so.FindProperty(f).floatValue = v; so.ApplyModifiedPropertiesWithoutUndo(); }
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

    /// <summary>Pavé numérique 3 x 4 avec son afficheur (digicode, ordinateur), sur un panneau plein écran.</summary>
    static KeypadPanel MakeKeypad(Transform panel, KeypadPanel.Target target, Vector2 center)
    {
        var half = new Vector2(0.5f, 0.5f);
        var pad = panel.gameObject.AddComponent<KeypadPanel>();
        pad.target = target;
        MakeImage(panel, "Ecran", new Color(0.04f, 0.07f, 0.05f), half, center + new Vector2(0, 205), new Vector2(480, 84), false);
        pad.display = MakeText(panel, "Saisie", "", 48, half, center + new Vector2(0, 205), new Vector2(480, 84));
        pad.display.color = new Color(0.3f, 1f, 0.45f);
        string[] keys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "C", "0", "OK" };
        for (int i = 0; i < keys.Length; i++)
        {
            var pos = center + new Vector2((i % 3 - 1) * 170, 115 - (i / 3) * 98);
            var kind = keys[i] == "C" ? PuzzleButton.Kind.KeyClear : keys[i] == "OK" ? PuzzleButton.Kind.KeyValidate : PuzzleButton.Kind.KeyDigit;
            var color = kind == PuzzleButton.Kind.KeyValidate ? ColorAccent : kind == PuzzleButton.Kind.KeyClear ? ColorDanger : ColorNeutral;
            MakeButton(panel, "Touche_" + keys[i], keys[i], half, pos, new Vector2(150, 86), color, kind, kind == PuzzleButton.Kind.KeyDigit ? int.Parse(keys[i]) : 0);
        }
        return pad;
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
        var toggle = MakeButtonBase(hud, "BoutonChat", "CHAT", new Vector2(1, 0), new Vector2(-60 - 120, 40 + 50), new Vector2(240, 100), ColorInfo);
        RestyleLabel(toggle, displayFont, 30);
        AddDropShadow(toggle);

        // Même langage visuel que le lobby : carte sombre arrondie, liseré, ombre portée.
        var panel = MakeCard(hud, "ChatPanel", new Vector2(1, 0), new Vector2(-60 - 450, 160 + 300), new Vector2(900, 600), ColorCard, ColorStroke, true);
        var panelGo = panel.gameObject;
        panelGo.GetComponent<UnityEngine.UI.Image>().raycastTarget = true; // les touchers ne traversent pas le panneau
        panelGo.SetActive(false);

        MakeLabel(panel, "Titre", "CHAT", displayFont, 40, ColorAccent, TextAnchor.MiddleLeft, half, new Vector2(-180, 250), new Vector2(480, 60));
        var dot = MakeImage(panel, "Voyant", ColorInfoLight, half, new Vector2(-276, 250), new Vector2(14, 14), false);
        dot.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var dotFx = dot.gameObject.AddComponent<LobbyFx>();
        dotFx.mode = LobbyFx.Mode.Pulse; dotFx.amount = new Vector2(0.3f, 1f); dotFx.period = 1.6f;
        MakeLabel(panel, "Canal", "Canal sécurisé", bodyBoldFont, 24, ColorInfoLight, TextAnchor.MiddleLeft, half, new Vector2(-110, 250), new Vector2(300, 40));
        var close = MakeButtonBase(panel, "BoutonFermer", "X", half, new Vector2(385, 250), new Vector2(80, 80), ColorNeutral);
        RestyleLabel(close, displayFont, 30);
        close.AddComponent<PanelToggle>().panel = panelGo;
        MakeImage(panel, "Separateur", ColorStroke, half, new Vector2(0, 200), new Vector2(840, 2), false);

        var history = MakeCard(panel, "Historique_Fond", half, new Vector2(0, 25), new Vector2(840, 320), new Color(0f, 0f, 0f, 0.30f), ColorStroke, false);
        var view = MakeLabel(history, "Historique", "", bodyFont, 28, ColorTextPrimary, TextAnchor.LowerLeft, half, Vector2.zero, new Vector2(790, 290));
        var chatView = view.gameObject.AddComponent<ChatView>();
        var cv = new SerializedObject(chatView);
        cv.FindProperty("visibleLines").intValue = 7;
        cv.FindProperty("senderColor").stringValue = "#" + ColorUtility.ToHtmlStringRGB(ColorInfoLight);
        cv.FindProperty("emptyText").stringValue = "<color=#" + ColorUtility.ToHtmlStringRGB(ColorTextSecondary) + ">Aucun message. Coordonnez-vous ici avec votre partenaire.</color>";
        cv.ApplyModifiedPropertiesWithoutUndo();

        var input = MakeInput(panel, "Champ", "Message...", half, new Vector2(-130, -225), new Vector2(580, 96), 120);
        input.image.color = ColorFieldDark;
        input.textComponent.font = bodyFont; input.textComponent.fontSize = 32;
        ((Text)input.placeholder).font = bodyFont; ((Text)input.placeholder).fontSize = 32;
        AddStroke((RectTransform)input.transform, ColorStroke);

        var sendBtn = MakeButtonBase(panel, "BoutonEnvoyer", "ENVOYER", half, new Vector2(300, -225), new Vector2(240, 96), ColorInfo);
        RestyleLabel(sendBtn, displayFont, 24);
        var sendComp = sendBtn.AddComponent<ChatSendButton>();
        sendComp.input = input;

        var pt = toggle.AddComponent<PanelToggle>();
        pt.panel = panelGo;

        // Pastille "messages non lus" sur le coin du bouton.
        var badge = MakeImage(toggle.transform, "NonLus", ColorDanger, new Vector2(1, 1), new Vector2(-8, -8), new Vector2(48, 48), false);
        badge.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var badgeCount = MakeLabel(badge, "Nombre", "1", bodyBoldFont, 24, Color.white, TextAnchor.MiddleCenter, half, Vector2.zero, new Vector2(48, 48));
        var unread = toggle.AddComponent<ChatUnreadBadge>();
        unread.chatPanel = panelGo; unread.badge = badge.gameObject; unread.countText = badgeCount;
        badge.gameObject.SetActive(false);
    }

    /// <summary>
    /// Joystick de déplacement : socle sombre cerclé avec 4 repères de direction, poignée dorée avec halo.
    /// Le CanvasGroup le rend discret au repos ; VirtualJoystick l'allume sous le doigt.
    /// </summary>
    static VirtualJoystick MakeJoystick(Transform hud)
    {
        var half = new Vector2(0.5f, 0.5f);
        var joyBg = MakeImage(hud, "Joystick", new Color(0f, 0f, 0f, 0.35f), Vector2.zero, new Vector2(300, 300), new Vector2(360, 360), true);
        joyBg.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var group = joyBg.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0.6f;
        MakeImage(joyBg, "Anneau", new Color(1f, 1f, 1f, 0.28f), half, Vector2.zero, new Vector2(360, 360), false)
            .GetComponent<UnityEngine.UI.Image>().sprite = ringSprite;
        MakeImage(joyBg, "AnneauInterieur", new Color(1f, 1f, 1f, 0.08f), half, Vector2.zero, new Vector2(200, 200), false)
            .GetComponent<UnityEngine.UI.Image>().sprite = ringSprite;
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 90f;
            var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
            var arrow = MakeLabel(joyBg, "Repere", ">", displayFont, 34, new Color(1f, 1f, 1f, 0.45f), TextAnchor.MiddleCenter, half, dir * 145f, new Vector2(50, 50));
            arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        // La poignée est un conteneur : halo + disque + cerclage bougent ensemble.
        var handle = new GameObject("Handle", typeof(RectTransform));
        handle.transform.SetParent(joyBg, false);
        var hrt = (RectTransform)handle.transform;
        hrt.anchorMin = hrt.anchorMax = half; hrt.sizeDelta = new Vector2(150, 150);
        MakeImage(hrt, "Halo", new Color(ColorAccent.r, ColorAccent.g, ColorAccent.b, 0.35f), half, Vector2.zero, new Vector2(300, 300), false)
            .GetComponent<UnityEngine.UI.Image>().sprite = glowSprite;
        var disc = MakeImage(hrt, "Disque", ColorAccent, half, Vector2.zero, new Vector2(150, 150), false);
        disc.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        AddDropShadow(disc.gameObject);
        MakeImage(hrt, "Cerclage", new Color(ColorOnAccent.r, ColorOnAccent.g, ColorOnAccent.b, 0.35f), half, Vector2.zero, new Vector2(100, 100), false)
            .GetComponent<UnityEngine.UI.Image>().sprite = ringSprite;

        var joy = joyBg.gameObject.AddComponent<VirtualJoystick>();
        SetRef(joy, "background", joyBg); SetRef(joy, "handle", hrt); SetRef(joy, "fade", group);
        return joy;
    }

    // ========================================================================================
    // ===== BANQUE : carte complète modélisée sous Blender (Assets/Resources/carte_complete_enigmes.glb) =====
    // ========================================================================================

    const string MapModelPath = "Assets/Resources/carte_complete_enigmes.glb";

    // Aides de modélisation Blender à ne pas afficher : volumes de brouillard (dont une boîte de 900 m autour de la ville),
    // modèles de fenêtres pour Geometry Nodes posés à l'origine, personnages.
    static bool IsMapHelper(string n) =>
        n.StartsWith("Brume_") || n.StartsWith("Brouillard_") || n.StartsWith("GN_") ||
        n.StartsWith("Perso_") || n.StartsWith("Mini_") || n.StartsWith("Mini Simple");

    // Sols extérieurs (rue, trottoirs, pelouses) : à masquer s'ils traversent l'intérieur de la banque (voir BuildBanque).
    static readonly string[] MapExteriorGround = { "Sol_Environnement", "Chaussee_", "Trottoir_", "Pelouse_", "Bordure_" };

    // Couleurs des matériaux procéduraux, extraites du .blend par Outils/extraire_couleurs_blend.py (à relancer après
    // une modification des matériaux sous Blender).
    const string MapColorsPath = "Assets/Editor/carte_couleurs.json";

    [System.Serializable] class MapColor { public string nom; public float[] couleur; public float metallique = -1f, rugosite = -1f; }
    [System.Serializable] class MapColors { public MapColor[] materiaux; }

    /// <summary>
    /// Les matériaux procéduraux de Blender (bruits, rampes…) arrivent blancs : l'export glTF ne sait pas les traduire.
    /// Les remplace par des copies teintées de leur couleur moyenne, sauvées dans Assets/Generated/Carte.
    /// </summary>
    static void ApplyMapColors(Transform bank)
    {
        if (!File.Exists(MapColorsPath)) { Debug.LogWarning("[GameSceneBuilder] " + MapColorsPath + " absent : matériaux procéduraux laissés blancs."); return; }
        var byName = new Dictionary<string, MapColor>();
        foreach (var c in JsonUtility.FromJson<MapColors>(File.ReadAllText(MapColorsPath)).materiaux) byName[c.nom] = c;
        const string dir = "Assets/Generated/Carte";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Generated", "Carte");

        var copies = new Dictionary<Material, Material>();
        foreach (var r in bank.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null || !byName.TryGetValue(mats[i].name, out var c)) continue;
                if (!copies.TryGetValue(mats[i], out var copy)) copies[mats[i]] = copy = ColoredCopy(mats[i], c, dir);
                mats[i] = copy;
                changed = true;
            }
            if (changed) r.sharedMaterials = mats;
        }
        AssetDatabase.SaveAssets();
    }

    static Material ColoredCopy(Material source, MapColor c, string dir)
    {
        string path = dir + "/" + string.Join("_", source.name.Split(Path.GetInvalidFileNameChars())) + ".mat";
        var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (copy == null) { copy = new Material(source); AssetDatabase.CreateAsset(copy, path); }
        else { copy.shader = source.shader; copy.CopyPropertiesFromMaterial(source); }

        var color = new Color(c.couleur[0], c.couleur[1], c.couleur[2], 1f); // sRGB
        foreach (var p in new[] { "baseColorFactor", "_BaseColor", "_Color" })
            if (copy.HasProperty(p)) copy.SetColor(p, color);
        if (c.metallique >= 0f)
            foreach (var p in new[] { "metallicFactor", "_Metallic" })
                if (copy.HasProperty(p)) copy.SetFloat(p, c.metallique);
        if (c.rugosite >= 0f)
        {
            if (copy.HasProperty("roughnessFactor")) copy.SetFloat("roughnessFactor", c.rugosite);
            if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", 1f - c.rugosite);
        }
        EditorUtility.SetDirty(copy);
        return copy;
    }

    /// <summary>Maillage de collision (COL_ statique, COLB_ ascenseur) ou sous-maillage de l'un d'eux.</summary>
    static bool IsCollisionMesh(Transform t, Transform root)
    {
        for (; t != null && t != root; t = t.parent)
            if (t.name.StartsWith("COL_") || t.name.StartsWith("COLB_")) return true;
        return false;
    }

    // Dalles exportées pleines alors qu'elles devraient être percées (Booléens non appliqués à l'export ?) : la chaussée
    // de la ville passe sous toute la banque et, avec le plafond du sous-sol, bouche la trémie de l'escalier.
    static readonly string[] MapSolidSlabs = { "Sol_Ville_Chaussee", "COL_Sol_Chaussee", "COL_Plafond_SS_02" };

    // Objets traversables : le seau du local technique du sous-sol est posé dans l'embrasure de sa porte.
    // COL_Diamant_Socle monte à 1,30 m et enferme le diamant (socle visible : 1,04 m) : remplacé par une boîte du socle.
    static readonly string[] BankNoCollider = { "Technique_Seau", "Diamant_Socle" };

    /// <summary>
    /// Si la dalle bouche la trémie (rayon vertical en <paramref name="wellProbe"/>), la remplace par 4 bandes qui n'en
    /// gardent que la partie hors de l'emprise de la banque. Sans effet une fois la dalle correctement percée sous Blender.
    /// </summary>
    static void CutSlabAroundBank(GameObject slab, Bounds footprint, Vector3 wellProbe)
    {
        var mc = slab.GetComponent<MeshCollider>();
        bool temp = mc == null;
        if (temp) { mc = slab.AddComponent<MeshCollider>(); mc.sharedMesh = slab.GetComponent<MeshFilter>().sharedMesh; }
        Physics.SyncTransforms();
        bool blocks = mc.Raycast(new Ray(wellProbe, Vector3.down), out _, 1.5f);
        var b = mc.bounds;
        if (temp) Object.DestroyImmediate(mc);
        if (!blocks) return;

        var renderer = slab.GetComponent<MeshRenderer>();
        float x0 = Mathf.Max(footprint.min.x, b.min.x), x1 = Mathf.Min(footprint.max.x, b.max.x);
        float z0 = Mathf.Max(footprint.min.z, b.min.z), z1 = Mathf.Min(footprint.max.z, b.max.z);
        void Strip(string side, float ax, float bx, float az, float bz)
        {
            if (bx - ax < 0.01f || bz - az < 0.01f) return;
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
            s.name = slab.name + "_" + side;
            s.transform.SetParent(slab.transform.parent, false);
            s.transform.position = new Vector3((ax + bx) / 2f, b.center.y, (az + bz) / 2f);
            s.transform.localScale = new Vector3(bx - ax, b.size.y, bz - az);
            if (renderer != null) { s.GetComponent<Renderer>().sharedMaterial = renderer.sharedMaterial; Object.DestroyImmediate(s.GetComponent<Collider>()); }
            else Object.DestroyImmediate(s.GetComponent<MeshRenderer>()); // dalle de collision : invisible
        }
        Strip("Sud", b.min.x, b.max.x, b.min.z, z0);
        Strip("Nord", b.min.x, b.max.x, z1, b.max.z);
        Strip("Ouest", b.min.x, x0, z0, z1);
        Strip("Est", x1, b.max.x, z0, z1);
        slab.SetActive(false);
    }

    // Sièges traversables : autour des tables, ils ne laissaient pas la place de passer.
    static bool IsBankSeat(string n) => n.Contains("Chaise") || n.Contains("Tabouret") || n.Contains("Fauteuil") || n.Contains("Pouf");

    // Portes dont le sens d'ouverture est imposé (vers le sol de la pièce indiquée) :
    // - porte blindée vers le couloir du sous-sol (la grille de jour, juste derrière, s'ouvre dans la chambre forte) ;
    // - portes de la cage d'escalier : jamais dans la cage, où le battant barrerait la volée.
    static readonly (string door, string floor)[] BankDoorSwing =
    {
        ("Porte_Chambre_Forte_Battant", "Sol_Couloir_SousSol"), ("Porte_Chambre_Forte_Grille_Jour", "Sol_Chambre_Forte"),
        ("Porte_Escalier_Battant", "Sol_Couloir"), ("Porte_Escalier_SousSol_Battant", "Sol_Hall_SousSol"),
    };

    // Battants (Porte_X_Battant, Porte_X_Battant_G/D) et grille de jour ; pas les huisseries, seuils, lecteurs de badge.
    static bool IsBankDoor(string n) =>
        n.StartsWith("Porte_") && !n.StartsWith("Porte_Entree") && (n.Contains("_Battant") || n.EndsWith("_Grille_Jour"));

    /// <summary>Bornes de l'huisserie (ou du dormant) d'un battant, s'il y en a une.</summary>
    static Bounds? DoorFrameBounds(Transform bank, string door)
    {
        int i = door.IndexOf("_Battant");
        string stem = i >= 0 ? door.Substring(0, i) : door.Replace("_Grille_Jour", "");
        foreach (var suffix in new[] { "_Huisserie", "_Dormant" })
        {
            var frame = bank.Find(stem + suffix);
            if (frame != null) return PartBounds(bank, frame.name);
        }
        return null;
    }

    static Bounds LeafBounds(GameObject door)
    {
        var rs = door.GetComponentsInChildren<Renderer>();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static Vector3 SnapHorizontal(Vector3 v) =>
        Mathf.Abs(v.x) >= Mathf.Abs(v.z) ? new Vector3(Mathf.Sign(v.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(v.z));

    /// <summary>
    /// Porte à charnière : le pivot du modèle est sur la charnière, la porte pivote de 90° à chaque interaction.
    /// Elle s'ouvre du côté le plus dégagé (la pièce plutôt que le couloir) pour que le battant ouvert ne barre pas
    /// un passage étroit. Nécessite les colliders des murs et de toutes les portes fermées (voir CloseDoor), sinon
    /// la sonde traverse l'embrasure d'en face et prend un couloir pour une pièce.
    /// </summary>
    static void CloseDoor(GameObject door, Bounds? frame = null)
    {
        // Plusieurs battants sont modélisés entrouverts : on les referme dans le plan de leur huisserie (même axe fin,
        // centre au plus près), sinon on arrondit simplement au quart de tour.
        var e = door.transform.localEulerAngles;
        float closed = Mathf.Round(e.y / 90f) * 90f;
        if (frame.HasValue)
        {
            var f = frame.Value;
            bool frameThinX = f.size.x < f.size.z;
            float best = float.PositiveInfinity;
            for (int k = 0; k < 4; k++)
            {
                door.transform.localEulerAngles = new Vector3(e.x, k * 90f, e.z);
                var leaf = LeafBounds(door);
                var d = leaf.center - f.center;
                float score = Mathf.Abs(d.x) + Mathf.Abs(d.z) + ((leaf.size.x < leaf.size.z) == frameThinX ? 0f : 10f);
                if (score < best) { best = score; closed = k * 90f; }
            }
        }
        door.transform.localEulerAngles = new Vector3(e.x, closed, e.z);
        door.AddComponent<BoxCollider>(); // s'ajuste au mesh et suit la rotation de la porte
    }

    /// <param name="opensToward">Force le battant à s'ouvrir vers ce point plutôt que vers le côté le plus dégagé.</param>
    static void MakeDoor(GameObject door, Vector3? opensToward = null)
    {
        var t = door.transform;
        var e = t.localEulerAngles;
        float closed = e.y;
        Bounds Leaf()
        {
            var rs = door.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
        t.localEulerAngles = new Vector3(e.x, closed, e.z);
        var shut = Leaf();
        var wallNormal = shut.size.x < shut.size.z ? Vector3.right : Vector3.forward;
        var origin = new Vector3(shut.center.x, shut.min.y + 1f, shut.center.z);
        float open = closed - 90f, bestScore = float.NegativeInfinity;
        foreach (float candidate in new[] { closed + 90f, closed - 90f })
        {
            t.localEulerAngles = new Vector3(e.x, candidate, e.z);
            var leaf = Leaf().center;
            var side = wallNormal * Mathf.Sign(Vector3.Dot(leaf - shut.center, wallNormal));
            float score = opensToward.HasValue ? -Vector3.Distance(leaf, opensToward.Value)
                : Physics.Raycast(origin, side, out RaycastHit hit, 4f) ? hit.distance : 4f;
            if (score > bestScore) { bestScore = score; open = candidate; }
        }
        t.localEulerAngles = new Vector3(e.x, closed, e.z); // fermée au départ

        var d = door.AddComponent<Door>();
        SetFloat(d, "closedYaw", closed);
        SetFloat(d, "openYaw", open);
        SetZoomZone(door, "Porte", "");
        UnityEventTools.AddPersistentListener(door.GetComponent<InteractableObject>().onInteracted, d.Toggle);
    }

    /// <summary>Rend cliquables les éléments d'un meuble d'énigme, avec un point de vue d'inspection commun facultatif.</summary>
    static void MakePuzzleParts(Transform bank, string display, string panelId, Transform focus, Transform inspectFrom, params string[] parts)
    {
        foreach (var n in parts)
        {
            var go = FindPart(bank, n).gameObject;
            // Pas de COL_ sur les meubles d'énigme : collider ajouté pour les viser (et ne pas les traverser).
            if (go.GetComponent<Collider>() == null && go.TryGetComponent<MeshFilter>(out var pmf)) go.AddComponent<MeshCollider>().sharedMesh = pmf.sharedMesh;
            SetZoomZone(go, display, panelId);
            if (inspectFrom == null) continue;
            var io = go.GetComponent<InteractableObject>();
            SetRef(io, "inspectFrom", inspectFrom);
            SetRef(io, "inspectTarget", focus);
        }
    }

    /// <summary>
    /// Bouton Zoomer de l'Infiltré sur `go` : vue de face du texte (PuzzleText3D, posé sur son plan), à une distance
    /// qui fait tenir le plan dans l'écran. Les points de vue sont partagés si plusieurs objets montrent le même texte.
    /// </summary>
    static void AddZoomPoint(GameObject go, PuzzleText3D text, Transform bank, Renderer requireVisible)
    {
        var tr = text.transform;
        var focus = tr.parent.Find(tr.name + "_Focus");
        var view = tr.parent.Find(tr.name + "_Zoom");
        if (focus == null)
        {
            focus = new GameObject(tr.name + "_Focus").transform;
            focus.SetParent(tr.parent, false);
            focus.position = tr.position;
            view = new GameObject(tr.name + "_Zoom").transform;
            view.SetParent(tr.parent, false);
            // Texte vu depuis -forward (Label orienté LookRotation(-normale)) ; FOV 60° : plan sur ~2/3 de la hauteur
            float extent = Mathf.Max(text.maxSize.x / 1.6f, text.maxSize.y) / 0.85f;
            view.position = tr.position - tr.forward * Mathf.Max(0.12f, extent * 1.4f);
        }
        var zp = go.AddComponent<ZoomPoint>();
        zp.inspectFrom = view;
        zp.inspectTarget = focus;
        zp.requireVisible = requireVisible;
    }

    /// <summary>Point de focus (centre de l'objet) et point d'inspection placé devant, du côté de la normale donnée.</summary>
    static void MakeInspectPoints(Transform bank, string name, Bounds target, Vector3 normal, float distance, out Transform focus, out Transform inspect)
    {
        focus = new GameObject(name + "_Focus").transform;
        focus.SetParent(bank, false);
        focus.position = target.center;
        inspect = new GameObject(name + "_InspectPoint").transform;
        inspect.SetParent(bank, false);
        inspect.position = target.center + normal * distance + Vector3.up * 0.2f;
    }

    /// <summary>Cadre rouge lumineux autour d'un tableau, visible uniquement par les caméras de surveillance.</summary>
    static GameObject MakePaintingFrame(Transform painting, Bounds b, Vector3 n, int camOnlyLayer)
    {
        var marker = new GameObject("Marqueur");
        marker.transform.SetParent(painting, false);
        if (camOnlyLayer >= 0) marker.layer = camOnlyLayer;
        float w = Mathf.Abs(n.x) > 0.5f ? b.size.z : b.size.x;
        float h = b.size.y;
        float thin = Mathf.Abs(n.x) > 0.5f ? b.size.x : b.size.z;
        const float t = 0.16f, m = 0.04f;
        var u = Vector3.Cross(Vector3.up, n);
        var rot = Quaternion.LookRotation(n, Vector3.up);
        var c = b.center + n * (thin / 2f + 0.02f);
        var mat = MatEmissive(new Color(0.9f, 0.15f, 0.1f));
        void Bar(Vector3 pos, float sizeU, float sizeUp)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            bar.name = "Bord";
            bar.transform.SetParent(marker.transform, false);
            bar.transform.SetPositionAndRotation(pos, rot);
            bar.transform.localScale = new Vector3(sizeU, sizeUp, 0.02f);
            bar.GetComponent<Renderer>().sharedMaterial = mat;
            if (camOnlyLayer >= 0) bar.layer = camOnlyLayer;
        }
        Bar(c + Vector3.up * (h / 2f + m + t / 2f), w + 2f * (m + t), t);
        Bar(c - Vector3.up * (h / 2f + m + t / 2f), w + 2f * (m + t), t);
        Bar(c + u * (w / 2f + m + t / 2f), t, h + 2f * m);
        Bar(c - u * (w / 2f + m + t / 2f), t, h + 2f * m);
        marker.SetActive(false);
        return marker;
    }

    static RenderTexture SurveillanceCamera(string name, Transform parent, Vector3 pos, Vector3 target, string rtName)
    {
        var camGo = new GameObject(name, typeof(Camera));
        camGo.transform.SetParent(parent, false);
        camGo.transform.position = pos;
        camGo.transform.rotation = Quaternion.LookRotation(target - pos);
        var cam = camGo.GetComponent<Camera>();
        cam.fieldOfView = 70f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 25f;
        var rt = EnsureRenderTexture(rtName);
        cam.targetTexture = rt;
        return rt;
    }

    /// <summary>Caméra de surveillance réelle placée juste devant un modèle de caméra de la banque, orientée vers sa cible.</summary>
    static RenderTexture CameraOnModel(Transform bank, string modelName, Vector3 target, string rtName, float below = 0.2f)
    {
        var model = PartBounds(bank, modelName).center;
        // Un peu sous le dôme : au sous-sol, les dômes sont dans l'épaisseur de la dalle de chaussée (-0,45..-0,15 m).
        var pos = model + (target - model).normalized * 0.2f + Vector3.down * below;
        return SurveillanceCamera("Cam_" + modelName, bank, pos, target, rtName);
    }

    /// <summary>Ascenseur : viser ses portes et interagir transporte le joueur à l'autre niveau.</summary>
    static void MakeElevator(Transform bank, string name, string[] parts, Vector3 arrival, float arrivalYaw)
    {
        var b = PartBounds(bank, parts[0]);
        for (int i = 1; i < parts.Length; i++) b.Encapsulate(PartBounds(bank, parts[i]));
        b.Expand(0.12f);
        var zone = new GameObject(name, typeof(BoxCollider));
        zone.transform.SetParent(bank, false);
        zone.transform.position = b.center;
        zone.GetComponent<BoxCollider>().size = b.size;
        var dest = new GameObject("Arrivee").transform;
        dest.SetParent(zone.transform, false);
        dest.SetPositionAndRotation(arrival, Quaternion.Euler(0f, arrivalYaw, 0f));
        var call = zone.AddComponent<ElevatorCall>();
        SetRef(call, "destination", dest);
        SetZoomZone(zone, "Prendre l'ascenseur", "");
        UnityEventTools.AddPersistentListener(zone.GetComponent<InteractableObject>().onInteracted, call.Use);
    }

    /// <summary>
    /// Instancie la carte complète (banque sur 2 niveaux + quartier), transforme ses maillages de collision COL_/COLB_ en
    /// colliders invisibles, rend les portes et l'ascenseur utilisables, branche les 4 énigmes de l'Infiltré (tableaux du
    /// hall, armoire électrique, coffre, levier) et place les 6 caméras de surveillance sur les modèles de caméras.
    /// Retourne les flux des 6 écrans de la camionnette, le premier étant celui qui montre le tableau à décrocher.
    /// </summary>
    static RenderTexture[] BuildBanque(Transform env, int camOnlyLayer, out Vector3 spawnPoint, out Quaternion spawnRotation)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MapModelPath);
        if (prefab == null) throw new System.Exception("[GameSceneBuilder] Carte introuvable : " + MapModelPath);
        var map = (GameObject)PrefabUtility.InstantiatePrefab(prefab, env);
        // Dépaquetée : on retire des composants (rendu des COL_, Animator) et on ajoute colliders et scripts.
        PrefabUtility.UnpackPrefabInstance(map, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        map.name = "Banque";
        map.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var bank = map.transform;
        // Animations Blender des personnages, sans contrôleur : inutiles en jeu.
        var animator = map.GetComponent<Animator>();
        if (animator != null) Object.DestroyImmediate(animator);

        foreach (Transform t in bank)
            if (IsMapHelper(t.name)) t.gameObject.SetActive(false);
        // Personnages (rig Blender et pack Mini) : l'Infiltré est en 1re personne, on ne doit pas croiser son double.
        foreach (var sk in bank.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sk.gameObject.SetActive(false);
        // Version basse définition de la camionnette, exportée près de l'origine : elle ressortait du mur du hall.
        FindPart(bank, "Camionnette_Visuel_LOD1").gameObject.SetActive(false);
        ApplyMapColors(bank);
        var van = FindPart(bank, "Camionnette_Racine");
        // Dalles extérieures exportées sans leur position (centrées sur l'origine) : elles traversent le hall à 0,33 m.
        // Masquées tant qu'elles coupent l'intérieur ; elles reviennent seules une fois replacées sous Blender.
        var inside = PartBounds(bank, "Dalle_Sol");
        inside.SetMinMax(new Vector3(inside.min.x + 0.3f, 0.05f, inside.min.z + 0.3f), new Vector3(inside.max.x - 0.3f, 2.5f, inside.max.z - 0.3f));
        foreach (Transform t in bank)
        {
            string n = t.name.StartsWith("COL_") ? t.name.Substring(4) : t.name;
            if (!System.Array.Exists(MapExteriorGround, p => n.StartsWith(p))) continue;
            var r = t.GetComponent<Renderer>();
            if (r != null && r.bounds.Intersects(inside)) t.gameObject.SetActive(false);
        }

        // Collisions : uniquement les maillages COL_ (décor) et COLB_ (ascenseur) préparés sous Blender, rendus invisibles.
        foreach (var mf in bank.GetComponentsInChildren<MeshFilter>(true))
        {
            var go = mf.gameObject;
            if (!IsCollisionMesh(go.transform, bank)) continue;
            // Camionnette : personne n'y marche, et ses COL_ (casier, baie, établi…) masqueraient les éléments touchables.
            bool inVan = go.transform.IsChildOf(van);
            string part = go.name.StartsWith("COLB_") ? go.name.Substring(5) : go.name.StartsWith("COL_") ? go.name.Substring(4) : go.name;
            if (!inVan && !IsBankSeat(go.name) && System.Array.IndexOf(BankNoCollider, part) < 0) go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            var r = go.GetComponent<MeshRenderer>();
            if (r != null) Object.DestroyImmediate(r);
        }
        // Trémie de l'escalier : sondée au-dessus de la 1re volée.
        var flight = PartBounds(bank, "Escalier_Volee_01");
        var wellProbe = new Vector3(flight.center.x, 0.5f, flight.center.z);
        foreach (var n in MapSolidSlabs)
        {
            var slab = bank.Find(n);
            if (slab != null && slab.gameObject.activeSelf) CutSlabAroundBank(slab.gameObject, inside, wellProbe);
        }

        // Portes : chaque battant reçoit un collider propre qui pivote avec lui. Les portes d'entrée restent fermées
        // (la partie se joue à l'intérieur).
        var doors = new List<GameObject>();
        foreach (Transform t in bank)
            if (IsBankDoor(t.name) && t.name != VaultDoorName) doors.Add(t.gameObject);
        foreach (var door in doors) CloseDoor(door, DoorFrameBounds(bank, door.name));
        // Portes d'entrée : fermées, et verrouillées jusqu'à la prise du diamant (voir DoorLocks).
        foreach (var n in new[] { "Porte_Entree_Battant_G", "Porte_Entree_Battant_D" })
        {
            CloseDoor(FindPart(bank, n).gameObject, DoorFrameBounds(bank, n));
            doors.Add(FindPart(bank, n).gameObject);
        }
        Physics.SyncTransforms(); // MakeDoor sonde les murs et les portes fermées pour choisir le sens d'ouverture
        foreach (var door in doors)
        {
            Vector3? toward = null;
            foreach (var (name, floor) in BankDoorSwing)
                if (name == door.name) toward = PartBounds(bank, floor).center;
            MakeDoor(door, toward);
        }
        foreach (var (name, step, message) in DoorLocks)
        {
            var d = FindPart(bank, name).GetComponent<Door>();
            SetInt(d, "lockStep", step);
            SetStr(d, "lockedMessage", message);
        }

        BuildEnigmes(bank, camOnlyLayer, PartBounds(bank, "Sol_Hall_Accueil").center);

        // ---- Ascenseur : couloir du RDC <-> hall du sous-sol (même emprise). La cabine reste derrière les portes
        // palières fermées ; on arrive devant les portes, dos à elles. ----
        var cabin = PartBounds(bank, "Ascenseur_Palier_RDC_Porte_G");
        cabin.Encapsulate(PartBounds(bank, "Ascenseur_Palier_RDC_Porte_D"));
        // Sortie de la cabine : perpendiculaire aux portes (leur axe fin), du côté du couloir.
        var doorAxis = cabin.size.x < cabin.size.z ? Vector3.right : Vector3.forward;
        var outside = doorAxis * Mathf.Sign(Vector3.Dot(PartBounds(bank, "Sol_Couloir").center - cabin.center, doorAxis));
        var front = new Vector3(cabin.center.x, 0f, cabin.center.z) + outside * 1.2f;
        float outsideYaw = Quaternion.LookRotation(outside).eulerAngles.y;
        MakeElevator(bank, "Ascenseur_RDC", new[] { "Ascenseur_Palier_RDC_Porte_G", "Ascenseur_Palier_RDC_Porte_D", "Ascenseur_Boutons_Appel_RDC" },
                     front + Vector3.up * -2.95f, outsideYaw);
        MakeElevator(bank, "Ascenseur_SousSol", new[] { "Ascenseur_Palier_SousSol_Porte_G", "Ascenseur_Palier_SousSol_Porte_D", "Ascenseur_Boutons_Appel_SousSol" },
                     front + Vector3.up * 0.05f, outsideYaw);

        // ---- Caméras de surveillance (une par écran de la camionnette) ----
        // Les deux dômes du hall se partagent les 5 tableaux : Dome_02 voit le mur nord (II, III, V), Dome_01 le mur ouest (I, IV).
        var feeds = new[]
        {
            CameraOnModel(bank, "Camera_Dome_02", new Vector3(-12f, 1.2f, -13.8f), "RT_Hall_Accueil"),
            CameraOnModel(bank, "Camera_Dome_01", new Vector3(-16.8f, 1.2f, -5.3f), "RT_Hall_Entree"),
            CameraOnModel(bank, "Camera_Murale_01", new Vector3(-10f, 0.8f, -15.5f), "RT_Couloir"),
            CameraOnModel(bank, "Camera_Dome_SS_01", new Vector3(-13f, -2.2f, -15f), "RT_SalleForte"),   // coffre et levier
            // Couloir du sous-sol jusqu'à la porte blindée ; 0,8 m sous le dôme pour passer sous la gaine de ventilation.
            CameraOnModel(bank, "Camera_Dome_SS_04", new Vector3(-15f, -2.2f, -10.15f), "RT_Sas", 0.8f),
            CameraOnModel(bank, "Camera_Dome_SS_05", new Vector3(-23f, -2.4f, -15f), "RT_Palier"),      // hall du sous-sol (escalier, ascenseur)
        };

        // Départ de l'Infiltré : dans le hall, juste derrière les portes d'entrée, face à l'intérieur.
        var hallCenter = PartBounds(bank, "Sol_Hall_Accueil").center;
        var entrance = PartBounds(bank, "Porte_Entree_Battant_G");
        entrance.Encapsulate(PartBounds(bank, "Porte_Entree_Battant_D"));
        var inward = SnapHorizontal(hallCenter - entrance.center);
        spawnPoint = new Vector3(entrance.center.x, 0.05f, entrance.center.z) + inward * 1.3f;
        spawnRotation = Quaternion.LookRotation(inward);
        return feeds;
    }

    // ========================================================================================
    // ===== LE CASSE : les étapes côté banque (voir PuzzleManager pour le déroulé) =====
    // ========================================================================================

    // Porte du coffre où l'on entre : porte la molette et les 6 symboles, s'ouvre seule quand la combinaison est bonne.
    const string VaultDoorName = "Porte_Coffre_Central_Battant";

    // Portes verrouillées jusqu'à une étape du casse, avec le message affiché à l'Infiltré.
    static readonly (string door, int step, string message)[] DoorLocks =
    {
        ("Porte_Bureau_Directeur_Battant", PuzzleManager.StepOffice, "Verrouillée : tapez le code sur le digicode."),
        // Garantit que les caméras (coupées avec l'électricité) ont servi à trouver le bon tableau avant.
        ("Porte_Local_Technique_SS_Battant", PuzzleManager.StepOffice, "Fermée à clé. Le double est dans le bureau du directeur."),
        ("Porte_Chambre_Forte_Battant", PuzzleManager.StepPower, "Sécurité active : coupez d'abord l'électricité de la banque."),
        ("Porte_Chambre_Forte_Grille_Jour", PuzzleManager.StepPower, "Sécurité active : coupez d'abord l'électricité de la banque."),
        ("Porte_Entree_Battant_G", PuzzleManager.StepDiamond, "Pas question de repartir sans le diamant !"),
        ("Porte_Entree_Battant_D", PuzzleManager.StepDiamond, "Pas question de repartir sans le diamant !"),
    };

    // Écran du digicode, recopie de la saisie du panneau (relié dans BuildGame).
    static TextMesh digicodeScreen;

    static void BuildEnigmes(Transform bank, int camOnlyLayer, Vector3 hallCenter)
    {
        var logic = new GameObject("Casse").transform;
        logic.SetParent(bank, false);

        // ---- 0. Les 5 tableaux du hall : le bon (cadre rouge visible des seules caméras) cache le code du bureau ----
        string[] roman = { "I", "II", "III", "IV", "V" };
        for (int i = 0; i < roman.Length; i++)
        {
            var painting = FindPart(bank, "Tableau_Hall_" + roman[i]);
            var b = PartBounds(bank, painting.name);
            var axis = b.size.x < b.size.z ? Vector3.right : Vector3.forward;
            var n = axis * Mathf.Sign(Vector3.Dot(hallCenter - b.center, axis)); // vers l'intérieur du hall
            float thin = Mathf.Abs(n.x) > 0.5f ? b.size.x : b.size.z;

            painting.gameObject.AddComponent<BoxCollider>(); // la carte n'a pas de COL_ pour les tableaux : il en faut un pour les viser
            var io = painting.gameObject.AddComponent<InteractableObject>();
            SetEnum(io, "type", 0);
            SetStr(io, "itemId", "tableau_" + (i + 1));
            SetStr(io, "displayName", "Décrocher le tableau " + roman[i]);
            var pm = painting.gameObject.AddComponent<PaintingMarker>();
            SetInt(pm, "paintingIndex", i + 1);
            SetRef(pm, "marker", MakePaintingFrame(painting, b, n, camOnlyLayer));

            // Plaque numérotée sous le tableau, fixée au mur (elle reste quand le tableau est décroché).
            var wallPoint = b.center - n * (thin / 2f) - Vector3.up * (b.size.y / 2f + 0.13f);
            var plate = Box("Plaque_" + roman[i], painting.parent, wallPoint + n * 0.006f, Vector3.one, new Color(0.62f, 0.5f, 0.24f));
            Object.DestroyImmediate(plate.GetComponent<Collider>());
            plate.transform.rotation = Quaternion.LookRotation(n);
            plate.transform.localScale = new Vector3(0.16f, 0.08f, 0.01f);
            var label = Label(roman[i], wallPoint + n * 0.013f, Quaternion.LookRotation(-n), painting.parent, 0.012f);
            label.color = new Color(0.12f, 0.09f, 0.04f);

            // Code du bureau, sur le papier collé au mur derrière (affiché seulement derrière le bon tableau)
            var sheet = PlaneText(bank, "Tableau_Hall_" + roman[i] + "_Etiquette", logic, PuzzleText3D.Source.OfficeCode,
                                  b.center + n * 5f, new Color(0.1f, 0.1f, 0.14f));
            sheet.paintingIndex = i + 1;
            // Bouton Zoomer une fois le tableau décroché (seulement derrière le bon : papier affiché)
            var sheetPart = FindPart(bank, "Tableau_Hall_" + roman[i] + "_Etiquette").gameObject;
            var sheetCol = sheetPart.AddComponent<BoxCollider>();
            sheetCol.size = Vector3.Max(sheetCol.size, new Vector3(0.02f, 0.02f, 0.02f)); // plan sans épaisseur
            AddZoomPoint(sheetPart, sheet, bank, sheetPart.GetComponent<Renderer>());
        }

        // ---- Bureau du directeur : digicode (panneau à pavé numérique) et post-it (symbole taché du coffre) ----
        var office = PartBounds(bank, "Sol_Bureau_Directeur").center;
        MakePartsClickable(bank, "Digicode", "digicode", "Digicode_Bureau_Directeur");
        var keypad = PartBounds(bank, "Digicode_Bureau_Directeur");
        var keypadOut = SnapHorizontal(keypad.center - office);
        var keypadText = PlaneText(bank, "Digicode_Bureau_Directeur_Ecran", logic, null, keypad.center + keypadOut * 5f, new Color(0.3f, 1f, 0.45f));
        digicodeScreen = keypadText.GetComponent<TextMesh>();
        Object.DestroyImmediate(keypadText); // texte écrit par le KeypadPanel du digicode
        var postIt = PartBounds(bank, "Bureau_Directeur_PostIt_Etiquette").center;
        var chair = PartBounds(bank, "Bureau_Directeur_Fauteuil_Cuir_01").center;
        // Lisible depuis le côté visiteur : le haut du texte pointe vers le fauteuil du directeur
        PlaneText(bank, "Bureau_Directeur_PostIt_Etiquette", logic, PuzzleText3D.Source.PostIt,
                  postIt + Vector3.up, new Color(0.15f, 0.12f, 0.1f), chair - postIt);
        // Trop petit pour être lu debout : toucher le post-it le montre de près, vu du côté visiteur
        var postItPart = FindPart(bank, "Bureau_Directeur_PostIt").gameObject;
        var postItCol = postItPart.AddComponent<BoxCollider>();
        postItCol.size = Vector3.Max(postItCol.size, new Vector3(0.02f, 0.02f, 0.02f)); // 1 mm d'épaisseur : à peine visable
        var visitor = -Vector3.ProjectOnPlane(chair - postIt, Vector3.up).normalized;
        var postItView = new GameObject("PostIt_InspectPoint").transform;
        postItView.SetParent(bank, false);
        postItView.position = postIt + visitor * 0.04f + Vector3.up * 0.1f;
        var postItFocus = new GameObject("PostIt_Focus").transform;
        postItFocus.SetParent(bank, false);
        postItFocus.position = postIt;
        SetZoomZone(postItPart, "Lire le post-it", "inspect");
        SetRef(postItPart.GetComponent<InteractableObject>(), "inspectFrom", postItView);
        SetRef(postItPart.GetComponent<InteractableObject>(), "inspectTarget", postItFocus);

        // ---- 1. Armoire électrique (local technique du sous-sol) : porte, 6 fils à couper, écran LCD ----
        var elecFloor = PartBounds(bank, "Sol_Local_Technique_SS").center;
        var cabinetBody = FindPart(bank, "Armoire_Electrique_Corps").gameObject;
        cabinetBody.AddComponent<MeshCollider>().sharedMesh = cabinetBody.GetComponent<MeshFilter>().sharedMesh;
        // Porte modélisée ouverte : refermée contre l'armoire (90° plus loin), puis rendue utilisable.
        var cabinetDoor = FindPart(bank, "Armoire_Electrique_Porte").gameObject;
        float openYaw = cabinetDoor.transform.localEulerAngles.y;
        float closedYaw = ClosestYaw(cabinetDoor, new[] { openYaw + 90f, openYaw - 90f }, PartBounds(bank, "Armoire_Electrique_Corps").center);
        closedYaw = Mathf.Round(closedYaw / 90f) * 90f; // ouverte de 100° dans le modèle : fermée = alignée sur l'armoire
        cabinetDoor.transform.localEulerAngles = new Vector3(0f, closedYaw, 0f);
        cabinetDoor.AddComponent<BoxCollider>();
        var cabDoor = cabinetDoor.AddComponent<Door>();
        SetFloat(cabDoor, "closedYaw", closedYaw);
        SetFloat(cabDoor, "openYaw", openYaw);
        SetZoomZone(cabinetDoor, "Armoire électrique", "");
        UnityEventTools.AddPersistentListener(cabinetDoor.GetComponent<InteractableObject>().onInteracted, cabDoor.Toggle);

        string[] wireModel = { "Rouge", "Bleu", "Jaune", "Vert", "Blanc", "Noir" }; // même ordre que PuzzleManager.WireNames
        var wires = logic.gameObject.AddComponent<WireSet>();
        var whole = new Object[6]; var cutA = new Object[6]; var cutB = new Object[6];
        for (int c = 0; c < 6; c++)
        {
            var w = FindPart(bank, "Fil_" + wireModel[c]).gameObject;
            var a = FindPart(bank, "Fil_" + wireModel[c] + "_Coupe_A").gameObject;
            var z = FindPart(bank, "Fil_" + wireModel[c] + "_Coupe_B").gameObject;
            a.SetActive(false);
            z.SetActive(false);
            whole[c] = w; cutA[c] = a; cutB[c] = z;
            // Collider un peu plus épais que le fil (2 cm) pour le viser au doigt, sans déborder sur le voisin (5 cm)
            var col = w.AddComponent<BoxCollider>();
            col.size = new Vector3(col.size.x, col.size.y, Mathf.Max(col.size.z, 0.04f));
            SetZoomZone(w, "Couper ce fil", "");
            var cut = w.AddComponent<PuzzleTrigger>();
            cut.action = PuzzleTrigger.Action.CutWire;
            cut.param = c;
            UnityEventTools.AddPersistentListener(w.GetComponent<InteractableObject>().onInteracted, cut.Fire);
        }
        SetRefArray(wires, "whole", whole);
        SetRefArray(wires, "cutA", cutA);
        SetRefArray(wires, "cutB", cutB);
        PlaneText(bank, "Ecran_LCD_Boitier_Ecran", logic, PuzzleText3D.Source.WireCode, elecFloor + Vector3.up * 1.5f, new Color(0.3f, 1f, 0.45f));

        // ---- 2. Boîtier de désactivation de la chambre forte : levier et code de coupure sur son flanc ----
        var leverBox = PartBounds(bank, "SF_Levier_Support");
        foreach (var n in new[] { "Levier_Synchro", "SF_Levier_Support" })
        {
            var go = FindPart(bank, n).gameObject;
            go.AddComponent<BoxCollider>();
            SetZoomZone(go, "Abaisser le levier", "");
            var pull = go.AddComponent<PuzzleTrigger>();
            pull.action = PuzzleTrigger.Action.PullLever;
            UnityEventTools.AddPersistentListener(go.GetComponent<InteractableObject>().onInteracted, pull.Fire);
        }
        var tag = PartBounds(bank, "Boitier_Desactivation_Etiquette");
        var breakerText = PlaneText(bank, "Boitier_Desactivation_Etiquette", logic, PuzzleText3D.Source.BreakerCode,
                  tag.center + (tag.center - leverBox.center).normalized * 5f, new Color(0.1f, 0.1f, 0.12f));
        // Code sur le flanc, petit : bouton Zoomer en visant le boîtier ou le levier (Interagir reste « Abaisser »)
        foreach (var n in new[] { "Levier_Synchro", "SF_Levier_Support" })
            AddZoomPoint(FindPart(bank, n).gameObject, breakerText, bank, null);

        // Petit coffre-fort de l'ancienne version, posé dans la chambre forte : il ferait doublon avec le grand coffre
        foreach (var n in new[] { "Coffre_Fort_Corps", "Coffre_Fort_Porte" })
            FindPart(bank, n).gameObject.SetActive(false);

        // ---- 3. Le coffre : porte à molette, 6 symboles, ouverture automatique sur la bonne combinaison ----
        var vaultDoor = FindPart(bank, VaultDoorName).gameObject;
        // Face avant (molette, symboles) : à l'opposé de l'intérieur du coffre
        var dialBounds = PartBounds(bank, "Coffre_Molette");
        var dialAxis = SnapHorizontal(dialBounds.center - PartBounds(bank, "Chambre_Forte_Coffre_Central").center);
        float vaultClosed = vaultDoor.transform.localEulerAngles.y;
        float vaultOpen = ClosestYaw(vaultDoor, new[] { vaultClosed + 90f, vaultClosed - 90f }, dialBounds.center + dialAxis * 3f); // s'ouvre vers la chambre forte
        vaultDoor.AddComponent<BoxCollider>();
        var vault = vaultDoor.AddComponent<Door>();
        SetFloat(vault, "closedYaw", vaultClosed);
        SetFloat(vault, "openYaw", vaultOpen);
        SetInt(vault, "openStep", PuzzleManager.StepSafe);
        SetFloat(vault, "speed", 45f); // lourde porte blindée

        var dial = FindPart(bank, "Coffre_Molette");
        dial.SetParent(vaultDoor.transform, true); // suit la porte quand elle s'ouvre
        var angles = new float[6];
        var symbols = new Object[6];
        for (int k = 0; k < 6; k++)
        {
            var sym = FindPart(bank, "Coffre_Symbole_" + (k + 1));
            var dir = Vector3.ProjectOnPlane(PartBounds(bank, sym.name).center - dialBounds.center, dialAxis);
            angles[k] = Vector3.SignedAngle(Vector3.up, dir, dialAxis); // le repère de la molette est en haut
            symbols[k] = sym.GetComponent<Renderer>();
        }
        var safeDial = dial.gameObject.AddComponent<SafeDial>();
        var soDial = new SerializedObject(safeDial);
        soDial.FindProperty("axis").vector3Value = dialAxis;
        var anglesProp = soDial.FindProperty("symbolAngles");
        anglesProp.arraySize = 6;
        for (int k = 0; k < 6; k++) anglesProp.GetArrayElementAtIndex(k).floatValue = angles[k];
        soDial.ApplyModifiedPropertiesWithoutUndo();
        SetRefArray(safeDial, "symbolRenderers", symbols);

        // Inspection bien en face : les symboles doivent être lisibles
        MakeInspectPoints(bank, "Coffre", dialBounds, dialAxis, 0.75f, out var safeFocus, out var safeInspect);
        safeInspect.position = dialBounds.center + dialAxis * 0.75f;
        SetZoomZone(vaultDoor, "Coffre", "safe");
        SetRef(vaultDoor.GetComponent<InteractableObject>(), "inspectFrom", safeInspect);
        SetRef(vaultDoor.GetComponent<InteractableObject>(), "inspectTarget", safeFocus);

        // ---- 4. Le diamant, sous sa vitrine au fond du coffre ----
        FindPart(bank, "Diamant_Socle").gameObject.AddComponent<BoxCollider>(); // s'arrête sous le diamant
        foreach (var n in new[] { "Diamant", "Diamant_Vitrine" })
        {
            var go = FindPart(bank, n).gameObject;
            go.AddComponent<BoxCollider>();
            SetZoomZone(go, "Prendre le diamant", "");
            var take = go.AddComponent<PuzzleTrigger>();
            take.action = PuzzleTrigger.Action.TakeDiamond;
            UnityEventTools.AddPersistentListener(go.GetComponent<InteractableObject>().onInteracted, take.Fire);
        }
        var lamp = new GameObject("Lumiere_Coffre", typeof(Light));
        lamp.transform.SetParent(logic, false);
        lamp.transform.position = PartBounds(bank, "Luminaire_Coffre_Central").center + Vector3.down * 0.3f;
        var lampLight = lamp.GetComponent<Light>();
        lampLight.type = LightType.Point; lampLight.color = new Color(0.85f, 0.92f, 1f); lampLight.intensity = 2f; lampLight.range = 6f;

        // ---- Réactions du décor : voyants, levier, sirène, diamant ----
        var visuals = logic.gameObject.AddComponent<PuzzleVisuals>();
        visuals.vaultLight = FindPart(bank, "Porte_Chambre_Forte_Voyant").GetComponent<Renderer>();
        visuals.leverLight = FindPart(bank, "Levier_Voyant").GetComponent<Renderer>();
        visuals.lever = FindPart(bank, "Levier_Synchro");
        // Le levier pivote autour de l'axe horizontal parallèle au mur et s'abaisse vers l'Infiltré
        var wallOut = SnapHorizontal(PartBounds(bank, "Levier_Synchro").center - leverBox.center);
        visuals.leverAxis = Vector3.Cross(Vector3.up, wallOut);
        visuals.leverAngle = 140f;
        visuals.siren = FindPart(bank, "Sirene_Chambre_Forte").GetComponent<Renderer>();
        visuals.diamond = new[] { FindPart(bank, "Diamant").gameObject, FindPart(bank, "Diamant_Vitrine").gameObject };

        // Zone de sortie : invisible, testée par ExitZone (ajouté dans BuildGame, qui connaît le rig de l'Infiltré)
        FindPart(bank, "Zone_Sortie").GetComponent<Renderer>().enabled = false;
    }

    /// <summary>Parmi des angles candidats, celui qui amène le battant le plus près du point donné.</summary>
    static float ClosestYaw(GameObject leaf, float[] candidates, Vector3 toward)
    {
        var t = leaf.transform;
        var e = t.localEulerAngles;
        float best = candidates[0], bestDist = float.PositiveInfinity;
        foreach (float yaw in candidates)
        {
            t.localEulerAngles = new Vector3(e.x, yaw, e.z);
            float d = Vector3.Distance(LeafBounds(leaf).center, toward);
            if (d < bestDist) { bestDist = d; best = yaw; }
        }
        t.localEulerAngles = e;
        return best;
    }

    /// <summary>
    /// Texte 3D posé sur un plan vide du modèle (étiquette, écran), tourné vers le côté où se trouve `facing`.
    /// `readUp` : direction du haut du texte pour un plan horizontal (sinon, la verticale).
    /// </summary>
    static PuzzleText3D PlaneText(Transform bank, string planeName, Transform parent, PuzzleText3D.Source? source,
                                  Vector3 facing, Color color, Vector3? readUp = null)
    {
        var plane = FindPart(bank, planeName);
        var r = plane.GetComponent<Renderer>();
        var b = r.bounds;
        // Normale = axe le plus fin du plan, orientée vers `facing`
        var size = b.size;
        var normal = size.x <= size.y && size.x <= size.z ? Vector3.right : size.y <= size.z ? Vector3.up : Vector3.forward;
        normal *= Mathf.Sign(Vector3.Dot(facing - b.center, normal));
        var up = readUp.HasValue ? Vector3.ProjectOnPlane(readUp.Value, normal).normalized : Vector3.up;
        // Largeur et hauteur du plan vues de face
        var right = Vector3.Cross(up, normal);
        var absRight = new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.y), Mathf.Abs(right.z));
        var absUp = new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z));
        var faceSize = new Vector2(Vector3.Dot(absRight, size), Vector3.Dot(absUp, size));

        var tm = Label("", b.center + normal * 0.002f, Quaternion.LookRotation(-normal, up), parent, 0.01f);
        tm.gameObject.name = "Texte_" + planeName;
        tm.color = color;
        tm.lineSpacing = 0.9f;
        var text = tm.gameObject.AddComponent<PuzzleText3D>();
        if (source.HasValue) text.source = source.Value;
        text.maxSize = faceSize * 0.85f;
        text.plane = source == PuzzleText3D.Source.OfficeCode ? r : null; // papier visible seulement derrière le bon tableau
        return text;
    }

    // ========================================================================================
    // ===== CAMIONNETTE : Camionnette_Racine de la carte (intérieur repris de l'ancien Camionnette.glb) =====
    // ========================================================================================

    // Plancher de la soute dans l'ancien Camionnette.glb (racine à l'origine, sans rotation) : repère commun aux deux modèles.
    static readonly Vector3 VanFloorInOldModel = new Vector3(-1.775f, -0.025f, 0f);

    static Transform FindPart(Transform root, string partName)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == partName) return t;
        throw new System.Exception("[GameSceneBuilder] Élément introuvable dans le modèle " + root.name + " : " + partName);
    }

    /// <summary>Bornes monde d'un élément du modèle, sous-éléments compris.</summary>
    static Bounds PartBounds(Transform root, string partName)
    {
        var renderers = FindPart(root, partName).GetComponentsInChildren<Renderer>(true);
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    static void SetZoomZone(GameObject go, string display, string panelId)
    {
        var io = go.AddComponent<InteractableObject>();
        SetEnum(io, "type", 1);
        SetStr(io, "displayName", display);
        SetStr(io, "panelId", panelId);
    }

    /// <summary>Quad plat visible depuis le +Z local de son parent (le quad Unity n'est visible que depuis son -Z).</summary>
    static Renderer FrontQuad(Transform parent, Vector2 size, Material mat)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Visuel";
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.transform.SetParent(parent, false);
        quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        quad.transform.localScale = new Vector3(size.x, size.y, 1f);
        var r = quad.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        return r;
    }

    /// <summary>
    /// Pose une dalle d'affichage sur un écran du modèle (face avant = +Z local de l'écran, vers la chaise) et y
    /// diffuse en continu le flux d'une caméra de surveillance. Toucher l'écran zoome dessus (Mode Inspection).
    /// </summary>
    static Transform MakeCameraScreen(Transform screenPart, Transform parent, RenderTexture feed)
    {
        var b = screenPart.GetComponent<MeshFilter>().sharedMesh.bounds; // repère local de l'écran
        var size = new Vector2(b.size.x * 0.95f, b.size.y * 0.92f);

        var root = new GameObject("Ecran_" + feed.name, typeof(BoxCollider));
        root.transform.SetParent(parent, false);
        root.transform.position = screenPart.TransformPoint(new Vector3(b.center.x, b.center.y, b.max.z + 0.004f));
        root.transform.rotation = screenPart.rotation;
        root.GetComponent<BoxCollider>().size = new Vector3(size.x, size.y, 0.01f);

        var r = FrontQuad(root.transform, size, new Material(Shader.Find("Universal Render Pipeline/Unlit")));
        var display = root.AddComponent<CameraFeedDisplay>();
        SetRef(display, "screenRenderer", r);
        SetRef(display, "feed", feed);
        var lost = Label("SIGNAL\nPERDU", root.transform.TransformPoint(new Vector3(0f, 0f, 0.003f)),
                         root.transform.rotation * Quaternion.Euler(0f, 180f, 0f), root.transform, size.y * 0.025f);
        lost.color = new Color(0.95f, 0.2f, 0.15f);
        lost.gameObject.SetActive(false);
        SetRef(display, "signalLost", lost.gameObject);

        SetZoomZone(root, "Caméra", "cameras");
        var inspect = new GameObject("InspectPoint");
        inspect.transform.SetParent(root.transform, false);
        inspect.transform.localPosition = new Vector3(0f, 0.02f, 0.4f);
        SetRef(root.GetComponent<InteractableObject>(), "inspectFrom", inspect.transform);
        return root.transform;
    }

    /// <summary>Feuille de papier avec un titre, purement visuelle (face avant = +Z local).</summary>
    static void MakeSheet(string name, Transform parent, Vector3 pos, Quaternion rot, Vector2 size, string title, float charSize)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = rot;
        FrontQuad(root.transform, size, Mat(new Color(0.93f, 0.91f, 0.84f)));

        var tm = Label(title, root.transform.TransformPoint(new Vector3(0f, size.y * 0.22f, 0.002f)), rot * Quaternion.Euler(0f, 180f, 0f), root.transform, charSize);
        tm.color = new Color(0.12f, 0.12f, 0.16f);
    }

    /// <summary>Éléments du modèle qui, touchés, mettent un document dans les mains du Support (HeldItemViewer).</summary>
    static void MakeHoldable(Transform root, string display, int item, params string[] partNames)
    {
        MakePartsClickable(root, display, "tenir", partNames);
        foreach (var n in partNames)
        {
            var go = FindPart(root, n).gameObject;
            var hold = go.AddComponent<PuzzleTrigger>();
            hold.action = PuzzleTrigger.Action.HoldItem;
            hold.param = item;
            UnityEventTools.AddPersistentListener(go.GetComponent<InteractableObject>().onInteracted, hold.Fire);
        }
    }

    const float HeldPixelsPerMeter = 4000f; // résolution du texte imprimé sur les documents tenus

    /// <summary>
    /// Document tenu en main, masqué sous la caméra du Support : copie du maillage du modèle, posée face à la
    /// caméra (axe fin du modèle = Y), avec un canvas imprimé sur chaque face. Recto = face tournée vers la caméra.
    /// </summary>
    static GameObject MakeHeldItem(Transform cam, string name, Transform model, out RectTransform front, out RectTransform back,
                                   Color frontColor, Color backColor)
    {
        var root = new GameObject(name);
        root.transform.SetParent(cam, false);
        var mf = model.GetComponent<MeshFilter>();
        var b = mf.sharedMesh.bounds;
        var lie = Quaternion.Euler(-90f, 0f, 0f); // dessus du modèle (+Y) vers la caméra, son +Z vers le haut

        var mesh = new GameObject("Maillage", typeof(MeshFilter), typeof(MeshRenderer));
        mesh.transform.SetParent(root.transform, false);
        mesh.transform.localRotation = lie;
        mesh.transform.localPosition = -(lie * b.center); // centré sur la racine (point de rotation)
        mesh.GetComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
        mesh.GetComponent<MeshRenderer>().sharedMaterials = model.GetComponent<MeshRenderer>().sharedMaterials;

        var face = new Vector2(b.size.x, b.size.z) * 0.96f;
        float half = b.size.y / 2f + 0.0006f;
        front = FaceCanvas(root.transform, "Recto", face, -half, false, frontColor);
        back = FaceCanvas(root.transform, "Verso", face, half, true, backColor);
        root.SetActive(false);
        return root;
    }

    static RectTransform FaceCanvas(Transform parent, string name, Vector2 size, float z, bool flipped, Color background)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(FaceCull));
        go.transform.SetParent(parent, false);
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = size * HeldPixelsPerMeter;
        rt.localScale = Vector3.one / HeldPixelsPerMeter;
        rt.localPosition = new Vector3(0f, 0f, z);
        rt.localRotation = flipped ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        var bg = MakeImage(rt, "Fond", background, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);
        StretchFull(bg);
        return rt;
    }

    static Text FaceText(RectTransform face, string name, string content, int size, float y, float height, Color color,
                         FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var t = MakeText(face, name, content, size, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(face.sizeDelta.x * 0.88f, height));
        t.color = color; t.fontStyle = style; t.alignment = align;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        return t;
    }

    /// <summary>
    /// Manuel de l'armoire électrique : livret qu'on ouvre et dont on tourne les pages (HeldBook, géométrie créée au
    /// premier affichage). Format et épaisseur repris du modèle Camionnette_Manuel.
    /// </summary>
    static GameObject MakeHeldManual(Transform cam, Transform model)
    {
        var root = new GameObject("Tenu_Manuel");
        root.transform.SetParent(cam, false);
        var b = model.GetComponent<MeshFilter>().sharedMesh.bounds; // posé à plat : épaisseur = Y
        var book = root.AddComponent<HeldBook>();
        book.font = font;
        // Non éclairé : tenu à 30 cm sous l'ampoule de la camionnette, un papier URP/Lit sature en blanc (texte illisible)
        var unlit = Shader.Find("Universal Render Pipeline/Unlit");
        book.coverMaterial = new Material(unlit) { color = new Color(0.11f, 0.16f, 0.28f) };
        book.paperMaterial = new Material(unlit) { color = new Color(0.84f, 0.82f, 0.75f) };
        book.pageSize = new Vector2(b.size.x, b.size.z);
        book.thickness = b.size.y;
        root.SetActive(false);
        return root;
    }

    /// <summary>Feuille du coffre : 3 symboles au recto, dont un sous une tache de café ; mention au verso.</summary>
    static GameObject MakeHeldPaper(Transform cam, Transform model)
    {
        var ink = new Color(0.1f, 0.14f, 0.35f); // stylo bleu
        var paper = new Color(0.96f, 0.94f, 0.88f);
        var go = MakeHeldItem(cam, "Tenu_Feuille", model, out var front, out var back, paper, paper);
        var grey = new Color(0.3f, 0.3f, 0.35f);
        var pencil = new Color(0.35f, 0.35f, 0.38f);
        float h = front.sizeDelta.y;
        var view = go.AddComponent<HeldPaperView>();

        // Recto encombré : seule la combinaison « ACTUELLE » est la bonne
        FaceText(front, "Titre", "COFFRE CENTRAL", 36, h * 0.43f, 54, new Color(0.15f, 0.15f, 0.18f), FontStyle.Bold);
        FaceText(front, "Ancienne", "Ancienne combinaison (jusqu'au 31/10) :", 22, h * 0.355f, 36, grey, FontStyle.Italic, TextAnchor.MiddleLeft);
        view.oldCombo = FaceText(front, "AncienneSymboles", "", 30, h * 0.305f, 44, ink, FontStyle.Italic, TextAnchor.MiddleLeft);
        // Trait rouge qui barre l'ancienne combinaison (largeur ajustée au texte par HeldPaperView)
        var strike = MakeImage(view.oldCombo.transform, "Rature", new Color(0.75f, 0.12f, 0.1f, 0.9f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(300, 4), false);
        strike.pivot = new Vector2(0f, 0.5f);
        strike.anchoredPosition = new Vector2(-8f, 0f);
        strike.localRotation = Quaternion.Euler(0f, 0f, 2f);
        view.oldStrike = strike;
        FaceText(front, "Maintenance", "Combinaison de maintenance (NE PAS UTILISER) :", 22, h * 0.235f, 36, grey, FontStyle.Italic, TextAnchor.MiddleLeft);
        view.maintenanceCombo = FaceText(front, "MaintenanceSymboles", "", 30, h * 0.185f, 44, pencil, FontStyle.Italic, TextAnchor.MiddleLeft);
        FaceText(front, "Actuelle", "ACTUELLE — depuis le 04/11, dans l'ordre :", 25, h * 0.095f, 40, new Color(0.15f, 0.15f, 0.18f), FontStyle.Bold, TextAnchor.MiddleLeft);
        view.lines = new Text[3];
        for (int i = 0; i < 3; i++)
            view.lines[i] = FaceText(front, "Ligne" + (i + 1), (i + 1) + ".", 46, h * (0.0f - i * 0.11f), 70, ink, FontStyle.Italic, TextAnchor.MiddleLeft);
        // Tache de café : grosse auréole + éclaboussure, placée sur la ligne tachée par HeldPaperView
        var stain = MakeImage(front, "Tache", new Color(0.42f, 0.27f, 0.13f, 0.9f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330, 120), false);
        stain.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var splash = MakeImage(stain, "Eclaboussure", new Color(0.42f, 0.27f, 0.13f, 0.75f), new Vector2(1f, 0f), new Vector2(10, -10), new Vector2(60, 48), false);
        splash.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        stain.anchoredPosition = new Vector2(30f, 0f);
        view.stain = stain;
        FaceText(front, "Notes", "Rappel : changer la combinaison chaque mois.\nProblème → Marc, poste 214", 20, -h * 0.4f, 70, pencil, FontStyle.Italic, TextAnchor.MiddleLeft);

        // Verso : notes sans rapport
        FaceText(back, "Notes", "Réunion jeudi 10 h — salle 2\n\nCode photocopieuse : 4417\n\nAcheter : café, gobelets, piles AA\n\n" +
                 "Badge de Sophie à renouveler\n\nNe JAMAIS noter la combinaison !!\n(bon… juste cette fois)", 26, 0f, h * 0.8f, pencil, FontStyle.Italic, TextAnchor.MiddleLeft);
        return go;
    }

    /// <summary>
    /// Rend cliquables plusieurs éléments du modèle formant un même meuble : un BoxCollider ajusté (et orienté)
    /// sur chaque mesh plutôt qu'une boîte englobante, qui capterait les touchers destinés aux meubles voisins.
    /// </summary>
    static void MakePartsClickable(Transform root, string display, string panelId, params string[] partNames)
    {
        foreach (var n in partNames)
        {
            var part = FindPart(root, n).gameObject;
            part.AddComponent<BoxCollider>(); // s'ajuste automatiquement aux bornes du mesh
            SetZoomZone(part, display, panelId);
        }
    }

    /// <summary>
    /// Place la soute de la camionnette modélisée sous Blender et y branche le côté Support du casse :
    /// 6 écrans = 6 caméras de surveillance (une chacun, dans l'ordre de `feeds`), manuel des fils, papier taché du
    /// coffre, ordinateur (code de coupure) et bouton rouge (Commande_Coupure).
    /// </summary>
    static void BuildCamionnette(Transform bank, RenderTexture[] feeds,
                                 out Vector3 supportEye, out Quaternion supportLook, out Transform swivelChair,
                                 out Transform[] screenRoots)
    {
        // Camionnette garée dans la rue de la carte. Son intérieur est celui de l'ancien Camionnette.glb, tourné et
        // surélevé ; les placements ci-dessous sont écrits dans le repère de l'ancien modèle (sans rotation, à l'origine).
        // On pose donc temporairement la camionnette pour que ce repère coïncide avec le monde, puis on la remet en
        // place : tout ce qui est créé ici lui est rattaché et la suit.
        var root = FindPart(bank, "Camionnette_Racine");
        var oldFrame = FindPart(root, "Sol_Soute").localToWorldMatrix * Matrix4x4.Translate(-VanFloorInOldModel);
        var parked = Matrix4x4.TRS(root.position, root.rotation, Vector3.one);
        var posed = oldFrame.inverse * parked;
        root.SetPositionAndRotation(posed.GetColumn(3), posed.rotation);
        var interactables = new GameObject("Support_Interactables").transform;
        interactables.SetParent(root, false);

        // Éclairage : point light sous l'ampoule suspendue du modèle.
        var bulb = PartBounds(root, "Ampoule");
        var lightGo = new GameObject("Lumiere_Camionnette", typeof(Light));
        lightGo.transform.SetParent(root, false);
        lightGo.transform.position = bulb.center + Vector3.down * 0.1f;
        var light = lightGo.GetComponent<Light>();
        light.type = LightType.Point; light.color = new Color(1f, 0.9f, 0.75f); light.intensity = 1.6f; light.range = 5f;

        // ---- Énigme 1 (caméras) : un flux par écran. Le premier flux (tableaux, indispensable) va sur l'écran
        //      du bas central, juste en face de la chaise. ----
        string[] screens = { "Ecran_Bas_2", "Ecran_Haut_1", "Ecran_Haut_2", "Ecran_Bas_3", "Ecran_Haut_3", "Ecran_Bas_1" };
        if (feeds.Length != screens.Length)
            throw new System.Exception($"[GameSceneBuilder] {feeds.Length} caméras pour {screens.Length} écrans dans la camionnette.");
        screenRoots = new Transform[screens.Length];
        for (int i = 0; i < screens.Length; i++)
            screenRoots[i] = MakeCameraScreen(FindPart(root, screens[i]), interactables, feeds[i]);

        // ---- Fils : le manuel de l'armoire électrique, pris en main (HeldItemViewer, objet 0) ----
        MakeHoldable(root, "Prendre le manuel", 0, "Camionnette_Manuel");
        // ---- Coffre : la feuille tachée (2 symboles sur 3), pris en main (objet 1) ----
        // Rangée dans le casier, derrière sa porte : tout le casier est touchable, sinon on ne peut pas viser la feuille
        MakeHoldable(root, "Prendre la feuille", 1, "Camionnette_Papier_Coffre",
                     "Casier", "Casier_Porte_Gauche", "Casier_Porte_Droite", "Casier_Papiers", "Casier_Classeurs");
        // ---- Alarme : l'ordinateur (saisie du code de coupure) et le bouton rouge de l'établi ----
        MakePartsClickable(root, "Ordinateur", "ordi", "Commande_Ordinateur");
        MakePartsClickable(root, "Bouton rouge", "", "Commande_Coupure");
        var redButton = FindPart(root, "Commande_Coupure").gameObject;
        var press = redButton.AddComponent<PuzzleTrigger>();
        press.action = PuzzleTrigger.Action.RedButton;
        UnityEventTools.AddPersistentListener(redButton.GetComponent<InteractableObject>().onInteracted, press.Fire);

        // Support assis sur la chaise pivotante (tête sur l'axe de pivot du modèle), regard sur l'écran des tableaux.
        swivelChair = FindPart(root, "Chaise_Bureau");
        var eye = new Vector3(swivelChair.position.x, 1.35f, swivelChair.position.z); // au-dessus du dossier (1,12 m)
        var look = PartBounds(root, screens[0]).center - eye;
        // Ordre des flèches ‹ › du Support : rangée du haut puis du bas, de gauche à droite vu de la chaise
        var right = Vector3.Cross(Vector3.up, look).normalized;
        System.Array.Sort(screenRoots, (a, b) =>
            Mathf.Abs(a.position.y - b.position.y) > 0.1f ? b.position.y.CompareTo(a.position.y)
                                                         : Vector3.Dot(a.position, right).CompareTo(Vector3.Dot(b.position, right)));

        // Retour à la place de stationnement ; le regard du Support suit.
        root.SetPositionAndRotation(parked.GetColumn(3), parked.rotation);
        supportEye = oldFrame.MultiplyPoint3x4(eye);
        supportLook = Quaternion.LookRotation(oldFrame.MultiplyVector(look));
    }

    // Tenue identique à Mini_Infiltre de la carte (barbe et cheveux 02, pantalon, chemise 02).
    const string AvatarPrefabPath = "Assets/Mini Simple Characters Demo/Prefabs/mini simple demo_02.prefab";
    const string AvatarClipsPath = "Assets/Mini Simple Characters Demo/Models/Animations/mini simple characters animations.fbx";

    /// <summary>
    /// Corps de l'Infiltré pour les caméras de surveillance : hors du rig (désactivé chez le Support), sur le layer
    /// CameraOnly (sa propre caméra ne le voit pas), positionné et animé par InfiltreAvatar.
    /// </summary>
    static void MakeInfiltreAvatar(Transform rig, int camOnlyLayer)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPrefabPath);
        if (prefab == null) throw new System.Exception("[GameSceneBuilder] Personnage introuvable : " + AvatarPrefabPath);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.name = "Avatar_Infiltre";
        go.transform.SetPositionAndRotation(rig.position, rig.rotation);
        go.transform.localScale = Vector3.one * 1.15f; // 1,55 m d'origine : à la taille de la capsule du joueur (1,8 m)
        // Matériaux du pack écrits pour le pipeline intégré (Standard) : magenta sous URP. Copie en URP/Lit, même texture.
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = EnsureUrpCopy(mats[i]);
            r.sharedMaterials = mats;
        }
        if (camOnlyLayer >= 0)
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = camOnlyLayer;

        var animator = go.GetComponent<Animator>();
        animator.runtimeAnimatorController = EnsureAvatarController();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // vu seulement à travers des RenderTextures
        var avatar = go.AddComponent<InfiltreAvatar>();
        SetRef(avatar, "source", rig);
        SetRef(avatar, "animator", animator);
    }

    /// <summary>Copie URP/Lit (sauvée dans Assets/Generated) d'un matériau Standard : texture et couleur conservées.</summary>
    static Material EnsureUrpCopy(Material source)
    {
        if (source == null || source.shader.name.StartsWith("Universal Render Pipeline")) return source;
        string path = "Assets/Generated/URP_" + source.name.Replace(' ', '_') + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetTexture("_BaseMap", source.mainTexture);
        mat.SetColor("_BaseColor", source.color);
        mat.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    /// <summary>Contrôleur repos / marche / course piloté par la vitesse au sol (« Vitesse », m/s ; le joueur va à 3 m/s).</summary>
    static RuntimeAnimatorController EnsureAvatarController()
    {
        const string path = "Assets/Generated/Avatar_Infiltre.controller";
        AssetDatabase.DeleteAsset(path);
        var clips = new List<AnimationClip>();
        foreach (var a in AssetDatabase.LoadAllAssetsAtPath(AvatarClipsPath))
            if (a is AnimationClip c && !c.name.StartsWith("__preview")) clips.Add(c);
        AnimationClip Clip(string n) =>
            clips.Find(c => c.name.EndsWith("|" + n)) ?? throw new System.Exception("[GameSceneBuilder] Animation introuvable : " + n);

        var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
        ctrl.CreateBlendTreeInController("Deplacement", out var tree, 0);
        tree.blendParameter = "Vitesse";
        tree.useAutomaticThresholds = false;
        tree.AddChild(Clip("Idle"), 0f);
        tree.AddChild(Clip("Walk"), 2.5f);
        tree.AddChild(Clip("Run"), 5f);
        return ctrl;
    }

    [MenuItem("Le Casse/Construire les scènes")]
    public static void BuildAll()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        textMaterial = EnsureTextMaterial();
        circleSprite = EnsureCircleSprite();
        roundedSprite = EnsureRoundedSprite();
        strokeSprite = EnsureRoundedSprite("Assets/Generated/rounded_stroke.png", 4f);
        glowSprite = EnsureGlowSprite();
        ringSprite = EnsureRingSprite();
        vignetteSprite = EnsureVignetteSprite();
        gridTexture = EnsureGridTexture();
        displayFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Orbitron-Black.ttf");
        bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/OpenSans-Regular.ttf");
        bodyBoldFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/OpenSans-Bold.ttf");
        EnsureLayer("CameraOnly"); // marqueurs visibles seulement par les caméras de surveillance
        // Serveur de données joignable en http:// sur le réseau local pendant la démo (Android bloque le HTTP par défaut)
        PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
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

    // ---------- Helpers du menu (lobby) ----------
    static readonly Color ColorCard = new Color(0.085f, 0.095f, 0.13f, 0.97f);
    static readonly Color ColorStroke = new Color(1f, 1f, 1f, 0.10f);
    static readonly Color ColorInfoLight = new Color(0.55f, 0.80f, 0.90f); // bleu clair lisible sur fond sombre
    static readonly Color ColorOnAccent = new Color(0.12f, 0.10f, 0.06f);
    static readonly Color ColorLaser = new Color(1f, 0.16f, 0.14f);
    static readonly Color ColorFieldDark = new Color(0f, 0f, 0f, 0.40f); // le blanc translucide du jeu ressort gris clair sur les cartes

    static RectTransform MakeStretch(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        StretchFull(rt);
        return rt;
    }

    static Text MakeLabel(Transform parent, string name, string content, Font f, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pos, Vector2 dim)
    {
        var t = MakeText(parent, name, content, size, anchor, pos, dim);
        t.font = f; t.color = color; t.alignment = align;
        return t;
    }

    /// <summary>Change la police du libellé d'un bouton (les polices du menu ont déjà leur graisse, pas de gras simulé).</summary>
    static Text RestyleLabel(GameObject button, Font f, int size)
    {
        var t = button.transform.Find("Label").GetComponent<Text>();
        t.font = f; t.fontSize = size; t.fontStyle = FontStyle.Normal;
        return t;
    }

    /// <summary>Liseré arrondi par-dessus un élément (contour de carte, de champ, de bouton secondaire).</summary>
    static void AddStroke(RectTransform target, Color color)
    {
        var s = MakeImage(target, "Lisere", color, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, false);
        StretchFull(s);
        var img = s.GetComponent<UnityEngine.UI.Image>();
        img.sprite = strokeSprite; img.type = UnityEngine.UI.Image.Type.Sliced;
    }

    static void AddDropShadow(GameObject go)
    {
        var s = go.AddComponent<Shadow>();
        s.effectColor = new Color(0f, 0f, 0f, 0.55f);
        s.effectDistance = new Vector2(0f, -10f);
    }

    static RectTransform MakeCard(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 dim, Color fill, Color stroke, bool shadow)
    {
        var rt = MakeImage(parent, name, fill, anchor, pos, dim, false);
        var img = rt.GetComponent<UnityEngine.UI.Image>();
        img.sprite = roundedSprite; img.type = UnityEngine.UI.Image.Type.Sliced;
        if (shadow) AddDropShadow(rt.gameObject);
        AddStroke(rt, stroke);
        return rt;
    }

    /// <summary>Gros bouton du menu principal : titre + sous-titre explicatif + chevron.</summary>
    static GameObject MakeMenuButton(Transform parent, string name, string title, string subtitle, Vector2 anchor, Vector2 pos, Vector2 dim, bool primary, LobbyButton.Kind kind, string screenId)
    {
        var fill = primary ? ColorAccent : new Color(0.12f, 0.135f, 0.18f, 0.95f);
        var go = MakeLobbyButton(parent, name, title, anchor, pos, dim, fill, kind, screenId);
        var titleColor = primary ? ColorOnAccent : ColorAccent;
        var subColor = primary ? new Color(ColorOnAccent.r, ColorOnAccent.g, ColorOnAccent.b, 0.8f) : ColorTextSecondary;

        var lbl = RestyleLabel(go, displayFont, 44);
        lbl.color = titleColor; lbl.alignment = TextAnchor.MiddleLeft;
        lbl.rectTransform.sizeDelta = new Vector2(dim.x - 140, 64);
        lbl.rectTransform.anchoredPosition = new Vector2(-30, 24);
        MakeLabel(go.transform, "SousTitre", subtitle, bodyFont, 28, subColor, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(-30, -32), new Vector2(dim.x - 140, 44));
        MakeLabel(go.transform, "Chevron", ">", displayFont, 48, titleColor, TextAnchor.MiddleCenter, new Vector2(1, 0.5f), new Vector2(-55, 0), new Vector2(60, 80));
        if (!primary) AddStroke((RectTransform)go.transform, new Color(ColorAccent.r, ColorAccent.g, ColorAccent.b, 0.85f));
        AddDropShadow(go);
        return go;
    }

    static void MakeRoleCard(Transform parent, string name, string role, string desc, Color accent, Vector2 anchor, Vector2 pos)
    {
        var card = MakeCard(parent, name, anchor, pos, new Vector2(430, 170), new Color(0.10f, 0.11f, 0.15f, 0.85f), ColorStroke, false);
        MakeImage(card, "Accent", accent, new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(6, 120), false);
        MakeLabel(card, "Role", role, displayFont, 30, accent, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(15, 45), new Vector2(360, 44));
        MakeLabel(card, "Description", desc, bodyFont, 25, ColorTextSecondary, TextAnchor.UpperLeft, new Vector2(0.5f, 0.5f), new Vector2(15, -25), new Vector2(360, 80));
    }

    static Text MakeFieldLabel(Transform parent, string content, float y)
    {
        return MakeLabel(parent, "Label", content, bodyBoldFont, 24, ColorTextSecondary, TextAnchor.MiddleLeft, new Vector2(0.5f, 0.5f), new Vector2(0, y), new Vector2(820, 40));
    }

    static void MakeOptionSlider(Transform parent, string name, Vector2 pos, VolumeSlider.Target target)
    {
        var slider = MakeSlider(parent, name, new Vector2(0.5f, 0.5f), pos, new Vector2(500, 44), target);
        // Les ancres verticales de la poignée suivent la hauteur du curseur (44) : +12 donne un disque de 56, assez gros pour le doigt.
        ((RectTransform)slider.handleRect).sizeDelta = new Vector2(56, 12);
        slider.transform.Find("Background").GetComponent<UnityEngine.UI.Image>().color = ColorFieldDark;
    }

    /// <summary>Faisceau laser de sécurité qui balaie lentement le fond (halo + trait fin).</summary>
    static void MakeLaser(Transform parent, string name, bool horizontal, float amplitude, float period, float phase, float alpha)
    {
        var line = horizontal ? new Vector2(0f, 0.5f) : new Vector2(0.5f, 0f);
        var lineEnd = horizontal ? new Vector2(1f, 0.5f) : new Vector2(0.5f, 1f);

        var rt = MakeImage(parent, name, new Color(ColorLaser.r, ColorLaser.g, ColorLaser.b, alpha), line, Vector2.zero, Vector2.zero, false);
        rt.GetComponent<UnityEngine.UI.Image>().sprite = glowSprite;
        rt.anchorMin = line; rt.anchorMax = lineEnd;
        rt.sizeDelta = horizontal ? new Vector2(0, 36) : new Vector2(36, 0);
        rt.anchoredPosition = Vector2.zero;

        var core = MakeImage(rt, "Coeur", new Color(1f, 0.45f, 0.40f, alpha * 2f), line, Vector2.zero, Vector2.zero, false);
        core.anchorMin = line; core.anchorMax = lineEnd;
        core.sizeDelta = horizontal ? new Vector2(0, 2) : new Vector2(2, 0);
        core.anchoredPosition = Vector2.zero;

        var fx = rt.gameObject.AddComponent<LobbyFx>();
        fx.mode = horizontal ? LobbyFx.Mode.SweepY : LobbyFx.Mode.SweepX;
        fx.amount = new Vector2(amplitude, 0f); fx.period = period; fx.phase = phase;
    }

    /// <summary>Écran secondaire du lobby : bouton Retour en haut à gauche + carte centrale titrée. Renvoie la carte.</summary>
    static RectTransform MakeModalScreen(Transform parent, string id, string title, out GameObject screen)
    {
        screen = MakeStretch(parent, "Screen_" + id).gameObject;
        var back = MakeLobbyButton(screen.transform, "BoutonRetour", "< RETOUR", new Vector2(0, 1), new Vector2(60 + 130, -50 - 45), new Vector2(260, 90),
                                   ColorNeutral, LobbyButton.Kind.OpenScreen, "main");
        RestyleLabel(back, displayFont, 26);
        var card = MakeCard(screen.transform, "Carte", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 780), ColorCard, ColorStroke, true);
        MakeLabel(card, "Title", title, displayFont, 52, ColorAccent, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 310), new Vector2(940, 80));
        MakeImage(card, "Separateur", ColorStroke, new Vector2(0.5f, 0.5f), new Vector2(0, 255), new Vector2(860, 2), false);
        return card;
    }

    static void BuildLobby()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var half = new Vector2(0.5f, 0.5f);
        var gameFont = font;
        font = bodyFont; // le menu a sa propre typo (Open Sans + Orbitron), le jeu garde la police par défaut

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

        // ===== Fond animé : plan de la banque, lueurs, lasers de sécurité =====
        var bg = MakeStretch(root.transform, "Fond");
        StretchFull(MakeImage(bg, "Base", ColorVoid, half, Vector2.zero, Vector2.zero, false));

        var gridGo = new GameObject("Quadrillage", typeof(RectTransform), typeof(RawImage));
        gridGo.transform.SetParent(bg, false);
        StretchFull((RectTransform)gridGo.transform);
        var grid = gridGo.GetComponent<RawImage>();
        grid.texture = gridTexture; grid.raycastTarget = false;
        grid.color = new Color(0.40f, 0.62f, 0.85f, 0.07f);
        grid.uvRect = new Rect(0f, 0f, 1920f / 128f, 1080f / 128f); // une case de 128 px de référence
        var gridFx = gridGo.AddComponent<LobbyFx>();
        gridFx.mode = LobbyFx.Mode.ScrollUV; gridFx.amount = new Vector2(0.012f, 0.006f);

        var glowGold = MakeImage(bg, "LueurOr", new Color(ColorAccent.r, ColorAccent.g, ColorAccent.b, 0.10f), new Vector2(0, 1), new Vector2(380, -260), new Vector2(1700, 1100), false);
        glowGold.GetComponent<UnityEngine.UI.Image>().sprite = glowSprite;
        var glowTeal = MakeImage(bg, "LueurBleue", new Color(ColorInfo.r, ColorInfo.g, ColorInfo.b, 0.16f), new Vector2(1, 0), new Vector2(-300, 200), new Vector2(1800, 1200), false);
        glowTeal.GetComponent<UnityEngine.UI.Image>().sprite = glowSprite;

        MakeLaser(bg, "Laser_H", true, 430f, 11f, 0f, 0.20f);
        MakeLaser(bg, "Laser_V", false, 880f, 16f, 0.35f, 0.14f);

        var vignette = MakeImage(bg, "Vignette", new Color(0f, 0f, 0f, 0.85f), half, Vector2.zero, Vector2.zero, false);
        StretchFull(vignette);
        vignette.GetComponent<UnityEngine.UI.Image>().sprite = vignetteSprite;

        // Tout le contenu interactif reste dans la zone sûre (encoche, coins arrondis des téléphones).
        var safe = MakeStretch(root.transform, "ZoneSure");
        safe.gameObject.AddComponent<SafeAreaFitter>();

        var screensRoot = MakeStretch(safe, "Screens").gameObject;

        // ===== Écran principal : identité à gauche, actions à droite =====
        var main = MakeStretch(screensRoot.transform, "Screen_main").gameObject;
        var left = new Vector2(0f, 0.5f);
        var right = new Vector2(1f, 0.5f);
        const float margin = 140f;

        MakeLabel(main.transform, "Accroche", "ESCAPE GAME COOPÉRATIF  ·  2 JOUEURS", bodyBoldFont, 28, ColorInfoLight, TextAnchor.MiddleLeft, left, new Vector2(margin + 500, 255), new Vector2(1000, 50));
        var mainTitle = MakeLabel(main.transform, "Title", "LE CASSE", displayFont, 130, ColorAccent, TextAnchor.MiddleLeft, left, new Vector2(margin + 500, 160), new Vector2(1000, 170));
        var titleShadow = mainTitle.gameObject.AddComponent<Shadow>();
        titleShadow.effectColor = new Color(0f, 0f, 0f, 0.7f); titleShadow.effectDistance = new Vector2(0f, -8f);
        MakeImage(main.transform, "TraitOr", ColorAccent, left, new Vector2(margin + 140, 62), new Vector2(280, 8), false);
        MakeLabel(main.transform, "Slogan", "Un infiltré. Un support. Une seule chance.", bodyFont, 38, ColorTextPrimary, TextAnchor.MiddleLeft, left, new Vector2(margin + 500, 0), new Vector2(1000, 60));
        MakeRoleCard(main.transform, "Role_Infiltre", "INFILTRÉ", "Dans la banque : il fouille, crochète et résout les énigmes.", ColorAccent, left, new Vector2(margin + 215, -190));
        MakeRoleCard(main.transform, "Role_Support", "SUPPORT", "Dans la camionnette : il guide avec les caméras et les plans.", ColorInfoLight, left, new Vector2(margin + 215 + 460, -190));

        MakeMenuButton(main.transform, "BoutonRejoindre", "REJOINDRE", "Entre le code de ton partenaire", right, new Vector2(-120 - 320, 100), new Vector2(640, 170), false, LobbyButton.Kind.OpenScreen, "join");
        MakeMenuButton(main.transform, "BoutonCreer", "CRÉER", "Génère un code à lui partager", right, new Vector2(-120 - 320, -100), new Vector2(640, 170), true, LobbyButton.Kind.OpenScreen, "create");
        var optionsButton = MakeLobbyButton(main.transform, "BoutonOptions", "OPTIONS", new Vector2(1, 1), new Vector2(-60 - 130, -50 - 45), new Vector2(260, 90), ColorNeutral, LobbyButton.Kind.OpenScreen, "options");
        RestyleLabel(optionsButton, displayFont, 26);

        // ===== Écran Rejoindre =====
        var joinCard = MakeModalScreen(screensRoot.transform, "join", "REJOINDRE", out var join);
        MakeFieldLabel(joinCard, "NOM DU JOUEUR", 195f);
        var joinName = MakeInput(joinCard, "NomJoueur", "Ton pseudo", half, new Vector2(0, 125), new Vector2(820, 100), 20);
        joinName.image.color = ColorFieldDark;
        AddStroke((RectTransform)joinName.transform, ColorStroke);
        MakeFieldLabel(joinCard, "CODE DE LA SALLE", 40f);
        var joinCode = MakeInput(joinCard, "CodeSalle", "5 caractères", half, new Vector2(0, -40), new Vector2(820, 120), 5);
        joinCode.characterValidation = InputField.CharacterValidation.Alphanumeric;
        joinCode.textComponent.font = displayFont; joinCode.textComponent.fontSize = 60;
        joinCode.textComponent.alignment = TextAnchor.MiddleCenter; joinCode.textComponent.color = ColorAccent;
        ((Text)joinCode.placeholder).alignment = TextAnchor.MiddleCenter;
        joinCode.image.color = ColorFieldDark;
        AddStroke((RectTransform)joinCode.transform, new Color(ColorAccent.r, ColorAccent.g, ColorAccent.b, 0.5f));
        var joinConfirm = MakeLobbyButton(joinCard, "BoutonConfirmerRejoindre", "REJOINDRE LA SALLE", half, new Vector2(0, -195), new Vector2(820, 130), ColorAccent, LobbyButton.Kind.ConfirmJoin, "");
        RestyleLabel(joinConfirm, displayFont, 38);
        var joinStatus = MakeLabel(joinCard, "Statut", "", bodyBoldFont, 30, ColorInfoLight, TextAnchor.MiddleCenter, half, new Vector2(0, -310), new Vector2(900, 60));

        // ===== Écran Créer =====
        var createCard = MakeModalScreen(screensRoot.transform, "create", "CRÉER UNE PARTIE", out var create);
        MakeFieldLabel(createCard, "CODE À PARTAGER", 195f);
        var codeBox = MakeCard(createCard, "CadreCode", half, new Vector2(-120, 115), new Vector2(580, 130), new Color(0f, 0f, 0f, 0.35f), new Color(ColorAccent.r, ColorAccent.g, ColorAccent.b, 0.6f), false);
        var codeText = MakeLabel(codeBox, "Code", "-----", displayFont, 80, ColorAccent, TextAnchor.MiddleCenter, half, Vector2.zero, new Vector2(560, 120));
        var regen = MakeLobbyButton(createCard, "BoutonRegenerer", "NOUVEAU\nCODE", half, new Vector2(300, 115), new Vector2(220, 130), ColorNeutral, LobbyButton.Kind.RegenerateCode, "");
        RestyleLabel(regen, displayFont, 24).lineSpacing = 1.1f;
        MakeFieldLabel(createCard, "NOM DU JOUEUR", 20f);
        var createName = MakeInput(createCard, "NomJoueur", "Ton pseudo", half, new Vector2(0, -50), new Vector2(820, 100), 20);
        createName.image.color = ColorFieldDark;
        AddStroke((RectTransform)createName.transform, ColorStroke);
        var createConfirm = MakeLobbyButton(createCard, "BoutonConfirmerCreer", "CRÉER LA SALLE", half, new Vector2(0, -195), new Vector2(820, 130), ColorAccent, LobbyButton.Kind.ConfirmCreate, "");
        RestyleLabel(createConfirm, displayFont, 38);
        var createStatus = MakeLabel(createCard, "Statut", "", bodyBoldFont, 30, ColorInfoLight, TextAnchor.MiddleCenter, half, new Vector2(0, -310), new Vector2(900, 60));

        // ===== Écran Options =====
        var optionsCard = MakeModalScreen(screensRoot.transform, "options", "OPTIONS", out var options);
        MakeLabel(optionsCard, "MusicLabel", "Musique", bodyBoldFont, 34, ColorTextPrimary, TextAnchor.MiddleLeft, half, new Vector2(-250, 170), new Vector2(320, 60));
        MakeOptionSlider(optionsCard, "MusicSlider", new Vector2(160, 170), VolumeSlider.Target.Music);
        MakeLabel(optionsCard, "SfxLabel", "Effets sonores", bodyBoldFont, 34, ColorTextPrimary, TextAnchor.MiddleLeft, half, new Vector2(-250, 60), new Vector2(320, 60));
        MakeOptionSlider(optionsCard, "SfxSlider", new Vector2(160, 60), VolumeSlider.Target.Sfx);
        MakeLabel(optionsCard, "MuteLabel", "Couper le son", bodyBoldFont, 34, ColorTextPrimary, TextAnchor.MiddleLeft, half, new Vector2(-250, -50), new Vector2(320, 60));
        var mute = MakeToggle(optionsCard, "MuteToggle", half, new Vector2(-50, -50));
        mute.targetGraphic.color = ColorFieldDark;
        AddStroke((RectTransform)mute.targetGraphic.transform, ColorStroke);
        MakeImage(optionsCard, "Separateur", ColorStroke, half, new Vector2(0, -140), new Vector2(860, 2), false);
        MakeFieldLabel(optionsCard, "DÉVELOPPEMENT", -185f);
        var localButton = MakeLobbyButton(optionsCard, "BoutonTestLocal", "Mode test local (sans réseau)", half, new Vector2(0, -270), new Vector2(820, 100), ColorNeutral, LobbyButton.Kind.PlayLocal, "");
        RestyleLabel(localButton, bodyBoldFont, 32);

        // ===== Voyant de connexion (visible sur tous les écrans) =====
        var pill = MakeCard(safe, "StatutConnexion", Vector2.zero, new Vector2(60 + 190, 50 + 32), new Vector2(380, 64), new Color(0f, 0f, 0f, 0.5f), ColorStroke, false);
        var dot = MakeImage(pill, "Voyant", ColorInfoLight, new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(16, 16), false);
        dot.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var dotFx = dot.gameObject.AddComponent<LobbyFx>();
        dotFx.mode = LobbyFx.Mode.Pulse; dotFx.amount = new Vector2(0.3f, 1f); dotFx.period = 1.6f;
        var connectionStatus = MakeLabel(pill, "Texte", "Connexion...", bodyFont, 26, ColorTextSecondary, TextAnchor.MiddleLeft, new Vector2(0, 0.5f), new Vector2(64 + 150, 0), new Vector2(300, 50));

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
        lobby.connectionStatusText = connectionStatus;
        lobby.introFont = displayFont;

        var screens = screensRoot.AddComponent<LobbyScreens>();
        screens.screens = new[]
        {
            new LobbyScreens.Entry { id = "main", panel = main },
            new LobbyScreens.Entry { id = "join", panel = join },
            new LobbyScreens.Entry { id = "create", panel = create },
            new LobbyScreens.Entry { id = "options", panel = options },
        };

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Lobby.unity");
        font = gameFont;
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
        RenderSettings.fogStartDistance = 34f; // la banque fait jusqu'à ~39 m de diagonale (emprise 30x25) ; au-delà, le quartier se perd dans le brouillard
        RenderSettings.fogEndDistance = 58f; // s'estompe juste avant le far clip des caméras (60 m)
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.21f, 0.24f);

        var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        var env = new GameObject("Environment");
        int camOnlyLayer = LayerMask.NameToLayer("CameraOnly");

        // ================= BANQUE (Joueur A) — carte complète Blender : banque sur 2 niveaux + quartier =================
        var feeds = BuildBanque(env.transform, camOnlyLayer, out Vector3 spawnPoint, out Quaternion spawnRotation);

        // ================= CAMIONNETTE (Joueur B) — garée dans la rue de la carte =================
        BuildCamionnette(env.transform.Find("Banque"), feeds, out Vector3 supportEye, out Quaternion supportLook, out Transform swivelChair, out Transform[] screenRoots);

        // ================= RIG A : Infiltré =================
        var rigA = new GameObject("RigInfiltre", typeof(CharacterController));
        rigA.transform.SetPositionAndRotation(spawnPoint, spawnRotation);
        var cc = rigA.GetComponent<CharacterController>();
        cc.height = 1.8f; cc.center = new Vector3(0, 0.9f, 0); cc.radius = 0.3f;
        var pivotA = new GameObject("CameraPivot"); pivotA.transform.SetParent(rigA.transform, false);
        pivotA.transform.localPosition = new Vector3(0, 1.6f, 0);
        var camA = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
        camA.transform.SetParent(pivotA.transform, false);
        camA.tag = "MainCamera";
        var camAComp = camA.GetComponent<Camera>();
        camAComp.farClipPlane = 60f; // au-delà, le quartier est noyé dans le brouillard
        if (camOnlyLayer >= 0) camAComp.cullingMask = ~(1 << camOnlyLayer); // ne voit pas les marqueurs réservés aux caméras de surveillance
        camAComp.clearFlags = CameraClearFlags.SolidColor;
        camAComp.backgroundColor = ColorVoid; // se fond avec le brouillard au-delà du far clip
        var fps = rigA.AddComponent<FirstPersonPlayerController>();
        var xhair = rigA.AddComponent<CrosshairInteractor>();
        MakeInfiltreAvatar(rigA.transform, camOnlyLayer);

        var hudA = MakeCanvas("HUD_Infiltre", rigA.transform, 10);
        var joy = MakeJoystick(hudA.transform);
        var reticule = MakeImage(hudA.transform, "Reticule", ColorAccent, half, Vector2.zero, new Vector2(12, 12), false);
        reticule.GetComponent<UnityEngine.UI.Image>().sprite = circleSprite;
        var interactBtn = MakeButton(hudA.transform, "BoutonInteragir", "Interagir", new Vector2(1, 0), new Vector2(-260, 260), new Vector2(340, 150), ColorAccent, PuzzleButton.Kind.Close, 0);
        Object.DestroyImmediate(interactBtn.GetComponent<PuzzleButton>());
        var interactLabel = interactBtn.transform.Find("Label").GetComponent<Text>();

        SetRef(fps, "joystick", joy); SetRef(fps, "cameraPivot", pivotA.transform);
        SetRef(xhair, "playerCamera", camA.GetComponent<Camera>());
        SetRef(xhair, "interactButton", interactBtn.GetComponent<Button>());
        SetRef(xhair, "interactLabel", interactLabel);
        // Lire un papier (derrière le tableau, flanc du boîtier du levier) sans déclencher l'action de l'objet
        var zoomBtn = MakeButton(hudA.transform, "BoutonZoomer", "Zoomer", new Vector2(1, 0), new Vector2(-260, 440), new Vector2(340, 130), ColorInfo, PuzzleButton.Kind.Close, 0);
        Object.DestroyImmediate(zoomBtn.GetComponent<PuzzleButton>());
        zoomBtn.SetActive(false);
        SetRef(xhair, "zoomButton", zoomBtn.GetComponent<Button>());

        // Panneaux de A
        var pDigi = MakePanel(hudA.transform, "digicode", "DIGICODE — BUREAU DU DIRECTEUR");
        var padOffice = MakeKeypad(pDigi.transform, KeypadPanel.Target.Office, new Vector2(0, 20));
        padOffice.worldDisplay = digicodeScreen;

        // Coffre : pas de fond, on voit la porte en Mode Inspection ; commandes de la molette en bas, à droite du joystick
        var pSafe = new GameObject("Panel_safe", typeof(RectTransform));
        pSafe.transform.SetParent(hudA.transform, false);
        StretchFull((RectTransform)pSafe.transform);
        pSafe.SetActive(false);
        var bottom = new Vector2(0.5f, 0f);
        MakeLive(pSafe.transform, "Progression", LiveText.Source.SafeProgress, "Symboles validés :  {0}", 46, new Vector2(0.5f, 1f), new Vector2(0, -270), new Vector2(1200, 80));
        MakeButton(pSafe.transform, "Gauche", "‹  Tourner", bottom, new Vector2(-110, 150), new Vector2(300, 170), ColorNeutral, PuzzleButton.Kind.DialLeft, 0);
        MakeButton(pSafe.transform, "Droite", "Tourner  ›", bottom, new Vector2(210, 150), new Vector2(300, 170), ColorNeutral, PuzzleButton.Kind.DialRight, 0);
        MakeButton(pSafe.transform, "Valider", "VALIDER LE SYMBOLE", bottom, new Vector2(640, 150), new Vector2(500, 170), ColorAccent, PuzzleButton.Kind.DialValidate, 0);
        MakeButton(pSafe.transform, "Quitter", "Quitter", bottom, new Vector2(640, 340), new Vector2(300, 110), ColorNeutral, PuzzleButton.Kind.Close, 0);

        var pInspect = new GameObject("Panel_inspect", typeof(RectTransform));
        pInspect.transform.SetParent(hudA.transform, false);
        StretchFull((RectTransform)pInspect.transform);
        pInspect.SetActive(false);
        MakeButton(pInspect.transform, "BoutonQuitter", "Quitter", bottom, new Vector2(0, 110), new Vector2(300, 110), ColorNeutral, PuzzleButton.Kind.Close, 0);

        var panelsA = hudA.gameObject.AddComponent<PuzzlePanels>();
        panelsA.panels = new[]
        {
            new PuzzlePanels.Entry { id = "digicode", panel = pDigi },
            new PuzzlePanels.Entry { id = "safe", panel = pSafe },
            new PuzzlePanels.Entry { id = "inspect", panel = pInspect },
        };

        rigA.SetActive(false);

        // ================= RIG B : Support =================
        var rigB = new GameObject("RigSupport");
        rigB.transform.position = supportEye; // assis sur la chaise de bureau du modèle
        rigB.transform.rotation = supportLook; // face au mur d'écrans (-Z), regard sur l'écran des tableaux
        var camB = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
        camB.transform.SetParent(rigB.transform, false);
        camB.tag = "MainCamera";
        var camBComp = camB.GetComponent<Camera>();
        camBComp.farClipPlane = 60f; // idem
        camBComp.clearFlags = CameraClearFlags.SolidColor;
        camBComp.backgroundColor = ColorVoid;
        var look = rigB.AddComponent<VanLookController>();
        SetRef(look, "vanCamera", camB.GetComponent<Camera>());
        SetRef(look, "swivel", swivelChair);

        var hudB = MakeCanvas("HUD_Support", rigB.transform, 10);

        // Pas de panneau plein écran ici : on inspecte l'écran touché en vrai (Mode Inspection),
        // juste un petit bouton flottant pour sortir, sans cacher la vue. Chaque écran a sa propre caméra.
        var pCam = new GameObject("Panel_cameras", typeof(RectTransform));
        pCam.transform.SetParent(hudB.transform, false);
        StretchFull((RectTransform)pCam.transform);
        pCam.SetActive(false);

        MakeButton(pCam.transform, "BoutonQuitter", "Quitter", new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(300, 110), ColorNeutral, PuzzleButton.Kind.Close, 0);
        // Passer directement à la caméra précédente / suivante (CameraScreenCycler), sur les bords de l'écran
        MakeButton(pCam.transform, "CameraPrecedente", "‹", new Vector2(0f, 0.5f), new Vector2(110, 0), new Vector2(150, 220), ColorAccent, PuzzleButton.Kind.CamPrev, 0);
        MakeButton(pCam.transform, "CameraSuivante", "›", new Vector2(1f, 0.5f), new Vector2(-110, 0), new Vector2(150, 220), ColorAccent, PuzzleButton.Kind.CamNext, 0);

        // Document tenu en main : pas de fond, juste de quoi le reposer
        var pHold = new GameObject("Panel_tenir", typeof(RectTransform));
        pHold.transform.SetParent(hudB.transform, false);
        StretchFull((RectTransform)pHold.transform);
        pHold.SetActive(false);
        MakeButton(pHold.transform, "BoutonReposer", "Reposer", new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(300, 110), ColorNeutral, PuzzleButton.Kind.Close, 0);
        // Tourner les pages du manuel (affichés par HeldItemViewer seulement pour un livret)
        var pageButtons = new GameObject("BoutonsPages", typeof(RectTransform));
        pageButtons.transform.SetParent(pHold.transform, false);
        StretchFull((RectTransform)pageButtons.transform);
        MakeButton(pageButtons.transform, "PagePrecedente", "‹  Page", new Vector2(0.5f, 0), new Vector2(-360, 110), new Vector2(280, 110), ColorAccent, PuzzleButton.Kind.PagePrev, 0);
        MakeButton(pageButtons.transform, "PageSuivante", "Page  ›", new Vector2(0.5f, 0), new Vector2(360, 110), new Vector2(280, 110), ColorAccent, PuzzleButton.Kind.PageNext, 0);
        pageButtons.SetActive(false);
        var manual = MakeHeldManual(camB.transform, FindPart(env.transform.Find("Banque"), "Camionnette_Manuel"));
        var paper = MakeHeldPaper(camB.transform, FindPart(env.transform.Find("Banque"), "Camionnette_Papier_Coffre"));

        var pOrdi = MakePanel(hudB.transform, "ordi", "ORDINATEUR — COUPURE D'ALIMENTATION");
        MakeKeypad(pOrdi.transform, KeypadPanel.Target.Breaker, new Vector2(0, 20));

        var panelsB = hudB.gameObject.AddComponent<PuzzlePanels>();
        panelsB.panels = new[]
        {
            new PuzzlePanels.Entry { id = "cameras", panel = pCam },
            new PuzzlePanels.Entry { id = "tenir", panel = pHold },
            new PuzzlePanels.Entry { id = "ordi", panel = pOrdi },
        };

        rigB.SetActive(false);

        // ================= Sortie : quitter la banque avec le diamant =================
        // Emprise de la dalle du RDC (le sous-sol est dessous), élargie de 0,6 m : il faut avoir franchi les portes.
        var bankBounds = PartBounds(env.transform.Find("Banque"), "Dalle_Sol");
        bankBounds.SetMinMax(new Vector3(bankBounds.min.x - 0.6f, -6f, bankBounds.min.z - 0.6f),
                             new Vector3(bankBounds.max.x + 0.6f, 5f, bankBounds.max.z + 0.6f));
        var exitZone = new GameObject("Sortie_Banque").AddComponent<ExitZone>();
        exitZone.transform.SetParent(env.transform, false);
        exitZone.infiltre = rigA.transform;
        exitZone.bank = bankBounds;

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
        var heldGo = new GameObject("HeldItemViewer"); heldGo.transform.SetParent(managersGame.transform, false);
        var held = heldGo.AddComponent<HeldItemViewer>();
        SetRef(held, "viewCamera", camBComp);
        SetRefArray(held, "items", new Object[] { manual, paper });
        SetRefArray(held, "disableWhileHolding", new Object[] { look });
        SetRef(held, "pageButtons", pageButtons);

        var inspectionGo = new GameObject("InspectionController"); inspectionGo.transform.SetParent(managersGame.transform, false);
        var inspection = inspectionGo.AddComponent<InspectionController>();
        SetRef(inspection, "infiltreCamera", camA.transform);
        SetRefArray(inspection, "infiltreDisable", new Object[] { fps, xhair });
        SetRef(inspection, "supportCamera", camB.transform);
        SetRefArray(inspection, "supportDisable", new Object[] { look });
        var cycler = inspectionGo.AddComponent<CameraScreenCycler>();
        var screenPoints = new Object[screenRoots.Length];
        for (int i = 0; i < screenRoots.Length; i++) screenPoints[i] = screenRoots[i].Find("InspectPoint");
        SetRefArray(cycler, "inspectPoints", screenPoints);
        SetRefArray(cycler, "screens", screenRoots);

        // ================= UI partagée =================
        var ui = MakeCanvas("UI_Partage", null, 20);
        var chrono = MakeLive(ui.transform, "Chrono", LiveText.Source.Timer, "{0}", 80, new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(500, 110));
        chrono.GetComponent<Text>().color = ColorAccent; chrono.GetComponent<Text>().fontStyle = FontStyle.Bold;
        var toast = MakeLive(ui.transform, "Toast", LiveText.Source.Toast, "{0}", 48, new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(1500, 100));
        toast.GetComponent<Text>().color = new Color(1f, 0.82f, 0.35f);
        toast.GetComponent<Text>().fontStyle = FontStyle.Bold;
        // Seulement pendant la coupure de courant : la fenêtre pour abaisser le levier
        var powerCut = MakeLive(ui.transform, "Coupure", LiveText.Source.PowerCut, "{0}", 48, new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(1000, 80));
        powerCut.GetComponent<Text>().color = ColorDanger;
        powerCut.GetComponent<Text>().fontStyle = FontStyle.Bold;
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
