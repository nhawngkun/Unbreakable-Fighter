using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class UIUpdate_Unbreakable : UICanvas_Unbreakable
{
    [System.Serializable]
    public class UpgradeCard
    {
        public enum CardType { SpeedUp, ReduceRegenTime, IncreaseDamage, HealFull }

        public CardType cardType;
        public string cardName; // ✅ THÊM: Tên của upgrade
        public Sprite cardImage;
        public string cardDescription;
    }

    [Header("3 Thẻ Upgrade UI")]
    public Button card1Button;
    public Image card1Image;
    public TextMeshProUGUI card1Name;      // ✅ THÊM: Text cho tên card
    public TextMeshProUGUI card1Text;

    public Button card2Button;
    public Image card2Image;
    public TextMeshProUGUI card2Name;      // ✅ THÊM: Text cho tên card
    public TextMeshProUGUI card2Text;

    public Button card3Button;
    public Image card3Image;
    public TextMeshProUGUI card3Name;      // ✅ THÊM: Text cho tên card
    public TextMeshProUGUI card3Text;

    [Header("Upgrade Cards Data")]
    public List<UpgradeCard> allCards = new List<UpgradeCard>();

    [Header("References")]
    private PlayerMovement3D_Unbreakable playerMovement;
    private PlayerStats_Unbreakable playerStats;

    private List<UpgradeCard> currentCards = new List<UpgradeCard>();
    private List<Button> cardButtons = new List<Button>();
    private List<Image> cardImages = new List<Image>();
    private List<TextMeshProUGUI> cardNames = new List<TextMeshProUGUI>();  // ✅ THÊM
    private List<TextMeshProUGUI> cardTexts = new List<TextMeshProUGUI>();

    void Awake()
    {
        cardButtons = new List<Button> { card1Button, card2Button, card3Button };
        cardImages = new List<Image> { card1Image, card2Image, card3Image };
        cardNames = new List<TextMeshProUGUI> { card1Name, card2Name, card3Name };  // ✅ THÊM
        cardTexts = new List<TextMeshProUGUI> { card1Text, card2Text, card3Text };

        currentCards = new List<UpgradeCard> { null, null, null };

        if (card1Button != null)
            card1Button.onClick.AddListener(() => OnCardSelected(0));
        if (card2Button != null)
            card2Button.onClick.AddListener(() => OnCardSelected(1));
        if (card3Button != null)
            card3Button.onClick.AddListener(() => OnCardSelected(2));

        InitializeCards();
    }

    void InitializeCards()
    {
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
        {
            playerMovement = playerObj.GetComponent<PlayerMovement3D_Unbreakable>();
            playerStats = playerObj.GetComponent<PlayerStats_Unbreakable>();
        }

        GenerateRandomCards();
        DisplayCards();

        Debug.Log("[UIUpdate] Cards initialized");
    }

    public override void Setup()
    {
        // Re-generate cards mỗi lần mở UI
        GenerateRandomCards();
        DisplayCards();

        Debug.Log("[UIUpdate] Setup complete, cards displayed");
    }

    public override void Open()
    {
        base.Open();

        // ✅ Tạm dừng game khi mở
        Time.timeScale = 0;

        // Re-generate cards
        Setup();

        Debug.Log("[UIUpdate] UI opened, game paused");
    }

    void GenerateRandomCards()
    {
        currentCards.Clear();
        List<UpgradeCard> tempCards = new List<UpgradeCard>(allCards);

        for (int i = 0; i < 3 && tempCards.Count > 0; i++)
        {
            int randomIndex = Random.Range(0, tempCards.Count);
            currentCards.Add(tempCards[randomIndex]);
            tempCards.RemoveAt(randomIndex);
        }

        if (currentCards.Count < 3)
        {
            Debug.LogError("[UIUpdate] Not enough cards in allCards list!");
        }

        if (currentCards.Count > 0)
            Debug.Log($"[UIUpdate] Generated 3 cards: {currentCards[0]?.cardType}, {currentCards[1]?.cardType}, {currentCards[2]?.cardType}");
    }

    void DisplayCards()
    {
        for (int i = 0; i < 3; i++)
        {
            if (currentCards[i] == null)
            {
                Debug.LogError($"[UIUpdate] currentCards[{i}] is null!");
                continue;
            }

            UpgradeCard card = currentCards[i];

            if (cardImages[i] != null && card.cardImage != null)
            {
                cardImages[i].sprite = card.cardImage;
                Debug.Log($"[UIUpdate] Card {i} image set to {card.cardImage.name}");
            }

            // ✅ THÊM: Hiển thị tên card
            if (cardNames[i] != null)
            {
                cardNames[i].text = card.cardName;
                Debug.Log($"[UIUpdate] Card {i} name: {card.cardName}");
            }

            if (cardTexts[i] != null)
            {
                cardTexts[i].text = card.cardDescription;
                Debug.Log($"[UIUpdate] Card {i} text: {card.cardDescription}");
            }
        }
    }

    void OnCardSelected(int cardIndex)
    {
        Debug.Log($"[UIUpdate] Card {cardIndex} selected!");

        if (currentCards == null || currentCards.Count <= cardIndex || currentCards[cardIndex] == null)
        {
            Debug.LogError($"[UIUpdate] Card {cardIndex} is null or not initialized!");
            return;
        }

        UpgradeCard card = currentCards[cardIndex];
        ApplyUpgrade(card);

        // ✅ Tắt UIUpdate
        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.EnableUpdate(false);
        }

        // ✅ Bật lại UIGameplay
        if (UIManager_Unbreakable.Instance != null)
        {
            UIManager_Unbreakable.Instance.EnableGameplay(true);
        }

        // ✅ Resume game
        Time.timeScale = 1;

        Debug.Log("[UIUpdate] Card selected, UIUpdate closed, UIGameplay shown, game resumed");
    }

    void ApplyUpgrade(UpgradeCard card)
    {
        switch (card.cardType)
        {
            case UpgradeCard.CardType.SpeedUp:
                if (playerMovement != null)
                {
                    playerMovement.moveSpeed += 0.5f;
                    Debug.Log($"[Upgrade] Speed increased to {playerMovement.moveSpeed}");
                }
                break;

            case UpgradeCard.CardType.ReduceRegenTime:
                if (playerStats != null)
                {
                    playerStats.energyRegenDelay -= 0.3f;
                    if (playerStats.energyRegenDelay < 0.1f)
                        playerStats.energyRegenDelay = 0.1f;
                    Debug.Log($"[Upgrade] Energy regen delay reduced to {playerStats.energyRegenDelay}");
                }
                break;

            case UpgradeCard.CardType.IncreaseDamage:
                if (playerStats != null)
                {
                    if (!playerStats.hasUpgradeDamage)
                    {
                        playerStats.hasUpgradeDamage = true;
                        playerStats.damageMultiplier = 1.5f;
                    }
                    else
                    {
                        playerStats.damageMultiplier += 0.5f;
                    }
                    Debug.Log($"[Upgrade] Damage multiplier increased to {playerStats.damageMultiplier}");
                }
                break;

            case UpgradeCard.CardType.HealFull:
                if (playerStats != null)
                {
                    // Chỉ hồi máu về full, không tăng max HP
                    playerStats.Heal(playerStats.maxHealth);
                    playerStats.OnHealthChanged?.Invoke(playerStats.currentHealth, playerStats.maxHealth);
                    Debug.Log($"[Upgrade] Healed to full! Current HP: {playerStats.currentHealth}/{playerStats.maxHealth}");
                }
                break;
        }
    }
}