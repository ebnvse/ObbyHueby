using UnityEngine;
using TMPro;

public class TrophySwordTrigger : MonoBehaviour
{
    public TrophySwordShopManager shopManager;

    [Header("Какой меч продаётся на этом стенде")]
    [Tooltip("Индекс меча из массива Swords в SwordPurchaseHandler (1, 2, 3...)")]
    public int swordIndexInHandler = 1;

    [Tooltip("Если >= 0, переопределит цену из SwordPurchaseHandler. Если -1 — возьмёт цену из Handler")]
    public int overrideTrophyPrice = -1;

    [Header("3D-тексты на стенде")]
    [Tooltip("Текст цены в кубках")]
    public TextMeshProUGUI standStatusText;
    [Tooltip("Отдельный текст, показывающий урон этого меча")]
    public TextMeshProUGUI swordDamageText;

    [Header("Материалы кнопки (Зелёный -> Синий)")]
    public Material notBoughtMaterial; // Зелёный материал (не куплено)
    public Material boughtMaterial;    // Синий материал (куплено)

    private Renderer buttonRenderer;

    private void Awake()
    {
        buttonRenderer = GetComponentInChildren<Renderer>();
    }

    private void Start()
    {
        if (shopManager == null)
        {
            shopManager = FindFirstObjectByType<TrophySwordShopManager>();
        }

        UpdateStandUI();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (shopManager != null)
        {
            shopManager.TryBuyOrEquipInstant(swordIndexInHandler, overrideTrophyPrice);
        }
    }

    public void UpdateStandUI()
    {
        if (shopManager == null || shopManager.swordHandler == null) return;

        var handler = shopManager.swordHandler;
        if (swordIndexInHandler < 0 || swordIndexInHandler >= handler.swords.Length) return;

        bool isOwned = handler.IsSwordOwned(swordIndexInHandler);

        // 1. Всегда показываем цену в кубках
        if (standStatusText != null)
        {
            int price = overrideTrophyPrice >= 0 ? overrideTrophyPrice : handler.swords[swordIndexInHandler].trophyPrice;
            standStatusText.text = FormatNumber(price);
        }

        // 2. Обновляем отдельный текст урона меча
        if (swordDamageText != null)
        {
            int damage = handler.swords[swordIndexInHandler].swordDamage;
            swordDamageText.text = $"Урон: {FormatNumber(damage)}";
        }

        // 3. Меняем материал с зелёного на синий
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
