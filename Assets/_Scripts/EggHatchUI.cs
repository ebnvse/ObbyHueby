using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class EggHatchUI : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public PetManager petManager;
    public UISoundPlayer uiSoundPlayer;

    [Header("Элементы UI")]
    public GameObject hatchPanelRoot;
    public Image eggImage;
    public Button eggClickButton;

    [Header("Настройки 5 кликов и анимации")]
    public int clicksRequired = 5;
    public float tiltAngle = 30f;
    public float punchScale = 0.85f;
    public float scaleRecoverDuration = 0.15f;
    public float finishDelay = 0.35f;

    [Header("Звуки (индексы из SoundLibrary)")]
    public int eggCrackSoundIndex = 10;

    private int currentClicks = 0;
    private bool isHatching = false;
    private bool isFinishing = false;
    private string pendingPetID = string.Empty;
    private System.Action onHatchCompletedCallback;
    private Coroutine scaleCoroutine;
    private Vector3 initialEggScale = Vector3.one;

    public bool IsHatching => isHatching;

    private void Awake()
    {
        if (eggImage != null)
        {
            initialEggScale = eggImage.rectTransform.localScale;

            if (eggClickButton == null)
                eggClickButton = eggImage.GetComponent<Button>();
        }
    }

    private void Start()
    {
        if (petManager == null)
            petManager = FindFirstObjectByType<PetManager>(FindObjectsInactive.Include);

        if (uiSoundPlayer == null)
            uiSoundPlayer = FindFirstObjectByType<UISoundPlayer>(FindObjectsInactive.Include);

        if (eggClickButton != null)
            eggClickButton.onClick.AddListener(OnEggClicked);

        if (hatchPanelRoot != null)
            hatchPanelRoot.SetActive(false);
    }

    public void StartHatching(Sprite customEggSprite, string petID, System.Action onCompleted = null)
    {
        if (isHatching || string.IsNullOrEmpty(petID)) return;

        isHatching = true;
        isFinishing = false;
        currentClicks = 0;
        pendingPetID = petID;
        onHatchCompletedCallback = onCompleted;

        if (eggImage != null)
        {
            if (customEggSprite != null)
                eggImage.sprite = customEggSprite;

            eggImage.rectTransform.localRotation = Quaternion.identity;
            eggImage.rectTransform.localScale = initialEggScale;
        }

        if (hatchPanelRoot != null)
            hatchPanelRoot.SetActive(true);
    }

    private void OnEggClicked()
    {
        if (!isHatching || isFinishing) return;

        currentClicks++;

        if (uiSoundPlayer != null)
        {
            uiSoundPlayer.PlaySoundByIndex(eggCrackSoundIndex);
        }

        if (eggImage != null)
        {
            float randomSign = Random.value < 0.5f ? -1f : 1f;
            eggImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, tiltAngle * randomSign);

            if (scaleCoroutine != null)
                StopCoroutine(scaleCoroutine);

            scaleCoroutine = StartCoroutine(PunchScaleRoutine());
        }

        if (currentClicks >= clicksRequired)
        {
            isFinishing = true;
            StartCoroutine(FinishHatchRoutine());
        }
    }

    private IEnumerator PunchScaleRoutine()
    {
        if (eggImage == null) yield break;

        RectTransform rt = eggImage.rectTransform;
        Vector3 targetSmallScale = initialEggScale * punchScale;
        rt.localScale = targetSmallScale;

        float elapsed = 0f;
        float duration = Mathf.Max(0.05f, scaleRecoverDuration);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            rt.localScale = Vector3.Lerp(targetSmallScale, initialEggScale, t);
            yield return null;
        }

        rt.localScale = initialEggScale;
        scaleCoroutine = null;
    }

    private IEnumerator FinishHatchRoutine()
    {
        yield return new WaitForSecondsRealtime(finishDelay);

        if (petManager != null && !string.IsNullOrEmpty(pendingPetID))
        {
            petManager.UnlockAndEquipPet(pendingPetID);
        }

        if (eggImage != null)
        {
            eggImage.rectTransform.localRotation = Quaternion.identity;
            eggImage.rectTransform.localScale = initialEggScale;
        }

        if (hatchPanelRoot != null)
            hatchPanelRoot.SetActive(false);

        onHatchCompletedCallback?.Invoke();

        isHatching = false;
        isFinishing = false;
        pendingPetID = string.Empty;
        onHatchCompletedCallback = null;
    }
}