using UnityEngine;

/// <summary>
/// Face imprimée (canvas world-space) d'un document tenu : affichée seulement quand elle est tournée vers la caméra.
/// Le texte des canvas n'a pas de face arrière : sans ça, une page fine laissait voir son recto en miroir par derrière.
/// </summary>
[RequireComponent(typeof(Canvas))]
public class FaceCull : MonoBehaviour
{
    Canvas canvas;

    void Awake() => canvas = GetComponent<Canvas>();

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        // Un canvas se lit depuis son côté -Z
        canvas.enabled = Vector3.Dot(cam.transform.position - transform.position, transform.forward) < 0f;
    }
}
