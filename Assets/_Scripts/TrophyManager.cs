using UnityEngine;
using TMPro;
using YG;

public class TrophyManager : MonoBehaviour
{
    public int currenTrophy = 0;
    public TextMeshProUGUI trophyText;

    [Header("Всплывающие 2D трофеи при получении")]
    [Tooltip("Готовый UI-префаб с иконкой кубка, текстом и компонентом CoinPopup2D")]
    public CoinPopup2D trophyPopupPrefab;
    [Tooltip("Основной Canvas UI на сцене")]
    public Canvas mainUICanvas;
    [Tooltip("Отдельная точка спавна попапа трофеев на Canvas")]
    public RectTransform trophyPopupSpawnPoint;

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
        SaveToYandex.RequestCloudSave();
        CheckAndSendLeaderboard();
    }

    private void CheckAndSendLeaderboard()
    {
        if (currenTrophy > YG2.saves.bestTrophy)
        {
            YG2.saves.bestTrophy = currenTrophy;
            SaveToYandex.RequestCloudSave();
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
        ShowTrophyPopup(amount);
        RefreashUI();
        SaveData();
    }

    private void ShowTrophyPopup(int amount)
    {
        if (trophyPopupPrefab == null || mainUICanvas == null) return;

        CoinPopup2D popup = Instantiate(trophyPopupPrefab, mainUICanvas.transform);
        RectTransform popupRect = popup.GetComponent<RectTransform>();
        if (popupRect != null)
        {
            popupRect.anchoredPosition = trophyPopupSpawnPoint != null
                ? trophyPopupSpawnPoint.anchoredPosition
                : Vector2.zero;
        }

        popup.Setup(amount);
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
