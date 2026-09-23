using UnityEngine;
using UnityEngine.UI;

/// <summary>Bouton qui fait défiler les angles de caméra affichés par un CameraFeedDisplay.</summary>
[RequireComponent(typeof(Button))]
public class CameraFeedButton : MonoBehaviour
{
    public CameraFeedDisplay display;

    void Awake() => GetComponent<Button>().onClick.AddListener(() => { if (display != null) display.NextCamera(); });
}
