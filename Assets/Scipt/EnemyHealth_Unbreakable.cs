using UnityEngine;
using DG.Tweening;

public class EnemyHealth_Unbreakable : MonoBehaviour
{
    [Header("Health Settings")]
    public float maxHealth = 50f;
    public float currentHealth;
    public float damagePerHit = 10f;

    [Header("Knockback Settings")]
    public float knockbackDistance = 1.5f;
    public float knockbackDuration = 0.25f;
    public Ease knockbackEase = Ease.OutQuad;

    [Header("Death Settings")]
    public ParticleSystem deathVFX;
    public float deathDelay = 0.5f;

    // ✅ THÊM: Drop System
    [Header("Drop Settings")]
    [Range(0f, 1f)]
    public float dropChance = 0.7f; // 70% cơ hội rơi item
    public GameObject healthPrefab;
    public GameObject energyPrefab;
    [Range(0f, 1f)]
    public float healthDropWeight = 0.5f; // 50% health, 50% energy
    public float dropSpawnHeight = 0.5f;
    public float dropPopUpForce = 1f;
    public ParticleSystem dropVFX;

    [Header("Debug")]
    public bool showDebug = true;

    private bool isDead = false;
    private EnemyAI_Unbreakable enemyAI;

    void Start()
    {
        currentHealth = maxHealth;
        enemyAI = GetComponent<EnemyAI_Unbreakable>();
    }

    public void TakeDamage(float damage, Vector3 knockbackDirection)
    {
        if (isDead) return;

        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        // ✅ Áp dụng knockback
        ApplyKnockback(knockbackDirection);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // Overload cho trường hợp không có knockback
    public void TakeDamage(float damage)
    {
        TakeDamage(damage, Vector3.zero);
    }

    void ApplyKnockback(Vector3 direction)
    {
        if (direction == Vector3.zero) return;

        // Tạm dừng AI
        if (enemyAI != null)
        {
            enemyAI.enabled = false;
        }

        // Dừng tất cả animation cũ
        transform.DOKill();

        // Tính vị trí đích
        Vector3 targetPosition = transform.position + direction * knockbackDistance;

        // Animation đẩy lùi
        transform.DOMove(targetPosition, knockbackDuration)
            .SetEase(knockbackEase)
            .OnComplete(() =>
            {
                // Bật lại AI (nếu chưa chết)
                if (enemyAI != null && !isDead)
                {
                    enemyAI.enabled = true;
                }
            });
    }

    void Die()
    {
        if (isDead) return;

        isDead = true;

        // ✅ THÊM: Drop item khi chết
        TryDropItem();

        // Death VFX
        if (deathVFX != null)
        {
            ParticleSystem vfx = Instantiate(deathVFX, transform.position, Quaternion.identity);
            vfx.Play();
            Destroy(vfx.gameObject, 3f);
        }

        // Disable AI
        if (enemyAI != null)
            enemyAI.enabled = false;

        // Death animation
        transform.DOScale(0f, deathDelay)
            .SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                Destroy(gameObject);
            });
    }

    // ✅ THÊM: Method drop item
    void TryDropItem()
    {
        // Kiểm tra xác suất rơi
        if (Random.value > dropChance)
        {
            if (showDebug)
                Debug.Log("[EnemyDrop] No item dropped (chance failed)");
            return;
        }

        // Chọn loại item
        GameObject itemToSpawn = Random.value < healthDropWeight ? healthPrefab : energyPrefab;

        if (itemToSpawn == null)
        {
            if (showDebug)
                Debug.LogWarning("[EnemyDrop] Item prefab is null!");
            return;
        }

        // Vị trí spawn
        Vector3 spawnPos = transform.position + Vector3.up * dropSpawnHeight;

        // Spawn VFX nếu có
        if (dropVFX != null)
        {
            ParticleSystem vfx = Instantiate(dropVFX, spawnPos, Quaternion.identity);
            vfx.Play();
            Destroy(vfx.gameObject, 2f);
        }

        // Spawn item
        GameObject droppedItem = Instantiate(itemToSpawn, spawnPos, Quaternion.identity);

        // Animation bật lên
        droppedItem.transform.localScale = Vector3.zero;
        droppedItem.transform.DOScale(Vector3.one, 0.3f)
            .SetEase(Ease.OutBack);

        // Bật lên một chút
        Vector3 popUpPos = spawnPos + Vector3.up * dropPopUpForce;
        droppedItem.transform.DOMove(popUpPos, 0.15f)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                // Rơi xuống vị trí ban đầu
                droppedItem.transform.DOMoveY(spawnPos.y, 0.15f)
                    .SetEase(Ease.InQuad);
            });

        if (showDebug)
        {
            string itemName = itemToSpawn == healthPrefab ? "Health" : "Energy";
            Debug.Log($"[EnemyDrop] Dropped {itemName} at {spawnPos}");
        }
    }

    public bool IsDead()
    {
        return isDead;
    }

    public float GetHealthPercent()
    {
        return currentHealth / maxHealth;
    }
    }