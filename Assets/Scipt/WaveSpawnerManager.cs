using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

public class WaveSpawnerManager : MonoBehaviour
{
    #region WAVE DATA STRUCTURE
    [System.Serializable]
    public class EnemyType
    {
        [Header("Enemy Info")]
        public GameObject enemyPrefab;
        public int count = 2;
    }

    [System.Serializable]
    public class Wave
    {
        [Header("Wave Info")]
        public string waveName = "Wave 1";

        [Header("Enemy Settings")]
        public List<EnemyType> enemyTypes = new List<EnemyType>();
        public float delayBetweenSpawns = 0.5f;

        [Header("Spawn Locations")]
        public List<Transform> enemySpawnPoints = new List<Transform>();
    }
    #endregion

    #region CONFIGURATION
    [Header("• WAVES CONFIGURATION")]
    public List<Wave> waves = new List<Wave>();
    public float delayBetweenWaves = 3f;

    [Header("• PLAYER SPAWN")]
    public Transform playerSpawnPoint;

    [Header("• COLLECTIBLE CONFIGURATION")]
    public List<Transform> collectibleSpawnPoints = new List<Transform>();
    public GameObject healthPrefab;
    public GameObject energyPrefab;
    public float collectibleSpawnInterval = 10f;

    [Header("• VFX CONFIGURATION")]
    public ParticleSystem enemySpawnVFX;
    public float vfxDuration = 1f;
    public ParticleSystem collectibleSpawnVFX;
    #endregion

    #region STATE
    [Header("• CURRENT STATE (READ ONLY)")]
    [SerializeField] private int currentWaveIndex = 0;
    [SerializeField] private int enemiesAlive = 0;
    [SerializeField] private bool isWaveActive = false;
    private bool isResettingWave = false;
    private bool isGameStarted = false;
    private bool waveCompleted = false;

    // ✅ THÊM: Biến để track trạng thái win/loss
    private bool hasWonCurrentWave = false;
    private bool hasLostCurrentWave = false;
    #endregion

    #region DEBUG
    [Header("• DEBUG")]
    public bool showDebug = true;
    #endregion

    private Coroutine waveCoroutine;
    private Coroutine collectibleCoroutine;

    void Start()
    {
        if (waves.Count == 0)
        {
            Debug.LogError("[WaveSpawner] Chưa có wave nào!");
            return;
        }

        if (playerSpawnPoint == null)
        {
            GameObject spawnObj = GameObject.Find("PlayerSpawnPoint");
            if (spawnObj != null)
                playerSpawnPoint = spawnObj.transform;
            else
                Debug.LogWarning("[WaveSpawner] PlayerSpawnPoint not found!");
        }
    }

    #region WAVE SYSTEM
    public void StartGame()
    {
        if (isGameStarted)
        {
            if (showDebug)
                Debug.LogWarning("[WaveSpawner] Game already started!");
            return;
        }

        isGameStarted = true;
        currentWaveIndex = 0;
        enemiesAlive = 0;
        isResettingWave = false;
        waveCompleted = false;
        hasWonCurrentWave = false;      // ✅ Reset flag
        hasLostCurrentWave = false;     // ✅ Reset flag

        SaveWaveStartState();

        if (showDebug)
            Debug.Log("[WaveSpawner] 🎮 GAME STARTED!");

        StartWaves();

        if (collectibleSpawnPoints.Count > 0 && (healthPrefab != null || energyPrefab != null))
        {
            if (collectibleCoroutine != null)
                StopCoroutine(collectibleCoroutine);
            collectibleCoroutine = StartCoroutine(SpawnCollectiblesLoop());
        }
    }

    public void StopGame()
    {
        isGameStarted = false;
        StopAllCoroutines();
        waveCoroutine = null;
        collectibleCoroutine = null;

        if (showDebug)
            Debug.Log("[WaveSpawner] 🛑 GAME STOPPED!");
    }

    void StartWaves()
    {
        if (waveCoroutine != null)
            StopCoroutine(waveCoroutine);

        waveCoroutine = StartCoroutine(WaveLoop());
    }

