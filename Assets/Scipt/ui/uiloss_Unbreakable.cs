using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UILoss_Unbreakable : UICanvas_Unbreakable
{
    [Header("UI Elements")]
    public Button resetButton;
    public Button homeButton;
    public TextMeshProUGUI gameOverText;

    [Header("Wave Display")]
    public TextMeshProUGUI currentWaveText;
    public TextMeshProUGUI highestWaveText;

    [Header("Wave Record Settings")]
    private const string HIGH_WAVE_KEY = "HighestWaveReached";

    protected override void Awake()
    {
        base.Awake();

        if (resetButton != null)
            resetButton.onClick.AddListener(OnResetButtonClicked);

        if (homeButton != null)
            homeButton.onClick.AddListener(OnHomeButtonClicked);
    }

    // ✅ OVERRIDE Open() để update text khi mở UI
    public override void Open()
    {
        base.Open();
        UpdateWaveDisplay();
        
    }

    // ✅ Method riêng để update wave display
    private void UpdateWaveDisplay()
    {
        // Set game over text
        if (gameOverText != null)
        {
            gameOverText.text = "GAME OVER";
        }

        // Lấy wave hiện tại từ PlayerPrefs
        int currentWave = PlayerPrefs.GetInt("CurrentWaveOnLoss", 1);

        // Lấy kỷ lục
        int highestWaveReached = PlayerPrefs.GetInt(HIGH_WAVE_KEY, 1);

        // Cập nhật kỷ lục nếu wave hiện tại cao hơn
        if (currentWave > highestWaveReached)
        {
            highestWaveReached = currentWave;
            PlayerPrefs.SetInt(HIGH_WAVE_KEY, highestWaveReached);
            PlayerPrefs.Save();
        }

        // Set text cho currentWaveText
        if (currentWaveText != null)
        {
            currentWaveText.text = $"WAVE: {currentWave}";
        }

        // Set text cho highestWaveText
        if (highestWaveText != null)
        {
            highestWaveText.text = $"BEST: {highestWaveReached}";
        }

       
    }

    void OnResetButtonClicked()
    {
        Time.timeScale = 1;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            PlayerStats_Unbreakable playerStats = playerObj.GetComponent<PlayerStats_Unbreakable>();
            if (playerStats != null)
            {
                playerStats.ResetUpgrades();
                playerStats.currentHealth = playerStats.maxHealth;
                playerStats.currentEnergy = playerStats.maxEnergy;
                playerStats.OnHealthChanged?.Invoke(playerStats.currentHealth, playerStats.maxHealth);
                playerStats.OnEnergyChanged?.Invoke(playerStats.currentEnergy, playerStats.maxEnergy);
                playerStats.Respawn();
            }

            PlayerMovement3D_Unbreakable movement = playerObj.GetComponent<PlayerMovement3D_Unbreakable>();
            if (movement != null)
            {
                movement.enabled = true;
                movement.moveSpeed = 8f;
            }

            PunchAttackSystem_Unbreakable punchSystem = playerObj.GetComponent<PunchAttackSystem_Unbreakable>();
            if (punchSystem != null)
            {
                punchSystem.enabled = true;
            }
        }

        WaveSpawnerManager waveSpawner = FindFirstObjectByType<WaveSpawnerManager>();
        if (waveSpawner != null)
        {
            waveSpawner.ResetToWave1();
        }

        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.EnableLoss(false);
            UIManager_Unbreakable.Instance.EnableGameplay(true);
        }

        Close(0);
    }

    void OnHomeButtonClicked()
    {
        Time.timeScale = 1;

        WaveSpawnerManager waveSpawner = FindFirstObjectByType<WaveSpawnerManager>();
        if (waveSpawner != null)
        {
            waveSpawner.StopGame();
        }

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (var enemy in enemies)
        {
            Destroy(enemy);
        }

        GameObject[] collectibles = GameObject.FindGameObjectsWithTag("Collectible");
        foreach (var collectible in collectibles)
        {
            Destroy(collectible);
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            PlayerStats_Unbreakable playerStats = playerObj.GetComponent<PlayerStats_Unbreakable>();
            if (playerStats != null)
            {
                playerStats.ResetUpgrades();
                playerStats.currentHealth = playerStats.maxHealth;
                playerStats.currentEnergy = playerStats.maxEnergy;
                playerStats.OnHealthChanged?.Invoke(playerStats.currentHealth, playerStats.maxHealth);
                playerStats.OnEnergyChanged?.Invoke(playerStats.currentEnergy, playerStats.maxEnergy);
                playerStats.Respawn();
            }

            PlayerMovement3D_Unbreakable movement = playerObj.GetComponent<PlayerMovement3D_Unbreakable>();
            if (movement != null)
            {
                movement.enabled = true;
                movement.moveSpeed = 8f;
            }

            PunchAttackSystem_Unbreakable punchSystem = playerObj.GetComponent<PunchAttackSystem_Unbreakable>();
            if (punchSystem != null)
            {
                punchSystem.enabled = true;
            }

            if (movement != null)
            {
                movement.ResetToInitialPosition();
            }
        }

        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.ResetAllUI();
            UIManager_Unbreakable.Instance.EnableHome(true);
        }

        Close(0);
    }
}