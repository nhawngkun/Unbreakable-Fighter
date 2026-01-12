using UnityEngine;

public class ArmColliderTrigger_Unbreakable : MonoBehaviour
{
    public bool isLeftArm = true;
    private PunchAttackSystem_Unbreakable punchSystem;
    private EnemyPunchSystem_Unbreakable enemyPunchSystem;

    void Start()
    {
        punchSystem = GetComponentInParent<PunchAttackSystem_Unbreakable>();
        enemyPunchSystem = GetComponentInParent<EnemyPunchSystem_Unbreakable>();

        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider collision)
    {
        // ===== XỬ LÝ CHO PLAYER =====
        if (punchSystem != null)
        {
            if (((1 << collision.gameObject.layer) & punchSystem.hitLayer.value) != 0)
            {
                punchSystem.OnArmHit(isLeftArm);

                // ✅ Tính hướng knockback (từ player đến target)
                Vector3 knockbackDirection = (collision.transform.position - transform.position).normalized;
                knockbackDirection.y = 0; // Chỉ đẩy theo phương ngang

                // ✅ Kiểm tra nếu đấm trúng Enemy
                if (collision.CompareTag("Enemy"))
                {
                    EnemyHealth_Unbreakable enemyHealth = collision.GetComponent<EnemyHealth_Unbreakable>();
                    if (enemyHealth != null)
                    {
                        // ✅ Áp dụng damage multiplier từ upgrades
                        float damage = enemyHealth.damagePerHit;
                        if (punchSystem.playerStats != null && punchSystem.playerStats.damageMultiplier > 1f)
                        {
                            damage *= punchSystem.playerStats.damageMultiplier;
                        }

                        enemyHealth.TakeDamage(damage, knockbackDirection);

                       
                    }
                }

                // ✅ Kiểm tra nếu object có layer "obj"
                if (collision.gameObject.layer == LayerMask.NameToLayer("obj"))
                {
                    DestructibleObject_Unbreakable destructible = collision.GetComponent<DestructibleObject_Unbreakable>();

                    if (destructible != null)
                    {
                        destructible.OnPunched();
                    }
                    else
                    {
                        Debug.LogWarning($"[ArmCollider] Object {collision.gameObject.name} có layer 'obj' nhưng không có DestructibleObject script!");
                    }
                }
            }
        }

        // ===== XỬ LÝ CHO ENEMY =====
        if (enemyPunchSystem != null)
        {
            if (((1 << collision.gameObject.layer) & enemyPunchSystem.hitLayer.value) != 0)
            {
                enemyPunchSystem.OnArmHit(isLeftArm);

                // ✅ Tính hướng knockback (từ enemy đến player)
                Vector3 knockbackDirection = (collision.transform.position - transform.position).normalized;
                knockbackDirection.y = 0;

                // ✅ Kiểm tra nếu đấm trúng Player
                if (collision.CompareTag("Player"))
                {
                    PlayerStats_Unbreakable playerStats = collision.GetComponent<PlayerStats_Unbreakable>();
                    if (playerStats != null)
                    {
                        playerStats.TakeDamage(10f, knockbackDirection);

                        
                    }
                }
            }
        }
    }
}