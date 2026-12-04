using System;
using System.Collections;
using UnityEngine;
using YG;

public class SaveToYandex : MonoBehaviour
{
    public static SaveToYandex Instance { get; private set; }

    public PlayerStats playerStats;
    public Money money;

    [Header("Защита от лимита player.setData() Яндекса")]
    [Tooltip("Минимальный интервал между реальными отправками в облако (в секундах)")]
    public float minCloudSaveInterval = 3.5f;

    public static event Action OnLoadStats;

    private static bool isCloudSaveQueued = false;
    private static float lastCloudSaveTime = -100f;
    private Coroutine cloudSaveCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Безопасное сохранение с защитой от превышения лимита запросов Яндекса.
    /// </summary>
    public static void RequestCloudSave()
    {
        if (Instance == null)
        {
            YG2.SaveProgress();
            return;
        }

        isCloudSaveQueued = true;

        if (Instance.cloudSaveCoroutine == null)
        {
            Instance.cloudSaveCoroutine = Instance.StartCoroutine(Instance.CloudSaveQueueRoutine());
        }
    }

    /// <summary>
    /// Мгновенная отправка накопленных изменений (при выходе или покупке за Яны).
    /// </summary>
    public static void FlushCloudSaveNow()
    {
        if (Instance != null)
        {
            if (Instance.cloudSaveCoroutine != null)
            {
                Instance.StopCoroutine(Instance.cloudSaveCoroutine);
                Instance.cloudSaveCoroutine = null;
            }
        }

        isCloudSaveQueued = false;
        lastCloudSaveTime = Time.unscaledTime;
        YG2.SaveProgress();
    }

    private IEnumerator CloudSaveQueueRoutine()
    {
        while (isCloudSaveQueued)
        {
            float elapsed = Time.unscaledTime - lastCloudSaveTime;
            if (elapsed < minCloudSaveInterval)
            {
                yield return new WaitForSecondsRealtime(minCloudSaveInterval - elapsed);
            }

            if (isCloudSaveQueued)
            {
                isCloudSaveQueued = false;
                lastCloudSaveTime = Time.unscaledTime;
                YG2.SaveProgress();
            }
        }

        cloudSaveCoroutine = null;
    }

    public void UpdateSavesStats()
    {
        if (money != null)
            money.WriteMoneyToSaves();

        if (playerStats != null)
        {
            playerStats.SaveStats();
        }
        else
        {
            RequestCloudSave();
        }

        OnLoadStats?.Invoke();
    }

    public static void NotifyStatsLoaded()
    {
        OnLoadStats?.Invoke();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && isCloudSaveQueued)
            FlushCloudSaveNow();
    }

    private void OnApplicationQuit()
    {
        if (isCloudSaveQueued)
            FlushCloudSaveNow();
    }
}
