using UnityEngine;
using YG;

public class LevelLeaderboard : MonoBehaviour
{
    [Header("Настройки лидерборда уровня YG2")]
    [Tooltip("Техническое название лидерборда из Консоли Яндекс Игр")]
    public string leaderboardName = "LevelLB";

    [Tooltip("Минимальный интервал отправки в секундах (по правилам YG2 минимум 1 сек)")]
    public float sendCooldown = 1.5f;

    [Header("Ссылки")]
    public PlayerStats playerStats;

    private float lastSendTime = -10f;
    private bool hasPendingRecord = false;

    private void OnEnable()
    {
        PlayerEvents.OnPlayerLevelChanged += OnLevelChanged;
        YG2.onGetSDKData += OnSDKDataLoaded;
    }

    private void OnDisable()
    {
        PlayerEvents.OnPlayerLevelChanged -= OnLevelChanged;
        YG2.onGetSDKData -= OnSDKDataLoaded;
    }

    private void Start()
    {
        if (playerStats != null && playerStats.HasLoadedProgress)
        {
            CheckAndSubmitLevel(playerStats.currentLevelPlayer);
        }
    }

    private void Update()
    {
        if (hasPendingRecord && Time.unscaledTime - lastSendTime >= sendCooldown)
        {
            SendLevelToLeaderboard(YG2.saves.bestLevel);
        }
    }

    private void OnSDKDataLoaded()
    {
        if (playerStats != null && playerStats.HasLoadedProgress)
        {
            CheckAndSubmitLevel(playerStats.currentLevelPlayer);
        }
    }

    private void OnLevelChanged(int newLevel)
    {
        CheckAndSubmitLevel(newLevel);
    }

    public void CheckAndSubmitLevel(int currentLevel)
    {
        if (string.IsNullOrEmpty(leaderboardName)) return;
        if (playerStats != null && !playerStats.HasLoadedProgress) return;
        if (currentLevel <= 0) return;

        if (currentLevel > YG2.saves.bestLevel)
        {
            YG2.saves.bestLevel = currentLevel;
            YG2.SaveProgress();

            if (Time.unscaledTime - lastSendTime >= sendCooldown)
            {
                SendLevelToLeaderboard(currentLevel);
            }
            else
            {
                hasPendingRecord = true;
            }
        }
    }

    private void SendLevelToLeaderboard(int levelToSend)
    {
        hasPendingRecord = false;
        lastSendTime = Time.unscaledTime;
        YG2.SetLeaderboard(leaderboardName, levelToSend);
    }
}
