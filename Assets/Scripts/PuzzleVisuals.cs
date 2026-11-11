using UnityEngine;

/// <summary>
/// Réactions du décor à l'avancement du casse, identiques chez les deux joueurs (l'état est synchronisé) :
/// voyant de la chambre forte, levier abaissé et son voyant, sirène qui clignote à chaque alarme, diamant pris.
/// </summary>
public class PuzzleVisuals : MonoBehaviour
{
    [Header("Chambre forte")]
    public Renderer vaultLight;   // rouge, puis vert quand l'électricité est coupée
    public Renderer leverLight;   // rouge, puis vert quand l'alarme est désactivée
    public Transform lever;
    public Vector3 leverAxis = Vector3.forward; // monde
    public float leverAngle = -110f;
    public Renderer siren;

    [Header("Coffre")]
    public GameObject[] diamond;  // diamant et vitrine, masqués une fois le diamant pris

    static readonly Color Red = new Color(0.9f, 0.1f, 0.08f), Green = new Color(0.1f, 0.9f, 0.25f);

    Material vaultMat, leverMat, sirenMat;
    Quaternion leverRest;
    Vector3 leverLocalAxis;
    float leverT;
    int lastAlarm;
    float sirenUntil;

    void Awake()
    {
        vaultMat = Lamp(vaultLight);
        leverMat = Lamp(leverLight);
        sirenMat = Lamp(siren);
        if (lever != null)
        {
            leverRest = lever.localRotation;
            leverLocalAxis = lever.parent != null ? lever.parent.InverseTransformDirection(leverAxis) : leverAxis;
        }
    }

    static Material Lamp(Renderer r)
    {
        if (r == null) return null;
        var m = r.material; // copie propre à cet objet
        m.EnableKeyword("_EMISSION");
        return m;
    }

    static void SetLight(Material m, Color c, float glow)
    {
        if (m == null) return;
        m.color = c;
        m.SetColor("_EmissionColor", c * glow);
    }

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null) return;

        SetLight(vaultMat, pm.IsSolved(PuzzleManager.StepPower) ? Green : Red, 2f);
        SetLight(leverMat, pm.IsSolved(PuzzleManager.StepAlarm) ? Green : Red, 2f);

        if (pm.AlarmSeq != lastAlarm)
        {
            lastAlarm = pm.AlarmSeq;
            sirenUntil = Time.time + 4f;
        }
        bool flash = Time.time < sirenUntil && Mathf.Repeat(Time.time * 4f, 1f) < 0.5f;
        SetLight(sirenMat, flash ? Red : Red * 0.35f, flash ? 4f : 0f);

        if (lever != null)
        {
            leverT = Mathf.MoveTowards(leverT, pm.IsSolved(PuzzleManager.StepAlarm) ? 1f : 0f, Time.deltaTime * 3f);
            lever.localRotation = Quaternion.AngleAxis(leverAngle * leverT, leverLocalAxis) * leverRest;
        }

        bool taken = pm.IsSolved(PuzzleManager.StepDiamond);
        foreach (var d in diamond)
            if (d != null && d.activeSelf == taken) d.SetActive(!taken);
    }
}
