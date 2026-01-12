using UnityEngine;
using DG.Tweening;

public class ArmController_Unbreakable : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform armHolder;

    [Header("Positioning")]
    public float armDistance = 0.5f;
    public float armHeight = 0.5f;
    public float lateralSpacing = 0.3f;

    // ✅ Thêm biến kiểm soát trạng thái
    [HideInInspector] public bool isLeftBusy = false;
    [HideInInspector] public bool isRightBusy = false;

    // ✅ NEW: Reference to player movement để check dash state
    private PlayerMovement3D_Unbreakable playerMovement;

    void Start()
    {
        // ✅ Get player movement reference
        if (player != null)
        {
            playerMovement = player.GetComponent<PlayerMovement3D_Unbreakable>();
        }
    }

    void LateUpdate()
    {
        if (player == null || armHolder == null) return;

        // ✅ FIX: Skip update nếu player đang dash hoặc knockback
        if (playerMovement != null)
        {
            // Check nếu player đang bị knockback hoặc đang dash
            if (playerMovement.isKnockedBack)
            {
                return; // Không update position khi bị knockback
            }
        }

        // 1. Di chuyển Holder theo Player (Luôn chạy)
        Vector3 targetPos = player.position + player.forward * armDistance;
        targetPos.y = player.position.y + armHeight;

        armHolder.position = targetPos;
        armHolder.rotation = player.rotation;

        Transform leftArm = armHolder.Find("LeftArm");
        Transform rightArm = armHolder.Find("RightArm");

        // ✅ FIX: Kiểm tra xem tay có đang animate hay không (kiểm tra DOTween)
        // Nếu không có active tween thì reset position
        if (leftArm != null && !isLeftBusy && !leftArm.GetComponent<Transform>().GetComponent<DOTweenAnimation>()
            || (leftArm != null && !isLeftBusy && leftArm.localPosition.z != 0))
        {
            Vector3 leftPos = leftArm.localPosition;
            leftPos.x = -lateralSpacing;
            leftPos.z = 0; // ✅ Luôn reset Z position
            leftArm.localPosition = leftPos;
        }

        if (rightArm != null && !isRightBusy && !rightArm.GetComponent<Transform>().GetComponent<DOTweenAnimation>()
            || (rightArm != null && !isRightBusy && rightArm.localPosition.z != 0))
        {
            Vector3 rightPos = rightArm.localPosition;
            rightPos.x = lateralSpacing;
            rightPos.z = 0; // ✅ Luôn reset Z position
            rightArm.localPosition = rightPos;
        }

        // ✅ Force reset arms nếu bị stuck (kiểm tra distance)
        if (leftArm != null && !isLeftBusy)
        {
            Vector3 expectedLeftPos = new Vector3(-lateralSpacing, leftArm.localPosition.y, 0);
            if (Vector3.Distance(leftArm.localPosition, expectedLeftPos) > 0.1f)
            {
                // Kill any animation
                leftArm.DOKill();
                // Force set position
                leftArm.localPosition = expectedLeftPos;
                if (Application.isEditor)
                    Debug.LogWarning("[ArmController] Force reset left arm position!");
            }
        }

        if (rightArm != null && !isRightBusy)
        {
            Vector3 expectedRightPos = new Vector3(lateralSpacing, rightArm.localPosition.y, 0);
            if (Vector3.Distance(rightArm.localPosition, expectedRightPos) > 0.1f)
            {
                // Kill any animation
                rightArm.DOKill();
                // Force set position
                rightArm.localPosition = expectedRightPos;
                if (Application.isEditor)
                    Debug.LogWarning("[ArmController] Force reset right arm position!");
            }
        }
    }
}