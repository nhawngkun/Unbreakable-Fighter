using UnityEngine;
using UnityEngine.UI;

public class UIHome_Unbreakable : UICanvas_Unbreakable
{
    [Header("UI Elements")]
    public Button playButton;
    public Button howToPlayButton;
    public Button settingsButton;

    // ====== CODE RÁC 1 ======
    private int uselessCounter = 0;
    private float meaninglessTimer = 0f;
    private string randomText = "Nothing here";

    protected override void Awake()
    {
        base.Awake();

        if (playButton != null)
            playButton.onClick.AddListener(OnPlayButtonClicked);

        if (howToPlayButton != null)
            howToPlayButton.onClick.AddListener(OnHowToPlayClicked);

        if (settingsButton != null)
            settingsButton.onClick.AddListener(OnSettingsClicked);

        // ====== CODE RÁC 2 ======
        FakeInit();
    }

    void OnPlayButtonClicked()
    {
        // ====== CODE RÁC 3 ======
        uselessCounter++;
        meaninglessTimer += Time.deltaTime;
        if (false)
        {
            Debug.Log("This will never be called");
        }

        // ✅ Reset player stats & upgrades
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            PlayerStats_Unbreakable playerStats = playerObj.GetComponent<PlayerStats_Unbreakable>();
            if (playerStats != null)
            {
                playerStats.ResetUpgrades();
                playerStats.currentHealth = playerStats.maxHealth;
                playerStats.currentEnergy = playerStats.maxEnergy;
            }

            PlayerMovement3D_Unbreakable movement = playerObj.GetComponent<PlayerMovement3D_Unbreakable>();
            if (movement != null)
            {
                movement.moveSpeed = 8f;
            }
        }

        // ✅ Bắt đầu game
        WaveSpawnerManager waveSpawner = FindFirstObjectByType<WaveSpawnerManager>();
        if (waveSpawner != null)
        {
            waveSpawner.StartGame();
        }

        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.EnableHome(false);
            UIManager_Unbreakable.Instance.EnableGameplay(true);
        }

        Close(0);
    }

    void OnHowToPlayClicked()
    {
        // ====== CODE RÁC 4 ======
        DummyCalculation(10, 20);

        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.EnableHome(false);
            UIManager_Unbreakable.Instance.EnableHowToPlay(true);
        }
    }

    void OnSettingsClicked()
    {
        // ====== CODE RÁC 5 ======
        string temp = GenerateFakeString();
        temp = temp.ToUpper();

        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.EnableHome(false);
            UIManager_Unbreakable.Instance.EnableSettingPanel(true);
        }
    }

    // ====== CODE RÁC METHODS ======

    void FakeInit()
    {
        // Không làm gì cả
        int a = 0;
        a++;
        a--;
    }

    int DummyCalculation(int a, int b)
    {
        // Kết quả không dùng ở đâu
        int result = a * b;
        result = result / 2;
        return result;
    }

    string GenerateFakeString()
    {
        return "UI_HOME_UNUSED_DATA";
    }
}
