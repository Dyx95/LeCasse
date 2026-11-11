using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manuel de l'armoire électrique tenu par le Support : un vrai livret qu'on ouvre et dont on tourne les pages
/// (boutons ‹ ›, page qui pivote autour de la reliure). Une seule page sert vraiment (règles de coupure, chapitre 5),
/// les autres noient l'information. Géométrie créée au premier affichage ; couverture et papier fournis par le builder.
/// </summary>
public class HeldBook : MonoBehaviour
{
    public static HeldBook Current { get; private set; }

    public Font font;
    public Material coverMaterial;
    public Material paperMaterial;
    public Vector2 pageSize = new Vector2(0.148f, 0.205f);
    public float thickness = 0.014f;
    [SerializeField] float turnSpeed = 330f; // degrés par seconde

    const float Ppm = 4000f; // pixels par mètre du texte imprimé
    static readonly Color Ink = new Color(0.12f, 0.12f, 0.16f);

    string[] pages;
    int spread = -1;          // -1 : fermé ; s : pages (2s-1 | 2s) visibles
    int MaxSpread => pages.Length / 2;

    Transform content, leafPivot;
    GameObject leftBlock, leftBack, leaf;
    Renderer leafRenderer;
    RectTransform leftFace;
    Text rightText, rightNum, leftText, leftNum, leafFrontText, leafFrontNum, leafBackText, leafBackNum;
    GameObject leafCoverArt;
    float leafAngle, leafTarget;
    int pendingSpread;
    bool built;

    public bool IsTurning => leaf != null && leaf.activeSelf && !Mathf.Approximately(leafAngle, leafTarget);

    void Awake()
    {
        pages = ManualPages.All;
        Build();
    }

    void OnEnable()
    {
        Current = this;
        if (built) ShowClosed();
    }

    void OnDisable() { if (Current == this) Current = null; }

    // ---------- Tourner les pages ----------

    /// <summary>+1 : page suivante (ouvre le livret s'il est fermé) ; -1 : page précédente (le referme au début).</summary>
    public void Turn(int dir)
    {
        if (IsTurning) return;
        if (dir > 0 && spread < MaxSpread)
        {
            pendingSpread = spread + 1;
            bool cover = spread == -1;
            SetLeaf(cover, front: cover ? -2 : RightIndex(spread), back: LeftIndex(pendingSpread));
            leafAngle = 0f; leafTarget = 180f;
            SetPage(rightText, rightNum, RightIndex(pendingSpread)); // dévoilée sous la page qui tourne
            leftBlock.SetActive(true);
            leftBack.SetActive(true);
        }
        else if (dir < 0 && spread >= 0)
        {
            pendingSpread = spread - 1;
            bool cover = spread == 0;
            SetLeaf(cover, front: cover ? -2 : RightIndex(pendingSpread), back: LeftIndex(spread));
            leafAngle = 180f; leafTarget = 0f;
            if (cover) leftFace.gameObject.SetActive(false);
            else SetPage(leftText, leftNum, LeftIndex(pendingSpread));
        }
        else return;
        SfxManager.Play("clic");
    }

    void Update()
    {
        // Livret fermé centré dans la main, ouvert centré sur la reliure
        float targetX = pendingSpread == -1 ? -pageSize.x / 2f : 0f;
        var p = content.localPosition;
        content.localPosition = new Vector3(Mathf.MoveTowards(p.x, targetX, Time.deltaTime * 0.6f), 0f, 0f);

        if (!leaf.activeSelf) return;
        leafAngle = Mathf.MoveTowards(leafAngle, leafTarget, turnSpeed * Time.deltaTime);
        leafPivot.localRotation = Quaternion.Euler(0f, leafAngle, 0f);
        if (!Mathf.Approximately(leafAngle, leafTarget)) return;

        // Page posée
        spread = pendingSpread;
        if (spread == -1) { ShowClosed(); return; }
        leaf.SetActive(false);
        leftFace.gameObject.SetActive(true);
        SetPage(leftText, leftNum, LeftIndex(spread));
        SetPage(rightText, rightNum, RightIndex(spread));
    }

