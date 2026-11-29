using UnityEngine;
using TMPro;
using YG;

public class GearScoreManager : MonoBehaviour
{
    [Header("Ссылки")]
    public PlayerStats playerStats;
    public TextMeshProUGUI gearScoreText;

    [Header("Настройки лидерборда YG2")]
    [Tooltip("Техническое название лидерборда из Консоли Яндекс Игр")]
    public string leaderboardName = "GearScoreLB";
    [Tooltip("Минимальный интервал отправки рекорда в секундах")]
    public float sendCooldown = 1.5f;

    [Header("Вес характеристик в формуле Gear Score")]
    public float attackWeight = 2.0f;
    public float defenseWeight = 1.5f;
    public float attackSpeedWeight = 50f;
    public float speedWeight = 5.0f;
    public float healthWeight = 0.2f;
    public float levelWeight = 10f;

    public int CurrentGearScore { get; private set; }

    private float lastSendTime = -10f;
    private bool hasPendingRecord = false;

    private void OnEnable()
    {
        PlayerStats.OnStatsUpdated += RecalculateGearScore;
        YG2.onGetSDKData += OnSDKDataLoaded;
    }

    private void OnDisable()
    {
        PlayerStats.OnStatsUpdated -= RecalculateGearScore;
        YG2.onGetSDKData -= OnSDKDataLoaded;
    }

    private void Start()
    {
        RecalculateGearScore();
    }

    private void Update()
    {
        if (hasPendingRecord && Time.unscaledTime - lastSendTime >= sendCooldown)
        {
            SendRecordToLeaderboard(YG2.saves.bestGearScore);
        }
    }

    private void OnSDKDataLoaded()
    {
        RecalculateGearScore();
    }

    public void RecalculateGearScore()
    {
        if (playerStats == null) return;

        float score =
            playerStats.BaseAtkDmg * attackWeight +
            playerStats.BaseDef * defenseWeight +
            playerStats.BaseAtkSpeed * attackSpeedWeight +
            playerStats.BaseSpeed * speedWeight +
            playerStats.maxHealth * healthWeight +
            playerStats.currentLevelPlayer * levelWeight;

        CurrentGearScore = Mathf.Max(1, Mathf.RoundToInt(score));
        UpdateUI();
        CheckAndSubmitLeaderboard(CurrentGearScore);
    }

    private void CheckAndSubmitLeaderboard(int newScore)
    {
        if (string.IsNullOrEmpty(leaderboardName)) return;
        if (playerStats != null && !playerStats.HasLoadedProgress) return;

        if (newScore > YG2.saves.bestGearScore)
        {
            YG2.saves.bestGearScore = newScore;
            YG2.SaveProgress();

            if (Time.unscaledTime - lastSendTime >= sendCooldown)
            {
                SendRecordToLeaderboard(newScore);
            }
            else
            {
                hasPendingRecord = true;
            }
        }
    }

    private void SendRecordToLeaderboard(int scoreToSend)
    {
        hasPendingRecord = false;
        lastSendTime = Time.unscaledTime;
        YG2.SetLeaderboard(leaderboardName, scoreToSend);
    }

    private void UpdateUI()
    {
        if (gearScoreText != null)
        {
            gearScoreText.text = $"Сила: {FormatNumber(CurrentGearScore)}";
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
}
