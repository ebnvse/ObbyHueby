using UnityEngine;
using TMPro;

public class TrophyManager : MonoBehaviour
{
    public int currenTrophy = 0;
    public TextMeshProUGUI trophyText;

    public bool playerBuyTicketOfTrophy = false;

    public void GiveTrophy(int amount)
    {
        if(amount <= 0) return;
        currenTrophy += amount;
        RefreashUI();
    }
    public void Take(int amount)
    {
        if(amount <= 0) return;
        currenTrophy -= amount;
        RefreashUI();
    }

    public void RefreashUI()
    {
        trophyText.text = currenTrophy.ToString();
    }

}
