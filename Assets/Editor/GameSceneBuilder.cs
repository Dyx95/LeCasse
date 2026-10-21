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
    // ===== BANQUE : pièces modélisées sous Blender (Assets/Resources/Banque_3D/*.glb) =====
    // ========================================================================================

    const string BankModelDir = "Assets/Resources/Banque_3D/";

    /// <summary>
    /// Pièces de la banque et leur décalage. Les fichiers exportés en coordonnées monde tombent déjà à leur
    /// place (X Unity = -X Blender, Z Unity = -Y Blender). salle_reu, Bureau_dir et guichet ont été exportés
    /// dans leur repère local : le décalage recale leur sol sur l'emprise du plan.
    /// </summary>
    static readonly (string file, Vector3 offset)[] BankRooms =
    {
        ("hall", Vector3.zero), ("couloir", Vector3.zero), ("bureaux", Vector3.zero),
        ("salle_reu", new Vector3(-14.065f, 0f, -11.57f)),
        ("Bureau_dir", new Vector3(-15.42f, 0f, -8.65f)),
        ("guichet", new Vector3(-10.965f, 0f, -4.27f)),
        ("personnel", Vector3.zero), ("local_elec", Vector3.zero), ("toilette", Vector3.zero), ("escalier", Vector3.zero),
        ("coffre-fort", Vector3.zero), ("securite", Vector3.zero), ("sas", Vector3.zero), ("travail", Vector3.zero),
        ("reserve", Vector3.zero), ("serveur", Vector3.zero), ("palier", Vector3.zero),
    };

    // Objets laissés par erreur dans un export (modèle de duplication posé à l'origine).
    // Doublons pleins des murs du palier, qui ferment l'escalier : PS_Mur_Droit (0,3 m trop à l'ouest, bloque aussi la
    // porte du poste) et Es_Cage_Haut_SS (bloc sans ouverture, le palier fournit déjà le mur percé de la sortie d'escalier).
    // Escalier du modèle (U arrivant au nord, sur le palier) et gaine d'ascenseur : remplacés par BuildStairwell.
    static readonly string[] BankHiddenParts =
    {
        "SF_Colonne_Modele", "PS_Mur_Droit", "Es_Cage_Haut_SS",
        "Es_Escalier", "Es_Nez_De_Marche", "Es_Garde_Corps", "Es_Plaques_Niveau", "Es_Cloison_Escalier_Ascenseur",
        "Es_Gaine_Guides", "Es_Gaine_Fond_Cuvette", "Ascenseur_Cabine", "Ascenseur_Panneau_Commande",
        "Es_Cage_Gauche_SS", "Es_Cage_Bas_SS",
    };
    // Équipements du poste fixés sur PS_Mur_Droit : recollés sur la vraie cloison (0,1 m plus à l'est) et décalés hors
    // de l'embrasure de la porte du palier, qu'ils rendaient trop étroite pour la capsule du joueur.
    static readonly string[] BankSecurityWallItems = { "Centrale_Alarme", "Interrupteur_Coupure_Alarme", "PS_Plaque_Coupure" };
    // Objets traversables : pas de collider.
    static readonly string[] BankNoCollider = { "Barriere_Laser_Faisceaux" };
    // Plaques et signalétique : décoratives, et celles posées au-dessus ou dans les embrasures (vers 1,8 m)
    // accrochaient la tête du joueur.
    static bool IsBankSign(string n) => n.Contains("Plaque");

    // Sièges traversables : autour des tables, ils ne laissaient pas la place de passer (salle du personnel coupée en
    // trois, local électrique et toilettes inaccessibles).
    static bool IsBankSeat(string n) => n.Contains("Chaise") || n.Contains("Tabouret") || n.Contains("Fauteuil");

    // Portes dont le sens d'ouverture est imposé (vers le sol de la pièce indiquée) :
    // - porte blindée et grille de jour : dans la salle forte (côté sas, le battant blindé couvrirait en partie la
    //   porte voisine du poste de sécurité) ;
    // - portes donnant sur la cage d'escalier : jamais dans la cage, où le battant barrerait la 2e volée.
    static readonly (string door, string floor)[] BankDoorSwing =
    {
        ("Porte_Salle_Forte", "SF_Sol"), ("Grille_Salle_Forte", "SF_Sol"),
        ("Porte_Sas_Escalier", "SAS_Sol"), ("Porte_Salle_Serveurs", "SV_Sol"),
    };

    static bool IsBankDoor(string n) =>
        (n.StartsWith("Porte_") || n.StartsWith("Grille_")) && !n.StartsWith("Porte_Entree") && !n.EndsWith("_Plaque");

    static Vector3 SnapHorizontal(Vector3 v) =>
        Mathf.Abs(v.x) >= Mathf.Abs(v.z) ? new Vector3(Mathf.Sign(v.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(v.z));

    /// <summary>
    /// Porte à charnière : le pivot du modèle est sur la charnière, la porte pivote de 90° à chaque interaction.
    /// Elle s'ouvre du côté le plus dégagé (la pièce plutôt que le couloir) pour que le battant ouvert ne barre pas
    /// un passage étroit. Nécessite les colliders des murs et de toutes les portes fermées (voir CloseDoor), sinon
    /// la sonde traverse l'embrasure d'en face et prend un couloir pour une pièce.
    /// </summary>
    static void CloseDoor(GameObject door)
    {
        var e = door.transform.localEulerAngles;
        door.transform.localEulerAngles = new Vector3(e.x, Mathf.Round(e.y / 90f) * 90f, e.z);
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
            SetZoomZone(go, display, panelId);
            if (inspectFrom == null) continue;
            var io = go.GetComponent<InteractableObject>();
            SetRef(io, "inspectFrom", inspectFrom);
            SetRef(io, "inspectTarget", focus);
        }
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
    static RenderTexture CameraOnModel(Transform bank, string modelName, Vector3 target, string rtName)
    {
        var model = PartBounds(bank, modelName).center;
        return SurveillanceCamera("Cam_" + modelName, bank, model + (target - model).normalized * 0.2f, target, rtName);
    }

    /// <summary>
    /// Cage d'escalier refaite pour suivre le plan du sous-sol. L'escalier en U du modèle repartait vers le nord et
    /// arrivait sur le palier : il fallait traverser le poste de sécurité pour rejoindre le sas, et les portes du sas et
    /// de la salle des serveurs donnaient sous les marches. Celui-ci tourne sur toute la largeur de la cage (gaine
    /// d'ascenseur comprise ; l'ascenseur reste une téléportation par ses portes) : volée 1 le long du mur nord vers
    /// l'est, palier intermédiaire contre le mur est, volée 2 le long du mur sud vers l'ouest, arrivée au sud-ouest
    /// devant les portes du sas et des serveurs. Sous le palier du RDC, un passage relie l'arrivée au palier nord.
    /// Coordonnées en X/Y Blender (Unity x = -X, z = -Y), hauteurs Unity.
    /// </summary>
    static void BuildStairwell(Transform bank)
    {
        Material Mat(string part) => FindPart(bank, part).GetComponent<Renderer>().sharedMaterial;
        var granite = Mat("Es_Escalier");
        var beton = Mat("Es_Cage_Gauche_SS");
        var mur = Mat("Es_Cloison_Escalier_Ascenseur");
        var bois = Mat("Es_Garde_Corps");
        var sol = Mat("PL_Sol");
        var plafond = Mat("Es_Plafond_Cage");
        var root = new GameObject("Escalier_Plan").transform;
        root.SetParent(FindPart(bank, "Es_Escalier").parent, false);

        void Part(string n, float x0, float x1, float y0, float y1, float h0, float h1, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(-(x0 + x1) / 2f, (h0 + h1) / 2f, -(y0 + y1) / 2f);
            go.transform.localScale = new Vector3(x1 - x0, h1 - h0, y1 - y0);
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        const float west = 15.37f, east = 19.17f, south = 4.48f, north = 6.93f, split = 5.70f;
        const float landingEnd = 16.80f; // palier du RDC (porte X 15,87..16,76) et arrivée au sous-sol (porte des serveurs jusqu'à X 16,78)
        const float midStart = 18.37f;   // palier intermédiaire contre le mur est
        const int risers = 9;            // par volée : 9 × 16,7 cm = 1,5 m
        const float rise = 1.5f / risers;
        float tread = (midStart - landingEnd) / (risers - 1);

        Part("Sol_Cage", west, east, 4.19f, north, -3.3f, -3f, sol); // jusqu'au nu du mur des serveurs : seuil de leur porte
        Part("Palier_RDC", west, landingEnd, split, north, -0.25f, 0f, granite);
        Part("Palier_Intermediaire", midStart, east, south, north, -3f, -1.5f, granite);
        for (int i = 1; i < risers; i++)
        {
            float a0 = landingEnd + (i - 1) * tread;
            Part("Marche_Volee1_" + i, a0, a0 + tread, split, north, -3f, -i * rise, granite);
            float b1 = midStart - (i - 1) * tread;
            Part("Marche_Volee2_" + i, b1 - tread, b1, south, split, -3f, -1.5f - i * rise, granite);
        }
        // Mur d'échiffre entre les volées (garde-corps de la volée 1) et garde-corps du palier du RDC au-dessus de l'arrivée.
        Part("Mur_Echiffre", landingEnd, midStart, split - 0.05f, split + 0.05f, -3f, 1f, mur);
        Part("Garde_Corps_Palier_RDC", west, landingEnd, split - 0.03f, split + 0.03f, 0f, 1f, bois);

        // Murs de la cage remplaçant les blocs pleins du modèle, percés aux portes du sas et de la salle des serveurs.
        Part("Mur_Cage_Ouest", 15.27f, west, 5.67f, 7.03f, -3.3f, 0f, beton);         // côté poste de sécurité
        Part("Mur_Cage_Ouest_Haut", 15.27f, west, 4.19f, 5.67f, -0.3f, 0f, beton);     // au-dessus du mur percé du sas
        Part("Mur_Cage_Sud_1", west, 15.89f, 4.19f, south, -3f, 0f, beton);
        Part("Mur_Cage_Sud_Linteau", 15.89f, 16.79f, 4.19f, south, -0.91f, 0f, beton);
        Part("Mur_Cage_Sud_2", 16.79f, east, 4.19f, south, -3f, 0f, beton);
        Part("Plafond_Raccord", 17.25f, 17.35f, south, north, 2.7f, 2.75f, plafond);  // fente laissée par la cloison retirée

        // Appliques de la cloison retirée : reposées sur le mur est (palier intermédiaire et haut de la cage).
        foreach (var n in new[] { "Es_Applique_RDC", "Es_Applique_Palier" })
            FindPart(bank, n).position += new Vector3(-(east - 17.25f), 0f, 0f);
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
    /// Assemble la banque à partir des 17 pièces Blender, ajoute les collisions, rend les portes et l'ascenseur
    /// utilisables, branche les énigmes de l'Infiltré (tableaux du hall, armoire électrique, coffre, levier)
    /// et place les 6 caméras de surveillance sur les modèles de caméras. Retourne les flux des 6 écrans de la
    /// camionnette, le premier étant celui qui montre le tableau à décrocher.
    /// </summary>
    static RenderTexture[] BuildBanque(Transform env, int camOnlyLayer, out Vector3 spawnPoint, out Quaternion spawnRotation)
    {
        var bank = new GameObject("Banque").transform;
        bank.SetParent(env, false);

        foreach (var (file, offset) in BankRooms)
        {
            string path = BankModelDir + file + ".glb";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new System.Exception("[GameSceneBuilder] Pièce introuvable : " + path);
            var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab, bank);
            room.transform.SetPositionAndRotation(offset, Quaternion.identity);
            // Dépaqueté pour pouvoir rattacher les plaques aux portes (reparentage interdit dans une instance de prefab).
            PrefabUtility.UnpackPrefabInstance(room, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        }

        foreach (var t in bank.GetComponentsInChildren<Transform>(true))
            if (System.Array.IndexOf(BankHiddenParts, t.name) >= 0) t.gameObject.SetActive(false);
        foreach (var n in BankSecurityWallItems) FindPart(bank, n).position += new Vector3(0.1f, 0f, 0.2f);

        // Collisions : sols, murs, escalier, mobilier. Les portes ont un collider propre qui pivote avec elles.
        var doors = new List<GameObject>();
        foreach (var t in bank.GetComponentsInChildren<Transform>(true))
            if (IsBankDoor(t.name)) doors.Add(t.gameObject);
        // Plaque nominative posée sur le battant : elle suit la porte au lieu de rester suspendue dans l'embrasure.
        foreach (var door in doors)
        {
            var plate = door.transform.parent.Find(door.name + "_Plaque");
            if (plate != null) plate.SetParent(door.transform, true);
        }
        foreach (var mf in bank.GetComponentsInChildren<MeshFilter>(true))
        {
            var go = mf.gameObject;
            if (System.Array.IndexOf(BankNoCollider, go.name) >= 0 || IsBankSeat(go.name) || IsBankSign(go.name) || doors.Contains(go)) continue;
            go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        foreach (var door in doors) CloseDoor(door);
        Physics.SyncTransforms(); // MakeDoor sonde les murs et les portes fermées pour choisir le sens d'ouverture
        foreach (var door in doors)
        {
            Vector3? toward = null;
            foreach (var (name, floor) in BankDoorSwing)
                if (name == door.name) toward = PartBounds(bank, floor).center;
            MakeDoor(door, toward);
        }

        // Raccord entre pièces : seuil sous la porte blindée (aucun sol dans l'épaisseur du mur entre sas et salle forte).
        var sasFloor = PartBounds(bank, "SAS_Sol");
        var vaultFloor = PartBounds(bank, "SF_Sol");
        var vaultDoor = PartBounds(bank, "Porte_Salle_Forte");
        var sill = GameObject.CreatePrimitive(PrimitiveType.Cube);
        sill.name = "Seuil_Salle_Forte";
        sill.transform.SetParent(bank, false);
        sill.transform.position = new Vector3((sasFloor.max.x + vaultFloor.min.x) / 2f, sasFloor.max.y - 0.05f, vaultDoor.center.z);
        sill.transform.localScale = new Vector3(vaultFloor.min.x - sasFloor.max.x + 0.04f, 0.1f, vaultDoor.size.z);
        sill.GetComponent<Renderer>().sharedMaterial = FindPart(bank, "SF_Sol").GetComponent<Renderer>().sharedMaterial;

        BuildStairwell(bank);

        // ---- Énigme 1 : les 5 tableaux du hall (le bon est signalé aux caméras par un cadre rouge) ----
        var hallCenter = PartBounds(bank, "Hall_Sol_Marbre").center;
        string[] roman = { "I", "II", "III", "IV", "V" };
        for (int i = 0; i < roman.Length; i++)
        {
            var painting = FindPart(bank, "Tableau_Hall_" + roman[i]);
            var b = PartBounds(bank, painting.name);
            var axis = b.size.x < b.size.z ? Vector3.right : Vector3.forward;
            var n = axis * Mathf.Sign(Vector3.Dot(hallCenter - b.center, axis)); // vers l'intérieur du hall
            float thin = Mathf.Abs(n.x) > 0.5f ? b.size.x : b.size.z;

            var io = painting.gameObject.AddComponent<InteractableObject>();
            SetEnum(io, "type", 0);
            SetStr(io, "itemId", "tableau_" + (i + 1));
            SetStr(io, "displayName", "Tableau " + roman[i]);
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
        }

        // ---- Énigme 2 : l'armoire électrique du local électrique (écran LCD + fils) ----
        var cabinet = PartBounds(bank, "Armoire_Electrique_Corps");
        var elecFloor = PartBounds(bank, "El_Sol").center;
        MakeInspectPoints(bank, "Armoire_Electrique", cabinet, SnapHorizontal(elecFloor - cabinet.center), 1.3f, out var cabFocus, out var cabInspect);
        MakePuzzleParts(bank, "Armoire électrique", "wire", cabFocus, cabInspect,
            "Armoire_Electrique_Corps", "Armoire_Electrique_Porte", "Ecran_LCD_Boitier",
            "Fil_Blanc", "Fil_Bleu", "Fil_Jaune", "Fil_Noir", "Fil_Rouge", "Fil_Vert");

        // ---- Énigme 3 : le coffre-fort de la salle forte (inspection face à sa porte) ----
        var safeDoor = PartBounds(bank, "Coffre_Fort_Porte");
        var safeBody = PartBounds(bank, "Coffre_Fort_Corps");
        MakeInspectPoints(bank, "Coffre", safeDoor, SnapHorizontal(safeDoor.center - safeBody.center), 1.4f, out var safeFocus, out var safeInspect);
        MakePuzzleParts(bank, "Coffre-fort", "safe", safeFocus, safeInspect, "Coffre_Fort_Porte", "Coffre_Fort_Corps");

        // ---- Énigme 4 : le levier de synchronisation, à côté du coffre ----
        MakePuzzleParts(bank, "Levier", "lever", null, null, "Levier_Synchro", "SF_Levier_Support");

        // ---- Ascenseur : RDC (couloir) <-> sous-sol (palier), arrivée face aux portes ouvertes côté couloir/palier ----
        var cabin = PartBounds(bank, "Ascenseur_Porte_G");
        cabin.Encapsulate(PartBounds(bank, "Ascenseur_Porte_D"));
        MakeElevator(bank, "Ascenseur_RDC", new[] { "Ascenseur_Porte_G", "Ascenseur_Porte_D", "Ascenseur_Bouton_Appel" },
                     new Vector3(cabin.center.x, -2.95f, -7.8f), 180f);
        MakeElevator(bank, "Ascenseur_SousSol", new[] { "Ascenseur_Porte_SS_G", "Ascenseur_Porte_SS_D", "Ascenseur_Bouton_Appel_SS" },
                     new Vector3(cabin.center.x, 0.05f, -7.8f), 180f);

        // ---- Caméras de surveillance (une par écran de la camionnette) ----
        // Les deux caméras du hall se partagent les 5 tableaux : Accueil voit les murs III et V, Entrée voit I, II et IV.
        var feeds = new[]
        {
            CameraOnModel(bank, "Camera_Surveillance_Hall_Accueil", new Vector3(-10f, 1.3f, -4.2f), "RT_Hall_Accueil"),
            CameraOnModel(bank, "Camera_Surveillance_Hall_Entree", new Vector3(-0.5f, 1.3f, -0.8f), "RT_Hall_Entree"),
            CameraOnModel(bank, "Camera_Surveillance_Couloir_Ouest", new Vector3(-19f, 1.0f, -7.8f), "RT_Couloir"),
            CameraOnModel(bank, "Camera_Surveillance_SalleForte_3", new Vector3(-6.2f, -2.0f, -5.8f), "RT_SalleForte"),
            CameraOnModel(bank, "Camera_Surveillance_Sas", new Vector3(-10f, -2.3f, -4.9f), "RT_Sas"),
            CameraOnModel(bank, "Camera_Surveillance_Palier_SS", new Vector3(-16f, -2.4f, -7.8f), "RT_Palier"),
        };

        // Départ de l'Infiltré : dans le hall, juste derrière les portes d'entrée, face à l'intérieur.
        var entrance = PartBounds(bank, "Porte_Entree_G");
        entrance.Encapsulate(PartBounds(bank, "Porte_Entree_D"));
        var inward = SnapHorizontal(hallCenter - entrance.center);
        spawnPoint = new Vector3(entrance.center.x, 0.05f, entrance.center.z) + inward * 1.3f;
        spawnRotation = Quaternion.LookRotation(inward);
        return feeds;
    }

    // ========================================================================================
    // ===== CAMIONNETTE : modèle Blender de l'utilisateur (Assets/Resources/Camionnette 3D/Camionnette.glb) =====
    // ========================================================================================

    const string VanModelPath = "Assets/Resources/Camionnette 3D/Camionnette.glb";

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
    static void MakeCameraScreen(Transform screenPart, Transform parent, RenderTexture feed)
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

        SetZoomZone(root, "Caméra", "cameras");
        var inspect = new GameObject("InspectPoint");
        inspect.transform.SetParent(root.transform, false);
        inspect.transform.localPosition = new Vector3(0f, 0.02f, 0.4f);
        SetRef(root.GetComponent<InteractableObject>(), "inspectFrom", inspect.transform);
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
    /// Place la soute de la camionnette modélisée sous Blender et y branche le côté Support des 4 énigmes :
    /// 6 écrans = 6 caméras de surveillance (une chacun, dans l'ordre de `feeds`), Plan électrique = baie serveurs
    /// (feuille visible derrière sa vitre), Note du coffre = casier, coupure = Commande_Coupure.
    /// </summary>
    static void BuildCamionnette(Transform env, Transform interactables, RenderTexture[] feeds,
                                 out Vector3 supportEye, out Quaternion supportLook, out Transform swivelChair)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(VanModelPath);
        if (prefab == null) throw new System.Exception("[GameSceneBuilder] Modèle introuvable : " + VanModelPath);

        var van = (GameObject)PrefabUtility.InstantiatePrefab(prefab, env);
        van.name = "Camionnette";
        van.transform.position = new Vector3(100f, 0f, 0f);
        van.transform.rotation = Quaternion.identity;
        var root = van.transform;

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
        for (int i = 0; i < screens.Length; i++)
            MakeCameraScreen(FindPart(root, screens[i]), interactables, feeds[i]);

        // ---- Énigme 2 (boîtier) : plan électrique rangé dans la baie serveurs, glissé derrière la vitre (transparente).
        //      Toucher n'importe quelle partie de la baie l'ouvre. ----
        var glass = PartBounds(root, "BaieServeurs_Vitre");
        var servers = PartBounds(root, "BaieServeurs_Serveurs");
        var planSize = new Vector2(0.21f, 0.297f);
        MakeSheet("Plan_Electrique_Feuille", interactables,
            new Vector3(servers.center.x, servers.max.y - 0.05f - planSize.y / 2f, (glass.max.z + servers.min.z) / 2f),
            Quaternion.Euler(0f, 180f, 0f), planSize, "PLAN\nÉLECTRIQUE", 0.004f);
        MakePartsClickable(root, "Plan électrique", "plan", "BaieServeurs_Chassis", "BaieServeurs_Serveurs", "BaieServeurs_Vitre");

        // ---- Énigme 3 (coffre) : toucher le casier fait apparaître la note du coffre ----
        MakePartsClickable(root, "Casier", "cipher", "Casier", "Casier_Porte_Gauche", "Casier_Porte_Droite", "Casier_Papiers", "Casier_Classeurs");

        // ---- Énigme 4 (synchro) : la commande de coupure sur l'établi ----
        MakePartsClickable(root, "Alimentation", "power", "Commande_Coupure");

        // Support assis sur la chaise pivotante (tête sur l'axe de pivot du modèle), regard sur l'écran des tableaux.
        swivelChair = FindPart(root, "Chaise_Bureau");
        supportEye = new Vector3(swivelChair.position.x, 1.35f, swivelChair.position.z); // au-dessus du dossier (1,12 m)
        supportLook = Quaternion.LookRotation(PartBounds(root, screens[0]).center - supportEye);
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
        var feeds = BuildBanque(env.transform, camOnlyLayer, out Vector3 spawnPoint, out Quaternion spawnRotation);

        // ================= CAMIONNETTE (Joueur B) — à 100 m sur X, modèle Blender Camionnette.glb =================
        BuildCamionnette(env.transform, interactables.transform, feeds, out Vector3 supportEye, out Quaternion supportLook, out Transform swivelChair);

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
        camAComp.farClipPlane = 60f; // les salles sont à 100 m l'une de l'autre : on ne doit pas voir l'autre depuis ici
        if (camOnlyLayer >= 0) camAComp.cullingMask = ~(1 << camOnlyLayer); // ne voit pas les marqueurs réservés aux caméras de surveillance
        camAComp.clearFlags = CameraClearFlags.SolidColor;
        camAComp.backgroundColor = ColorVoid; // se fond avec le brouillard au-delà du far clip
        var fps = rigA.AddComponent<FirstPersonPlayerController>();
        var xhair = rigA.AddComponent<CrosshairInteractor>();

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
        rigB.transform.position = supportEye; // assis sur la chaise de bureau du modèle
        rigB.transform.rotation = supportLook; // face au mur d'écrans (-Z), regard sur l'écran des tableaux
        var camB = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
        camB.transform.SetParent(rigB.transform, false);
        camB.tag = "MainCamera";
        var camBComp = camB.GetComponent<Camera>();
        camBComp.farClipPlane = 60f; // idem : ne pas voir la banque depuis la camionnette
        camBComp.clearFlags = CameraClearFlags.SolidColor;
        camBComp.backgroundColor = ColorVoid;
        var look = rigB.AddComponent<VanLookController>();
        SetRef(look, "vanCamera", camB.GetComponent<Camera>());
        SetRef(look, "swivel", swivelChair);

        var hudB = MakeCanvas("HUD_Support", rigB.transform, 10);
        var aide = MakeText(hudB.transform, "Aide", "Glissez pour tourner la tête — touchez un objet pour l'examiner", 32, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1500, 60));
        aide.color = ColorTextSecondary;

        // Pas de panneau plein écran ici : on inspecte l'écran touché en vrai (Mode Inspection),
        // juste un petit bouton flottant pour sortir, sans cacher la vue. Chaque écran a sa propre caméra.
        var pCam = new GameObject("Panel_cameras", typeof(RectTransform));
        pCam.transform.SetParent(hudB.transform, false);
        StretchFull((RectTransform)pCam.transform);
        pCam.SetActive(false);

        MakeButton(pCam.transform, "BoutonQuitter", "Quitter", new Vector2(0.5f, 0), new Vector2(0, 110), new Vector2(300, 110), ColorNeutral, PuzzleButton.Kind.Close, 0);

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
