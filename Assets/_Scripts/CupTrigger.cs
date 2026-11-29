using UnityEngine;
using TMPro;

public class CupTrigger : MonoBehaviour
{
    public TrophyManager trophyManager;

    public int HowManyTrophyGive;
    public TextMeshProUGUI amountTextTrophy;

    void Start()
    {
        amountTextTrophy.text = "+" + HowManyTrophyGive.ToString();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerStats playerStats = other.gameObject.GetComponent<PlayerStats>();
            playerStats.TeleportToSpawn();

            trophyManager.GiveTrophy(HowManyTrophyGive);

        }
    }
}
