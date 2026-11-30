using UnityEngine;
using TMPro;

public class TrophySwordTrigger : MonoBehaviour
{
    [HideInInspector]
    public TrophySwordShopManager shopManager;

    [Header("Какой меч продаётся на этом стенде")]
    [Tooltip("Индекс меча из массива Swords в SwordPurchaseHandler (1, 2, 3...)")]
    public int swordIndexInHandler = 1;

    [Tooltip("Если >= 0, переопределит цену из SwordPurchaseHandler. Если -1 — возьмёт цену из Handler")]
    public int overrideTrophyPrice = -1;

    [Header("Опционально: 3D-текст цены/статуса над стендом")]
    public TextMeshProUGUI standStatusText;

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
        if (standStatusText == null || shopManager == null || shopManager.swordHandler == null) return;

        var handler = shopManager.swordHandler;
        if (swordIndexInHandler < 0 || swordIndexInHandler >= handler.swords.Length) return;

        if (handler.IsSwordEquipped(swordIndexInHandler))
        {
            standStatusText.text = "Надето";
        }
        else if (handler.IsSwordOwned(swordIndexInHandler))
        {
            standStatusText.text = "Надеть";
        }
        else
        {
            int price = overrideTrophyPrice >= 0 ? overrideTrophyPrice : handler.swords[swordIndexInHandler].trophyPrice;
            standStatusText.text = price.ToString();
        }
    }
}
