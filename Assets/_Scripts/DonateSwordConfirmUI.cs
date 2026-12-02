using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;
using YG;
using YG.Utils.Pay;

public class DonateSwordConfirmUI : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public SwordPurchaseHandler swordHandler;
    public UISoundPlayer uiSoundPlayer;

    [Header("Элементы UI панели")]
    public GameObject panelRoot;
    public TextMeshProUGUI priceText;
    public RawImage currencyRawImage; // Сюда загрузится иконка валюты Яндекса (Ян)
    public Button buyButton;
    public Button closeButton;

    private int currentSwordIndex = -1;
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
        if (swordHandler == null)
            swordHandler = FindFirstObjectByType<SwordPurchaseHandler>();

        if (buyButton != null)
            buyButton.onClick.AddListener(OnBuyButtonClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public void OpenForSword(int swordIndex)
    {
        if (swordHandler == null || swordHandler.swords == null) return;
        if (swordIndex < 0 || swordIndex >= swordHandler.swords.Length) return;

        string productID = swordHandler.swords[swordIndex].productID;
        if (string.IsNullOrEmpty(productID))
        {
            Debug.LogWarning($"[DonateSwordConfirmUI] У меча с индексом {swordIndex} не заполнен productID!");
            return;
        }

        currentSwordIndex = swordIndex;
        currentProductID = productID;

        // Получаем данные о товаре из Яндекс Игр по ID
        Purchase purchaseData = YG2.PurchaseByID(productID);

        if (purchaseData != null)
        {
            // priceValue — только число цены (например, "50"), чтобы рядом стояла иконка currencyRawImage
            if (priceText != null)
                priceText.text = purchaseData.priceValue;

            // Загружаем официальную иконку валюты Яндекс Игр по URL
            if (currencyRawImage != null && !string.IsNullOrEmpty(purchaseData.currencyImageURL))
            {
                if (loadIconCoroutine != null)
                    StopCoroutine(loadIconCoroutine);

                loadIconCoroutine = StartCoroutine(LoadCurrencyIcon(purchaseData.currencyImageURL));
            }
        }
        else
        {
            // Фолбэк, если данные каталога ещё не пришли или не настроены в симуляции Editor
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

        currentSwordIndex = -1;
        currentProductID = string.Empty;
    }

    private void OnBuyButtonClicked()
    {
        if (string.IsNullOrEmpty(currentProductID)) return;

        // Открываем окно оплаты Яндекс Игр
        YG2.BuyPayments(currentProductID);
    }

    private void OnPurchaseSuccess(string id)
    {
        // Саму выдачу и экипировку меча уже делает SwordPurchaseHandler.OnPurchaseSuccess.
        // Здесь мы просто закрываем окно и проигрываем звук, если купили именно открытый меч.
        if (id == currentProductID)
        {
            if (uiSoundPlayer != null)
            {
                uiSoundPlayer.PlayBuySomeItem();
                uiSoundPlayer.PlayPickUpSwordSounds();
            }

            ClosePanel();
        }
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
