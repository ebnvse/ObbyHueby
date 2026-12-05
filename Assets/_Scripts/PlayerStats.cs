using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using System.Collections;
using YG;

public class PlayerStats : MonoBehaviour
{
    public static event Action OnStatsUpdated;

    [Header("Характеристики игрока")]
    public int AtkDmg_Player = 20;
    public int Def_Player = 10;
    public float AtkSpped_Player = 1f;
    public float baseAttackCooldown = 0.5f;
    public float Speed_Player = 25f;
    public PlayerController playerController;
    public AttackController attackController;
    public ParryController parryController;

    [Header("Критический урон")]
    public float Critical_Chance_multiplier = 1.5f;
    public float Critical_Chance = 0.1f;

    [Header("Здоровье игрока")]
    public int baseMaxHealth = 300;
    public int maxHealth = 300;
    public int currentHealth;
    public bool isDead = false;

    [Header("Управление и движение")]
    public MonoBehaviour movementScript;

    [Header("Уровень и опыт")]
    public int NextLevelPlayer;
    public TextMeshProUGUI NextLevelPlayer_Text;
    public int currentLevelPlayer = 1;
    public int currentExp = 0;
    public int expToNextLevel = 50;
    public Image expFillImage;
    public TextMeshProUGUI currentLevelPlayer_Text;
    public TextMeshProUGUI currentExpPlayer_Text;

    [Header("Настройки прогрессии опыта")]
    public int baseExpReward = 100;
    [Range(0.5f, 1f)] public float expGainMultiplierPerLevel = 0.98f;

    [Header("Звуковые события (SoundEvents)")]
    public SoundEvent hurtVoiceSound;
    public SoundEvent critSound;
    public SoundEvent bodyImpactSound;
    public SoundEvent deathSound;
    public SoundEvent levelUpSound;

    [Header("Смерть и возрождение")]
    public GameObject deathPanel;
    public float deathPanelDelay = 2f;
    public TextMeshProUGUI revengeCountdownText;
    public float respawnHeightY = 1f;

    [Header("UI Здоровья")]
    public Image healthFillImage;
    public TextMeshProUGUI healthText;

    [Header("UI Статистики персонажа")]
    public TextMeshProUGUI AtkDmg_Player_Text;
    public TextMeshProUGUI Def_Player_Text;
    public TextMeshProUGUI AtkSpped_Player_Text;
    public TextMeshProUGUI Speed_Player_Text;
    public TextMeshProUGUI Critical_Chance_Text;

    [Header("UI Статистики персонажа в панельке")]
    public TextMeshProUGUI Panel_AtkDmg_Player_Text;

    [Header("Сохранение")]
    [Min(0.1f)] public float saveDelaySeconds = 1f;

    [Header("Всплывающий 2D урон")]
    public DamagePopup2D damagePopupPrefab;
    public Canvas mainUICanvas;
    public RectTransform spawnPoint;

    private CharacterController characterController;
    private Rigidbody rb;

    [Header("Менеджеры бафов и питомцев")]
    public BuffManager buffManager;
    public PetManager petManager;

    public int BaseAtkDmg => Mathf.Max(1, AtkDmg_Player - (buffManager != null ? buffManager.activeBonusAtk : 0) - (petManager != null ? petManager.activePetBonusAtk : 0));
    public int BaseDef => Mathf.Max(0, Def_Player - (buffManager != null ? buffManager.activeBonusDef : 0) - (petManager != null ? petManager.activePetBonusDef : 0));
    public float BaseAtkSpeed => Mathf.Max(0.01f, AtkSpped_Player - (buffManager != null ? buffManager.activeBonusAtkSpeed : 0f) - (petManager != null ? petManager.activePetBonusAtkSpeed : 0f));
    public float BaseSpeed => Mathf.Max(0.01f, Speed_Player - (buffManager != null ? buffManager.activeBonusSpeed : 0f) - (petManager != null ? petManager.activePetBonusSpeed : 0f));

    private bool hasLoadedProgress;
    private Coroutine saveCoroutine;
    private Coroutine deathPanelCoroutine;
    private Coroutine revengeCoroutine;
    private bool saveRequested;

    public bool HasLoadedProgress => hasLoadedProgress;