    IEnumerator WaveLoop()
    {
        for (int i = 0; i < waves.Count; i++)
        {
            currentWaveIndex = i;
            Wave wave = waves[i];
            waveCompleted = false;
            hasWonCurrentWave = false;      // ✅ Reset flag mỗi wave mới
            hasLostCurrentWave = false;     // ✅ Reset flag mỗi wave mới

            SaveWaveStartState();

            if (showDebug)
                Debug.Log($"[Wave] ┌──────────────────────────────── {wave.waveName} BẮT ĐẦU ───────────────────────────────┐");

            // Spawn wave
            yield return StartCoroutine(SpawnWave(wave));

            if (showDebug)
                Debug.Log($"[Wave] Chờ tiêu diệt hết {enemiesAlive} enemy...");

            // Chờ hết enemy HOẶC đang reset
            while (enemiesAlive > 0 || isResettingWave)
            {
                // Nếu đang reset, chờ reset xong
                if (isResettingWave)
                {
                    if (showDebug)
                        Debug.Log($"[Wave] Đang reset wave {currentWaveIndex + 1}, chờ...");

                    yield return new WaitUntil(() => !isResettingWave);

                    if (showDebug)
                        Debug.Log($"[Wave] Reset xong! Tiếp tục chờ hết enemy...");
                }

                yield return null;
            }

            // ✅ Wave hoàn thành - đánh dấu đã win
            waveCompleted = true;
            hasWonCurrentWave = true;

            if (showDebug)
                Debug.Log($"[Wave] ✓ {wave.waveName} HOÀN THÀNH!");

            // Nếu không phải wave cuối, hiển thị UI Upgrade
            if (i < waves.Count - 1)
            {
                if (showDebug)
                    Debug.Log("[Wave] Hiển thị UI Upgrade...");

                OnWaveComplete();

                // Chờ UI Upgrade đóng
                yield return new WaitUntil(() => IsUpdateUIClosed());

                SaveWaveStartState();

                if (showDebug)
                    Debug.Log($"[Wave] Upgrade hoàn tất! Wave tiếp theo sau {delayBetweenWaves}s...");

                yield return new WaitForSeconds(delayBetweenWaves);
            }
        }

        // Tất cả waves hoàn thành
        OnAllWavesComplete();
    }

    IEnumerator SpawnWave(Wave wave)
    {
        isWaveActive = true;

        if (wave.enemySpawnPoints.Count == 0)
        {
            Debug.LogWarning($"[Wave] {wave.waveName} không có spawn points!");
            isWaveActive = false;
            yield break;
        }

        if (wave.enemyTypes.Count == 0)
        {
            Debug.LogWarning($"[Wave] {wave.waveName} không có enemy types!");
            isWaveActive = false;
            yield break;
        }

        foreach (EnemyType enemyType in wave.enemyTypes)
        {
            if (enemyType.enemyPrefab == null)
            {
                Debug.LogWarning($"[Wave] Enemy prefab null!");
                continue;
            }

            for (int i = 0; i < enemyType.count; i++)
            {
                Transform spawnPoint = wave.enemySpawnPoints[Random.Range(0, wave.enemySpawnPoints.Count)];
                yield return StartCoroutine(SpawnEnemy(enemyType.enemyPrefab, spawnPoint));
                yield return new WaitForSeconds(wave.delayBetweenSpawns);
            }
        }

        isWaveActive = false;
    }

    IEnumerator SpawnEnemy(GameObject enemyPrefab, Transform spawnPoint)
    {
        if (enemyPrefab == null || spawnPoint == null)
            yield break;

        if (enemySpawnVFX != null)
        {
            ParticleSystem vfx = Instantiate(enemySpawnVFX, spawnPoint.position, Quaternion.identity);
            vfx.Play();
            Destroy(vfx.gameObject, vfxDuration + 1f);
            yield return new WaitForSeconds(vfxDuration);
        }

        GameObject enemy = Instantiate(enemyPrefab, spawnPoint.position, spawnPoint.rotation);
        enemy.transform.localScale = Vector3.zero;
        enemy.transform.DOScale(Vector3.one, 0.3f).SetEase(Ease.OutBack);

        enemiesAlive++;

        if (showDebug)
            Debug.Log($"[Spawn] {enemyPrefab.name} tại {spawnPoint.name}. Còn sống: {enemiesAlive}");

        StartCoroutine(WaitForEnemyDeath(enemy));
    }

    IEnumerator WaitForEnemyDeath(GameObject enemy)
    {
        while (enemy != null)
        {
            yield return null;
        }

        if (!isResettingWave)
        {
            enemiesAlive--;

            if (showDebug)
                Debug.Log($"[Enemy] Đã chết! Còn lại: {enemiesAlive}");
        }
    }

