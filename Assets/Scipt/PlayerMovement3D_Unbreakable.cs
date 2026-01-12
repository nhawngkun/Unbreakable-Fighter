using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement3D_Unbreakable : MonoBehaviour
{
    [Header("Settings")]
    public float moveSpeed = 8f;
    public float rotateSpeed = 15f;

    [Header("Dash Settings")]
    public float dashDistance = 5f;
    public float dashDuration = 0.3f;
    public float dashCooldown = 1f;
    private float lastDashTime = -10f;

    [Header("Input Method")]
    public bool useJoystick = true;
    public VariableJoystick_Unbreakable joystick;

    [Header("Debug")]
    public bool showDebug = true;

    [HideInInspector] public bool isKnockedBack = false;
    private bool isDashing = false;
    private float dashEndTime = 0f;

    private Vector3 initialPosition;
    private Quaternion initialRotation;
    private bool isResettingPosition = false;

    private Rigidbody rb;
    [SerializeField] private Animator animator;
    private Vector3 movementInput;

    void Awake()
    {
        initialPosition = transform.position;
        initialRotation = transform.rotation;

        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        if (joystick == null && useJoystick)
        {
            joystick = FindFirstObjectByType<VariableJoystick_Unbreakable>();
            if (joystick == null)
            {
                useJoystick = false;
            }
            else
            {
                Debug.Log($"[Player] Found joystick: {joystick.gameObject.name}");
            }
        }
    }

    void Update()
    {
        if (isResettingPosition)
        {
            movementInput = Vector3.zero;
            return;
        }

        // Get input
        float moveX = 0f;
        float moveZ = 0f;

        if (useJoystick && joystick != null)
        {
            moveX = joystick.Horizontal;
            moveZ = joystick.Vertical;
        }
        else
        {
            moveX = Input.GetAxisRaw("Horizontal");
            moveZ = Input.GetAxisRaw("Vertical");
        }

        Vector3 rawInput = new Vector3(moveX, 0f, moveZ);

        if (rawInput.magnitude > 0.1f)
        {
            movementInput = rawInput.normalized;
        }
        else
        {
            movementInput = Vector3.zero;
        }

        // Keyboard dash (giữ cho PC testing)
        if (Input.GetKeyDown(KeyCode.Space) && !isDashing && !isKnockedBack)
        {
            ExecuteDash();
        }
    }

    void FixedUpdate()
    {
        if (isResettingPosition)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }

        // ✅ FIX: Chỉ disable movement khi đang knockback HOẶC dash
        if (!isKnockedBack && !isDashing)
        {
            MovePlayer();
            RotatePlayer();
        }
        else
        {
            // ✅ Chỉ set velocity = 0 khi KHÔNG đang dash
            // (vì dash dùng DOTween để di chuyển)
            if (!isDashing)
            {
                rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            }
        }
    }

    void MovePlayer()
    {
        if (movementInput.magnitude > 0.01f)
        {
            Vector3 targetVelocity = movementInput * moveSpeed;
            rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);
        }
        else
        {
            rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
        }
    }

    void RotatePlayer()
    {
        if (movementInput != Vector3.zero)
        {
            Quaternion toRotation = Quaternion.LookRotation(movementInput, Vector3.up);
            transform.rotation = Quaternion.Lerp(transform.rotation, toRotation, rotateSpeed * Time.deltaTime);
        }
    }

    void ExecuteDash()
    {
        // Kiểm tra cooldown
        if (Time.time < lastDashTime + dashCooldown)
        {
            if (showDebug)
                Debug.Log($"[Dash] On cooldown! Wait {(lastDashTime + dashCooldown - Time.time):F1}s");
            return;
        }

        // ✅ FIX: Kill DOTween trước khi dash mới
        transform.DOKill();

        isDashing = true;
        lastDashTime = Time.time;
        dashEndTime = Time.time + dashDuration;

        Vector3 targetPos = transform.position + transform.forward * dashDistance;

        transform.DOMove(targetPos, dashDuration)
            .SetEase(Ease.InOutQuad)
            .OnComplete(() =>
            {
                isDashing = false;
                if (showDebug)
                    Debug.Log("[Dash] Complete!");
            })
            .OnKill(() =>
            {
                // ✅ Nếu dash bị interrupt (ví dụ bị đấm), reset flag
                isDashing = false;
                if (showDebug)
                    Debug.Log("[Dash] Interrupted!");
            });

        if (showDebug)
            Debug.Log($"[Dash] Executed! Target: {targetPos}");
    }

    // PUBLIC method để UI button gọi
    public void ExecuteDashFromButton()
    {
        if (isDashing || isKnockedBack) return;

        ExecuteDash();
    }

    public void ResetToInitialPosition()
    {
        isResettingPosition = true;
        StopAllCoroutines();

        // ✅ Kill DOTween để tránh conflict
        transform.DOKill();

        rb.isKinematic = true;

        transform.position = initialPosition;
        transform.rotation = initialRotation;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        
        // ✅ Reset cả 2 flags
        isKnockedBack = false;
        isDashing = false;
        movementInput = Vector3.zero;

        if (showDebug)
            Debug.Log("[Movement] Reset to initial position");

        StartCoroutine(ResetPositionRoutine());
    }

    private System.Collections.IEnumerator ResetPositionRoutine()
    {
        yield return new WaitForSeconds(0.5f);

        rb.isKinematic = false;
        isResettingPosition = false;

        if (showDebug)
            Debug.Log("[Movement] Reset complete, movement enabled");
    }
}