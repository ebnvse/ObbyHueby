using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;
using YG;
using YG.Utils.Pay;

public class TrophyTicketConfirmUI : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public TrophyManager trophyManager;
    public UISoundPlayer uiSoundPlayer;

    [Header("Элементы UI панели")]
    public GameObject panelRoot;
    public TextMeshProUGUI priceText;
    public RawImage currencyRawImage; // Иконка валюты Яндекс Игр (Ян)
    public Button buyButton;
    public Button closeButton;

    private string currentProductID = string.Empty;
    private Coroutine loadIconCoroutine;

    private void OnEnable()
    {
        YG2.onPurchaseSuccess += OnPurchaseSuccess;
        YG2.onPurchaseFailed += OnPurchaseFailed;
    }

    private void OnDisable()
    {
        YG2.onPurchaseSuccess -= OnPurchaseSuccess;
        YG2.onPurchaseFailed -= OnPurchaseFailed;
    }

    private void Start()
    {
        if (trophyManager == null)
            trophyManager = FindFirstObjectByType<TrophyManager>();

        if (buyButton != null)
            buyButton.onClick.AddListener(OnBuyButtonClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public void OpenForTicket(string productID)
    {
        if (string.IsNullOrEmpty(productID))
        {
            Debug.LogWarning("[TrophyTicketConfirmUI] Не указан productID для билета!");
            return;
        }

        // Если билет уже куплен — панель не открываем
        if (trophyManager != null && trophyManager.playerBuyTicketOfTrophy)
            return;

        currentProductID = productID;

        Purchase purchaseData = YG2.PurchaseByID(productID);
        if (purchaseData != null)
        {
            if (priceText != null)
                priceText.text = purchaseData.priceValue;

            if (currencyRawImage != null && !string.IsNullOrEmpty(purchaseData.currencyImageURL))
            {
                if (loadIconCoroutine != null)
                    StopCoroutine(loadIconCoroutine);

                loadIconCoroutine = StartCoroutine(LoadCurrencyIcon(purchaseData.currencyImageURL));
            }
        }
        else
        {
            if (priceText != null)
                priceText.text = "---";
        }

        if (panelRoot != null)
            panelRoot.SetActive(true);
    }

    public void ClosePanel()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);

        currentProductID = string.Empty;
    }

    private void OnBuyButtonClicked()
    {
        if (string.IsNullOrEmpty(currentProductID)) return;

        YG2.BuyPayments(currentProductID);
    }

    private void OnPurchaseSuccess(string id)
    {
        if (id != currentProductID) return;

        if (trophyManager != null)
        {
            trophyManager.BuyTrophyTicket();
        }

        if (uiSoundPlayer != null)
        {
            uiSoundPlayer.PlayBuySomeItem();
        }

        ClosePanel();
    }

    private void OnPurchaseFailed(string id)
    {
        if (id == currentProductID && uiSoundPlayer != null)
        {
            uiSoundPlayer.PlayError();
        }
    }

    private IEnumerator LoadCurrencyIcon(string url)
    {
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success && currencyRawImage != null)
            {
                Texture2D texture = DownloadHandlerTexture.GetContent(request);
                currencyRawImage.texture = texture;
                currencyRawImage.enabled = true;
            }
        }
    }
}
