using UnityEngine;

public class Spawner : MonoBehaviour
{
    public GameObject[] places;
    public GameObject prefabEnemy;
    public Billboard3DTextManager billboard3DTextManager;

    void Start()
    {
        for (int i = 0; i < places.Length; i++)
        {
            if (places[i] == null) continue;

            PlaceTrigger trigger = places[i].GetComponent<PlaceTrigger>();
            if (trigger != null)
            {
                trigger.placeIndex = i;
                trigger.spawner = this;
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
                EnemyStats enemyStats = newEnemy.GetComponent<EnemyStats>();

                if (place.placeIndex > 1 && enemyStats != null)
                {
                    int bonusHealth = (place.placeIndex - 2) * 150;
                    int bonusAtack = (place.placeIndex - 2) * 35;

                    enemyStats.maxHealth += bonusHealth;
                    enemyStats.currentHealth = enemyStats.maxHealth;

                    enemyStats.AtkDmg_Enemy += bonusAtack;

                    enemyStats.UpdateHealthUI();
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
        place.ResetBlocks(); // Включаем блоки обратно при выходе с плейса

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
