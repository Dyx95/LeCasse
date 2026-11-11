using UnityEngine;
using UnityEngine.UI;

/// <summary>Texte d'interface mis à jour chaque frame depuis le PuzzleManager.</summary>
[RequireComponent(typeof(Text))]
public class LiveText : MonoBehaviour
{
    public enum Source { Timer, Toast, PowerCut, SafeProgress, SafePaper }

    public Source source;
    [TextArea] public string format = "{0}";

    Text label;

    void Awake() => label = GetComponent<Text>();

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (pm == null) return;

        string value = source switch
        {
            Source.Timer => pm.TimerText,
            Source.Toast => pm.ToastText,
            Source.PowerCut => pm.PowerCutText,
            Source.SafeProgress => pm.SafeProgressText,
            Source.SafePaper => pm.SafePaperText,
            _ => ""
        };
        label.text = string.Format(format, value);
    }
}
