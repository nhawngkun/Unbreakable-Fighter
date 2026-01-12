using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;

public class PlayerStats_Unbreakable : MonoBehaviour
{
    [Header("Stats")]
    public float maxHealth = 100f;
    public float maxEnergy = 100f;
    public float currentHealth;
    public float currentEnergy;

    [Header("Energy Costs")]
    public float punchEnergyCost = 10f;

    [Header("Regeneration")]
    public float energyRegenRate = 5f;
    public float energyRegenDelay = 2f;
    private float lastEnergyUseTime;

    [Header("Knockback Settings")]
    public float knockbackDistance = 2f;
    public float knockbackDuration = 0.3f;
    public Ease knockbackEase = Ease.OutQuad;

    [Header("Collision Settings")]
    public LayerMask obstacleLayer;
    public float wallCheckRadius = 0.5f;

    [Header("Upgrade System")]
    public bool hasUpgradeDamage = false;
    public float damageMultiplier = 1f;

    [Header("Events")]
    public UnityEvent<float, float> OnHealthChanged;
    public UnityEvent<float, float> OnEnergyChanged;
    public UnityEvent OnPlayerDeath;

    [Header("Debug")]
    public bool showDebug = true;
    public bool showKnockbackGizmos = true;

    private bool isDead = false;
    private PlayerMovement3D_Unbreakable movement;

    // Original stats để reset
    private float originalMaxHealth;
    private float originalMaxEnergy;
    private float originalEnegyRegenDelay;

    void Start()
    {
        currentHealth = maxHealth;
        currentEnergy = maxEnergy;

        // Lưu original stats
        originalMaxHealth = maxHealth;
        originalMaxEnergy = maxEnergy;
        originalEnegyRegenDelay = energyRegenDelay;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);

        movement = GetComponent<PlayerMovement3D_Unbreakable>();

