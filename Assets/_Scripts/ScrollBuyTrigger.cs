using UnityEngine;
using TMPro;

public class ScrollBuyTrigger : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public Money money;
    public ScrollManager scrollManager;
    public UISoundPlayer uiSoundPlayer;

    [Header("Настройки товара")]
    [Tooltip("Цена покупки в монетах")]
    public int coinPrice = 100;
    [Tooltip("Сколько точек (свитков) получит игрок за одну покупку")]
    public int scrollsAmount = 1;

    [Header("UI тексты на стенде")]
    [Tooltip("Текст цены в монетах")]
    public TextMeshProUGUI priceText;
    [Tooltip("Текст количества получаемых точек")]
    public TextMeshProUGUI scrollsAmountText;

    [Header("Дополнительно (по желанию)")]
    [Tooltip("Если включено — будет покупать повторно, пока игрок стоит в триггере")]
    public bool allowContinuousBuy = false;
    public float continuousBuyInterval = 0.5f;

    private bool isPlayerInside;
    private float nextBuyTime;

    private void Start()
    {
        if (money == null)
            money = FindFirstObjectByType<Money>();

        if (scrollManager == null)
            scrollManager = FindFirstObjectByType<ScrollManager>();

        UpdateStandUI();
    }

    private void OnValidate()
    {
        // Автоматически обновляет тексты прямо в редакторе при изменении цифр в инспекторе
        UpdateStandUI();
    }

    private void Update()
    {
        if (!allowContinuousBuy || !isPlayerInside) return;

        if (Time.time >= nextBuyTime)
        {
            TryBuyScrolls();
            nextBuyTime = Time.time + Mathf.Max(0.1f, continuousBuyInterval);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        isPlayerInside = true;
        nextBuyTime = Time.time + Mathf.Max(0.1f, continuousBuyInterval);
        TryBuyScrolls();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        isPlayerInside = false;
    }

    public void TryBuyScrolls()
    {
        if (money == null || scrollManager == null) return;

        // Проверяем и списываем монеты через твой метод TrySpendMoney
        if (money.TrySpendMoney(coinPrice))
        {
            scrollManager.AddScrolls(scrollsAmount);

            if (uiSoundPlayer != null)
            {
                uiSoundPlayer.PlayBuySomeItem();
            }
        }
        else
        {
            if (uiSoundPlayer != null)
            {
                uiSoundPlayer.PlayError();
            }
        }
    }

    public void UpdateStandUI()
    {
        if (priceText != null)
        {
            priceText.text = FormatNumber(coinPrice);
        }

        if (scrollsAmountText != null)
        {
            scrollsAmountText.text = $"+{FormatNumber(scrollsAmount)}";
        }
    }

    private string FormatNumber(int num)
    {
        if (num >= 1000000)
            return (num / 1000000f).ToString("0.#") + "М";
        if (num >= 1000)
            return (num / 1000f).ToString("0.#") + "К";
        return num.ToString();
    }
}
