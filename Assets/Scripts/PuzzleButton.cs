using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Bouton d'interface qui déclenche une action de jeu (voir Kind).</summary>
public class PuzzleButton : MonoBehaviour
{
    public enum Kind { Close, Restart, SwitchRole, KeyDigit, KeyClear, KeyValidate, DialLeft, DialRight, DialValidate, PagePrev, PageNext, CamPrev, CamNext }

    public Kind kind;
    public int param;

    void Awake()
    {
        var button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(Click);
    }

    void Start()
    {
        if (kind == Kind.SwitchRole && (GameManager.Instance == null || !GameManager.Instance.CanSwitchRole))
            gameObject.SetActive(false);
    }

    void Click()
    {
        switch (kind)
        {
            case Kind.Close:
                SfxManager.Play("clic");
                var panels = GetComponentInParent<PuzzlePanels>();
                if (panels != null) panels.CloseAll();
                if (InspectionController.Instance != null) InspectionController.Instance.Exit();
                if (HeldItemViewer.Instance != null) HeldItemViewer.Instance.Release();
                break;
            case Kind.Restart:
                SfxManager.Play("clic");
                if (GameManager.Instance != null) GameManager.Instance.ReturnToLobby();
                else SceneManager.LoadScene("Lobby");
                break;
            case Kind.SwitchRole:
                SfxManager.Play("clic");
                if (GameManager.Instance != null) GameManager.Instance.SwitchRole();
                break;
            case Kind.KeyDigit:
            case Kind.KeyClear:
            case Kind.KeyValidate:
                var pad = GetComponentInParent<KeypadPanel>();
                if (pad != null) pad.Press(kind, param);
                break;
            case Kind.DialLeft: if (SafeDial.Instance != null) SafeDial.Instance.Step(-1); break;
            case Kind.DialRight: if (SafeDial.Instance != null) SafeDial.Instance.Step(1); break;
            case Kind.DialValidate: if (SafeDial.Instance != null) SafeDial.Instance.Validate(); break;
            case Kind.PagePrev: if (HeldBook.Current != null) HeldBook.Current.Turn(-1); break;
            case Kind.PageNext: if (HeldBook.Current != null) HeldBook.Current.Turn(1); break;
            case Kind.CamPrev: if (CameraScreenCycler.Instance != null) CameraScreenCycler.Instance.Step(-1); break;
            case Kind.CamNext: if (CameraScreenCycler.Instance != null) CameraScreenCycler.Instance.Step(1); break;
        }
    }
}