    public Spawner spawner;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        rb = GetComponent<Rigidbody>();
    }

    private void OnEnable()
    {
        YG2.onGetSDKData += LoadStats;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= LoadStats;
        SaveImmediatelyIfReady();
    }

    private void Start()
    {
        if (petManager == null)
            petManager = FindFirstObjectByType<PetManager>();

        isDead = false;
        if (deathPanel != null)
            deathPanel.SetActive(false);

        if (revengeCountdownText != null)
            revengeCountdownText.gameObject.SetActive(false);

        if (YG2.isSDKEnabled || Application.isEditor ||
            Application.platform != RuntimePlatform.WebGLPlayer)
        {
            LoadStats();
        }
    }

    public void LoadStats()
    {
        if (hasLoadedProgress) return;

        currentLevelPlayer = Mathf.Max(1, YG2.saves.level);
        currentExp = Mathf.Max(0, YG2.saves.currentExp);
        expToNextLevel = YG2.saves.expToNextLevel > 0
            ? YG2.saves.expToNextLevel
            : 50;

        if (YG2.saves.AtkDmg_Player > 0)
            AtkDmg_Player = YG2.saves.AtkDmg_Player;

        if (YG2.saves.Def_Player >= 0)
            Def_Player = YG2.saves.Def_Player;

        if (YG2.saves.AtkSpped_Player > 0f)
            AtkSpped_Player = YG2.saves.AtkSpped_Player;

        if (YG2.saves.Speed_Player > 0f)
            Speed_Player = YG2.saves.Speed_Player;

        currentExp = Mathf.Clamp(currentExp, 0, Mathf.Max(0, expToNextLevel - 1));
        hasLoadedProgress = true;

        ApplyLoadedStatsToGame();
        SaveToYandex.NotifyStatsLoaded();
    }

    private void ApplyLoadedStatsToGame()
    {
        currentLevelPlayer = Mathf.Max(1, currentLevelPlayer);
        expToNextLevel = Mathf.Max(1, expToNextLevel);
        currentExp = Mathf.Clamp(currentExp, 0, expToNextLevel - 1);

        maxHealth = baseMaxHealth + (currentLevelPlayer - 1) * 45;
        currentHealth = maxHealth;
        NextLevelPlayer = currentLevelPlayer + 1;

        if (playerController != null)
            playerController.runSpeed = Speed_Player;

        ApplyAttackSpeed();
        UpdateHealthUI();
        UpdatePlayerStatsUI();
        UpdateExpUIImmediate();

        PlayerEvents.InvokePlayerLevelChanged(currentLevelPlayer);
        OnStatsUpdated?.Invoke();
    }

    private void WriteStatsToSaves()
    {
        YG2.saves.level = Mathf.Max(1, currentLevelPlayer);
        YG2.saves.currentExp = Mathf.Max(0, currentExp);
        YG2.saves.expToNextLevel = Mathf.Max(1, expToNextLevel);

        YG2.saves.AtkDmg_Player = BaseAtkDmg;
        YG2.saves.Def_Player = BaseDef;
        YG2.saves.AtkSpped_Player = BaseAtkSpeed;
        YG2.saves.Speed_Player = BaseSpeed;
    }

    public void SaveStats()
    {
        if (!hasLoadedProgress)
        {
            Debug.LogWarning("[PlayerStats] Сохранение пропущено: данные ещё не загружены.");
            return;
        }

        WriteStatsToSaves();
        saveRequested = true;

        if (saveCoroutine == null)
            saveCoroutine = StartCoroutine(SaveQueue());

        OnStatsUpdated?.Invoke();
    }

    private IEnumerator SaveQueue()
    {
        while (saveRequested)
        {
            saveRequested = false;
            yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, saveDelaySeconds));

            SaveToYandex.RequestCloudSave();
        }

        saveCoroutine = null;
    }

    private void SaveImmediatelyIfReady()
    {
        if (!hasLoadedProgress) return;

        WriteStatsToSaves();
        saveRequested = false;

        if (saveCoroutine != null)
        {
            StopCoroutine(saveCoroutine);
            saveCoroutine = null;
        }

        SaveToYandex.FlushCloudSaveNow();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            SaveImmediatelyIfReady();
    }

    private void OnApplicationQuit()
    {
        SaveImmediatelyIfReady();
    }

    public void ApplyAttackSpeed()
    {
        if (attackController == null) return;

        float safeSpeed = Mathf.Clamp(AtkSpped_Player, 1f, 10f);
        attackController.attackCooldown = baseAttackCooldown / safeSpeed;
    }

    public int CalculationAtackDamagePlayer(int Enemy_Def, int Player_AtackDamage,
        float critChanse, float critMultipler, float damageMultiplier = 1f)
    {
        bool isCrit = UnityEngine.Random.value < critChanse;
        int damage;

        if (isCrit)
        {
            if (critSound != null) critSound.Play(transform.position, 0.4f);
            damage = Mathf.RoundToInt(Player_AtackDamage * critMultipler) - Enemy_Def;
        }
        else
        {
            damage = Player_AtackDamage - Enemy_Def;
        }

        int finalDamage = Mathf.Max(1, damage);

        finalDamage = Mathf.Max(1, Mathf.RoundToInt(finalDamage * damageMultiplier));
        ShowDamagePopup(finalDamage, isCrit);
        return finalDamage;
    }

    public void TakeDamage(int damage)
    {
        if (isDead || currentHealth <= 0) return;

        if (parryController != null && parryController.IsParrying)
        {
            parryController.PlayParrySound();
            return;
        }

        currentHealth = Mathf.Clamp(currentHealth - damage, 0, maxHealth);
        UpdateHealthUI();

        if (bodyImpactSound != null) bodyImpactSound.Play(transform.position);

        if (currentHealth <= 0)
            Die();
        else if (hurtVoiceSound != null)
            hurtVoiceSound.Play(transform.position);
    }

    public void UpdateHealthUI()
    {
        if (healthFillImage != null)
            healthFillImage.fillAmount = maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

        if (healthText != null)
            healthText.text = $"{currentHealth} / {maxHealth}";
    }

    private void Die()
    {
        isDead = true;
        if (movementScript != null) movementScript.enabled = false;
        if (rb != null) rb.linearVelocity = Vector3.zero;

        if (deathSound != null) deathSound.Play(transform.position);
        else if (hurtVoiceSound != null) hurtVoiceSound.Play(transform.position);

        if (deathPanel != null)
        {
            if (deathPanelCoroutine != null)
                StopCoroutine(deathPanelCoroutine);

            deathPanelCoroutine = StartCoroutine(ShowDeathPanelDelayed());
        }
    }

    private IEnumerator ShowDeathPanelDelayed()
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, deathPanelDelay));

        if (isDead && deathPanel != null)
            deathPanel.SetActive(true);

        deathPanelCoroutine = null;
    }

    public void RespawnButton()
    {
        if (deathPanelCoroutine != null)
        {
            StopCoroutine(deathPanelCoroutine);
            deathPanelCoroutine = null;
        }

        if (revengeCoroutine != null)
        {
            StopCoroutine(revengeCoroutine);
            revengeCoroutine = null;
        }

        if (revengeCountdownText != null)
            revengeCountdownText.gameObject.SetActive(false);

        TeleportToSpawn();
        currentHealth = maxHealth;
        isDead = false;
        UpdateHealthUI();

        if (movementScript != null) movementScript.enabled = true;
        if (deathPanel != null) deathPanel.SetActive(false);
    }

    public void UpdatePlayerStatsUI()
    {
        if (AtkDmg_Player_Text != null) AtkDmg_Player_Text.text = $"Атака: {AtkDmg_Player}";
        if (Def_Player_Text != null) Def_Player_Text.text = $"Защита: {Def_Player}";
        if (AtkSpped_Player_Text != null) AtkSpped_Player_Text.text = $"Скорость атаки: {AtkSpped_Player:0.#}";
        if (Speed_Player_Text != null) Speed_Player_Text.text = $"Скорость бега: {Speed_Player:0.#}";

        int critPercent = Mathf.RoundToInt(Critical_Chance * 100f);
        if (Critical_Chance_Text != null) Critical_Chance_Text.text = $"Шанс Крит. Атаки: {critPercent}%";
        if (Panel_AtkDmg_Player_Text != null) Panel_AtkDmg_Player_Text.text = $"Атака: {AtkDmg_Player}";
    }

    public void ShowDamagePopup(int damage, bool isCrit)
    {
        if (damagePopupPrefab == null || mainUICanvas == null) return;

        DamagePopup2D popup = Instantiate(damagePopupPrefab, mainUICanvas.transform);
        RectTransform popupRect = popup.GetComponent<RectTransform>();
        if (popupRect != null)
            popupRect.anchoredPosition = spawnPoint != null ? spawnPoint.anchoredPosition : Vector2.zero;

        popup.Setup(damage, isCrit);
    }

    public void UpdateExpUIImmediate()
    {
        if (expToNextLevel <= 0) return;

        float ratio = Mathf.Clamp01((float)currentExp / expToNextLevel);
        if (expFillImage != null) expFillImage.fillAmount = ratio;
        if (currentExpPlayer_Text != null)
            currentExpPlayer_Text.text = $"{Mathf.RoundToInt(ratio * 100f)}%";

        UpdateLevelTexts();
    }

    private void UpdateLevelTexts()
    {
        if (currentLevelPlayer_Text != null)
            currentLevelPlayer_Text.text = currentLevelPlayer.ToString();

        if (NextLevelPlayer_Text != null)
            NextLevelPlayer_Text.text = NextLevelPlayer.ToString();
    }

    public void LevelUp()
    {
        currentExp -= expToNextLevel;
        currentLevelPlayer++;
        NextLevelPlayer = currentLevelPlayer + 1;
        expToNextLevel += 10;

        maxHealth += 45;
        currentHealth = maxHealth;
        UpdateHealthUI();

        Def_Player += 2;

        if (petManager != null)
            petManager.ApplyPetBonuses();

        UpdatePlayerStatsUI();

        if (levelUpSound != null) levelUpSound.Play2D();

        PlayerEvents.InvokePlayerLevelChanged(currentLevelPlayer);
        UpdateExpUIImmediate();
        SaveStats();
    }

    public void Revenge()
    {
        if (deathPanelCoroutine != null)
        {
            StopCoroutine(deathPanelCoroutine);
            deathPanelCoroutine = null;
        }

        if (deathPanel != null)
            deathPanel.SetActive(false);

        if (revengeCoroutine != null)
            StopCoroutine(revengeCoroutine);

        revengeCoroutine = StartCoroutine(RevengeCountdownRoutine());
    }

    private IEnumerator RevengeCountdownRoutine()
    {
        if (revengeCountdownText != null)
        {
            revengeCountdownText.gameObject.SetActive(true);
            Color originalColor = revengeCountdownText.color;

            for (int i = 3; i >= 1; i--)
            {
                revengeCountdownText.text = i.ToString();
                float elapsed = 0f;

                while (elapsed < 1f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed));
                    revengeCountdownText.color = new Color(originalColor.r, originalColor.g, originalColor.b, alpha);
                    yield return null;
                }
            }

            revengeCountdownText.color = new Color(originalColor.r, originalColor.g, originalColor.b, 1f);
            revengeCountdownText.gameObject.SetActive(false);
        }
        else
        {
            yield return new WaitForSecondsRealtime(3f);
        }

        isDead = false;

        if (movementScript != null)
            movementScript.enabled = true;

        currentHealth = maxHealth;
        UpdateHealthUI();
        UpdateExpUIImmediate();
        SaveStats();

        if (spawner != null)
            spawner.ClearAllPlaces();

        revengeCoroutine = null;
    }

    public void TeleportToSpawn()
    {
        Vector3 targetPosition = new Vector3(0f, 4.9f, 18.25f);

        if (characterController != null)
        {
            characterController.enabled = false;
            transform.position = targetPosition;
            characterController.enabled = true;
        }
        else
        {
            transform.position = targetPosition;
        }

        if (rb != null) rb.linearVelocity = Vector3.zero;

        if (spawner != null)
            spawner.ClearAllPlaces();
    }

    public void AddExpToPlayer()
    {
        if (!hasLoadedProgress) return;

        float levelFactor = Mathf.Pow(expGainMultiplierPerLevel, currentLevelPlayer - 1);
        float rawExp = baseExpReward * levelFactor;

        currentExp += Mathf.Max(1, Mathf.RoundToInt(rawExp));

        while (currentExp >= expToNextLevel)
            LevelUp();

        UpdateExpUIImmediate();
        SaveStats();
    }

    public void HealPercent(float percent)
    {
        if (isDead || currentHealth <= 0) return;

        int healAmount = Mathf.Max(1, Mathf.RoundToInt(maxHealth * percent));
        currentHealth = Mathf.Clamp(currentHealth + healAmount, 0, maxHealth);
        UpdateHealthUI();
    }
    public void AddCustomExp(int amount)
    {
        if (!hasLoadedProgress || amount <= 0 || isDead) return;

        currentExp += amount;

        while (currentExp >= expToNextLevel)
            LevelUp();

        UpdateExpUIImmediate();
        SaveStats();
    }
}