    void ShowClosed()
    {
        spread = -1;
        pendingSpread = -1;
        content.localPosition = new Vector3(-pageSize.x / 2f, 0f, 0f);
        leftBlock.SetActive(false);
        leftBack.SetActive(false);
        leftFace.gameObject.SetActive(false);
        SetLeaf(true, -2, LeftIndex(0));
        leafAngle = leafTarget = 0f;
        leafPivot.localRotation = Quaternion.identity;
        SetPage(rightText, rightNum, RightIndex(0));
    }

    // Index dans pages ; -1 = intérieur de couverture (vide), -2 = couverture, pages.Length = dernière page vierge
    int LeftIndex(int s) => s <= 0 ? -1 : 2 * s - 1;
    int RightIndex(int s) => 2 * s;

    void SetLeaf(bool cover, int front, int back)
    {
        leaf.SetActive(true);
        leafRenderer.sharedMaterial = cover ? coverMaterial : paperMaterial;
        leafCoverArt.SetActive(cover);
        leafFrontText.gameObject.SetActive(!cover);
        leafFrontNum.gameObject.SetActive(!cover);
        if (!cover) SetPage(leafFrontText, leafFrontNum, front);
        SetPage(leafBackText, leafBackNum, back);
    }

    void SetPage(Text body, Text num, int index)
    {
        bool real = index >= 0 && index < pages.Length;
        body.text = real ? pages[index] : index == -1 ? ManualPages.InsideCover : "";
        num.text = real ? (index + 1).ToString() : "";
    }

    // ---------- Construction ----------

    void Build()
    {
        float w = pageSize.x, h = pageSize.y, t = thickness;
        content = new GameObject("Contenu").transform;
        content.SetParent(transform, false);

        // Blocs de pages (droite : toujours ; gauche : une fois ouvert) et dos de couverture
        Block("Pages_D", new Vector3(w / 2f, 0f, 0f), new Vector3(w, h, t), paperMaterial);
        leftBlock = Block("Pages_G", new Vector3(-w / 2f, 0f, 0f), new Vector3(w, h, t), paperMaterial);
        Block("Couverture_Dos", new Vector3(w / 2f, 0f, t / 2f + 0.001f), new Vector3(w * 1.02f, h * 1.02f, 0.002f), coverMaterial);
        leftBack = Block("Couverture_Avant", new Vector3(-w / 2f, 0f, t / 2f + 0.001f), new Vector3(w * 1.02f, h * 1.02f, 0.002f), coverMaterial);

        var right = Face(content, new Vector3(w / 2f, 0f, -t / 2f - 0.0005f), false);
        (rightText, rightNum) = PageTexts(right);
        leftFace = Face(content, new Vector3(-w / 2f, 0f, -t / 2f - 0.0005f), false);
        (leftText, leftNum) = PageTexts(leftFace);
        var backCover = Face(content, new Vector3(w / 2f, 0f, t / 2f + 0.0025f), true);
        Label(backCover, "Réf. ARM-EL 7741 — édition 2009\nNe pas jeter", 20, 0f, new Color(0.7f, 0.72f, 0.8f), FontStyle.Italic);
        // Vu de dos une fois ouvert : l'extérieur de la couverture
        var leftOutside = Face(content, new Vector3(-w / 2f, 0f, t / 2f + 0.0025f), true);
        leftOutside.SetParent(leftBack.transform, true);
        CoverArt(leftOutside);

        // Feuille qui tourne autour de la reliure (x = 0), côté caméra
        leafPivot = new GameObject("Reliure").transform;
        leafPivot.SetParent(content, false);
        leafPivot.localPosition = new Vector3(0f, 0f, -t / 2f - 0.0015f);
        leaf = Block("Feuille", new Vector3(w / 2f, 0f, 0f), new Vector3(w * 1.01f, h * 1.01f, 0.0015f), paperMaterial);
        leaf.transform.SetParent(leafPivot, false);
        leafRenderer = leaf.GetComponent<Renderer>();
        var leafFront = Face(leaf.transform, new Vector3(0f, 0f, -0.001f), false, scaleBack: leaf.transform.localScale);
        (leafFrontText, leafFrontNum) = PageTexts(leafFront);
        leafCoverArt = CoverArt(leafFront);
        var leafBack = Face(leaf.transform, new Vector3(0f, 0f, 0.001f), true, scaleBack: leaf.transform.localScale);
        (leafBackText, leafBackNum) = PageTexts(leafBack);

        built = true;
        ShowClosed();
    }

