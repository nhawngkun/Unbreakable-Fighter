using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(Rigidbody))]
public class GrenadierEnemyAI_Unbreakable : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public Transform grenadeLauncher;
    public Transform launchPoint;

    [Header("Detection Settings")]
    public float detectionRange = 20f;
    public float launchRange = 15f;
    public float loseTargetRange = 25f;
    public float optimalRange = 12f;
    public float minRange = 6f; // Không bắn khi player quá gần

    [Header("Grenade Settings")]
    public GameObject grenadePrefab;
    public float launchCooldown = 4f;
    public float launchDelay = 0.5f;
    public float grenadeFlightTime = 1.5f;

    [Header("Movement")]
    public float moveSpeed = 2.5f;
    public float rotateSpeed = 5f;
    public float keepDistanceRange = 8f;

    [Header("Launcher Animation")]
    public float launcherRecoilAngle = 20f;
    public float launcherRecoilDuration = 0.2f;

    [Header("VFX")]
    public ParticleSystem launchVFX;
    public ParticleSystem chargingVFX;

    [Header("Debug")]
    public bool showDebug = true;
    public bool showGizmos = true;

    private Rigidbody rb;
    private Animator animator;
    private float lastLaunchTime = 0f;
    private bool isLaunching = false;
    private bool hasTarget = false;
    private bool isCharging = false;

    private Vector3 launcherStartRot;
    private Vector3 launcherStartPos;

    public enum GrenadierState
    {
        Idle,
        Positioning,
        Retreating,
        Launching
    }

    private GrenadierState currentState = GrenadierState.Idle;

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

        // Lưu rotation gốc của launcher
        if (grenadeLauncher != null)
        {
            launcherStartRot = grenadeLauncher.localEulerAngles;
            launcherStartPos = grenadeLauncher.localPosition;
        }

        // Tự động tạo launch point nếu chưa có
        if (launchPoint == null && grenadeLauncher != null)
        {
            GameObject pointObj = new GameObject("LaunchPoint");
            launchPoint = pointObj.transform;
            launchPoint.SetParent(grenadeLauncher);
            launchPoint.localPosition = new Vector3(0, 0, 1f);
        }

        if (player == null)
            Debug.LogError("[Grenadier] Player not found!");
        if (grenadePrefab == null)
            Debug.LogError("[Grenadier] Grenade prefab not assigned!");
    }

    void Update()
    {
        if (player == null) return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // State Machine
        switch (currentState)
        {
            case GrenadierState.Idle:
                HandleIdleState(distanceToPlayer);
                break;

            case GrenadierState.Positioning:
                HandlePositioningState(distanceToPlayer);
                break;

            case GrenadierState.Retreating:
                HandleRetreatingState(distanceToPlayer);
                break;

            case GrenadierState.Launching:
                HandleLaunchingState(distanceToPlayer);
                break;
        }

        UpdateAnimator();
    }

    void FixedUpdate()
    {
        if (currentState == GrenadierState.Positioning)
        {
            MoveToOptimalPosition();
        }
        else if (currentState == GrenadierState.Retreating)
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

            if (distance < minRange)
            {
                currentState = GrenadierState.Retreating;
                
            }
            else if (distance > launchRange)
            {
                currentState = GrenadierState.Positioning;
               
            }
            else
            {
                currentState = GrenadierState.Launching;
               
            }
        }
    }

    void HandlePositioningState(float distance)
    {
        if (distance > loseTargetRange)
        {
            currentState = GrenadierState.Idle;
            hasTarget = false;
            return;
        }

        RotateTowardsPlayer();

        if (distance < minRange)
        {
            currentState = GrenadierState.Retreating;
        }
        else if (distance <= optimalRange)
        {
            currentState = GrenadierState.Launching;
           
        }
    }

    void HandleRetreatingState(float distance)
    {
        if (distance > loseTargetRange)
        {
            currentState = GrenadierState.Idle;
            hasTarget = false;
            return;
        }

        RotateTowardsPlayer();

        if (distance >= keepDistanceRange)
        {
            currentState = GrenadierState.Launching;
          
        }
    }

    void HandleLaunchingState(float distance)
    {
        if (distance > loseTargetRange)
        {
            currentState = GrenadierState.Idle;
            hasTarget = false;
            return;
        }

        RotateTowardsPlayer();

        // Kiểm tra khoảng cách
        if (distance < minRange)
        {
            currentState = GrenadierState.Retreating;
            return;
        }
        else if (distance > launchRange)
        {
            currentState = GrenadierState.Positioning;
            return;
        }

        // Launch grenade
        if (!isLaunching && Time.time >= lastLaunchTime + launchCooldown)
        {
            StartLaunching();
        }
    }

    void MoveToOptimalPosition()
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

        Vector3 targetVelocity = direction * moveSpeed;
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

        // Aim launcher at player
        if (grenadeLauncher != null)
        {
            Vector3 targetPos = player.position;
            Vector3 launcherPos = grenadeLauncher.position;
            
            Vector3 aimDirection = (targetPos - launcherPos).normalized;
            Quaternion aimRotation = Quaternion.LookRotation(aimDirection);
            
            grenadeLauncher.rotation = Quaternion.Slerp(
                grenadeLauncher.rotation, 
                aimRotation, 
                rotateSpeed * 0.5f * Time.deltaTime
            );
        }
    }

    void StartLaunching()
    {
        isLaunching = true;
        isCharging = true;
        lastLaunchTime = Time.time;

        if (showDebug)
            Debug.Log("[Grenadier] Charging grenade launcher!");

        // Start charging VFX
        if (chargingVFX != null)
        {
            chargingVFX.Play();
        }

        Invoke(nameof(ExecuteLaunch), launchDelay);
    }

    void ExecuteLaunch()
    {
        if (player == null || grenadePrefab == null)
        {
            isLaunching = false;
            isCharging = false;
            return;
        }

        if (launchPoint == null)
            launchPoint = grenadeLauncher;

        // Tính vị trí dự đoán player sẽ đứng
        Vector3 targetPosition = PredictPlayerPosition();

        // Spawn grenade
        GameObject grenadeObj = Instantiate(grenadePrefab, launchPoint.position, Quaternion.identity);
        Grenade_Unbreakable grenade = grenadeObj.GetComponent<Grenade_Unbreakable>();
        
        if (grenade != null)
        {
            grenade.Launch(targetPosition, grenadeFlightTime);
        }

        // Launcher recoil animation
        if (grenadeLauncher != null)
        {
            LauncherRecoil();
        }

        // Launch VFX
        if (launchVFX != null)
        {
            ParticleSystem vfx = Instantiate(launchVFX, launchPoint.position, launchPoint.rotation);
            vfx.Play();
            Destroy(vfx.gameObject, 2f);
        }

        // Stop charging VFX
        if (chargingVFX != null)
        {
            chargingVFX.Stop();
        }

        isLaunching = false;
        isCharging = false;

        
    }

    Vector3 PredictPlayerPosition()
    {
        if (player == null)
            return transform.position + transform.forward * 5f;

        // Lấy vị trí hiện tại
        Vector3 currentPos = player.position;

        // Dự đoán player sẽ di chuyển (nếu có Rigidbody)
        Rigidbody playerRb = player.GetComponent<Rigidbody>();
        if (playerRb != null && playerRb.linearVelocity.magnitude > 0.1f)
        {
            // Dự đoán vị trí sau grenadeFlightTime giây
            Vector3 predictedPos = currentPos + playerRb.linearVelocity * grenadeFlightTime * 0.5f;
            return predictedPos;
        }

        return currentPos;
    }

    void LauncherRecoil()
    {
        grenadeLauncher.DOKill();

        // Giật lùi launcher
        Vector3 recoilRot = launcherStartRot;
        recoilRot.x += launcherRecoilAngle;

        grenadeLauncher.DOLocalRotate(recoilRot, launcherRecoilDuration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                // Về rotation ban đầu
                grenadeLauncher.DOLocalRotate(launcherStartRot, launcherRecoilDuration * 2)
                    .SetEase(Ease.OutBack);
            });
    }

    void UpdateAnimator()
    {
        if (animator == null) return;

        bool isMoving = (currentState == GrenadierState.Positioning || 
                        currentState == GrenadierState.Retreating) && 
                        rb.linearVelocity.magnitude > 0.1f;

        animator.SetBool("run", isMoving);
    }

    // void OnDrawGizmos()
    // {
    //     if (!showGizmos) return;

    //     // Detection range
    //     Gizmos.color = Color.yellow;
    //     Gizmos.DrawWireSphere(transform.position, detectionRange);

    //     // Launch range
    //     Gizmos.color = Color.red;
    //     Gizmos.DrawWireSphere(transform.position, launchRange);

    //     // Optimal range
    //     Gizmos.color = Color.green;
    //     Gizmos.DrawWireSphere(transform.position, optimalRange);

    //     // Min range (danger zone)
    //     Gizmos.color = Color.cyan;
    //     Gizmos.DrawWireSphere(transform.position, minRange);

    //     // Line to player
    //     if (player != null && hasTarget)
    //     {
    //         Gizmos.color = Color.magenta;
    //         Gizmos.DrawLine(transform.position, player.position);

    //         // Predicted position
    //         Vector3 predictedPos = PredictPlayerPosition();
    //         Gizmos.color = Color.blue;
    //         Gizmos.DrawWireSphere(predictedPos, 0.5f);
    //         Gizmos.DrawLine(transform.position, predictedPos);
    //     }

    //     // Launch arc visualization
    //     if (launchPoint != null && player != null)
    //     {
    //         Gizmos.color = Color.yellow;
    //         Vector3 startPos = launchPoint.position;
    //         Vector3 targetPos = player.position;
            
    //         // Vẽ arc đơn giản
    //         int segments = 20;
    //         Vector3 lastPos = startPos;
            
    //         for (int i = 1; i <= segments; i++)
    //         {
    //             float t = i / (float)segments;
    //             Vector3 arcPos = Vector3.Lerp(startPos, targetPos, t);
    //             arcPos.y += Mathf.Sin(t * Mathf.PI) * 3f; // Arc height
                
    //             Gizmos.DrawLine(lastPos, arcPos);
    //             lastPos = arcPos;
    //         }
    //     }
    // }
}