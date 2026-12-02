using UnityEngine;
using TMPro;
using YG;
using YG.Utils.Pay;

public class TrophyTicketTrigger : MonoBehaviour
{
    [Header("Настройки товара в Яндекс Играх")]
    [Tooltip("ID товара из консоли Яндекс Игр (например: trophy_ticket)")]
    public string ticketProductID = "trophy_ticket";

    [Header("Ссылки")]
    public TrophyManager trophyManager;
    public TrophyTicketConfirmUI confirmUI;

    [Header("Объекты проходки (необязательно)")]
    [Tooltip("Дверь/стена/коллайдер, который выключится после покупки билета")]
    public GameObject barrierToDisable;
    [Tooltip("Текст цены на 3D-стенде перед входом")]
    public TextMeshProUGUI standPriceText;

    [Header("Материалы кнопки (необязательно)")]
    public Renderer customButtonRenderer;
    public Material notBoughtMaterial;
    public Material boughtMaterial;

    private Renderer buttonRenderer;

    private void Awake()
    {
        buttonRenderer = customButtonRenderer != null
            ? customButtonRenderer
            : GetComponentInChildren<Renderer>();
    }

    private void OnEnable()
    {
        YG2.onGetSDKData += CheckAndRefreshState;
        YG2.onGetPayments += CheckAndRefreshState;
        YG2.onPurchaseSuccess += OnPurchaseSuccess;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= CheckAndRefreshState;
        YG2.onGetPayments -= CheckAndRefreshState;
        YG2.onPurchaseSuccess -= OnPurchaseSuccess;
    }

    private void Start()
    {
        if (trophyManager == null)
            trophyManager = FindFirstObjectByType<TrophyManager>(FindObjectsInactive.Include);

        if (confirmUI == null)
            confirmUI = FindFirstObjectByType<TrophyTicketConfirmUI>(FindObjectsInactive.Include);

        CheckAndRefreshState();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Если билет уже куплен — ничего не открываем
        if (trophyManager != null && trophyManager.playerBuyTicketOfTrophy)
            return;

        if (confirmUI != null)
        {
            confirmUI.OpenForTicket(ticketProductID);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (confirmUI != null)
        {
            confirmUI.ClosePanel();
        }
    }

    private void OnPurchaseSuccess(string id)
    {
        if (id == ticketProductID)
        {
            if (trophyManager != null && !trophyManager.playerBuyTicketOfTrophy)
            {
                trophyManager.BuyTrophyTicket();
            }

            CheckAndRefreshState();
        }
    }

    public void CheckAndRefreshState()
    {
        // Страховка: если покупка зависла неконсумированной при перезаходе в игру — выдаём билет
        if (!string.IsNullOrEmpty(ticketProductID) && trophyManager != null && !trophyManager.playerBuyTicketOfTrophy)
        {
            Purchase purchase = YG2.PurchaseByID(ticketProductID);
            if (purchase != null && !purchase.consumed)
            {
                trophyManager.BuyTrophyTicket();
            }
        }

        bool isPurchased = trophyManager != null && trophyManager.playerBuyTicketOfTrophy;

        // Выключаем физический барьер, если он назначен
        if (barrierToDisable != null)
        {
            barrierToDisable.SetActive(!isPurchased);
        }

        // Обновляем цену на стенде
        if (standPriceText != null && !string.IsNullOrEmpty(ticketProductID))
        {
            Purchase purchase = YG2.PurchaseByID(ticketProductID);
            if (purchase != null)
            {
                standPriceText.text = purchase.price;
            }
        }

        // Меняем материал кнопки
        if (buttonRenderer != null && notBoughtMaterial != null && boughtMaterial != null)
        {
            buttonRenderer.sharedMaterial = isPurchased ? boughtMaterial : notBoughtMaterial;
        }
    }
}
