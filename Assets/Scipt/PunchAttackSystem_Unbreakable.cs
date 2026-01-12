using UnityEngine;
using DG.Tweening;

public class PunchAttackSystem_Unbreakable : MonoBehaviour
{
    [Header("Punch Settings")]
    public Transform leftArm;
    public Transform rightArm;
    public Transform punchTarget;
    public float punchSpeed = 0.25f;
    public float punchDistance = 0.8f;
    public float returnSpeed = 0.15f;
    public float comboWindow = 0.5f;

    [Header("Animation Smoothness")]
    public float pullBackDuration = 0.08f;
    public float pullBackDistance = 0.25f;
    public float overshootAmount = 1.2f;

    [Header("Collider Settings")]
    public Collider leftArmCollider;
    public Collider rightArmCollider;
    public Collider leftShieldCollider;
    public Collider rightShieldCollider;
    public LayerMask hitLayer;

    [Header("VFX Settings")]
    public ParticleSystem leftArmVFX;
    public ParticleSystem rightArmVFX;

    [Header("Guard Settings")]
    public float guardTransitionDuration = 0.2f;
    public float guardLeftRotZ = -113.025f;
    public float guardLeftPosX = -0.062f;
    public float guardRightRotZ = 113.025f;
    public float guardRightPosX = 0.062f;
    public float normalLeftPosX = -0.3f;
    public float normalRightPosX = 0.3f;

    // ✅ FIX: Lưu Z position ban đầu
    private float armZPositionDefault = 0.06900227f;

    [Header("Hit Retreat Settings")]
    public float hitRetreatSpeed = 0.1f;

    [Header("Stats Reference")]
    public PlayerStats_Unbreakable playerStats;

    [Header("Debug")]
    public bool showDebug = true;
    public bool showGizmos = true;

    [Header("Combo")]
    private bool isLeftArmNext = true;
    private float lastPunchTime = 0f;
    private bool canPunch = true;

    private Vector3 leftArmStartPos;
    private Vector3 rightArmStartPos;
    private Vector3 leftArmStartRot;
    private Vector3 rightArmStartRot;
    private bool isGuarding = false;
    private bool leftArmHitThisFrame = false;
    private bool rightArmHitThisFrame = false;

    private bool isLeftArmPunching = false;
    private bool isRightArmPunching = false;

    void Start()
    {
        if (playerStats == null)
        {
            playerStats = GetComponent<PlayerStats_Unbreakable>();
            if (playerStats == null)
            {
                Debug.LogError("[PunchAttack] PlayerStats not found!");
            }
        }

        if (leftArm != null)
        {
            leftArmStartPos = leftArm.localPosition;
            leftArmStartRot = leftArm.localEulerAngles;
            // ✅ Lưu Z position ban đầu từ inspector
            armZPositionDefault = leftArmStartPos.z;
        }
        if (rightArm != null)
        {
            rightArmStartPos = rightArm.localPosition;
            rightArmStartRot = rightArm.localEulerAngles;
        }

        if (punchTarget == null)
        {
            GameObject targetObj = new GameObject("PunchTarget");
            punchTarget = targetObj.transform;
            punchTarget.SetParent(transform);
            punchTarget.localPosition = new Vector3(0, 0.5f, 2f);

            
        }

        DisableAllColliders();
    }

    void Update()
    {
        // ✅ Keyboard input (giữ nguyên cho PC testing)
        if (Input.GetKeyDown(KeyCode.N) && !isGuarding)
        {
            StartGuard();
        }

        if (Input.GetKeyUp(KeyCode.N) && isGuarding)
        {
            StopGuard();
        }

        if (Input.GetKeyDown(KeyCode.B) && canPunch && !isGuarding)
        {
            ExecutePunch();
        }

        leftArmHitThisFrame = false;
        rightArmHitThisFrame = false;
    }

