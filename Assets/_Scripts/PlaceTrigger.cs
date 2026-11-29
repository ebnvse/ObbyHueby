using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class PlaceTrigger : MonoBehaviour
{
    public TrophyManager trophyManager;
    public int placeIndex;
    public Spawner spawner;

    public Transform[] pointsToSpawnEnemy;

    public TextMeshProUGUI etapText;
    public int currentEtap;

    public bool playerAlreadyFarmedThis = false;
    public GameObject defaultBlcok;
    public GameObject donatBlcok;

    [Header("Триггеры наград")]
    public CupTrigger defaultCupTrigger;
    public CupTrigger donatCupTrigger;

    public int howAddTrohy = 5;
    public int howAddTrophyDonat = 10;

    public List<GameObject> spawnedMobsOnThisPlace = new List<GameObject>();
    private bool isWaveActive = false;

    public void UpdateEtapText()
    {
        currentEtap = placeIndex + 1;

        if (etapText != null)
        {
            etapText.text = "Этап " + currentEtap.ToString();
        }
    }

    public void SetupRewards(int defaultReward, int donatReward)
    {
        howAddTrohy = defaultReward;
        howAddTrophyDonat = donatReward;

        if (defaultCupTrigger != null)
        {
            defaultCupTrigger.trophyManager = trophyManager;
            defaultCupTrigger.SetTrophyAmount(howAddTrohy);
        }

        if (donatCupTrigger != null)
        {
            donatCupTrigger.trophyManager = trophyManager;
            donatCupTrigger.SetTrophyAmount(howAddTrophyDonat);
        }
    }

    void Update()
    {
        if (!isWaveActive) return;

        bool anyAlive = false;
        for (int i = 0; i < spawnedMobsOnThisPlace.Count; i++)
        {
            if (spawnedMobsOnThisPlace[i] != null)
            {
                anyAlive = true;
                break;
            }
        }

        if (!anyAlive)
        {
            isWaveActive = false;
            spawnedMobsOnThisPlace.Clear();
            ChekAliveMob();
        }
    }

    public void StartWave()
    {
        isWaveActive = true;
    }

    public void StopWave()
    {
        isWaveActive = false;
    }

    public void ChekAliveMob()
    {
        if (defaultBlcok != null)
        {
            defaultBlcok.SetActive(false);
        }

        if (trophyManager != null && trophyManager.playerBuyTicketOfTrophy && donatBlcok != null)
        {
            donatBlcok.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            spawner.PlayerEnteredPlace(this);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            spawner.ExitThePlace(this);
        }
    }

    public void ResetBlocks()
    {
        if (defaultBlcok != null)
        {
            defaultBlcok.SetActive(true);
        }

        if (donatBlcok != null)
        {
            donatBlcok.SetActive(true);
        }
    }
}
