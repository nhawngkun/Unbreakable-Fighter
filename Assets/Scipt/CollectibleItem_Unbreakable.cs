using UnityEngine;
using DG.Tweening;

public class CollectibleItem_Unbreakable : MonoBehaviour
{
    public enum ItemType
    {
        Health,
        Energy
    }

    [Header("Item Settings")]
    public ItemType itemType = ItemType.Health;
    public float restoreAmount = 25f;

    [Header("Animation")]
    public float rotateSpeed = 90f;
    public float floatHeight = 0.3f;
    public float floatSpeed = 1f;

    [Header("VFX")]
    public ParticleSystem collectVFX;
    public AudioClip collectSound;

    [Header("Auto Destroy")]
    public bool autoDestroy = true;
    public float destroyDelay = 0.5f;

    [Header("Debug")]
    public bool showDebug = true;

    private Vector3 startPosition;
    private AudioSource audioSource;

    void Start()
    {
        startPosition = transform.position;

        // Tạo AudioSource nếu có sound
        if (collectSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
        }

        // Animation lơ lửng
        StartFloatingAnimation();

        // Đảm bảo có Collider và là Trigger
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
        else
        {
            Debug.LogWarning($"[Collectible] {gameObject.name} không có Collider!");
        }
    }

    void Update()
    {
        // Xoay liên tục
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
    }

    void StartFloatingAnimation()
    {
        // Tạo hiệu ứng lơ lửng lên xuống
        transform.DOMoveY(startPosition.y + floatHeight, floatSpeed)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    void OnTriggerEnter(Collider other)
    {
        // Kiểm tra xem có phải Player không
        if (other.CompareTag("Player"))
        {
            PlayerStats_Unbreakable playerStats = other.GetComponent<PlayerStats_Unbreakable>();
            if (playerStats != null)
            {
                CollectItem(playerStats);
            }
        }
    }

    void CollectItem(PlayerStats_Unbreakable playerStats)
    {
        

        // Áp dụng hiệu ứng
        switch (itemType)
        {
            case ItemType.Health:
                playerStats.Heal(restoreAmount);
                break;
            case ItemType.Energy:
                playerStats.AddEnergy(restoreAmount);
                break;
        }

        // VFX
        if (collectVFX != null)
        {
            ParticleSystem vfx = Instantiate(collectVFX, transform.position, Quaternion.identity);
            vfx.Play();
            Destroy(vfx.gameObject, 3f);
        }

        // Sound
        if (audioSource != null && collectSound != null)
        {
            // Tạo temporary AudioSource để play sound sau khi object bị destroy
            GameObject tempAudio = new GameObject("TempCollectAudio");
            tempAudio.transform.position = transform.position;
            AudioSource tempSource = tempAudio.AddComponent<AudioSource>();
            tempSource.clip = collectSound;
            tempSource.Play();
            Destroy(tempAudio, collectSound.length);
        }

        // Destroy item
        if (autoDestroy)
        {
            // Stop animation
            transform.DOKill();

            // Scale down animation
            transform.DOScale(0f, destroyDelay)
                .SetEase(Ease.InBack)
                .OnComplete(() =>
                {
                    Destroy(gameObject);
                });
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    // Visualize trong Scene view
    // void OnDrawGizmos()
    // {
    //     if (!showDebug) return;

    //     Gizmos.color = itemType == ItemType.Health ? Color.red : Color.yellow;
    //     Gizmos.DrawWireSphere(transform.position, 0.5f);
    // }
}