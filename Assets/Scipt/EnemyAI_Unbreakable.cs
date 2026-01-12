using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(Rigidbody))]
public class EnemyAI_Unbreakable : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public EnemyPunchSystem_Unbreakable punchSystem;

    [Header("Detection Settings")]
    public float detectionRange = 10f;
    public float attackRange = 2f;
    public float loseTargetRange = 15f;

    [Header("Attack Settings")]
    public float attackCooldown = 1.5f;
    public float attackDelay = 0.3f;

    [Header("Movement")]
    public float moveSpeed = 3.5f;
    public float rotateSpeed = 5f;
    public float stoppingDistance = 0.3f;

    [Header("Pathfinding Settings")] // ✅ NEW
    public LayerMask obstacleLayer; // Layer "obj" + "wall"
    public float obstacleDetectionDistance = 2f; // Khoảng cách detect vật cản
    public float avoidanceRadius = 1.5f; // Bán kính tránh vật cản
    public int raycastCount = 5; // Số lượng raycast để tìm hướng đi
    public float raycastAngle = 60f; // Góc quét (±60 độ)

    [Header("Contact Damage Settings")]
    public float contactDamage = 5f;
    public float contactRange = 1f;
    public float knockbackDistance = 1.5f;
    public float knockbackDuration = 0.25f;
    public Ease knockbackEase = Ease.OutQuad;
    public float contactCooldown = 1f;
    private float lastContactTime = -10f;

    [Header("Debug")]
    public bool showDebug = true;
    public bool showGizmos = true;

    private Rigidbody rb;
    private Animator animator;
    private float lastAttackTime = 0f;
    private bool isAttacking = false;
    private bool hasTarget = false;
    private Vector3 currentMoveDirection; // ✅ Hướng di chuyển hiện tại

    public enum EnemyState
    {
        Idle,
        Chasing,
        Attacking
    }

    private EnemyState currentState = EnemyState.Idle;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.useGravity = true;

        animator = GetComponent<Animator>();

        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
        }

        if (punchSystem == null)
        {
            punchSystem = GetComponent<EnemyPunchSystem_Unbreakable>();
        }

        // ✅ Setup obstacle layer (obj + wall + default)
        if (obstacleLayer == 0)
        {
            obstacleLayer = LayerMask.GetMask("obj", "wall", "Default");
            if (showDebug)
                Debug.Log($"[EnemyAI] Auto-assigned obstacle layer: obj, wall, Default");
        }

        if (player == null)
        {
            Debug.LogError("[EnemyAI] Player not found! Make sure Player has 'Player' tag.");
        }

        if (punchSystem == null)
        {
            Debug.LogError("[EnemyAI] EnemyPunchSystem not found!");
        }
    }

    void Update()
    {
        if (player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        switch (currentState)
        {
            case EnemyState.Idle:
                HandleIdleState(distanceToPlayer);
                break;

            case EnemyState.Chasing:
                HandleChasingState(distanceToPlayer);
                break;

            case EnemyState.Attacking:
                HandleAttackingState(distanceToPlayer);
                break;
        }

        CheckContactDamage(distanceToPlayer);
        UpdateAnimator();
    }

    void FixedUpdate()
    {
        if (currentState == EnemyState.Chasing)
        {
            MoveTowardsPlayer();
        }
        else
        {
            rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
        }
    }

    void HandleIdleState(float distance)
    {
        if (distance <= detectionRange)
        {
            currentState = EnemyState.Chasing;
            hasTarget = true;

            
        }
    }

    void HandleChasingState(float distance)
    {
        if (distance > loseTargetRange)
        {
            currentState = EnemyState.Idle;
            hasTarget = false;

           
            return;
        }

        RotateTowardsPlayer();

        if (distance <= attackRange + stoppingDistance)
        {
            currentState = EnemyState.Attacking;

           
        }
    }

    void HandleAttackingState(float distance)
    {
        RotateTowardsPlayer();

        if (distance > attackRange + stoppingDistance + 0.5f)
        {
            currentState = EnemyState.Chasing;

            if (showDebug)
                Debug.Log("[EnemyAI] Player moved away, resume chasing.");
            return;
        }

        if (!isAttacking && Time.time >= lastAttackTime + attackCooldown)
        {
            StartAttack();
        }
    }

    // ✅ NEW: Di chuyển với obstacle avoidance
    void MoveTowardsPlayer()
    {
        if (player == null) return;

        // Tính hướng đến player
        Vector3 directionToPlayer = (player.position - transform.position).normalized;
        directionToPlayer.y = 0;

        // ✅ Tìm hướng đi tốt nhất (tránh vật cản)
        Vector3 bestDirection = FindBestDirection(directionToPlayer);

        // Lưu hướng di chuyển hiện tại
        currentMoveDirection = bestDirection;

        // Di chuyển theo hướng đã tính
        Vector3 targetVelocity = bestDirection * moveSpeed;
        rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);
    }

    // ✅ NEW: Tìm hướng di chuyển tốt nhất bằng Raycast
    Vector3 FindBestDirection(Vector3 desiredDirection)
    {
        // Kiểm tra hướng trực tiếp đến player
        if (!IsObstacleInDirection(desiredDirection, obstacleDetectionDistance))
        {
            // Đường thẳng tới player - đi luôn!
            return desiredDirection;
        }

        // ✅ Có vật cản - tìm hướng đi vòng
        Vector3 bestDirection = desiredDirection;
        float bestScore = -1f;

        // Quét các góc xung quanh để tìm hướng tốt nhất
        for (int i = 0; i < raycastCount; i++)
        {
            // Tính góc quét: từ -raycastAngle đến +raycastAngle
            float angle = Mathf.Lerp(-raycastAngle, raycastAngle, i / (float)(raycastCount - 1));
            Vector3 testDirection = Quaternion.Euler(0, angle, 0) * desiredDirection;

            // Kiểm tra xem hướng này có vật cản không
            if (!IsObstacleInDirection(testDirection, obstacleDetectionDistance))
            {
                // Tính điểm cho hướng này (càng gần hướng mong muốn càng tốt)
                float score = Vector3.Dot(testDirection, desiredDirection);

                if (score > bestScore)
                {
                    bestScore = score;
                    bestDirection = testDirection;
                }
            }
        }

        // Nếu không tìm được hướng nào, thử đi sang bên
        if (bestScore < 0)
        {
            // Thử bên trái
            Vector3 leftDirection = Quaternion.Euler(0, -90, 0) * desiredDirection;
            if (!IsObstacleInDirection(leftDirection, obstacleDetectionDistance))
            {
                return leftDirection;
            }

            // Thử bên phải
            Vector3 rightDirection = Quaternion.Euler(0, 90, 0) * desiredDirection;
            if (!IsObstacleInDirection(rightDirection, obstacleDetectionDistance))
            {
                return rightDirection;
            }

            // Không còn cách nào - đứng yên
            return Vector3.zero;
        }

        return bestDirection;
    }

    // ✅ NEW: Kiểm tra có vật cản theo hướng không
    bool IsObstacleInDirection(Vector3 direction, float distance)
    {
        Vector3 startPos = transform.position + Vector3.up * 0.5f; // Raycast từ giữa enemy

        // SphereCast để detect vật cản (tốt hơn raycast vì có bán kính)
        if (Physics.SphereCast(startPos, avoidanceRadius, direction, out RaycastHit hit, distance, obstacleLayer))
        {
            if (showDebug)
            {
                Debug.DrawRay(startPos, direction * distance, Color.red, 0.1f);
                Debug.DrawLine(startPos, hit.point, Color.yellow, 0.1f);
            }
            return true;
        }

       

        return false;
    }

    void StartAttack()
    {
        isAttacking = true;
        lastAttackTime = Time.time;

      

        Invoke(nameof(ExecuteAttack), attackDelay);
    }

    void ExecuteAttack()
    {
        if (punchSystem != null)
        {
            punchSystem.ExecutePunch();
        }

        isAttacking = false;
    }

    void RotateTowardsPlayer()
    {
        if (player == null) return;

        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0;

        if (direction != Vector3.zero)
        {
            Quaternion lookRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, lookRotation, rotateSpeed * Time.deltaTime);
        }
    }

    void UpdateAnimator()
    {
        if (animator == null) return;

        bool isMoving = currentState == EnemyState.Chasing && rb.linearVelocity.magnitude > 0.1f;
        animator.SetBool("run", isMoving);
    }

    void CheckContactDamage(float distanceToPlayer)
    {
        if (player == null) return;
        if (distanceToPlayer > contactRange) return;
        if (Time.time < lastContactTime + contactCooldown) return;

        PlayerStats_Unbreakable playerStats = player.GetComponent<PlayerStats_Unbreakable>();
        if (playerStats != null && !playerStats.IsDead())
        {
            Vector3 knockbackDirection = (player.position - transform.position).normalized;
            knockbackDirection.y = 0;

            playerStats.TakeDamage(contactDamage, knockbackDirection);
            lastContactTime = Time.time;

           
        }
    }

    // void OnDrawGizmos()
    // {
    //     if (!showGizmos) return;

    //     // Detection range
    //     Gizmos.color = Color.yellow;
    //     Gizmos.DrawWireSphere(transform.position, detectionRange);

    //     // Attack range
    //     Gizmos.color = Color.red;
    //     Gizmos.DrawWireSphere(transform.position, attackRange);

    //     // Contact range
    //     Gizmos.color = Color.cyan;
    //     Gizmos.DrawWireSphere(transform.position, contactRange);

    //     // Lose target range
    //     Gizmos.color = Color.gray;
    //     Gizmos.DrawWireSphere(transform.position, loseTargetRange);

    //     // ✅ Obstacle detection range
    //     Gizmos.color = Color.magenta;
    //     Gizmos.DrawWireSphere(transform.position, obstacleDetectionDistance);

    //     // Line to player
    //     if (player != null && hasTarget)
    //     {
    //         Gizmos.color = Color.green;
    //         Gizmos.DrawLine(transform.position, player.position);

    //         // ✅ Hiển thị hướng di chuyển hiện tại
    //         if (currentMoveDirection != Vector3.zero)
    //         {
    //             Gizmos.color = Color.blue;
    //             Gizmos.DrawRay(transform.position, currentMoveDirection * 2f);
    //         }
    //     }

    //     // ✅ Visualize raycast directions
    //     if (Application.isPlaying && player != null && hasTarget)
    //     {
    //         Vector3 directionToPlayer = (player.position - transform.position).normalized;
    //         directionToPlayer.y = 0;

    //         // Vẽ các hướng raycast
    //         for (int i = 0; i < raycastCount; i++)
    //         {
    //             float angle = Mathf.Lerp(-raycastAngle, raycastAngle, i / (float)(raycastCount - 1));
    //             Vector3 testDirection = Quaternion.Euler(0, angle, 0) * directionToPlayer;

    //             bool hasObstacle = IsObstacleInDirection(testDirection, obstacleDetectionDistance);
    //             Gizmos.color = hasObstacle ? Color.red : Color.green;
    //             Gizmos.DrawRay(transform.position + Vector3.up * 0.5f, testDirection * obstacleDetectionDistance * 0.5f);
    //         }
    //     }
    // }

    public void ForceStopAttack()
    {
        isAttacking = false;
        CancelInvoke(nameof(ExecuteAttack));
    }

    public void TakeDamage()
    {
        if (showDebug)
            Debug.Log("[EnemyAI] Took damage!");
    }

    public EnemyState GetCurrentState()
    {
        return currentState;
    }
}