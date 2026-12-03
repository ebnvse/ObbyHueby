using UnityEngine;
using TMPro;

public class CupTrigger : MonoBehaviour
{
    public TrophyManager trophyManager;
    public UISoundPlayer uiSoundPlayer;

    [Header("Звук при получении кубков")]
    public int pickupSoundIndex = 9;

    public int HowManyTrophyGive;
    public TextMeshProUGUI amountTextTrophy;

    void Start()
    {
        if (uiSoundPlayer == null)
            uiSoundPlayer = FindFirstObjectByType<UISoundPlayer>();

        UpdateRewardText();
    }

    public void SetTrophyAmount(int amount)
    {
        HowManyTrophyGive = amount;
        UpdateRewardText();
    }

    private void UpdateRewardText()
    {
        if (amountTextTrophy != null)
        {
            amountTextTrophy.text = "+" + FormatNumber(HowManyTrophyGive);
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

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if (uiSoundPlayer != null)
            {
                uiSoundPlayer.PlaySoundByIndex(pickupSoundIndex);
            }

            PlayerStats playerStats = other.gameObject.GetComponent<PlayerStats>();
            if (playerStats != null)
            {
                playerStats.TeleportToSpawn();
            }

            if (trophyManager != null)
            {
                trophyManager.GiveTrophy(HowManyTrophyGive);
            }
        }
    }
}