    void OnWaveComplete()
    {
        if (showDebug)
            Debug.Log("[Wave] Hiển thị Upgrade UI...");

        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.EnableGameplay(false);
            UIManager_Unbreakable.Instance.EnableUpdate(true);

            Debug.Log("[Wave] UIGameplay hidden, UIUpdate shown");
        }
    }

    bool IsUpdateUIClosed()
    {
        if (UIManager_Unbreakable.Instance == null)
            return true;

        CanvasGroup updatePanel = GameObject.Find("UpdatePanel")?.GetComponent<CanvasGroup>();
        if (updatePanel == null)
            return true;

        return updatePanel.alpha < 0.5f;
    }

    void OnAllWavesComplete()
    {
        if (collectibleCoroutine != null)
        {
            StopCoroutine(collectibleCoroutine);
        }

        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.EnableWin(true);
        }
    }
    #endregion

    #region COLLECTIBLE SYSTEM
    IEnumerator SpawnCollectiblesLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(collectibleSpawnInterval);

            if (collectibleSpawnPoints.Count == 0)
                continue;

            Transform spawnPoint = collectibleSpawnPoints[Random.Range(0, collectibleSpawnPoints.Count)];
            GameObject prefab = Random.value > 0.5f ? healthPrefab : energyPrefab;

            if (prefab != null && spawnPoint != null)
            {
                if (collectibleSpawnVFX != null)
                {
                    ParticleSystem vfx = Instantiate(collectibleSpawnVFX, spawnPoint.position, Quaternion.identity);
                    vfx.Play();
                    Destroy(vfx.gameObject, 2f);
                }

                GameObject item = Instantiate(prefab, spawnPoint.position, Quaternion.identity);
                item.transform.localScale = Vector3.zero;
                item.transform.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack);

                if (showDebug)
                {
                    string type = prefab == healthPrefab ? "Health" : "Energy";
                    Debug.Log($"[Collectible] Spawn {type} tại {spawnPoint.name}");
                }
            }
        }
    }

    void ClearAllCollectibles()
    {
        GameObject[] collectibles = GameObject.FindGameObjectsWithTag("Collectible");
        foreach (var collectible in collectibles)
        {
            Destroy(collectible);
        }
    }

    void ClearAllEnemies()
    {
        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (var enemy in enemies)
        {
            Destroy(enemy);
        }
    }
    #endregion

    #region PUBLIC METHODS
    public void ResetPlayerPosition()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null && playerSpawnPoint != null)
        {
            playerObj.transform.position = playerSpawnPoint.position;
            playerObj.transform.rotation = playerSpawnPoint.rotation;

            Rigidbody rb = playerObj.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    private void SaveWaveStartState()
    {
        UIgamePlay_Unbreakable uiGameplay = FindFirstObjectByType<UIgamePlay_Unbreakable>();
        if (uiGameplay != null)
        {
            uiGameplay.SaveWaveStartState();
        }
    }

    public void RestartCurrentWave()
    {
        // ✅ Reset flag khi restart wave
        hasWonCurrentWave = false;
        hasLostCurrentWave = false;

        isResettingWave = true;

        ClearAllEnemies();
        ClearAllCollectibles();

        enemiesAlive = 0;

        ResetPlayerPosition();

        StartCoroutine(RestartCurrentWaveCoroutine());

        if (collectibleSpawnPoints.Count > 0)
        {
            if (collectibleCoroutine != null)
            {
                StopCoroutine(collectibleCoroutine);
            }
            collectibleCoroutine = StartCoroutine(SpawnCollectiblesLoop());
        }
    }

    IEnumerator RestartCurrentWaveCoroutine()
    {
        yield return new WaitForSeconds(0.5f);

        if (currentWaveIndex < waves.Count)
        {
            yield return StartCoroutine(SpawnWave(waves[currentWaveIndex]));
        }

        isResettingWave = false;
    }

    public void ResetToWave1()
    {
        StopAllCoroutines();
        waveCoroutine = null;
        collectibleCoroutine = null;

        ClearAllEnemies();
        ClearAllCollectibles();

        currentWaveIndex = 0;
        enemiesAlive = 0;
        isWaveActive = false;
        isResettingWave = false;
        isGameStarted = true;
        waveCompleted = false;
        hasWonCurrentWave = false;      // ✅ Reset flag
        hasLostCurrentWave = false;     // ✅ Reset flag

        ResetPlayerPosition();

        SaveWaveStartState();

        StartWaves();

        if (collectibleSpawnPoints.Count > 0)
        {
            collectibleCoroutine = StartCoroutine(SpawnCollectiblesLoop());
        }
    }

    public int GetCurrentWaveNumber()
    {
        return currentWaveIndex + 1;
    }

    public int GetTotalWaves()
    {
        return waves.Count;
    }

    public int GetEnemiesAlive()
    {
        return enemiesAlive;
    }

    public bool IsWaveActive()
    {
        return isWaveActive;
    }

    public bool IsGameStarted()
    {
        return isGameStarted;
    }

    // ✅ THÊM: Getter cho flag win/loss
    public bool HasWonCurrentWave()
    {
        return hasWonCurrentWave;
    }

    public bool HasLostCurrentWave()
    {
        return hasLostCurrentWave;
    }

    // ✅ THÊM: Method để đánh dấu đã loss
    public void SetPlayerLost()
    {
        if (!hasWonCurrentWave)
        {
            hasLostCurrentWave = true;
            if (showDebug)
                Debug.Log("[WaveSpawner] Player lost this wave!");
        }
        else
        {
            if (showDebug)
                Debug.LogWarning("[WaveSpawner] Player already won this wave - ignoring loss!");
        }
    }

    #endregion
}