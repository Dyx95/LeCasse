using UnityEngine;

/// <summary>
/// Support : flèches ‹ › pour passer d'un écran de surveillance au suivant sans quitter le zoom.
/// Les écrans sont rangés par le builder dans l'ordre de lecture (rangée du haut puis du bas, de gauche à droite).
/// </summary>
public class CameraScreenCycler : MonoBehaviour
{
    public static CameraScreenCycler Instance { get; private set; }

    [SerializeField] Transform[] inspectPoints;
    [SerializeField] Transform[] screens; // centre de chaque écran, autour duquel tourne l'inspection

    void Awake() => Instance = this;
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Step(int dir)
    {
        var inspection = InspectionController.Instance;
        if (inspection == null || !inspection.IsActive || inspectPoints.Length == 0) return;
        int i = System.Array.IndexOf(inspectPoints, inspection.CurrentInspectPoint);
        if (i < 0) return;
        int next = (i + dir + inspectPoints.Length) % inspectPoints.Length;
        SfxManager.Play("clic");
        inspection.Exit();
        inspection.Enter(inspectPoints[next], screens[next]);
    }
}
