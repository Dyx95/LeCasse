using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Joystick virtuel tactile. À placer sur une zone UI (Image transparente) ;
/// le "handle" est un enfant. Nécessite un EventSystem dans la scène.
/// Discret au repos (CanvasGroup optionnel), il s'allume et grossit légèrement sous le doigt.
/// </summary>
public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] RectTransform background;
    [SerializeField] RectTransform handle;
    [SerializeField, Range(0.1f, 1f)] float handleRange = 0.8f;
    [SerializeField] CanvasGroup fade;
    [SerializeField, Range(0f, 1f)] float idleAlpha = 0.6f;

    /// <summary>Valeur normalisée, longueur max 1.</summary>
    public Vector2 Value { get; private set; }

    bool held;

    void Reset()
    {
        background = transform as RectTransform;
    }

    void OnDisable()
    {
        held = false;
        Value = Vector2.zero;
        if (handle != null) { handle.anchoredPosition = Vector2.zero; handle.localScale = Vector3.one; }
    }

    void Update()
    {
        float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
        if (fade != null) fade.alpha = Mathf.Lerp(fade.alpha, held ? 1f : idleAlpha, k);
        if (handle != null)
        {
            float s = Mathf.Lerp(handle.localScale.x, held ? 1.12f : 1f, k);
            handle.localScale = new Vector3(s, s, 1f);
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        held = true;
        OnDrag(eventData);
    }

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
        held = false;
        Value = Vector2.zero;
        if (handle != null) handle.anchoredPosition = Vector2.zero;
    }
}