    void DisableAllColliders()
    {
        if (leftArmCollider != null)
            leftArmCollider.enabled = false;
        if (rightArmCollider != null)
            rightArmCollider.enabled = false;
        if (leftShieldCollider != null)
            leftShieldCollider.enabled = false;
        if (rightShieldCollider != null)
            rightShieldCollider.enabled = false;
    }

    // ✅ PUBLIC method để UI button gọi
    public void StartGuard()
    {
        if (isGuarding) return;

        isGuarding = true;
        

        // ✅ FIX: Kill animation của cả 2 tay NGAY LẬP TỨC
        if (leftArm != null)
            leftArm.DOKill();
        if (rightArm != null)
            rightArm.DOKill();

        // ✅ Disable punch colliders
        if (leftArmCollider != null)
            leftArmCollider.enabled = false;
        if (rightArmCollider != null)
            rightArmCollider.enabled = false;

        // ✅ Enable shield colliders
        if (leftShieldCollider != null)
            leftShieldCollider.enabled = true;
        if (rightShieldCollider != null)
            rightShieldCollider.enabled = true;

        // ✅ FIX: Set position thủ với Z position chính xác từ ban đầu
        if (leftArm != null)
        {
            Vector3 guardPos = new Vector3(guardLeftPosX, leftArm.localPosition.y, armZPositionDefault);
            leftArm.localPosition = guardPos;
            leftArm.localEulerAngles = new Vector3(leftArm.localEulerAngles.x, leftArm.localEulerAngles.y, guardLeftRotZ);

           
        }

        if (rightArm != null)
        {
            Vector3 guardPos = new Vector3(guardRightPosX, rightArm.localPosition.y, armZPositionDefault);
            rightArm.localPosition = guardPos;
            rightArm.localEulerAngles = new Vector3(rightArm.localEulerAngles.x, rightArm.localEulerAngles.y, guardRightRotZ);

           
        }

        // ✅ Reset punch state
        isLeftArmPunching = false;
        isRightArmPunching = false;
    }

    // ✅ PUBLIC method để UI button gọi
    public void StopGuard()
    {
        if (!isGuarding) return;

        isGuarding = false;
     

        if (leftArm != null)
            leftArm.DOKill();
        if (rightArm != null)
            rightArm.DOKill();

        if (leftShieldCollider != null)
            leftShieldCollider.enabled = false;
        if (rightShieldCollider != null)
            rightShieldCollider.enabled = false;

        // ✅ FIX: Khôi phục vị trí ban đầu (X, Y, Z chính xác)
        if (leftArm != null)
        {
            leftArm.localPosition = leftArmStartPos;
            leftArm.localEulerAngles = new Vector3(leftArmStartRot.x, leftArmStartRot.y, 0);

           
        }

        if (rightArm != null)
        {
            rightArm.localPosition = rightArmStartPos;
            rightArm.localEulerAngles = new Vector3(rightArmStartRot.x, rightArmStartRot.y, 0);

           
        }
    }

    // ✅ PUBLIC method để UI button gọi
    public void ExecutePunch()
    {
        if (!canPunch || isGuarding) return;

        // Kiểm tra năng lượng trước khi đấm
        if (playerStats != null)
        {
            if (!playerStats.UseEnergy(playerStats.punchEnergyCost))
            {
               
                return;
            }
        }

        // ✅ Play punch sound
        if (SoundManager_Unbreakable.Instance != null)
        {
            SoundManager_Unbreakable.Instance.PlayVFXSound(3);
        }

        if (punchTarget == null)
        {
           
            return;
        }

        canPunch = false;
        lastPunchTime = Time.time;

        CancelInvoke(nameof(ResetPunch));

        if (isLeftArmNext)
        {
            
            isLeftArmPunching = true;
            PunchTowardsTarget(leftArm, leftArmStartPos, true);
        }
        else
        {
           
            isRightArmPunching = true;
            PunchTowardsTarget(rightArm, rightArmStartPos, false);
        }

        isLeftArmNext = !isLeftArmNext;

        float totalAnimTime = pullBackDuration + punchSpeed + returnSpeed;
        Invoke(nameof(ResetPunch), totalAnimTime);
    }

