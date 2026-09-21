using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Joystick virtuel tactile. À placer sur une zone UI (Image transparente) ;
/// le "handle" est un enfant. Nécessite un EventSystem dans la scène.
/// </summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] RectTransform background;
    [SerializeField] RectTransform handle;
    [SerializeField, Range(0.1f, 1f)] float handleRange = 0.8f;

    /// <summary>Valeur normalisée, longueur max 1.</summary>
    public Vector2 Value { get; private set; }

    void Reset()
    {
        background = transform as RectTransform;
    }

    public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

    public void OnDrag(PointerEventData eventData)
    {
        if (background == null) return;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background, eventData.position, eventData.pressEventCamera, out Vector2 local);

        Vector2 radius = background.sizeDelta * 0.5f;
        Vector2 normalized = new Vector2(local.x / radius.x, local.y / radius.y);
        Value = Vector2.ClampMagnitude(normalized, 1f);

        if (handle != null)
            handle.anchoredPosition = new Vector2(Value.x * radius.x, Value.y * radius.y) * handleRange;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Value = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
    }
}
