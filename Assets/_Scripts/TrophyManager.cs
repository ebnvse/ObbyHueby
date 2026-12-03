using UnityEngine;
using TMPro;
using YG;

public class TrophyManager : MonoBehaviour
{
    public int currenTrophy = 0;
    public TextMeshProUGUI trophyText;

    [Header("Настройки лидерборда трофеев")]
    [Tooltip("Техническое название лидерборда из Консоли Яндекс Игр")]
    public string trophyLeaderboardName = "TrophyLB";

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
        if (YG2.isSDKEnabled || Application.isEditor || Application.platform != RuntimePlatform.WebGLPlayer)
        {
            LoadData();
        }
    }

    public void LoadData()
    {
        currenTrophy = YG2.saves.current_trophy;
        playerBuyTicketOfTrophy = YG2.saves.ticketOfTrophyPurchased;
        RefreashUI();
        CheckAndSendLeaderboard();
    }

    public void SaveData()
    {
        YG2.saves.current_trophy = currenTrophy;
        YG2.saves.ticketOfTrophyPurchased = playerBuyTicketOfTrophy;
        YG2.SaveProgress();
        CheckAndSendLeaderboard();
    }

    private void CheckAndSendLeaderboard()
    {
        if (currenTrophy > YG2.saves.bestTrophy)
        {
            YG2.saves.bestTrophy = currenTrophy;
            YG2.SaveProgress();
        }

        if (!string.IsNullOrEmpty(trophyLeaderboardName) && YG2.saves.bestTrophy > 0)
        {
            YG2.SetLeaderboard(trophyLeaderboardName, YG2.saves.bestTrophy);
        }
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
