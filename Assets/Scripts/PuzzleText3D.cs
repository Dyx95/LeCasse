using UnityEngine;

/// <summary>
/// Texte tiré au hasard affiché dans le décor, sur un plan vide du modèle (_Etiquette, _Ecran) :
/// code derrière le bon tableau, code de l'écran LCD, code du boîtier du levier, post-it du directeur.
/// Le texte est réduit pour tenir dans le plan.
/// </summary>
[RequireComponent(typeof(TextMesh))]
public class PuzzleText3D : MonoBehaviour
{
    public enum Source { OfficeCode, WireCode, BreakerCode, PostIt }

    public Source source;
    [Tooltip("OfficeCode : numéro du tableau (1 à 5) ; le code n'apparaît que derrière le bon.")]
    public int paintingIndex;
    [Tooltip("Taille maximale du texte (m), celle du plan qui le porte.")]
    public Vector2 maxSize = new Vector2(0.1f, 0.05f);
    [Tooltip("Optionnel : plan du modèle, masqué tant qu'il n'y a rien à afficher.")]
    public Renderer plane;

    TextMesh textMesh;
    Renderer textRenderer;
    string shown;
    bool fitPending;

    void Awake()
    {
        textMesh = GetComponent<TextMesh>();
        textRenderer = GetComponent<Renderer>();
        textMesh.text = "";
        if (plane != null) plane.enabled = false;
    }

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null) return;
        string text = source switch
        {
            Source.OfficeCode => paintingIndex == pm.CorrectPaintingIndex ? "BUREAU DIR.\n" + pm.OfficeCodeText : "",
            Source.WireCode => pm.WireCodeText,
            Source.BreakerCode => pm.SetupReady ? "COUPURE\n" + pm.BreakerCodeText : "",
            Source.PostIt => pm.PostItText,
            _ => ""
        };
        if (text == shown) return;
        shown = text;
        textMesh.text = text;
        if (plane != null) plane.enabled = text != "";
        // Part minuscule : le maillage n'existe qu'après un 1er rendu, on évite ainsi une image de texte géant
        transform.localScale = Vector3.one * 0.02f;
        fitPending = true;
    }

    void LateUpdate()
    {
        if (!fitPending || shown == "") return;
        // Taille actuelle mesurée dans le plan du texte (le maillage du TextMesh n'existe qu'après son 1er rendu :
        // on réessaie tant qu'il est vide)
        var size = textRenderer.bounds.size;
        float w = Vector3.Dot(Abs(transform.right), size), h = Vector3.Dot(Abs(transform.up), size);
        if (w <= 0.0001f || h <= 0.0001f) return;
        fitPending = false;
        transform.localScale *= Mathf.Min(maxSize.x / w, maxSize.y / h);
    }

    static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));

    void OnBecameVisible()
    {
        if (shown != "") fitPending = true;
    }
}
