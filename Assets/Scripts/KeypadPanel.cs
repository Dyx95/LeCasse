using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pavé numérique d'un panneau (digicode du bureau pour l'Infiltré, ordinateur de la camionnette pour le Support).
/// La saisie reste locale ; seul le code complet est envoyé au PuzzleManager.
/// </summary>
public class KeypadPanel : MonoBehaviour
{
    public enum Target { Office, Breaker }

    public Target target;
    public Text display;
    public int digits = 4;
    [Tooltip("Optionnel : écran 3D du modèle qui recopie la saisie (digicode).")]
    public TextMesh worldDisplay;

    string entry = "";

    void OnEnable() { entry = ""; Refresh(); }

    void Update() => Refresh();

    public void Press(PuzzleButton.Kind kind, int digit)
    {
        var pm = PuzzleManager.Instance;
        if (pm == null || Done(pm)) return;

        switch (kind)
        {
            case PuzzleButton.Kind.KeyDigit:
                if (entry.Length < digits) entry += digit;
                SfxManager.Play("bip");
                break;
            case PuzzleButton.Kind.KeyClear:
                entry = "";
                SfxManager.Play("clic");
                break;
            case PuzzleButton.Kind.KeyValidate:
                if (entry.Length < digits) { SfxManager.Play("buzzer"); return; }
                int code = int.Parse(entry);
                entry = "";
                if (target == Target.Office) pm.SubmitOfficeCode(code);
                else pm.SubmitBreakerCode(code);
                break;
        }
        Refresh();
    }

    bool Done(PuzzleManager pm) => target == Target.Office ? pm.IsSolved(PuzzleManager.StepOffice) : pm.BreakerArmed;

    void Refresh()
    {
        var pm = PuzzleManager.Instance;
        string text;
        if (pm != null && Done(pm))
            text = target == Target.Office ? "OUVERT" : "CODE ACCEPTÉ";
        else
            text = string.Join(" ", entry.PadRight(digits, '_').ToCharArray());
        if (display != null) display.text = text;
        if (worldDisplay != null) worldDisplay.text = text;
    }
}
