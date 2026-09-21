using UnityEngine;
using UnityEngine.UI;

/// <summary>Texte d'interface mis à jour chaque frame depuis le PuzzleManager.</summary>
[RequireComponent(typeof(Text))]
public class LiveText : MonoBehaviour
{
    public enum Source { Timer, Status, Toast, SafeEntry, WireCode, PaintingHint, SafeCipher }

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
            Source.Status => pm.StatusText,
            Source.Toast => pm.ToastText,
            Source.SafeEntry => pm.SafeEntryText,
            Source.WireCode => pm.WireCodeText,
            Source.PaintingHint => pm.PaintingHintText,
            Source.SafeCipher => pm.SafeCipherText,
            _ => ""
        };
        label.text = string.Format(format, value);
    }
}
