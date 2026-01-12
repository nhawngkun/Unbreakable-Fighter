using UnityEngine;
using UnityEngine.EventSystems;

public class VariableJoystick_Unbreakable : MonoBehaviour, IDragHandler, IPointerUpHandler, IPointerDownHandler
{
    [Header("Joystick Components")]
    public RectTransform background;
    public RectTransform handle;

    [Header("Settings")]
    public float handleRange = 1f;
    public float deadZone = 0.1f;

    [Header("Dynamic Joystick")]
    public bool isDynamic = true;
    public float joystickRadius = 100f;

    [Header("Visual")]
    [Range(0f, 1f)]
    public float activeAlpha = 1f;
    [Range(0f, 1f)]
    public float inactiveAlpha = 0.3f;

    [Header("Debug")]
    public bool showDebug = true;

    private Vector2 input = Vector2.zero;
    private Canvas canvas;
    private Camera cam;
    private CanvasGroup canvasGroup;
    private Vector2 initialBackgroundPosition;
    private bool isActive = false;

    public float Horizontal => input.x;
    public float Vertical => input.y;
    public Vector2 Direction => new Vector2(Horizontal, Vertical);

    void Start()
    {
        canvas = GetComponentInParent<Canvas>();

        if (canvas == null)
        {
            Debug.LogError("[Joystick] Canvas not found!");
            return;
        }

        if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
            cam = canvas.worldCamera;

        if (background == null)
        {
            background = GetComponent<RectTransform>();
        }

        if (background != null)
        {
            initialBackgroundPosition = background.anchoredPosition;
        }

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }

        if (handle != null)
        {
            ResetHandle();
        }

        if (isDynamic)
        {
            SetAlpha(inactiveAlpha);
        }
        else
        {
            SetAlpha(activeAlpha);
        }

        if (showDebug)
            Debug.Log($"[Joystick] Dynamic Mode: {isDynamic}, Radius: {joystickRadius}");
    }

    void ResetHandle()
    {
        if (handle == null) return;

        handle.anchorMin = new Vector2(0.5f, 0.5f);
        handle.anchorMax = new Vector2(0.5f, 0.5f);
        handle.pivot = new Vector2(0.5f, 0.5f);
        handle.anchoredPosition = Vector2.zero;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (showDebug)
            Debug.Log($"[Joystick] OnPointerDown at screen pos: {eventData.position}");

        isActive = true;

        // ✅ Nếu dynamic mode, di chuyển joystick tới vị trí chạm
        if (isDynamic && background != null)
        {
            Vector2 localPoint;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvas.transform as RectTransform,
                eventData.position,
                cam,
                out localPoint
            );

            background.anchoredPosition = localPoint;

            if (showDebug)
                Debug.Log($"[Joystick] Dynamic: Moved background to {localPoint}");

            // ✅ Hiển thị joystick + handle
            SetAlpha(activeAlpha);

            // ✅ Đảm bảo handle cũng hiển thị
            if (handle != null)
            {
                CanvasGroup handleCanvasGroup = handle.GetComponent<CanvasGroup>();
                if (handleCanvasGroup == null)
                    handleCanvasGroup = handle.gameObject.AddComponent<CanvasGroup>();
                handleCanvasGroup.alpha = activeAlpha;
            }
        }

        ResetHandle();
        OnDrag(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isActive || background == null) return;

        // ✅ Lấy vị trí tương đối so với background
        Vector2 position;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            background,
            eventData.position,
            cam,
            out position))
        {
            if (showDebug)
                Debug.Log($"[Joystick] OnDrag - Local position: {position}");

            // ✅ SỬA: Tính input dựa trên position và radius
            float maxDistance = joystickRadius;

            // Normalize position theo radius
            input = position / maxDistance;

            // Giới hạn trong vòng tròn
            if (input.magnitude > 1.0f)
                input = input.normalized;

            // Apply deadzone
            if (input.magnitude < deadZone)
                input = Vector2.zero;

            if (showDebug)
                Debug.Log($"[Joystick] Input: {input}");

            // ✅ Di chuyển handle - FIX BUG
            if (handle != null)
            {
                // ✅ QUAN TRỌNG: Đặt handle là child của background
                if (handle.parent != background)
                {
                    handle.SetParent(background);
                    if (showDebug)
                        Debug.LogWarning("[Joystick] Handle reparented to background!");
                }

                handle.anchoredPosition = input * maxDistance * handleRange;

                if (showDebug)
                    Debug.Log($"[Joystick] Handle position: {handle.anchoredPosition}");
            }
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (showDebug)
            Debug.Log("[Joystick] OnPointerUp");

        input = Vector2.zero;
        ResetHandle();

        if (isDynamic && background != null)
        {
            SetAlpha(inactiveAlpha);

            // ✅ Ẩn handle khi thả tay
            if (handle != null)
            {
                CanvasGroup handleCanvasGroup = handle.GetComponent<CanvasGroup>();
                if (handleCanvasGroup == null)
                    handleCanvasGroup = handle.gameObject.AddComponent<CanvasGroup>();
                handleCanvasGroup.alpha = inactiveAlpha;
            }

            background.anchoredPosition = initialBackgroundPosition;
        }

        isActive = false;
    }

    void SetAlpha(float alpha)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = alpha;
        }
    }
}