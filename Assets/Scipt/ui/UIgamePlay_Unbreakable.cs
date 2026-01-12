using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class UIgamePlay_Unbreakable : UICanvas_Unbreakable
{
    [Header("Gameplay UI Elements")]
    public VariableJoystick_Unbreakable joystick;
    public TextMeshProUGUI waveText;
    public Button homeButton;
    public Button resetButton;

    [Header("Action Buttons")]
    public Button punchButton;      // ✅ Nút Đấm (B)
    public Button guardButton;      // ✅ Nút Thủ (N) - giữ liên tục
    public Button dashButton;       // ✅ Nút Lưới (Space)

    [Header("Player Stats UI")]
    public Image healthFillImage;
    public TextMeshProUGUI healthText;
    public Image energyFillImage;
    public TextMeshProUGUI energyText;

    [Header("Colors")]
    public Color healthColor = Color.red;
    public Color energyColor = Color.yellow;

    [Header("Animation")]
    public float smoothSpeed = 5f;

    private float targetHealthFill = 1f;
    private float targetEnergyFill = 1f;
    private PlayerStats_Unbreakable playerStats;
    private WaveSpawnerManager waveSpawner;
    private bool isSetupComplete = false;

    // ✅ References to player systems
    private PunchAttackSystem_Unbreakable punchSystem;
    private PlayerMovement3D_Unbreakable playerMovement;

    // Lưu trạng thái đầu mỗi wave
    private float waveStartHealth = 100f;
    private float waveStartEnergy = 100f;

    protected override void Awake()
    {
        base.Awake();
    }

    void Start()
    {
        if (!isSetupComplete)
        {
            Setup();
        }
    }

    public override void Setup()
    {
        if (isSetupComplete) return;

        isSetupComplete = true;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerStats = playerObj.GetComponent<PlayerStats_Unbreakable>();
            punchSystem = playerObj.GetComponent<PunchAttackSystem_Unbreakable>();
            playerMovement = playerObj.GetComponent<PlayerMovement3D_Unbreakable>();

            if (playerStats != null)
            {
                playerStats.OnHealthChanged.AddListener(UpdateHealthBar);
                playerStats.OnEnergyChanged.AddListener(UpdateEnergyBar);
                playerStats.OnPlayerDeath.AddListener(OnPlayerDeath);

                UpdateHealthBar(playerStats.currentHealth, playerStats.maxHealth);
                UpdateEnergyBar(playerStats.currentEnergy, playerStats.maxEnergy);

                waveStartHealth = playerStats.currentHealth;
                waveStartEnergy = playerStats.currentEnergy;

                
            }

            if (punchSystem == null)
                Debug.LogWarning("[UIGamePlay] PunchAttackSystem not found!");
            if (playerMovement == null)
                Debug.LogWarning("[UIGamePlay] PlayerMovement3D not found!");
        }

        waveSpawner = FindFirstObjectByType<WaveSpawnerManager>();

        if (homeButton != null)
            homeButton.onClick.AddListener(OnHomeButtonClicked);

        if (resetButton != null)
            resetButton.onClick.AddListener(OnResetButtonClicked);

        // ✅ Setup action buttons
        SetupActionButtons();

        if (healthFillImage != null)
            healthFillImage.color = healthColor;
        if (energyFillImage != null)
            energyFillImage.color = energyColor;
    }

    void SetupActionButtons()
    {
        // ✅ Punch button - click để đấm
        if (punchButton != null)
        {
            punchButton.onClick.AddListener(OnPunchButtonClicked);
        }

        // ✅ Guard button - giữ để thủ
        if (guardButton != null)
        {
            var eventTrigger = guardButton.gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            if (eventTrigger == null)
            {
                eventTrigger = guardButton.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            }

            // Clear existing triggers
            eventTrigger.triggers.Clear();

            // PointerDown - bắt đầu thủ
            var pointerDown = new UnityEngine.EventSystems.EventTrigger.Entry();
            pointerDown.eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown;
            pointerDown.callback.AddListener((data) => { OnGuardButtonDown(); });
            eventTrigger.triggers.Add(pointerDown);

            // PointerUp - thôi thủ
            var pointerUp = new UnityEngine.EventSystems.EventTrigger.Entry();
            pointerUp.eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp;
            pointerUp.callback.AddListener((data) => { OnGuardButtonUp(); });
            eventTrigger.triggers.Add(pointerUp);
        }

        // ✅ Dash button - click để lưới
        if (dashButton != null)
        {
            dashButton.onClick.AddListener(OnDashButtonClicked);
        }
    }

    void Update()
    {
        if (!isSetupComplete)
            Setup();

        UpdateWaveText();

        if (playerStats != null)
        {
            targetHealthFill = Mathf.Clamp01(playerStats.currentHealth / playerStats.maxHealth);
            targetEnergyFill = Mathf.Clamp01(playerStats.currentEnergy / playerStats.maxEnergy);

            if (healthText != null)
                healthText.text = $"{(int)playerStats.currentHealth}/{(int)playerStats.maxHealth}";
            if (energyText != null)
                energyText.text = $"{(int)playerStats.currentEnergy}/{(int)playerStats.maxEnergy}";
        }

        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = Mathf.Lerp(
                healthFillImage.fillAmount,
                targetHealthFill,
                smoothSpeed * Time.deltaTime
            );
        }

        if (energyFillImage != null)
        {
            energyFillImage.fillAmount = Mathf.Lerp(
                energyFillImage.fillAmount,
                targetEnergyFill,
                smoothSpeed * Time.deltaTime
            );
        }
    }

    void UpdateHealthBar(float current, float max)
    {
        targetHealthFill = Mathf.Clamp01(current / max);
        if (healthText != null)
            healthText.text = $"{(int)current}/{(int)max}";

        if (healthFillImage != null)
            healthFillImage.fillAmount = targetHealthFill;
    }

    void UpdateEnergyBar(float current, float max)
    {
        targetEnergyFill = Mathf.Clamp01(current / max);
        if (energyText != null)
            energyText.text = $"{(int)current}/{(int)max}";

        if (energyFillImage != null)
            energyFillImage.fillAmount = targetEnergyFill;
    }

    void UpdateWaveText()
    {
        if (waveSpawner == null)
        {
            waveSpawner = FindFirstObjectByType<WaveSpawnerManager>();
        }

        if (waveSpawner != null && waveText != null)
        {
            try
            {
                int currentWave = waveSpawner.GetCurrentWaveNumber();
                int totalWaves = waveSpawner.GetTotalWaves();
                waveText.text = $"Wave {currentWave}";
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[UIGamePlay] Error updating wave text: {e.Message}");
            }
        }
    }

    void OnPlayerDeath()
    {
      

        // ✅ Save current wave to PlayerPrefs so UILoss can display it
        WaveSpawnerManager waveSpawner = FindFirstObjectByType<WaveSpawnerManager>();
        if (waveSpawner != null)
        {
            int currentWave = waveSpawner.GetCurrentWaveNumber();
            PlayerPrefs.SetInt("CurrentWaveOnLoss", currentWave);
            PlayerPrefs.Save();
            
        }

        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.EnableLoss(true);
        }
    }

    public void SaveWaveStartState()
    {
        if (playerStats != null)
        {
            waveStartHealth = playerStats.currentHealth;
            waveStartEnergy = playerStats.currentEnergy;
           
        }
    }

    // ✅ ACTION BUTTON HANDLERS
    void OnPunchButtonClicked()
    {
        if (punchSystem != null)
        {
            punchSystem.ExecutePunch();
          
        }
        else
        {
           
        }
    }

    void OnGuardButtonDown()
    {
        if (punchSystem != null)
        {
            punchSystem.StartGuard();
            
        }
        else
        {
            
        }
    }

    void OnGuardButtonUp()
    {
        if (punchSystem != null)
        {
            punchSystem.StopGuard();
            
        }
        else
        {
           
        }
    }

    void OnDashButtonClicked()
    {
        if (playerMovement != null)
        {
            playerMovement.ExecuteDashFromButton();
          
        }
        else
        {
            Debug.LogWarning("[UIGameplay] PlayerMovement not found!");
        }
    }

    // Home button: Về UIHome (chưa bắt đầu wave)
    void OnHomeButtonClicked()
    {
        Time.timeScale = 1;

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

        if (playerStats != null)
        {
            playerStats.ResetUpgrades();
            playerStats.currentHealth = playerStats.maxHealth;
            playerStats.currentEnergy = playerStats.maxEnergy;

            // ✅ FIX: Gọi Respawn() để reset isDead flag
            playerStats.Respawn();

            playerStats.OnHealthChanged?.Invoke(playerStats.currentHealth, playerStats.maxHealth);
            playerStats.OnEnergyChanged?.Invoke(playerStats.currentEnergy, playerStats.maxEnergy);
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            PlayerMovement3D_Unbreakable movement = playerObj.GetComponent<PlayerMovement3D_Unbreakable>();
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

    // Reset button khôi phục máu/mana về đầu wave
    void OnResetButtonClicked()
    {
        if (playerStats != null)
        {
            playerStats.currentHealth = waveStartHealth;
            playerStats.currentEnergy = waveStartEnergy;
            playerStats.OnHealthChanged?.Invoke(playerStats.currentHealth, playerStats.maxHealth);
            playerStats.OnEnergyChanged?.Invoke(playerStats.currentEnergy, playerStats.maxEnergy);

           
        }

        if (waveSpawner != null)
        {
            waveSpawner.RestartCurrentWave();
        }

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            PlayerMovement3D_Unbreakable movement = playerObj.GetComponent<PlayerMovement3D_Unbreakable>();
            if (movement != null)
            {
                movement.ResetToInitialPosition();
            }
        }

       
    }

    // ✅ Override Open để play sound khi UI mở
    public override void Open()
    {
        base.Open();
        if (SoundManager_Unbreakable.Instance != null)
        {
            SoundManager_Unbreakable.Instance.PlayVFXSound(0);
           
        }
    }

    void OnDestroy()
    {
        if (playerStats != null)
        {
            playerStats.OnHealthChanged.RemoveListener(UpdateHealthBar);
            playerStats.OnEnergyChanged.RemoveListener(UpdateEnergyBar);
            playerStats.OnPlayerDeath.RemoveListener(OnPlayerDeath);
        }
    }
}