using UnityEngine;
using TMPro;
using YG;

public class EggBuyTrigger : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public TrophyManager trophyManager;
    public PetManager petManager;
    public EggHatchUI eggHatchUI;
    public UISoundPlayer uiSoundPlayer;

    [Header("Настройки яйца и питомца")]
    [Tooltip("Уникальный ID питомца (должен совпадать с petID в PetManager)")]
    public string petID = "pet_1";
    [Tooltip("Цена яйца в трофеях")]
    public int trophyPrice = 10;
    [Tooltip("Заранее выставленный объект этого яйца внутри камеры (будет включаться на 4 клика)")]
    public GameObject eggObjectInCamera;

    [Header("Звуки (индексы из SoundLibrary)")]
    [Tooltip("Индекс звука при надевании уже купленного питомца")]
    public int equipSoundIndex = 13;

    [Header("Визуал стенда/кнопки (смена цвета при покупке)")]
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
        YG2.onGetSDKData += RefreshVisualState;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= RefreshVisualState;
    }

    private void Start()
    {
        if (trophyManager == null)
            trophyManager = FindFirstObjectByType<TrophyManager>(FindObjectsInactive.Include);

        if (petManager == null)
            petManager = FindFirstObjectByType<PetManager>(FindObjectsInactive.Include);

        if (eggHatchUI == null)
            eggHatchUI = FindFirstObjectByType<EggHatchUI>(FindObjectsInactive.Include);

        if (uiSoundPlayer == null)
            uiSoundPlayer = FindFirstObjectByType<UISoundPlayer>(FindObjectsInactive.Include);

        if (eggObjectInCamera != null)
            eggObjectInCamera.SetActive(false);

        RefreshVisualState();
    }

    private void OnValidate()
    {
        if (standPriceText != null)
        {
            standPriceText.text = FormatNumber(trophyPrice);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || isPlayerInside) return;
        isPlayerInside = true;

        TryInteractWithEgg();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        isPlayerInside = false;
    }

    public void TryInteractWithEgg()
    {
        if (petManager == null)
            petManager = FindFirstObjectByType<PetManager>(FindObjectsInactive.Include);

        if (eggHatchUI != null && eggHatchUI.IsHatching)
            return;

        // 1. Если питомец уже куплен ранее — бесплатно надеваем его и проигрываем звук 13
        if (petManager != null && petManager.IsPetUnlocked(petID))
        {
            if (!petManager.IsPetEquipped(petID))
            {
                petManager.EquipPet(petID);
                if (uiSoundPlayer != null && equipSoundIndex >= 0)
                    uiSoundPlayer.PlaySoundByIndex(equipSoundIndex);
            }

            RefreshVisualState();
            return;
        }

        // 2. Если питомец ещё не куплен — проверяем трофеи и запускаем вылупление
        if (trophyManager == null || eggHatchUI == null) return;

        if (trophyManager.currenTrophy < trophyPrice)
        {
            if (uiSoundPlayer != null)
                uiSoundPlayer.PlayError();
            return;
        }

        trophyManager.Take(trophyPrice);

        if (uiSoundPlayer != null)
            uiSoundPlayer.PlayBuySomeItem();

        SetStandMaterial(true);

        eggHatchUI.StartHatching(eggObjectInCamera, petID);
    }

    public void RefreshVisualState()
    {
        bool isUnlocked = petManager != null && petManager.IsPetUnlocked(petID);
        SetStandMaterial(isUnlocked);

        if (standPriceText != null)
        {
            standPriceText.text = FormatNumber(trophyPrice);
        }
    }

    private void SetStandMaterial(bool isBought)
    {
        if (buttonRenderer != null && notBoughtMaterial != null && boughtMaterial != null)
        {
            buttonRenderer.sharedMaterial = isBought ? boughtMaterial : notBoughtMaterial;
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
