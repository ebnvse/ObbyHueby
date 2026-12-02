using UnityEngine;
using TMPro;
using YG;
using YG.Utils.Pay;

public class DonateSwordTrigger : MonoBehaviour
{
    [Header("Ссылки")]
    public SwordPurchaseHandler swordHandler;
    public DonateSwordConfirmUI confirmUI;
    public UISoundPlayer uiSoundPlayer;

    [Header("Какой донатный меч на этом стенде")]
    [Tooltip("Индекс меча из массива Swords в SwordPurchaseHandler (у которого заполнен productID)")]
    public int swordIndexInHandler = 1;

    [Header("3D-тексты на стенде (необязательно)")]
    public TextMeshProUGUI standPriceText;
    public TextMeshProUGUI swordDamageText;

    [Header("Материалы кнопки (Зелёный -> Синий)")]
    public Material notBoughtMaterial;
    public Material boughtMaterial;

    private Renderer buttonRenderer;

    private void Awake()
    {
        buttonRenderer = GetComponentInChildren<Renderer>();
    }

    private void OnEnable()
    {
        YG2.onGetSDKData += UpdateStandUI;
        YG2.onGetPayments += UpdateStandUI;
        YG2.onPurchaseSuccess += OnPurchaseUpdated;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= UpdateStandUI;
        YG2.onGetPayments -= UpdateStandUI;
        YG2.onPurchaseSuccess -= OnPurchaseUpdated;
    }

    private void Start()
    {
        if (swordHandler == null)
            swordHandler = FindFirstObjectByType<SwordPurchaseHandler>();

        if (confirmUI == null)
            confirmUI = FindFirstObjectByType<DonateSwordConfirmUI>();

        UpdateStandUI();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (swordHandler == null || swordHandler.swords == null) return;
        if (swordIndexInHandler < 0 || swordIndexInHandler >= swordHandler.swords.Length) return;

        // 1. Если меч уже надет — ничего не делаем
        if (swordHandler.IsSwordEquipped(swordIndexInHandler)) return;

        // 2. Если донатный меч уже куплен ранее — бесплатно экипируем его
        if (swordHandler.IsSwordOwned(swordIndexInHandler))
        {
            swordHandler.EquipSwordByIndex(swordIndexInHandler);
            UpdateStandUI();

            if (uiSoundPlayer != null)
                uiSoundPlayer.PlayPickUpSwordSounds();

            return;
        }

        // 3. Если не куплен — открываем панель подтверждения покупки за Яны
        if (confirmUI != null)
        {
            confirmUI.OpenForSword(swordIndexInHandler);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // Закрываем окно подтверждения, если игрок отошёл со стенда
        if (confirmUI != null)
        {
            confirmUI.ClosePanel();
        }
    }

    private void OnPurchaseUpdated(string id)
    {
        UpdateStandUI();
    }

    public void UpdateStandUI()
    {
        if (swordHandler == null || swordHandler.swords == null) return;
        if (swordIndexInHandler < 0 || swordIndexInHandler >= swordHandler.swords.Length) return;

        bool isOwned = swordHandler.IsSwordOwned(swordIndexInHandler);
        string productID = swordHandler.swords[swordIndexInHandler].productID;

        // Обновляем цену на стенде из каталога Яндекса (например, "50 YAN")
        if (standPriceText != null && !string.IsNullOrEmpty(productID))
        {
            Purchase purchase = YG2.PurchaseByID(productID);
            if (purchase != null)
                standPriceText.text = purchase.price;
        }

        // Обновляем урон на стенде
        if (swordDamageText != null)
        {
            int damage = swordHandler.swords[swordIndexInHandler].swordDamage;
            swordDamageText.text = $"Урон: {FormatNumber(damage)}";
        }

        // Меняем цвет/материал кнопки
        if (buttonRenderer != null && notBoughtMaterial != null && boughtMaterial != null)
        {
            buttonRenderer.sharedMaterial = isOwned ? boughtMaterial : notBoughtMaterial;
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
