using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animations d'ambiance du menu : défilement lent du quadrillage "plan", balayage des lasers,
/// pulsation d'un voyant. Purement décoratif, en temps non mis à l'échelle (insensible à Time.timeScale).
/// </summary>
public class LobbyFx : MonoBehaviour
{
    public enum Mode { ScrollUV, SweepY, SweepX, Pulse }

    public Mode mode;
    [Tooltip("ScrollUV : vitesse en UV/s. Sweep : amplitude (px) en x. Pulse : alpha min/max en x/y.")]
    public Vector2 amount = new Vector2(0.01f, 0.005f);
    [Tooltip("Durée d'un aller-retour (Sweep/Pulse), en secondes.")]
    public float period = 8f;
    [Tooltip("Décalage de phase (0-1), pour désynchroniser plusieurs effets identiques.")]
    public float phase;

    RawImage raw;
    Graphic graphic;
    RectTransform rt;
    Vector2 origin;

    void Awake()
    {
        raw = GetComponent<RawImage>();
        graphic = GetComponent<Graphic>();
        rt = (RectTransform)transform;
        origin = rt.anchoredPosition;
    }

    void Update()
    {
        float t = Time.unscaledTime;
        float wave = Mathf.Sin((t / period + phase) * Mathf.PI * 2f); // -1..1
        switch (mode)
        {
            case Mode.ScrollUV:
                if (raw == null) return;
                var r = raw.uvRect;
                r.position = amount * t;
                raw.uvRect = r;
                break;
            case Mode.SweepY:
                rt.anchoredPosition = origin + new Vector2(0f, wave * amount.x);
                break;
            case Mode.SweepX:
                rt.anchoredPosition = origin + new Vector2(wave * amount.x, 0f);
                break;
            case Mode.Pulse:
                if (graphic == null) return;
                var c = graphic.color;
                c.a = Mathf.Lerp(amount.x, amount.y, wave * 0.5f + 0.5f);
                graphic.color = c;
                break;
        }
    }
}
