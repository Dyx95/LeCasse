using UnityEngine;

/// <summary>Objet du décor qui déclenche une action du casse quand on interagit avec (branché sur InteractableObject.onInteracted).</summary>
public class PuzzleTrigger : MonoBehaviour
{
    public enum Action { CutWire, PullLever, TakeDiamond, RedButton, HoldItem }

    public Action action;
    [Tooltip("CutWire : couleur du fil (voir PuzzleManager.WireNames). HoldItem : index dans HeldItemViewer.")]
    public int param;

    public void Fire(InteractableObject _)
    {
        if (action == Action.HoldItem)
        {
            if (HeldItemViewer.Instance != null) HeldItemViewer.Instance.Hold(param);
            return;
        }

        var pm = PuzzleManager.Instance;
        if (pm == null) return;
        switch (action)
        {
            case Action.CutWire:
                if (pm.IsWireCut(param) || pm.IsSolved(PuzzleManager.StepPower)) return;
                SfxManager.Play("snip");
                pm.CutWire(param);
                break;
            case Action.PullLever:
                if (pm.IsSolved(PuzzleManager.StepAlarm)) return;
                SfxManager.Play("levier");
                pm.PullLever();
                break;
            case Action.TakeDiamond:
                pm.TakeDiamond();
                break;
            case Action.RedButton:
                SfxManager.Play("electrik");
                pm.PressRedButton();
                break;
        }
    }
}
