using UnityEngine;
using TMPro;
using YG;

public class TrophyManager : MonoBehaviour
{
    public int currenTrophy = 0;
    public TextMeshProUGUI trophyText;

    public bool playerBuyTicketOfTrophy = false;

    private void OnEnable()
    {
        YG2.onGetSDKData += LoadData;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= LoadData;
    }

    private void Start()
    {
        LoadData();
    }

    public void LoadData()
    {
        currenTrophy = YG2.saves.current_trophy;
        playerBuyTicketOfTrophy = YG2.saves.ticketOfTrophyPurchased;
        RefreashUI();
    }

    public void SaveData()
    {
        YG2.saves.current_trophy = currenTrophy;
        YG2.saves.ticketOfTrophyPurchased = playerBuyTicketOfTrophy;
        YG2.SaveProgress();
    }

    public void GiveTrophy(int amount)
    {
        if (amount <= 0) return;

        currenTrophy += amount;
        RefreashUI();
        SaveData();
    }

    public void Take(int amount)
    {
        if (amount <= 0) return;

        currenTrophy = Mathf.Max(0, currenTrophy - amount);
        RefreashUI();
        SaveData();
    }

    // Вызывай этот метод, когда игрок покупает билет на донатные трофеи
    public void BuyTrophyTicket()
    {
        playerBuyTicketOfTrophy = true;
        SaveData();
    }

    public void RefreashUI()
    {
        if (trophyText != null)
        {
            trophyText.text = currenTrophy.ToString();
        }
    }
}
