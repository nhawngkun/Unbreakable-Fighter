using UnityEngine;
using DG.Tweening;

public class DestructibleObject_Unbreakable : MonoBehaviour
{
    [Header("Settings")]
    [Tooltip("Vật có thể bị phá hủy sau 3 lần đấm")]
    public bool isDestructible = true;

    [Header("Shake Settings")]
    public float shakeDuration = 0.5f;
    public float shakeStrength = 0.3f;
    public int shakeVibrato = 10;

    [Header("Destruction Settings")]
    public int hitsToDestroy = 3;
    public float destroyDelay = 0.2f;

    [Header("VFX Settings (Optional)")]
    public ParticleSystem hitVFX;
    public ParticleSystem destroyVFX;

    [Header("Collectible Drop Settings")]
    public GameObject healthPrefab;
    public GameObject energyPrefab;
    public float dropChance = 0.7f; // 70% rơi ra item
    public float dropHeight = 0.5f; // Độ cao rơi
    public int dropCount = 1; // Số lượng item rơi ra

    [Header("Respawn Settings")]
    public bool canRespawn = true;
    public float respawnDelay = 30f; // 30 giây sau sẽ hồi lại

    [Header("Debug")]
    public bool showDebug = true;

    private int currentHits = 0;
    private Vector3 originalPosition;
    private bool isShaking = false;
    private bool isDestroyed = false;
    private Collider objectCollider;
    private Renderer objectRenderer;

    void Start()
    {
        originalPosition = transform.position;
        objectCollider = GetComponent<Collider>();
        objectRenderer = GetComponent<Renderer>();

        // Đảm bảo object có layer "obj"
        if (gameObject.layer != LayerMask.NameToLayer("obj"))
        {
            if (showDebug)
                Debug.LogWarning($"[DestructibleObject] {gameObject.name} không có layer 'obj'!");
        }
    }

    // Được gọi từ ArmColliderTrigger hoặc script khác khi bị đấm
    public void OnPunched()
    {
        if (isShaking || isDestroyed) return;

        currentHits++;

        if (showDebug)
            Debug.Log($"[DestructibleObject] {gameObject.name} bị đấm! ({currentHits}/{hitsToDestroy})");

        // Play hit VFX
        if (hitVFX != null)
        {
            hitVFX.Play();
        }

        // Rung object
        ShakeObject();

        // Kiểm tra phá hủy
        if (isDestructible && currentHits >= hitsToDestroy)
        {
            DestroyObject();
        }
    }

    void ShakeObject()
    {
        isShaking = true;

        // Kill animation cũ nếu có
        transform.DOKill();

        // Shake animation
        transform.DOShakePosition(shakeDuration, shakeStrength, shakeVibrato)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                // Đảm bảo về đúng vị trí ban đầu
                transform.position = originalPosition;
                isShaking = false;

               
            });
    }

    void DestroyObject()
    {
       

        isDestroyed = true;

        // Kill shake animation
        transform.DOKill();

        // Play destroy VFX
        if (destroyVFX != null)
        {
            ParticleSystem vfx = Instantiate(destroyVFX, transform.position, Quaternion.identity);
            vfx.Play();
            Destroy(vfx.gameObject, 3f);
        }

        // ✅ Rơi CollectibleItem (70% chance)
        DropCollectibles();

        // ✅ Ẩn đi thay vì xóa
        HideObject();

        // ✅ Lên lịch respawn sau 30 giây
        if (canRespawn)
        {
            Invoke(nameof(RespawnObject), respawnDelay);
        }
    }

    // ✅ NEW: Rơi collectible items
    void DropCollectibles()
    {
        // Kiểm tra xác suất rơi (70%)
        if (Random.value > dropChance)
        {
           
            return;
        }

        // Random chọn giữa Health hoặc Energy
        GameObject prefabToDrop = Random.value > 0.5f ? healthPrefab : energyPrefab;

        if (prefabToDrop == null)
        {
          
            return;
        }

        // Rơi số lượng item
        for (int i = 0; i < dropCount; i++)
        {
            Vector3 dropPos = transform.position + Vector3.up * dropHeight;

            // Thêm random offset để không rơi đè nhau
            dropPos += Random.insideUnitSphere * 0.3f;
            dropPos.y = transform.position.y + dropHeight; // Đảm bảo height

            GameObject droppedItem = Instantiate(prefabToDrop, dropPos, Quaternion.identity);

           

            // Optional: Thêm animation rơi
            if (droppedItem.transform.localScale == Vector3.zero)
            {
                droppedItem.transform.localScale = Vector3.one;
            }
        }
    }

    // ✅ NEW: Ẩn object thay vì xóa
    void HideObject()
    {
        // Disable collider
        if (objectCollider != null)
        {
            objectCollider.enabled = false;
        }

        // Scale down animation trước khi ẩn
        transform.DOScale(0f, destroyDelay)
            .SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                // Ẩn renderer
                if (objectRenderer != null)
                {
                    objectRenderer.enabled = false;
                }

                gameObject.SetActive(false);

                
            });
    }

    // ✅ NEW: Hồi lại object sau 30 giây
    void RespawnObject()
    {
       

        // Reset trạng thái
        currentHits = 0;
        isDestroyed = false;
        isShaking = false;

        // Kích hoạt lại
        gameObject.SetActive(true);

        // Hiện renderer
        if (objectRenderer != null)
        {
            objectRenderer.enabled = true;
        }

        // Kích hoạt collider
        if (objectCollider != null)
        {
            objectCollider.enabled = true;
        }

        // Reset scale
        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.position = originalPosition;

       
    }

    // Reset object (dùng cho testing hoặc respawn)
    public void ResetObject()
    {
        currentHits = 0;
        transform.DOKill();
        transform.position = originalPosition;
        transform.localScale = Vector3.one;
        isShaking = false;
        isDestroyed = false;

        gameObject.SetActive(true);

        if (objectRenderer != null)
            objectRenderer.enabled = true;

        if (objectCollider != null)
            objectCollider.enabled = true;

    }

    // Visualize trong Scene view
    // void OnDrawGizmosSelected()
    // {
    //     if (!showDebug) return;

    //     Gizmos.color = isDestructible ? Color.red : Color.green;
    //     Gizmos.DrawWireSphere(transform.position, 0.5f);

    //     // Vẽ vùng drop
    //     Gizmos.color = Color.yellow;
    //     Gizmos.DrawWireSphere(transform.position + Vector3.up * dropHeight, 0.3f);
    // }
}