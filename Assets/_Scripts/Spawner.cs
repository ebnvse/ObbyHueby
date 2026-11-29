using UnityEngine;

public class Spawner : MonoBehaviour
{
    [Tooltip("Перетащи сюда родительский объект, внутри которого лежат все плейсы по порядку")]
    public Transform placesParent;
    public TrophyManager trophyManager;

    [HideInInspector]
    public GameObject[] places;
    public GameObject prefabEnemy;
    public Billboard3DTextManager billboard3DTextManager;

    [Header("Настройка прогрессии кубков")]
    public int baseDefaultTrophy = 5;
    public int baseDonatTrophy = 10;
    public bool useTrophyMultiplier = true;
    public float stageTrophyMultiplier = 1.25f;
    public int stepDefaultTrophy = 5;
    public int stepDonatTrophy = 10;

    [Header("Настройка прогрессии врагов")]
    [Tooltip("Вкл = умножается каждый этап, Выкл = прибавляется фиксированный шаг")]
    public bool useEnemyMultiplier = true;
    public float enemyHpMultiplier = 1.22f;   // +22% ХП за каждый этап
    public float enemyDmgMultiplier = 1.18f;  // +18% урона за каждый этап
    public int stepEnemyHp = 150;             // Если useEnemyMultiplier выключен
    public int stepEnemyDmg = 35;

    void Start()
    {
        if (placesParent != null)
        {
            int count = placesParent.childCount;
            places = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                places[i] = placesParent.GetChild(i).gameObject;
            }
        }

        for (int i = 0; i < places.Length; i++)
        {
            if (places[i] == null) continue;

            PlaceTrigger trigger = places[i].GetComponent<PlaceTrigger>();
            if (trigger != null)
            {
                trigger.placeIndex = i;
                trigger.spawner = this;

                if (trigger.trophyManager == null && trophyManager != null)
                {
                    trigger.trophyManager = trophyManager;
                }

                trigger.UpdateEtapText();

                int currentDefaultReward;
                int currentDonatReward;

                if (useTrophyMultiplier)
                {
                    float power = Mathf.Pow(stageTrophyMultiplier, i);
                    currentDefaultReward = Mathf.RoundToInt(baseDefaultTrophy * power);
                    currentDonatReward = Mathf.RoundToInt(baseDonatTrophy * power);
                }
                else
                {
                    currentDefaultReward = baseDefaultTrophy + (i * stepDefaultTrophy);
                    currentDonatReward = baseDonatTrophy + (i * stepDonatTrophy);
                }

                trigger.SetupRewards(currentDefaultReward, currentDonatReward);
            }
        }
    }

    public void PlayerEnteredPlace(PlaceTrigger place)
    {
        place.spawnedMobsOnThisPlace.RemoveAll(mob => mob == null);

        if (place.pointsToSpawnEnemy.Length == 0) return;

        foreach (Transform spawnPoint in place.pointsToSpawnEnemy)
        {
            if (spawnPoint != null)
            {
                GameObject newEnemy = Instantiate(prefabEnemy, spawnPoint.position, spawnPoint.rotation);
                place.spawnedMobsOnThisPlace.Add(newEnemy);
                
                EnemyStats enemyStats = newEnemy.GetComponentInChildren<EnemyStats>();
                if (enemyStats != null)
                {
                    enemyStats.SetupStatsForStage(
                        place.placeIndex,
                        useEnemyMultiplier,
                        enemyHpMultiplier,
                        enemyDmgMultiplier,
                        stepEnemyHp,
                        stepEnemyDmg
                    );
                }
            }
        }

        if (place.spawnedMobsOnThisPlace.Count > 0)
        {
            place.StartWave();
        }

        RefreshUi();
    }

    public void ExitThePlace(PlaceTrigger place)
    {
        place.StopWave();
        place.ResetBlocks();

        foreach (GameObject mob in place.spawnedMobsOnThisPlace)
        {
            if (mob != null)
            {
                Destroy(mob);
            }
        }

        place.spawnedMobsOnThisPlace.Clear();

        RefreshUi();
    }

    public void RefreshUi()
    {
        if (billboard3DTextManager != null)
        {
            billboard3DTextManager.RefreshList();
        }
    }

    public void ClearAllPlaces()
    {
        if (places == null) return;

        foreach (GameObject placeObj in places)
        {
            if (placeObj == null) continue;

            PlaceTrigger trigger = placeObj.GetComponent<PlaceTrigger>();
            if (trigger != null)
            {
                trigger.StopWave();

                foreach (GameObject mob in trigger.spawnedMobsOnThisPlace)
                {
                    if (mob != null)
                    {
                        Destroy(mob);
                    }
                }
                trigger.spawnedMobsOnThisPlace.Clear();
                trigger.ResetBlocks();
            }
        }

        RefreshUi();
    }
}
