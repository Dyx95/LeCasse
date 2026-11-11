using UnityEngine;

/// <summary>
/// Molette du coffre (Coffre_Molette) : tourne d'un cran à la fois (60°) d'un symbole de la porte au suivant.
/// Le repère de la molette, en haut au départ, désigne le symbole sélectionné, mis en surbrillance.
/// Valider envoie ce symbole au PuzzleManager. Purement local : seul le résultat est synchronisé.
/// </summary>
public class SafeDial : MonoBehaviour
{
    public static SafeDial Instance { get; private set; }

    [Tooltip("Axe de rotation (monde), perpendiculaire à la porte du coffre.")]
    [SerializeField] Vector3 axis = Vector3.right;
    [Tooltip("Angle (autour de l'axe) qui amène le repère sur chaque symbole, dans l'ordre Coffre_Symbole_1..6.")]
    [SerializeField] float[] symbolAngles;
    [SerializeField] Renderer[] symbolRenderers;
    [SerializeField] float speed = 360f; // degrés par seconde

    Quaternion rest;
    Vector3 localAxis;
    int current;
    float angle, targetAngle;
    Material[] baseMats, litMats;

    void Awake()
    {
        Instance = this;
        rest = transform.localRotation;
        // Axe exprimé dans le repère du parent : la molette suit la porte quand elle s'ouvre
        localAxis = transform.parent != null ? transform.parent.InverseTransformDirection(axis) : axis;
        baseMats = new Material[symbolRenderers.Length];
        litMats = new Material[symbolRenderers.Length];
        for (int i = 0; i < symbolRenderers.Length; i++)
        {
            baseMats[i] = symbolRenderers[i].sharedMaterial;
            litMats[i] = new Material(baseMats[i]);
            var gold = new Color(1f, 0.75f, 0.2f);
            litMats[i].color = gold;
            litMats[i].EnableKeyword("_EMISSION");
            litMats[i].SetColor("_EmissionColor", gold * 0.8f);
        }
        angle = targetAngle = symbolAngles[0];
        Apply();
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>Un cran vers le symbole suivant (+1, sens horaire) ou précédent (-1).</summary>
    public void Step(int dir)
    {
        int n = symbolAngles.Length;
        int next = ((current + dir) % n + n) % n;
        // Chemin le plus court entre les deux angles, dans le sens demandé
        targetAngle += Mathf.DeltaAngle(symbolAngles[current], symbolAngles[next]);
        current = next;
        SfxManager.Play("safe_clic");
    }

    public void Validate()
    {
        if (PuzzleManager.Instance == null) return;
        SfxManager.Play("clic");
        PuzzleManager.Instance.EnterSymbol(current + 1);
    }

    void Update()
    {
        if (Mathf.Approximately(angle, targetAngle)) return;
        angle = Mathf.MoveTowards(angle, targetAngle, speed * Time.deltaTime);
        Apply();
    }

    void Apply()
    {
        transform.localRotation = Quaternion.AngleAxis(angle, localAxis) * rest;
        bool settled = Mathf.Approximately(angle, targetAngle);
        for (int i = 0; i < symbolRenderers.Length; i++)
            symbolRenderers[i].sharedMaterial = settled && i == current ? litMats[i] : baseMats[i];
    }
}