    void PunchTowardsTarget(Transform arm, Vector3 startPos, bool isLeftArm)
    {
        if (arm == null || punchTarget == null) return;

        arm.DOKill();

        if (isLeftArm && leftArmCollider != null)
        {
            leftArmCollider.enabled = true;
        }
        else if (!isLeftArm && rightArmCollider != null)
        {
            rightArmCollider.enabled = true;
        }

        Vector3 armWorldPos = arm.position;
        Vector3 targetWorldPos = punchTarget.position;
        Vector3 directionWorld = (targetWorldPos - armWorldPos).normalized;

        Vector3 directionLocal = arm.parent.InverseTransformDirection(directionWorld);

        Vector3 pullBackPos = startPos - directionLocal * pullBackDistance;
        arm.DOLocalMove(pullBackPos, pullBackDuration)
            .SetEase(Ease.InOutQuad);

        Vector3 punchPos = startPos + directionLocal * punchDistance;
        arm.DOLocalMove(punchPos, punchSpeed)
            .SetDelay(pullBackDuration)
            .SetEase(Ease.OutBack, overshootAmount);

        // ✅ Return arm to start position
        arm.DOLocalMove(startPos, returnSpeed)
            .SetDelay(pullBackDuration + punchSpeed)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                if (isLeftArm)
                {
                    if (leftArmCollider != null)
                        leftArmCollider.enabled = false;
                    isLeftArmPunching = false;
                }
                else
                {
                    if (rightArmCollider != null)
                        rightArmCollider.enabled = false;
                    isRightArmPunching = false;
                }
            });
    }

    void ResetPunch()
    {
        canPunch = true;
    }

    public void OnArmHit(bool isLeftArm)
    {
        if (showDebug)
            Debug.Log($"[OnArmHit] Called - isLeftArm: {isLeftArm}");

        if (isLeftArm)
        {
            leftArmHitThisFrame = true;

            if (leftArmVFX != null)
            {
                leftArmVFX.Play();
            }

            if (isLeftArmPunching && leftArm != null)
            {
                leftArm.DOKill();

                // ✅ Return arm immediately
                leftArm.DOLocalMove(leftArmStartPos, hitRetreatSpeed)
                    .SetEase(Ease.OutQuad)
                    .OnComplete(() =>
                    {
                        if (leftArmCollider != null)
                            leftArmCollider.enabled = false;
                        isLeftArmPunching = false;
                    });

               
            }
        }
        else
        {
            rightArmHitThisFrame = true;

            if (rightArmVFX != null)
            {
                rightArmVFX.Play();
            }

            if (isRightArmPunching && rightArm != null)
            {
                rightArm.DOKill();

                // ✅ Return arm immediately
                rightArm.DOLocalMove(rightArmStartPos, hitRetreatSpeed)
                    .SetEase(Ease.OutQuad)
                    .OnComplete(() =>
                    {
                        if (rightArmCollider != null)
                            rightArmCollider.enabled = false;
                        isRightArmPunching = false;
                    });

                
            }
        }
    }

    // void OnDrawGizmos()
    // {
    //     if (!showGizmos || punchTarget == null) return;

    //     Gizmos.color = Color.red;
    //     Gizmos.DrawWireSphere(punchTarget.position, 0.2f);

    //     if (leftArm != null)
    //     {
    //         Gizmos.color = Color.cyan;
    //         Gizmos.DrawLine(leftArm.position, punchTarget.position);
    //     }

    //     if (rightArm != null)
    //     {
    //         Gizmos.color = Color.yellow;
    //         Gizmos.DrawLine(rightArm.position, punchTarget.position);
    //     }
    // }
}