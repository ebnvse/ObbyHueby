using System.Collections.Generic;
using UnityEngine;
using TMPro;
using YG;

public class AutoFarmZoneBuyTrigger : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public Money money;
    public UISoundPlayer uiSoundPlayer;

    [Header("Настройки зоны авто-фарма")]
    [Tooltip("Уникальный ID этой зоны для сохранения (например: autofarm_zone_1)")]
    public string zoneID = "autofarm_zone_1";
    [Tooltip("Цена открытия зоны в монетах")]
    public int coinPrice = 500;

    [Header("Объекты, которые включаются / выключаются при покупке")]
    [Tooltip("Объекты зоны авто-фарма, которые включатся после покупки")]
    public GameObject[] objectsToEnableOnBuy;
    [Tooltip("Объекты (например, барьер/замок/сам триггер), которые выключатся после покупки")]
    public GameObject[] objectsToDisableOnBuy;

    [Header("Визуал кнопки/стенда (смена материала)")]
    public Renderer customButtonRenderer;
    public Material notBoughtMaterial;
    public Material boughtMaterial;

    [Header("3D-текст цены на стенде (необязательно)")]
    public TextMeshProUGUI standPriceText;

    private Renderer buttonRenderer;
    private bool isPlayerInside = false;

    private void Awake()
    {
        buttonRenderer = customButtonRenderer != null
            ? customButtonRenderer
            : GetComponentInChildren<Renderer>();
    }

    private void OnEnable()
    {
        YG2.onGetSDKData += RefreshZoneState;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= RefreshZoneState;
    }

    private void Start()
    {
        if (money == null)
            money = FindFirstObjectByType<Money>(FindObjectsInactive.Include);

        if (uiSoundPlayer == null)
            uiSoundPlayer = FindFirstObjectByType<UISoundPlayer>(FindObjectsInactive.Include);

        if (YG2.isSDKEnabled || Application.isEditor || Application.platform != RuntimePlatform.WebGLPlayer)
        {
            RefreshZoneState();
        }
    }

    private void OnValidate()
    {
        if (standPriceText != null)
        {
            standPriceText.text = FormatNumber(coinPrice);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || isPlayerInside) return;
        isPlayerInside = true;

        TryBuyZone();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        isPlayerInside = false;
    }

    public bool IsZonePurchased()
    {
        if (string.IsNullOrEmpty(zoneID) || YG2.saves.boughtAutoFarmZones == null)
            return false;

        return YG2.saves.boughtAutoFarmZones.Contains(zoneID);
    }

    public void TryBuyZone()
    {
        // Если зона уже куплена — повторно монеты не списываем
        if (IsZonePurchased())
        {
            ApplyZonePurchasedState(true);
            return;
        }

        if (money == null)
            money = FindFirstObjectByType<Money>(FindObjectsInactive.Include);

        if (money == null) return;

        // Проверяем баланс и списываем монеты через TrySpendMoney из твоего Money.cs
        if (!money.TrySpendMoney(coinPrice))
        {
            if (uiSoundPlayer != null)
                uiSoundPlayer.PlayError();
            return;
        }

        // Записываем покупку в сохранение
        if (YG2.saves.boughtAutoFarmZones == null)
            YG2.saves.boughtAutoFarmZones = new List<string>();

        if (!YG2.saves.boughtAutoFarmZones.Contains(zoneID))
            YG2.saves.boughtAutoFarmZones.Add(zoneID);

        // Проигрываем звук покупки
        if (uiSoundPlayer != null)
            uiSoundPlayer.PlayBuySomeItem();

        // Открываем зону и меняем материал стенда
        ApplyZonePurchasedState(true);

        // Сохраняем прогресс через безопасную очередь
        SaveToYandex.RequestCloudSave();
    }

    public void RefreshZoneState()
    {
        bool isBought = IsZonePurchased();
        ApplyZonePurchasedState(isBought);

        if (standPriceText != null)
        {
            standPriceText.text = FormatNumber(coinPrice);
        }
    }

    private void ApplyZonePurchasedState(bool isBought)
    {
        if (buttonRenderer != null && notBoughtMaterial != null && boughtMaterial != null)
        {
            buttonRenderer.sharedMaterial = isBought ? boughtMaterial : notBoughtMaterial;
        }

        if (objectsToEnableOnBuy != null)
        {
            for (int i = 0; i < objectsToEnableOnBuy.Length; i++)
            {
                if (objectsToEnableOnBuy[i] != null)
                    objectsToEnableOnBuy[i].SetActive(isBought);
            }
        }

        if (objectsToDisableOnBuy != null)
        {
            for (int i = 0; i < objectsToDisableOnBuy.Length; i++)
            {
                if (objectsToDisableOnBuy[i] != null)
                    objectsToDisableOnBuy[i].SetActive(!isBought);
            }
        }
    }

    private string FormatNumber(int num)
    {
        if (num >= 1000000)
            return (num / 1000000f).ToString("0.#") + "M";
        if (num >= 1000)
            return (num / 1000f).ToString("0.#") + "K";
        return num.ToString();
    }
}
