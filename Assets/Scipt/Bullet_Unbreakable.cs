using UnityEngine;

public class Bullet_Unbreakable : MonoBehaviour
{
    [Header("Bullet Settings")]
    public float damage = 15f;
    public float speed = 20f;
    public float lifetime = 5f;

    [Header("Knockback")]
    public float knockbackDistance = 1f;

    [Header("VFX")]
    public ParticleSystem hitVFX;
    public ParticleSystem trailVFX;

    [Header("Reflect Settings")]
    public bool canReflect = true;
    public LayerMask reflectLayer; // Layer của player's arm collider
    public float reflectSpeedMultiplier = 1.2f; // Đạn bay ngược nhanh hơn

    [Header("Debug")]
    public bool showDebug = true;

    private Vector3 direction;
    private bool hasHit = false;
    private bool isReflected = false;
    private Rigidbody bulletRb;

    void Start()
    {
        // Tự hủy sau lifetime
        Destroy(gameObject, lifetime);

        // Spawn trail VFX nếu có
        if (trailVFX != null)
        {
            Quaternion trailRotation = Quaternion.Euler(-90f, 0f, 0f);
            ParticleSystem trail = Instantiate(trailVFX, transform.position, trailRotation);
            trail.transform.SetParent(transform);
            trail.Play();
        }

        bulletRb = GetComponent<Rigidbody>();
        if (bulletRb == null)
        {
            bulletRb = gameObject.AddComponent<Rigidbody>();
            bulletRb.isKinematic = true;
        }
    }

    void Update()
    {
        if (!hasHit)
        {
            // Di chuyển đạn
            transform.position += direction * speed * Time.deltaTime;
        }
    }

    public void Initialize(Vector3 shootDirection)
    {
        direction = shootDirection.normalized;
        transform.rotation = Quaternion.LookRotation(direction);

       
    }

    void OnTriggerEnter(Collider other)
    {
        if (hasHit) return;

        // ✅ NEW: Kiểm tra xem có phải arm collider của player không
        if (canReflect && other.CompareTag("Player"))
        {
            // Kiểm tra xem collider này có phải arm collider không
            ArmColliderTrigger_Unbreakable armTrigger = other.GetComponent<ArmColliderTrigger_Unbreakable>();
            if (armTrigger != null && !isReflected)
            {
                ReflectBullet(other.transform);
                return;
            }
        }

        // Bỏ qua enemy
        if (other.CompareTag("Enemy"))
            return;

        // Chạm Player (khác arm collider)
        if (other.CompareTag("Player"))
        {
            PlayerStats_Unbreakable playerStats = other.GetComponent<PlayerStats_Unbreakable>();
            if (playerStats != null && !playerStats.IsDead())
            {
                // Tính hướng knockback
                Vector3 knockbackDir = direction;
                knockbackDir.y = 0;

                playerStats.TakeDamage(damage, knockbackDir.normalized);

                
            }

            HitEffect(other.transform.position);
            return;
        }

        // Chạm tường/vật cản
        if (other.gameObject.layer == LayerMask.NameToLayer("Default") ||
            other.gameObject.layer == LayerMask.NameToLayer("Ground") ||
            other.gameObject.layer == LayerMask.NameToLayer("obj"))
        {
            HitEffect(transform.position);

            
        }
    }

    // ✅ NEW: Phản xạ đạn
    void ReflectBullet(Transform armTransform)
    {
        

        isReflected = true;

        // Tính hướng phản xạ (bay ngược lại)
        direction = -direction;

        // Tăng tốc độ đạn phản xạ
        speed *= reflectSpeedMultiplier;

        // Xoay đạn theo hướng mới
        transform.rotation = Quaternion.LookRotation(direction);

        // VFX phản xạ
        if (hitVFX != null)
        {
            ParticleSystem vfx = Instantiate(hitVFX, transform.position, Quaternion.identity);
            vfx.Play();
            Destroy(vfx.gameObject, 1f);
        }
    }

    void HitEffect(Vector3 position)
    {
        hasHit = true;

        // Spawn hit VFX
        if (hitVFX != null)
        {
            ParticleSystem vfx = Instantiate(hitVFX, position, Quaternion.identity);
            vfx.Play();
            Destroy(vfx.gameObject, 2f);
        }

        // Hủy đạn
        Destroy(gameObject);
    }

    // void OnDrawGizmos()
    // {
    //     if (!showDebug) return;

    //     Gizmos.color = isReflected ? Color.green : Color.yellow;
    //     Gizmos.DrawWireSphere(transform.position, 0.1f);
    //     Gizmos.DrawLine(transform.position, transform.position + direction * 2f);
    // }
}