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

    public List<GameObject> spawnedMobsOnThisPlace = new List<GameObject>();
    private bool isWaveActive = false;

    void Start()
    {
        if (etapText != null)
        {
            etapText.text = "Этап " + currentEtap.ToString();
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
