using System.Collections;
using UnityEngine;
using YG;

public class LeaderboardSyncManager : MonoBehaviour
{
    [Header("Все таблицы лидербордов на сцене")]
    [Tooltip("Перетащи сюда все 3 компонента LeaderboardYG (Сила, Время, Уровень)")]
    public LeaderboardYG[] leaderboards;

    [Header("Настройки задержек (защита от лимита SDK)")]
    [Tooltip("Пауза перед первым запросом после старта сцены")]
    public float initialDelay = 1.5f;

    [Tooltip("Пауза между запросами каждого следующего стенда")]
    public float delayBetweenRequests = 2.5f;

    private bool hasStartedSync = false;

    private void OnEnable()
    {
        YG2.onGetSDKData += StartSafeSync;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= StartSafeSync;
    }

    private void Start()
    {
        if (YG2.isSDKEnabled || Application.isEditor)
        {
            StartSafeSync();
        }
    }

    public void StartSafeSync()
    {
        if (hasStartedSync) return;
        hasStartedSync = true;
        StartCoroutine(SyncAllRoutine());
    }

    private IEnumerator SyncAllRoutine()
    {
        yield return new WaitForSecondsRealtime(initialDelay);

        if (leaderboards == null) yield break;

        for (int i = 0; i < leaderboards.Length; i++)
        {
            if (leaderboards[i] != null)
            {
                leaderboards[i].UpdateLB();
                yield return new WaitForSecondsRealtime(delayBetweenRequests);
            }
        }
    }
}
