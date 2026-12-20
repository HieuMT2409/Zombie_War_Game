using UnityEngine;
using UnityEngine.EventSystems;

public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] private RectTransform background;
    [SerializeField] private RectTransform handle;
    [SerializeField, Range(0f, 1f)] private float deadZone = 0.1f;

    // Hướng kéo chuẩn hóa (-1 đến 1) để script nhân vật đọc
    public Vector2 Direction { get; private set; }

    private float _maxRadius;
    private Canvas _canvas;

    private void Awake()
    {
        _canvas = GetComponentInParent<Canvas>();
        _maxRadius = background.sizeDelta.x * 0.5f;
    }

    public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

    public void OnDrag(PointerEventData eventData)
    {
        Camera uiCam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position, uiCam, out Vector2 localPoint))
            return;

        Vector2 clamped = Vector2.ClampMagnitude(localPoint, _maxRadius);
        handle.anchoredPosition = clamped;

        Vector2 normalized = clamped / _maxRadius;
        Direction = normalized.magnitude < deadZone ? Vector2.zero : normalized;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        handle.anchoredPosition = Vector2.zero;
        Direction = Vector2.zero;
    }
}