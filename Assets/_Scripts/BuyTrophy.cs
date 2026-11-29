using UnityEngine;
using YG;
using YG.Utils.Pay;

public class BuyTrophy : MonoBehaviour
{
    public TrophyManager trophyManager;
    public string ticketProductID = "trophy_ticket";

    private void OnEnable()
    {
        YG2.onPurchaseSuccess += OnPurchaseSuccess;
        YG2.onGetSDKData += LoadTicket;
    }

    private void OnDisable()
    {
        YG2.onPurchaseSuccess -= OnPurchaseSuccess;
        YG2.onGetSDKData -= LoadTicket;
    }

    private void Start()
    {
        if (YG2.isSDKEnabled)
        {
            LoadTicket();
        }
    }

    public void BuyTicketButton()
    {
        YG2.BuyPayments(ticketProductID);
    }

    private void OnPurchaseSuccess(string id)
    {
        if (id == ticketProductID)
        {
            ActivateTicket();
        }
    }

    private void LoadTicket()
    {
        if (YG2.saves.ticketOfTrophyPurchased)
        {
            trophyManager.playerBuyTicketOfTrophy = true;
        }
    }

    private void ActivateTicket()
    {
        trophyManager.playerBuyTicketOfTrophy = true;
        YG2.saves.ticketOfTrophyPurchased = true;
        YG2.SaveProgress();
    }
}
