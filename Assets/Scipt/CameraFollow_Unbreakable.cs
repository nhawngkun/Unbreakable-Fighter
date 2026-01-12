using UnityEngine;

public class CameraFollow_Unbreakable : MonoBehaviour
{
    [Header("Target")]
    public Transform player;

    [Header("Camera Settings")]
    public Vector3 offset = new Vector3(0f, 8f, -6f);
    public float smoothTime = 0.15f;
    public float lookAheadDistance = 2f;

    [Header("Camera Angle")]
    public float lookDownAngle = 45f;

    [Header("Boundaries")]
    public bool useBoundaries = false;
    public float minX = -50f;
    public float maxX = 50f;
    public float minZ = -50f;
    public float maxZ = 50f;

    [Header("Dynamic Angle (Fix mất Player ở biên minZ)")]
    public bool useDynamicAngle = true;
    public float zThreshold = 5f;
    public float maxAngleAdjustment = 10f; // Độ chúi xuống thêm khi ở minZ

    [Header("Debug")]
    public bool showDebug = true;

    private Vector3 currentVelocity = Vector3.zero;
    private float currentAngle;

    void Start()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                player = playerObj.transform;
                if (showDebug) Debug.Log("[CameraFollow] Found player automatically");
            }
            else
            {
                Debug.LogError("[CameraFollow] Player not found! Make sure Player has 'Player' tag.");
            }
        }

        if (player != null)
        {
            transform.position = player.position + offset;
            currentAngle = lookDownAngle;
            transform.rotation = Quaternion.Euler(currentAngle, 0f, 0f);
        }
    }

    void LateUpdate()
    {
        if (player == null) return;

        Vector3 desiredPosition = player.position + offset;

        // Look ahead
        Rigidbody playerRb = player.GetComponent<Rigidbody>();
        if (playerRb != null && playerRb.linearVelocity.magnitude > 0.1f)
        {
            Vector3 lookAhead = playerRb.linearVelocity.normalized * lookAheadDistance;
            lookAhead.y = 0;
            desiredPosition += lookAhead;
        }

        // Boundaries
        if (useBoundaries)
        {
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, minX, maxX);
            desiredPosition.z = Mathf.Clamp(desiredPosition.z, minZ, maxZ);
        }

        // Smooth follow
        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref currentVelocity,
            smoothTime
        );

        // ✅ [FIX] Dynamic Angle khi player gần biên minZ
        float targetAngle = lookDownAngle;

        if (useBoundaries && useDynamicAngle)
        {
            float playerZ = player.position.z;

            // Gần biên dưới (minZ) - Nhìn chúi xuống hơn
            if (playerZ <= minZ + zThreshold)
            {
                float distanceFromEdge = playerZ - minZ;
                float t = Mathf.Clamp01(distanceFromEdge / zThreshold);
                float angleAdjust = Mathf.Lerp(maxAngleAdjustment, 0f, t);
                targetAngle = lookDownAngle + angleAdjust;

                
            }
        }

        // Smooth angle transition
        currentAngle = Mathf.Lerp(currentAngle, targetAngle, 5f * Time.deltaTime);
        transform.rotation = Quaternion.Euler(currentAngle, 0f, 0f);
    }

    // void OnDrawGizmosSelected()
    // {
    //     if (!useBoundaries) return;

    //     Gizmos.color = Color.yellow;
    //     Vector3 pos = transform.position;

    //     Vector3 bottomLeft = new Vector3(minX, pos.y, minZ);
    //     Vector3 bottomRight = new Vector3(maxX, pos.y, minZ);
    //     Vector3 topLeft = new Vector3(minX, pos.y, maxZ);
    //     Vector3 topRight = new Vector3(maxX, pos.y, maxZ);

    //     Gizmos.DrawLine(bottomLeft, bottomRight);
    //     Gizmos.DrawLine(bottomRight, topRight);
    //     Gizmos.DrawLine(topRight, topLeft);
    //     Gizmos.DrawLine(topLeft, bottomLeft);

    //     // ✅ Vẽ vùng Dynamic Angle (chỉ minZ)
    //     if (useDynamicAngle)
    //     {
    //         Gizmos.color = Color.cyan;

    //         // Vùng minZ (angle tăng)
    //         Vector3 minZLine1 = new Vector3(minX, pos.y, minZ + zThreshold);
    //         Vector3 minZLine2 = new Vector3(maxX, pos.y, minZ + zThreshold);
    //         Gizmos.DrawLine(minZLine1, minZLine2);
    //     }
    // }
}