    GameObject Block(string name, Vector3 pos, Vector3 size, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(content, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    /// <summary>Canvas imprimé sur une face (recto : vu depuis -Z ; verso retourné).</summary>
    RectTransform Face(Transform parent, Vector3 pos, bool flipped, Vector3? scaleBack = null)
    {
        var go = new GameObject(flipped ? "Verso" : "Recto", typeof(RectTransform), typeof(Canvas), typeof(FaceCull));
        go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = pageSize * 0.96f * Ppm;
        var s = Vector3.one / Ppm;
        if (scaleBack.HasValue) // parent mis à l'échelle (feuille) : on compense
        {
            var k = scaleBack.Value;
            s = new Vector3(s.x / k.x, s.y / k.y, s.z / k.z);
            pos = new Vector3(pos.x / k.x, pos.y / k.y, pos.z / k.z);
        }
        rt.localScale = s;
        rt.localPosition = pos;
        rt.localRotation = flipped ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
        return rt;
    }

    (Text, Text) PageTexts(RectTransform face)
    {
        var body = Label(face, "", 21, 0.02f, Ink, FontStyle.Normal, TextAnchor.UpperLeft, 0.86f);
        var num = Label(face, "", 18, -0.45f, new Color(0.45f, 0.45f, 0.5f), FontStyle.Normal);
        ((RectTransform)num.transform).sizeDelta = new Vector2(face.sizeDelta.x * 0.9f, 30f);
        return (body, num);
    }

    GameObject CoverArt(RectTransform face)
    {
        var art = new GameObject("Couverture", typeof(RectTransform));
        var rt = (RectTransform)art.transform;
        rt.SetParent(face, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
        var bg = new GameObject("Fond", typeof(RectTransform), typeof(Image));
        var bgRt = (RectTransform)bg.transform;
        bgRt.SetParent(rt, false);
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = new Color(0.11f, 0.16f, 0.28f);
        Label(rt, "MANUEL\nTECHNIQUE", 60, 0.24f, new Color(0.8f, 0.63f, 0.28f), FontStyle.Bold);
        Label(rt, "Armoire électrique\nInstallation, entretien, sécurité", 30, 0f, new Color(0.9f, 0.9f, 0.95f), FontStyle.Normal);
        Label(rt, "Réservé au personnel habilité", 20, -0.4f, new Color(0.65f, 0.68f, 0.75f), FontStyle.Italic);
        return art;
    }

    Text Label(RectTransform parent, string text, int size, float yFraction, Color color, FontStyle style,
               TextAnchor align = TextAnchor.MiddleCenter, float heightFraction = 0.2f)
    {
        var go = new GameObject("Texte", typeof(RectTransform), typeof(Text));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        var size2 = parent.sizeDelta.x > 0 ? parent.sizeDelta : pageSize * 0.96f * Ppm;
        rt.sizeDelta = new Vector2(size2.x * 0.86f, size2.y * heightFraction);
        rt.anchoredPosition = new Vector2(0f, size2.y * yFraction);
        var t = go.GetComponent<Text>();
        t.font = font; t.text = text; t.fontSize = size; t.color = color; t.fontStyle = style;
        t.alignment = align; t.supportRichText = true; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}

/// <summary>Contenu du manuel : beaucoup de technique inutile, une seule page utile (chapitre 5).</summary>
public static class ManualPages
{
    public const string InsideCover = "<i>Propriété de la Banque Centrale\nService technique — sous-sol\n\n\nToute reproduction interdite.</i>";

    public static readonly string[] All =
    {
        "<b>SOMMAIRE</b>\n\n" +
        "1.  Consignes de sécurité ............ 2\n" +
        "2.  Caractéristiques techniques ...... 3\n" +
        "3.  Écran et voyants ................. 4\n" +
        "4.  Entretien périodique ............. 5\n" +
        "5.  Coupure d'urgence ................ 6\n" +
        "6.  Repérage des conducteurs ......... 7\n" +
        "7.  Garantie et contacts ............. 8",

        "<b>1. CONSIGNES DE SÉCURITÉ</b>\n\n" +
        "• Toute intervention est réservée au personnel habilité B2V / BR.\n" +
        "• Porter des gants isolants classe 00 et une visière anti-UV.\n" +
        "• Vérifier l'absence de tension avec un VAT avant toute manipulation.\n" +
        "• Ne jamais intervenir seul : un surveillant doit rester à proximité.\n" +
        "• Ne pas stocker de produits inflammables dans le local technique.\n" +
        "• En cas d'incendie, utiliser un extincteur CO2. Ne jamais utiliser d'eau.\n" +
        "• Signaler tout échauffement anormal au responsable de site.",

        "<b>2. CARACTÉRISTIQUES TECHNIQUES</b>\n\n" +
        "Référence : ARM-EL 7741\n" +
        "Tension nominale : 400 V triphasé + N\n" +
        "Fréquence : 50 Hz\n" +
        "Intensité maximale : 125 A\n" +
        "Indice de protection : IP 55 / IK 08\n" +
        "Pouvoir de coupure : 25 kA\n" +
        "Poids à vide : 86 kg\n" +
        "Dimensions : 1600 x 800 x 370 mm\n" +
        "Température d'utilisation : -5 °C à +40 °C\n" +
        "Année de fabrication : 2009",

        "<b>3. ÉCRAN ET VOYANTS</b>\n\n" +
        "Voyant vert fixe : fonctionnement normal.\n" +
        "Voyant orange clignotant : maintenance à prévoir.\n" +
        "Voyant rouge fixe : défaut d'isolement.\n" +
        "Affichage « --- » : perte de communication.\n" +
        "Affichage « 888 » : test de l'afficheur.\n\n" +
        "Lors d'une coupure, l'écran affiche un <b>code de service</b> (une lettre suivie de deux chiffres). " +
        "Ce code n'indique pas une panne : voir le chapitre 5.",

        "<b>4. ENTRETIEN PÉRIODIQUE</b>\n\n" +
        "Chaque mois : contrôle visuel, test des voyants.\n" +
        "Tous les 6 mois : resserrage des bornes, dépoussiérage.\n" +
        "Chaque année : thermographie infrarouge, essai des différentiels.\n" +
        "Tous les 5 ans : remplacement des parafoudres.\n\n" +
        "Consigner chaque intervention dans le registre de sécurité (classeur rouge).\n\n" +
        "<i>Dernière visite : 12/09 — RAS</i>",

        "<b>5. COUPURE D'URGENCE</b>\n\n" + PuzzleManager.ManualText,

        "<b>6. REPÉRAGE DES CONDUCTEURS</b>\n\n" +
        "Dans cette installation, les couleurs des fils <b>ne suivent pas</b> la norme NF C 15-100 : " +
        "elles ont été choisies pour le repérage de maintenance.\n\n" +
        "Les fils sont numérotés sur le bornier supérieur, mais l'ordre peut avoir été modifié lors " +
        "des interventions. Se fier uniquement à la position réelle des fils, de gauche à droite.",

        "<b>7. GARANTIE ET CONTACTS</b>\n\n" +
        "Garantie constructeur : 2 ans pièces et main-d'œuvre.\n" +
        "Service après-vente : 03 87 41 22 90\n" +
        "Astreinte 24 h/24 : 06 12 48 77 31\n" +
        "Courriel : sav@arm-el.fr\n\n" +
        "<i>Notes :</i>\n" +
        "<i>Commander des fusibles 32 A.</i>\n" +
        "<i>Le gardien a la clé du local le week-end.</i>",
    };
}
