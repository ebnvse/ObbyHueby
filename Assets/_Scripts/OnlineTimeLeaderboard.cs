using UnityEngine;
using TMPro;
using YG;

public class OnlineTimeLeaderboard : MonoBehaviour
{
    [Header("Настройки лидерборда времени YG2")]
    [Tooltip("Техническое название лидерборда типа 'time' из Консоли Яндекс Игр")]
    public string leaderboardName = "TimeLB";

    [Tooltip("Как часто сохранять время и отправлять рекорд в лидерборд (в секундах)")]
    public float syncInterval = 30f;

    [Header("Опционально: текст времени в UI")]
    public TextMeshProUGUI onlineTimeText;

    private float totalSeconds = 0f;
    private float syncTimer = 0f;
    private bool isLoaded = false;

    private void OnEnable()
    {
        YG2.onGetSDKData += LoadTime;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= LoadTime;
        SaveAndSendNow();
    }

    private void Start()
    {
        if (YG2.isSDKEnabled || Application.isEditor || Application.platform != RuntimePlatform.WebGLPlayer)
        {
            LoadTime();
        }
    }

    private void LoadTime()
    {
        if (isLoaded) return;

        totalSeconds = Mathf.Max(0f, YG2.saves.totalOnlineSeconds);
        isLoaded = true;
        UpdateTimeUI();
    }

    private void Update()
    {
        if (!isLoaded) return;

        totalSeconds += Time.unscaledDeltaTime;
        syncTimer += Time.unscaledDeltaTime;

        UpdateTimeUI();

        if (syncTimer >= syncInterval)
        {
            syncTimer = 0f;
            SaveAndSendNow();
        }
    }

    public void SaveAndSendNow()
    {
        if (!isLoaded) return;

        YG2.saves.totalOnlineSeconds = totalSeconds;
        YG2.SaveProgress();

        if (!string.IsNullOrEmpty(leaderboardName))
        {
            long totalMilliseconds = (long)(totalSeconds * 1000.0);
            int safeScore = (int)System.Math.Min(totalMilliseconds, int.MaxValue);

            if (safeScore > 0)
            {
                YG2.SetLeaderboard(leaderboardName, safeScore);
            }
        }
    }

    private void UpdateTimeUI()
    {
        if (onlineTimeText == null) return;

        int totalSecInt = Mathf.FloorToInt(totalSeconds);
        int hours = totalSecInt / 3600;
        int minutes = (totalSecInt % 3600) / 60;
        int seconds = totalSecInt % 60;

        onlineTimeText.text = $"{hours:00}:{minutes:00}:{seconds:00}";
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus)
            SaveAndSendNow();
    }

    private void OnApplicationQuit()
    {
        SaveAndSendNow();
    }
}
