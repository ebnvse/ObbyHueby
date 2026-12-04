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
    [Tooltip("Уникальный ID питомца (должен совпадать с ID в PetManager)")]
    public string petID = "pet_1";
    [Tooltip("Цена яйца в трофеях")]
    public int trophyPrice = 10;
    [Tooltip("Спрайт этого яйца для UI-окна")]
    public Sprite eggUiSprite;

    [Header("3D-текст цены на стенде (необязательно)")]
    public TextMeshProUGUI standPriceText;

    [Header("Материалы кнопки/стенда (Не куплен -> Куплен)")]
    public Renderer customButtonRenderer;
    public Material notBoughtMaterial;
    public Material boughtMaterial;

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
        YG2.onGetSDKData += UpdateStandUI;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= UpdateStandUI;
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

        UpdateStandUI();
    }

    private void OnValidate()
    {
        UpdateStandUI();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || isPlayerInside) return;
        isPlayerInside = true;

        HandleTriggerEnter();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        isPlayerInside = false;
    }

    private void HandleTriggerEnter()
    {
        if (petManager == null || eggHatchUI == null) return;
        if (eggHatchUI.IsHatching) return;

        // 1. Если питомец уже куплен ранее
        if (petManager.IsPetUnlocked(petID))
        {
            // Если он ещё не в слоте — бесплатно надеваем его (с ротацией 1 -> 2 -> 3 -> 1)
            if (!petManager.IsPetEquipped(petID))
            {
                petManager.EquipPet(petID);

                if (uiSoundPlayer != null)
                    uiSoundPlayer.PlayPickUpSwordSounds();
            }

            UpdateStandUI();
            return;
        }

        // 2. Если питомец ещё не куплен — проверяем трофеи
        if (trophyManager == null) return;

        if (trophyManager.currenTrophy < trophyPrice)
        {
            if (uiSoundPlayer != null)
                uiSoundPlayer.PlayError();
            return;
        }

        // Списываем трофеи
        trophyManager.Take(trophyPrice);

        // Звук покупки
        if (uiSoundPlayer != null)
            uiSoundPlayer.PlayBuySomeItem();

        // Запускаем 5 кликов по яйцу, после которых питомец сохранится, наденется и стенд перекрасится
        eggHatchUI.StartHatching(eggUiSprite, petID, UpdateStandUI);
    }

    public void UpdateStandUI()
    {
        bool isUnlocked = petManager != null && petManager.IsPetUnlocked(petID);

        if (standPriceText != null)
        {
            standPriceText.text = FormatNumber(trophyPrice);
        }

        if (buttonRenderer != null && notBoughtMaterial != null && boughtMaterial != null)
        {
            buttonRenderer.sharedMaterial = isUnlocked ? boughtMaterial : notBoughtMaterial;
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