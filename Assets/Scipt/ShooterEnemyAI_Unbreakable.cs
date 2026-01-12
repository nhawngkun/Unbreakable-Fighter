using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(Rigidbody))]
public class ShooterEnemyAI_Unbreakable : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform leftGun;
    public Transform rightGun;

    [Header("Detection Settings")]
    public float detectionRange = 15f;
    public float shootRange = 12f;
    public float loseTargetRange = 20f;
    public float optimalRange = 8f; // Khoảng cách tối ưu để bắn

    [Header("Shooting Settings")]
    public GameObject bulletPrefab;
    public float shootCooldown = 1.5f;
    public float shootDelay = 0.3f;
    public Transform leftMuzzle; // Điểm spawn đạn tay trái
    public Transform rightMuzzle; // Điểm spawn đạn tay phải

    [Header("Movement")]
    public float moveSpeed = 3f;
    public float rotateSpeed = 5f;
    public float keepDistanceRange = 2f; // Giữ khoảng cách an toàn với player

    [Header("Gun Animation")]
    public float gunRecoilDistance = 0.3f;
    public float gunRecoilDuration = 0.1f;

    [Header("VFX")]
    public ParticleSystem leftMuzzleFlash;
    public ParticleSystem rightMuzzleFlash;

    [Header("Debug")]
    public bool showDebug = true;
    public bool showGizmos = true;

    private Rigidbody rb;
    private Animator animator;
    private float lastShootTime = 0f;
    private bool isShooting = false;
    private bool hasTarget = false;
    private bool isLeftGunNext = true;

    private Vector3 leftGunStartPos;
    private Vector3 rightGunStartPos;

    public enum ShooterState
    {
        Idle,
        Approaching,
        Retreating,
        Shooting
    }

    private ShooterState currentState = ShooterState.Idle;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
        rb.useGravity = true;

        animator = GetComponent<Animator>();

        // Tự động tìm player
        if (player == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                player = playerObj.transform;
        }

        // Lưu vị trí gốc của súng
        if (leftGun != null)
            leftGunStartPos = leftGun.localPosition;
        if (rightGun != null)
            rightGunStartPos = rightGun.localPosition;

        // Tự động tạo muzzle points nếu chưa có
        if (leftMuzzle == null && leftGun != null)
        {
            GameObject muzzleObj = new GameObject("LeftMuzzle");
            leftMuzzle = muzzleObj.transform;
            leftMuzzle.SetParent(leftGun);
            leftMuzzle.localPosition = new Vector3(0, 0, 0.5f);
        }

        if (rightMuzzle == null && rightGun != null)
        {
            GameObject muzzleObj = new GameObject("RightMuzzle");
            rightMuzzle = muzzleObj.transform;
            rightMuzzle.SetParent(rightGun);
            rightMuzzle.localPosition = new Vector3(0, 0, 0.5f);
        }

        if (player == null)
            Debug.LogError("[ShooterEnemy] Player not found!");
        if (bulletPrefab == null)
            Debug.LogError("[ShooterEnemy] Bullet prefab not assigned!");
    }

    void Update()
    {
        if (player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // State Machine
        switch (currentState)
        {
            case ShooterState.Idle:
                HandleIdleState(distanceToPlayer);
                break;

            case ShooterState.Approaching:
                HandleApproachingState(distanceToPlayer);
                break;

            case ShooterState.Retreating:
                HandleRetreatingState(distanceToPlayer);
                break;

            case ShooterState.Shooting:
                HandleShootingState(distanceToPlayer);
                break;
        }

        UpdateAnimator();
    }

    void FixedUpdate()
    {
        if (currentState == ShooterState.Approaching)
        {
            MoveTowardsPlayer();
        }
        else if (currentState == ShooterState.Retreating)
        {
            MoveAwayFromPlayer();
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
            hasTarget = true;

            if (distance > shootRange)
                currentState = ShooterState.Approaching;
            else if (distance < keepDistanceRange)
                currentState = ShooterState.Retreating;
            else
                currentState = ShooterState.Shooting;

            
        }
    }

    void HandleApproachingState(float distance)
    {
        if (distance > loseTargetRange)
        {
            currentState = ShooterState.Idle;
            hasTarget = false;
            return;
        }

        RotateTowardsPlayer();

        if (distance <= optimalRange)
        {
            currentState = ShooterState.Shooting;
            
        }
    }

    void HandleRetreatingState(float distance)
    {
        if (distance > loseTargetRange)
        {
            currentState = ShooterState.Idle;
            hasTarget = false;
            return;
        }

        RotateTowardsPlayer();

        if (distance >= keepDistanceRange + 1f)
        {
            currentState = ShooterState.Shooting;
            
        }
    }

    void HandleShootingState(float distance)
    {
        if (distance > loseTargetRange)
        {
            currentState = ShooterState.Idle;
            hasTarget = false;
            return;
        }

        RotateTowardsPlayer();

        // Điều chỉnh khoảng cách
        if (distance > shootRange)
        {
            currentState = ShooterState.Approaching;
            return;
        }
        else if (distance < keepDistanceRange)
        {
            currentState = ShooterState.Retreating;
            return;
        }

        // Bắn
        if (!isShooting && Time.time >= lastShootTime + shootCooldown)
        {
            StartShooting();
        }
    }

    void MoveTowardsPlayer()
    {
        if (player == null) return;

        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0;

        Vector3 targetVelocity = direction * moveSpeed;
        rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);
    }

    void MoveAwayFromPlayer()
    {
        if (player == null) return;

        Vector3 direction = (transform.position - player.position).normalized;
        direction.y = 0;

        Vector3 targetVelocity = direction * moveSpeed * 0.7f; // Lùi chậm hơn tiến
        rb.linearVelocity = new Vector3(targetVelocity.x, rb.linearVelocity.y, targetVelocity.z);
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

    void StartShooting()
    {
        isShooting = true;
        lastShootTime = Time.time;

      

        Invoke(nameof(ExecuteShoot), shootDelay);
    }

    void ExecuteShoot()
    {
        if (player == null || bulletPrefab == null)
        {
            isShooting = false;
            return;
        }

        // Bắn lần lượt 2 tay
        Transform shootGun = isLeftGunNext ? leftGun : rightGun;
        Transform muzzle = isLeftGunNext ? leftMuzzle : rightMuzzle;
        ParticleSystem muzzleFlash = isLeftGunNext ? leftMuzzleFlash : rightMuzzleFlash;

        if (muzzle != null)
        {
            // Tính hướng bắn đến player
            Vector3 shootDirection = (player.position - muzzle.position).normalized;

            // Spawn bullet
            GameObject bullet = Instantiate(bulletPrefab, muzzle.position, Quaternion.identity);
            Bullet_Unbreakable bulletScript = bullet.GetComponent<Bullet_Unbreakable>();
            if (bulletScript != null)
            {
                bulletScript.Initialize(shootDirection);
            }

            // Gun recoil animation
            if (shootGun != null)
            {
                GunRecoil(shootGun, isLeftGunNext);
            }

            // Muzzle flash VFX
            if (muzzleFlash != null)
            {
                muzzleFlash.Play();
            }

            
        }

        isLeftGunNext = !isLeftGunNext;
        isShooting = false;
    }

    void GunRecoil(Transform gun, bool isLeft)
    {
        Vector3 startPos = isLeft ? leftGunStartPos : rightGunStartPos;

        gun.DOKill();

        // Giật lùi
        gun.DOLocalMoveZ(startPos.z - gunRecoilDistance, gunRecoilDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                // Về vị trí ban đầu
                gun.DOLocalMove(startPos, gunRecoilDuration * 2)
                    .SetEase(Ease.OutBack);
            });
    }

    void UpdateAnimator()
    {
        if (animator == null) return;

        bool isMoving = (currentState == ShooterState.Approaching ||
                        currentState == ShooterState.Retreating) &&
                        rb.linearVelocity.magnitude > 0.1f;

        animator.SetBool("run", isMoving);
    }

    // void OnDrawGizmos()
    // {
    //     if (!showGizmos) return;

    //     // Detection range
    //     Gizmos.color = Color.yellow;
    //     Gizmos.DrawWireSphere(transform.position, detectionRange);

    //     // Shoot range
    //     Gizmos.color = Color.red;
    //     Gizmos.DrawWireSphere(transform.position, shootRange);

    //     // Optimal range
    //     Gizmos.color = Color.green;
    //     Gizmos.DrawWireSphere(transform.position, optimalRange);

    //     // Keep distance
    //     Gizmos.color = Color.cyan;
    //     Gizmos.DrawWireSphere(transform.position, keepDistanceRange);

    //     // Line to player
    //     if (player != null && hasTarget)
    //     {
    //         Gizmos.color = Color.magenta;
    //         Gizmos.DrawLine(transform.position, player.position);
    //     }
    // }
}