using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(Rigidbody))]
public class Grenade_Unbreakable : MonoBehaviour
{
    [Header("Grenade Settings")]
    public float damage = 30f;
    public float explosionRadius = 4f;
    public float fuseTime = 3f;

    [Header("Knockback")]
    public float knockbackForce = 5f;

    [Header("Arc Settings")]
    public float arcHeight = 3f;
    public AnimationCurve arcCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("VFX")]
    public ParticleSystem explosionVFX;
    public ParticleSystem trailVFX;

    [Header("Visual")]
    public GameObject grenadeModel;
    public float blinkSpeed = 0.1f;

    [Header("Debug")]
    public bool showDebug = true;
    public bool showGizmos = true;

    private Rigidbody rb;
    private Vector3 targetPosition;
    private bool isFlying = true;
    private bool hasExploded = false;
    private float timer = 0f;
    private Renderer modelRenderer;
    private bool isBlinking = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false; // Tắt gravity vì dùng arc animation

        if (grenadeModel != null)
        {
            modelRenderer = grenadeModel.GetComponent<Renderer>();
        }

        // Spawn trail
        if (trailVFX != null)
        {
            ParticleSystem trail = Instantiate(trailVFX, transform.position, Quaternion.identity);
            trail.transform.SetParent(transform);
            trail.Play();
        }

        // Bắt đầu đếm ngược
        timer = fuseTime;
    }

    void Update()
    {
        // Đếm ngược
        timer -= Time.deltaTime;

        // Nháy đỏ khi sắp nổ (1 giây cuối)
        if (timer <= 1f && !isBlinking)
        {
            StartBlinking();
        }

        // Nổ khi hết thời gian
        if (timer <= 0f && !hasExploded)
        {
            Explode();
        }

        // Xoay lựu đạn khi bay
        if (isFlying && grenadeModel != null)
        {
            grenadeModel.transform.Rotate(Vector3.right, 500f * Time.deltaTime);
        }
    }

    public void Launch(Vector3 target, float flightDuration = 1f)
    {
        targetPosition = target;
        isFlying = true;

        if (showDebug)
            Debug.Log($"[Grenade] Launching to {target}");

        // Tính toán arc path
        Vector3 startPos = transform.position;
        float distance = Vector3.Distance(startPos, target);
        
        // Path với DOTween
        transform.DOPath(
            new Vector3[] { 
                startPos, 
                Vector3.Lerp(startPos, target, 0.5f) + Vector3.up * arcHeight,
                target 
            },
            flightDuration,
            PathType.CatmullRom
        )
        .SetEase(Ease.OutQuad)
        .OnComplete(() => 
        {
            isFlying = false;
            OnLanded();
        });
    }

    void OnLanded()
    {
        if (showDebug)
            Debug.Log("[Grenade] Landed!");

        // Dừng xoay
        if (grenadeModel != null)
        {
            grenadeModel.transform.DOKill();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        // Dừng lại khi chạm vật cản trong khi bay
        if (isFlying)
        {
            if (other.gameObject.layer == LayerMask.NameToLayer("Default") || 
                other.gameObject.layer == LayerMask.NameToLayer("Ground") ||
                other.gameObject.layer == LayerMask.NameToLayer("obj") ||
                other.gameObject.layer == LayerMask.NameToLayer("wall")
                )
                
            {
                if (showDebug)
                    Debug.Log($"[Grenade] Hit obstacle: {other.name}, stopping!");

                // Dừng animation
                transform.DOKill();
                isFlying = false;
                OnLanded();
            }
        }
    }

    void StartBlinking()
    {
        isBlinking = true;

        if (modelRenderer != null)
        {
            // Nháy đỏ
            modelRenderer.material.DOColor(Color.red, blinkSpeed)
                .SetLoops(-1, LoopType.Yoyo);
        }
    }

    void Explode()
    {
        if (hasExploded) return;
        hasExploded = true;

        if (showDebug)
            Debug.Log($"[Grenade] EXPLODING at {transform.position}!");

        // Dừng mọi animation
        transform.DOKill();

        // Spawn explosion VFX
        if (explosionVFX != null)
        {
            ParticleSystem vfx = Instantiate(explosionVFX, transform.position, Quaternion.identity);
            vfx.transform.localScale = Vector3.one * (explosionRadius / 2f);
            vfx.Play();
            Destroy(vfx.gameObject, 3f);
        }

        // Tìm tất cả objects trong bán kính nổ
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, explosionRadius);

        foreach (Collider hit in hitColliders)
        {
            // Damage player
            if (hit.CompareTag("Player"))
            {
                PlayerStats_Unbreakable playerStats = hit.GetComponent<PlayerStats_Unbreakable>();
                if (playerStats != null && !playerStats.IsDead())
                {
                    // Tính hướng knockback từ tâm nổ
                    Vector3 knockbackDir = (hit.transform.position - transform.position).normalized;
                    knockbackDir.y = 0;

                    // Tính damage theo khoảng cách (gần = mạnh hơn)
                    float distance = Vector3.Distance(transform.position, hit.transform.position);
                    float damageFalloff = 1f - (distance / explosionRadius);
                    float finalDamage = damage * Mathf.Clamp01(damageFalloff);

                    playerStats.TakeDamage(finalDamage, knockbackDir * knockbackForce);

                }
            }

            // Có thể damage destructible objects
            if (hit.gameObject.layer == LayerMask.NameToLayer("obj"))
            {
                DestructibleObject_Unbreakable destructible = hit.GetComponent<DestructibleObject_Unbreakable>();
                if (destructible != null)
                {
                    destructible.OnPunched();
                   
                }
            }
        }

        // Hủy lựu đạn
        Destroy(gameObject);
    }

    // void OnDrawGizmos()
    // {
    //     if (!showGizmos) return;

    //     // Vẽ explosion radius
    //     Gizmos.color = hasExploded ? Color.red : Color.yellow;
    //     Gizmos.DrawWireSphere(transform.position, explosionRadius);

    //     // Vẽ line đến target
    //     if (isFlying)
    //     {
    //         Gizmos.color = Color.cyan;
    //         Gizmos.DrawLine(transform.position, targetPosition);
    //     }
    // }
}