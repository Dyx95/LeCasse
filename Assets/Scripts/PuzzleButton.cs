using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Bouton d'interface qui déclenche une action de jeu (voir Kind).</summary>
public class PuzzleButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public enum Kind { Close, CutWire, SafeSymbol, SafeClear, LeverHold, PowerHold, Restart, SwitchRole }

    public Kind kind;
    public int param;

    bool held;
    bool IsHold => kind == Kind.LeverHold || kind == Kind.PowerHold;

    void Awake()
    {
        var button = GetComponent<Button>();
        if (button != null && !IsHold) button.onClick.AddListener(Click);
    }

    void Start()
    {
        if (kind == Kind.SwitchRole && (GameManager.Instance == null || !GameManager.Instance.CanSwitchRole))
            gameObject.SetActive(false);
    }

    void OnDisable() => held = false;

    void Update()
    {
        var pm = PuzzleManager.Instance;
        if (!held || pm == null) return;
        if (kind == Kind.LeverHold) pm.SetLeverHeld();
        else pm.SetPowerHeld();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!IsHold) return;
        held = true;
        var pm = PuzzleManager.Instance;
        if (pm != null && !pm.Unlocked) pm.NotifyLocked();
    }

    public void OnPointerUp(PointerEventData eventData) => held = false;

    void Click()
    {
        var pm = PuzzleManager.Instance;
        switch (kind)
        {
            case Kind.Close:
                var panels = GetComponentInParent<PuzzlePanels>();
                if (panels != null) panels.CloseAll();
                if (InspectionController.Instance != null) InspectionController.Instance.Exit();
                break;
            case Kind.CutWire: if (pm != null) pm.CutWire(param); break;
            case Kind.SafeSymbol: if (pm != null) pm.EnterSymbol(param); break;
            case Kind.SafeClear: if (pm != null) pm.ClearSafe(); break;
            case Kind.Restart:
                if (GameManager.Instance != null) GameManager.Instance.ReturnToLobby();
                else SceneManager.LoadScene("Lobby");
                break;
            case Kind.SwitchRole: if (GameManager.Instance != null) GameManager.Instance.SwitchRole(); break;
        }
    }
}
