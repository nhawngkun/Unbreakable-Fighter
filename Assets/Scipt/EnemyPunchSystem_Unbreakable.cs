using UnityEngine;
using DG.Tweening;

public class EnemyPunchSystem_Unbreakable : MonoBehaviour
{
    [Header("Arm References")]
    public Transform leftArm;
    public Transform rightArm;
    public Transform armHolder;
    public Transform punchTarget; // ✅ Target mà enemy sẽ đấm về (thường là Player)

    [Header("Punch Settings")]
    public float punchSpeed = 0.25f;
    public float punchDistance = 0.8f;
    public float returnSpeed = 0.15f;

    [Header("Animation Smoothness")]
    public float pullBackDuration = 0.08f;
    public float pullBackDistance = 0.25f;
    public float overshootAmount = 1.2f;

    [Header("Positioning")]
    public float armDistance = 0.5f;
    public float armHeight = 0.5f;
    public float lateralSpacing = 0.3f;

    [Header("Collider Settings")]
    public Collider leftArmCollider;
    public Collider rightArmCollider;
    public LayerMask hitLayer;

    [Header("VFX Settings")]
    public ParticleSystem leftArmVFX;
    public ParticleSystem rightArmVFX;

    [Header("Hit Retreat Settings")]
    public float hitRetreatSpeed = 0.1f; // ✅ Tốc độ thu tay về khi trúng

    [Header("Debug")]
    public bool showDebug = true;
    public bool showGizmos = true;

    private bool isLeftArmNext = true;
    private bool canPunch = true;
    private Vector3 leftArmStartPos;
    private Vector3 rightArmStartPos;
    private bool isLeftArmPunching = false;
    private bool isRightArmPunching = false;

    void Start()
    {
        SetupArms();

        if (leftArm != null)
        {
            leftArmStartPos = leftArm.localPosition;
        }
        if (rightArm != null)
        {
            rightArmStartPos = rightArm.localPosition;
        }

        // ✅ Tự động tìm player làm target
        if (punchTarget == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                punchTarget = playerObj.transform;
                if (showDebug)
                    Debug.Log("[EnemyPunch] Auto-assigned Player as punch target");
            }
            else
            {
                Debug.LogWarning("[EnemyPunch] No punch target found! Create a target or tag Player.");
            }
        }

        DisableAllColliders();
    }

    void LateUpdate()
    {
        UpdateArmHolderPosition();
    }

    void SetupArms()
    {
        if (armHolder == null)
        {
            GameObject holderObj = new GameObject("ArmHolder");
            armHolder = holderObj.transform;
            armHolder.SetParent(transform);

            
        }

        if (leftArm == null)
        {
            Transform found = armHolder.Find("LeftArm");
            if (found != null)
                leftArm = found;
        }

        if (rightArm == null)
        {
            Transform found = armHolder.Find("RightArm");
            if (found != null)
                rightArm = found;
        }
    }

    void UpdateArmHolderPosition()
    {
        if (armHolder == null) return;

        Vector3 targetPos = transform.position + transform.forward * armDistance;
        targetPos.y = transform.position.y + armHeight;

        armHolder.position = targetPos;
        armHolder.rotation = transform.rotation;

        if (leftArm != null && !isLeftArmPunching)
        {
            Vector3 leftPos = leftArm.localPosition;
            leftPos.x = -lateralSpacing;
            leftPos.z = 0;
            leftArm.localPosition = leftPos;
        }

        if (rightArm != null && !isRightArmPunching)
        {
            Vector3 rightPos = rightArm.localPosition;
            rightPos.x = lateralSpacing;
            rightPos.z = 0;
            rightArm.localPosition = rightPos;
        }
    }

    void DisableAllColliders()
    {
        if (leftArmCollider != null)
            leftArmCollider.enabled = false;
        if (rightArmCollider != null)
            rightArmCollider.enabled = false;
    }

    public void ExecutePunch()
    {
        if (!canPunch) return;

        if (punchTarget == null)
        {
          
            return;
        }

        canPunch = false;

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

        // Bật punch collider
        if (isLeftArm && leftArmCollider != null)
        {
            leftArmCollider.enabled = true;
        }
        else if (!isLeftArm && rightArmCollider != null)
        {
            rightArmCollider.enabled = true;
        }

        // ✅ Tính hướng từ tay đến target (trong local space)
        Vector3 armWorldPos = arm.position;
        Vector3 targetWorldPos = punchTarget.position;
        Vector3 directionWorld = (targetWorldPos - armWorldPos).normalized;

        // Chuyển về local space
        Vector3 directionLocal = arm.parent.InverseTransformDirection(directionWorld);

        // Pull back - rút tay về phía sau
        Vector3 pullBackPos = startPos - directionLocal * pullBackDistance;
        arm.DOLocalMove(pullBackPos, pullBackDuration)
            .SetEase(Ease.InOutQuad);

        // Punch forward - đấm về phía target
        Vector3 punchPos = startPos + directionLocal * punchDistance;
        arm.DOLocalMove(punchPos, punchSpeed)
            .SetDelay(pullBackDuration)
            .SetEase(Ease.OutBack, overshootAmount);

        // Return - về vị trí ban đầu
        arm.DOLocalMove(startPos, returnSpeed)
            .SetDelay(pullBackDuration + punchSpeed)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                // Tắt collider khi đấm xong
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

    // ✅ Gọi từ ArmColliderTrigger khi tay enemy đấm trúng
    public void OnArmHit(bool isLeftArm)
    {
        

        if (isLeftArm)
        {
            // VFX
            if (leftArmVFX != null)
            {
                leftArmVFX.Play();
            }

            // ✅ Thu tay về ngay khi trúng (giống player)
            if (isLeftArmPunching && leftArm != null)
            {
                leftArm.DOKill(); // Dừng animation hiện tại

                // Thu tay về vị trí gốc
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
            // VFX
            if (rightArmVFX != null)
            {
                rightArmVFX.Play();
            }

            // ✅ Thu tay về ngay khi trúng (giống player)
            if (isRightArmPunching && rightArm != null)
            {
                rightArm.DOKill(); // Dừng animation hiện tại

                // Thu tay về vị trí gốc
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

    // ✅ Visualize punch target trong Scene view
    void OnDrawGizmos()
    {
        if (!showGizmos) return;

        // Vẽ target point
        if (punchTarget != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(punchTarget.position, 0.2f);

            // Vẽ line từ enemy đến target
            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(transform.position, punchTarget.position);
        }

        // Vẽ line từ mỗi tay đến target
        if (leftArm != null && punchTarget != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(leftArm.position, punchTarget.position);
        }

        if (rightArm != null && punchTarget != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(rightArm.position, punchTarget.position);
        }
    }
}