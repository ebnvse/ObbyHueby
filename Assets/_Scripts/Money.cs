using UnityEngine;
using TMPro;
using YG;

public class Money : MonoBehaviour
{
    public TextMeshProUGUI money_text;
    public int current_money;

    [Header("Всплывающие 2D монеты при получении")]
    [Tooltip("Префаб с компонентом CoinPopup2D (иконка монеты + текст)")]
    public CoinPopup2D coinPopupPrefab;
    [Tooltip("Основной Canvas UI, на котором появится попап")]
    public Canvas mainUICanvas;
    [Tooltip("Точка спавна попапа на Canvas (можно указать ту же, что и для урона)")]
    public RectTransform popupSpawnPoint;

    private bool hasLoadedMoney;

    private void OnEnable()
    {
        YG2.onGetSDKData += LoadMoney;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= LoadMoney;
    }

    private void Start()
    {
        if (YG2.isSDKEnabled || Application.isEditor || 
            Application.platform != RuntimePlatform.WebGLPlayer)
        {
            LoadMoney();
        }

        UpdateMoneyUI();
    }

    public void LoadMoney()
    {
        if (hasLoadedMoney) return;

        if (YG2.saves.hasMoneySave)
            current_money = Mathf.Max(0, YG2.saves.current_money);

        hasLoadedMoney = true;
        WriteMoneyToSaves();

        UpdateMoneyUI();
    }

    public void AddMoney(int amount)
    {
        if (!hasLoadedMoney || amount <= 0) return;

        current_money = Mathf.Max(0, current_money + amount);
        ShowCoinPopup(amount);
        SaveMoney();
    }

    public bool TrySpendMoney(int amount)
    {
        if (!hasLoadedMoney || amount <= 0 || current_money < amount)
            return false;

        current_money -= amount;
        SaveMoney();
        return true;
    }

    private void ShowCoinPopup(int amount)
    {
        if (coinPopupPrefab == null || mainUICanvas == null) return;

        CoinPopup2D popup = Instantiate(coinPopupPrefab, mainUICanvas.transform);
        RectTransform popupRect = popup.GetComponent<RectTransform>();
        if (popupRect != null)
        {
            popupRect.anchoredPosition = popupSpawnPoint != null
                ? popupSpawnPoint.anchoredPosition
                : Vector2.zero;
        }

        popup.Setup(amount);
    }

    public void SaveMoney()
    {
        if (!hasLoadedMoney)
        {
            Debug.LogWarning("[Money] Сохранение валюты пропущено: данные ещё не загружены.");
            return;
        }

        WriteMoneyToSaves();
        SaveToYandex.RequestCloudSave();
    }

    public void WriteMoneyToSaves()
    {
        if (!hasLoadedMoney) return;

        YG2.saves.current_money = Mathf.Max(0, current_money);
        YG2.saves.hasMoneySave = true;
        UpdateMoneyUI();
    }

    public void UpdateMoneyUI()
    {
        if (money_text != null)
            money_text.text = current_money.ToString();
    }
}
