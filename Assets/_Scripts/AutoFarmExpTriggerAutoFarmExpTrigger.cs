using System.Collections;
using UnityEngine;
using TMPro;

public class AutoFarmExpTrigger : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public PlayerStats playerStats;
    public PlayerController playerController;
    public AttackController attackController;
    public Money money;
    public TrophyManager trophyManager;
    public UISoundPlayer uiSoundPlayer;

    [Header("Манекен врага в зоне авто-фарма")]
    [Tooltip("Перетащи сюда врага с включенной галочкой isInvulnerable в EnemyStats")]
    public EnemyStats dummyEnemy;

    [Header("Настройки авто-фарма (интервал и награды)")]
    [Tooltip("Интервал в секундах между начислениями наград")]
    [Min(0.1f)] public float intervalSeconds = 3f;

    [Tooltip("Сколько опыта начислять за один тик (0 = не выдавать опыт)")]
    [Min(0)] public int expPerTick = 15;

    [Tooltip("Сколько монет начислять за один тик (0 = не выдавать монеты)")]
    [Min(0)] public int coinsPerTick = 10;

    [Tooltip("Сколько трофеев начислять за один тик (0 = не выдавать трофеи)")]
    [Min(0)] public int trophiesPerTick = 1;

    [Header("3D / UI тексты информации о наградах зоны")]
    public TextMeshProUGUI coinsInfoText;
    public TextMeshProUGUI trophiesInfoText;
    public TextMeshProUGUI expInfoText;

    [Header("Звук при получении награды (необязательно)")]
    public bool playSoundOnTick = false;
    [Tooltip("Индекс звука из SoundLibrary (если включено playSoundOnTick)")]
    public int tickSoundIndex = 6;

    private Coroutine farmCoroutine;
    private int playersInsideCount = 0;

    private void Start()
    {
        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>(FindObjectsInactive.Include);

        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);

        if (attackController == null)
            attackController = FindFirstObjectByType<AttackController>(FindObjectsInactive.Include);

        if (money == null)
            money = FindFirstObjectByType<Money>(FindObjectsInactive.Include);

        if (trophyManager == null)
            trophyManager = FindFirstObjectByType<TrophyManager>(FindObjectsInactive.Include);

        if (uiSoundPlayer == null)
            uiSoundPlayer = FindFirstObjectByType<UISoundPlayer>(FindObjectsInactive.Include);

        if (dummyEnemy != null)
            dummyEnemy.isInvulnerable = true;

        UpdateZoneInfoTexts();
    }

    private void OnValidate()
    {
        UpdateZoneInfoTexts();
    }

    public void UpdateZoneInfoTexts()
    {
        string formattedInterval = intervalSeconds.ToString("0.#");

        if (coinsInfoText != null)
        {
            coinsInfoText.text = $"Монет в {formattedInterval} сек. +{FormatNumber(coinsPerTick)}";
        }

        if (trophiesInfoText != null)
        {
            trophiesInfoText.text = $"Трофеев в {formattedInterval} сек. +{FormatNumber(trophiesPerTick)}";
        }

        if (expInfoText != null)
        {
            expInfoText.text = $"Опыта в {formattedInterval} сек. +{FormatNumber(expPerTick)}";
        }
    }

    private string FormatNumber(int num)
    {
        if (num >= 1000000)
            return (num / 1000000f).ToString("0.#") + "M";
        if (num >= 1000)
            return (num / 1000f).ToString("0.#") + "K";
        return num.ToString();
    }

    private void OnDisable()
    {
        StopAutoFarm();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playersInsideCount++;
        StartAutoFarm();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        playersInsideCount = Mathf.Max(0, playersInsideCount - 1);
        if (playersInsideCount == 0)
        {
            StopAutoFarm();
        }
    }

    private void StartAutoFarm()
    {
        if (dummyEnemy != null)
        {
            dummyEnemy.isInvulnerable = true;

            if (playerController == null)
                playerController = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);

            if (playerController != null)
                playerController.currentTarget = dummyEnemy.transform;
        }

        if (attackController == null)
            attackController = FindFirstObjectByType<AttackController>(FindObjectsInactive.Include);

        if (attackController != null)
            attackController.isAutoAttacking = true;

        if (farmCoroutine == null)
        {
            farmCoroutine = StartCoroutine(AutoFarmRoutine());
        }
    }

    private void StopAutoFarm()
    {
        if (attackController != null)
            attackController.isAutoAttacking = false;

        if (playerController != null && dummyEnemy != null && playerController.currentTarget == dummyEnemy.transform)
            playerController.currentTarget = null;

        if (farmCoroutine != null)
        {
            StopCoroutine(farmCoroutine);
            farmCoroutine = null;
        }

        playersInsideCount = 0;
    }

    private IEnumerator AutoFarmRoutine()
    {
        while (playersInsideCount > 0)
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, intervalSeconds));

            if (playersInsideCount <= 0) break;

            if (playerStats == null)
                playerStats = FindFirstObjectByType<PlayerStats>(FindObjectsInactive.Include);

            if (playerStats != null && !playerStats.isDead)
            {
                bool gaveReward = false;

                if (expPerTick > 0)
                {
                    playerStats.AddCustomExp(expPerTick);
                    gaveReward = true;
                }

                if (coinsPerTick > 0)
                {
                    if (money == null)
                        money = FindFirstObjectByType<Money>(FindObjectsInactive.Include);

                    if (money != null)
                    {
                        money.AddMoney(coinsPerTick);
                        gaveReward = true;
                    }
                }

                if (trophiesPerTick > 0)
                {
                    if (trophyManager == null)
                        trophyManager = FindFirstObjectByType<TrophyManager>(FindObjectsInactive.Include);

                    if (trophyManager != null)
                    {
                        trophyManager.GiveTrophy(trophiesPerTick);
                        gaveReward = true;
                    }
                }

                if (gaveReward && playSoundOnTick && uiSoundPlayer != null && tickSoundIndex >= 0)
                {
                    uiSoundPlayer.PlaySoundByIndex(tickSoundIndex);
                }
            }
        }

        farmCoroutine = null;
    }
}