        if (showDebug)
            Debug.Log($"[PlayerStats] Initialized. HP: {currentHealth}/{maxHealth}, Energy: {currentEnergy}/{maxEnergy}");
    }

    void Update()
    {
        // FIX: Kiểm tra isDead trước khi hồi mana
        if (isDead)
            return;

        if (Time.time >= lastEnergyUseTime + energyRegenDelay)
        {
            if (currentEnergy < maxEnergy)
            {
                AddEnergy(energyRegenRate * Time.deltaTime);
            }
        }
    }

    // ===== HEALTH =====
    public void TakeDamage(float damage, Vector3 knockbackDirection)
    {
        if (isDead) return;

        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        // Play damage sound
        if (SoundManager_Unbreakable.Instance != null)
        {
            SoundManager_Unbreakable.Instance.PlayVFXSound(4);
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (showDebug)
            Debug.Log($"[PlayerStats] Took {damage} damage. HP: {currentHealth}/{maxHealth}");

        // Áp dụng knockback (có kiểm tra tường)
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

        // ✅ FIX: Kill tất cả DOTween animations (bao gồm dash)
        transform.DOKill();

        // Normalize direction
        direction = direction.normalized;

        // Tính vị trí đích ban đầu
        Vector3 targetPosition = transform.position + direction * knockbackDistance;

        // Raycast để kiểm tra va chạm với tường
        RaycastHit hit;
        float safeDistance = knockbackDistance;

        if (Physics.SphereCast(
            transform.position,
            wallCheckRadius,
            direction,
            out hit,
            knockbackDistance,
            obstacleLayer))
        {
            // Nếu có tường, giảm khoảng cách knockback
            safeDistance = Mathf.Max(0.2f, hit.distance - wallCheckRadius);
            targetPosition = transform.position + direction * safeDistance;

            if (showDebug)
                Debug.Log($"[Knockback] Wall detected at {hit.distance}m, reduced to {safeDistance}m");
        }

        // Kiểm tra lại vị trí cuối cùng có hợp lệ không
        if (Physics.CheckSphere(targetPosition, wallCheckRadius, obstacleLayer))
        {
            if (showDebug)
                Debug.LogWarning("[Knockback] Target position blocked, skipping knockback");
            return;
        }

        // Disable movement tạm thời
        if (movement != null)
        {
            movement.isKnockedBack = true;
            Rigidbody rb = movement.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
            }
        }

        // Animation đẩy lùi
        transform.DOMove(targetPosition, knockbackDuration)
            .SetEase(knockbackEase)
            .OnStart(() =>
            {
                if (movement != null)
                {
                    Rigidbody rb = movement.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = true;
                    }
                }
            })
            .OnComplete(() =>
            {
                if (movement != null)
                {
                    Rigidbody rb = movement.GetComponent<Rigidbody>();
                    if (rb != null)
                    {
                        rb.isKinematic = false;
                        rb.linearVelocity = Vector3.zero;
                    }
                    movement.isKnockedBack = false;
                }

                if (showDebug)
                    Debug.Log("[PlayerStats] Knockback complete!");
            });

        if (showDebug)
            Debug.Log($"[PlayerStats] Knockback applied! Direction: {direction}, Distance: {safeDistance}");
    }

    public void Heal(float amount)
    {
        if (isDead) return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (showDebug)
            Debug.Log($"[PlayerStats] Healed {amount}. Health: {currentHealth}/{maxHealth}");
    }

    // ===== ENERGY =====
    public bool UseEnergy(float amount)
    {
        if (currentEnergy >= amount)
        {
            currentEnergy -= amount;
            currentEnergy = Mathf.Clamp(currentEnergy, 0, maxEnergy);
            lastEnergyUseTime = Time.time;

            OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);

            if (showDebug)
                Debug.Log($"[PlayerStats] Used {amount} energy. Remaining: {currentEnergy}/{maxEnergy}");

            return true;
        }

        if (showDebug)
            Debug.Log($"[PlayerStats] Not enough energy! Need {amount}, have {currentEnergy}");

        return false;
    }

    public void AddEnergy(float amount)
    {
        if (isDead) return;

        currentEnergy += amount;
        currentEnergy = Mathf.Clamp(currentEnergy, 0, maxEnergy);

        OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);
    }

    public bool HasEnoughEnergy(float amount)
    {
        return currentEnergy >= amount;
    }

    // ===== DEATH =====
    // ✅ CẬP NHẬT METHOD Die() TRONG PlayerStats.cs

    void Die()
    {
        if (isDead) return;

        isDead = true;

        // Play death sound
        if (SoundManager_Unbreakable.Instance != null)
        {
            SoundManager_Unbreakable.Instance.PlayVFXSound(2);
        }

        if (showDebug)
            Debug.Log("[PlayerStats] Player died!");

        OnPlayerDeath?.Invoke();

        // Disable movement
        PlayerMovement3D_Unbreakable movement = GetComponent<PlayerMovement3D_Unbreakable>();
        if (movement != null)
            movement.enabled = false;

        // Disable punch system
        PunchAttackSystem_Unbreakable punchSystem = GetComponent<PunchAttackSystem_Unbreakable>();
        if (punchSystem != null)
            punchSystem.enabled = false;

        // ✅ THÊM: Kiểm tra xem đã win wave hay chưa
        WaveSpawnerManager waveSpawner = FindFirstObjectByType<WaveSpawnerManager>();
        if (waveSpawner != null)
        {
            // Chỉ trigger loss nếu chưa win wave
            if (!waveSpawner.HasWonCurrentWave())
            {
                waveSpawner.SetPlayerLost();

                // Save current wave to PlayerPrefs so UILoss can display it
                int currentWave = waveSpawner.GetCurrentWaveNumber();
                PlayerPrefs.SetInt("CurrentWaveOnLoss", currentWave);
                PlayerPrefs.Save();

                // Show UILoss
                if (UIManager_Unbreakable.Instance != null)
                {
                    UIManager_Unbreakable.Instance.EnableLoss(true);
                }

                if (showDebug)
                    Debug.Log("[PlayerStats] Showing UILoss...");
            }
            else
            {
                if (showDebug)
                    Debug.LogWarning("[PlayerStats] Wave already won - not showing UILoss!");
            }
        }
    }

    // NEW: Respawn function để reset isDead flag
    public void Respawn()
    {
        isDead = false;
        lastEnergyUseTime = Time.time;

        if (showDebug)
            Debug.Log("[PlayerStats] Player respawned!");
    }

    // ===== RESET UPGRADES =====
    public void ResetUpgrades()
    {
        maxHealth = originalMaxHealth;
        maxEnergy = originalMaxEnergy;
        energyRegenDelay = originalEnegyRegenDelay;
        damageMultiplier = 1f;
        hasUpgradeDamage = false;
        currentHealth = maxHealth;
        currentEnergy = maxEnergy;

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnEnergyChanged?.Invoke(currentEnergy, maxEnergy);

        if (showDebug)
            Debug.Log("[PlayerStats] Upgrades reset to default");
    }

    public bool IsDead()
    {
        return isDead;
    }
}