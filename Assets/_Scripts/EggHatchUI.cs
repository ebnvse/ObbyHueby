using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class EggHatchUI : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public PetManager petManager;
    public UISoundPlayer uiSoundPlayer;

    [Header("Объект яйца в камере по умолчанию (если в триггере не указан свой)")]
    [Tooltip("Перетащи сюда выключенный объект яйца, уже выставленный внутри камеры")]
    public GameObject defaultEggObjectInCamera;

    [Header("UI для перехвата кликов по экрану")]
    [Tooltip("Полноэкранная панель с Button, чтобы кликать в любом месте экрана")]
    public GameObject hatchPanelRoot;
    public Button fullScreenClickButton;

    [Header("Настройки кликов (1–3 клики)")]
    public int clicksRequired = 4;
    [Tooltip("Угол наклона яйца при клике (влево -> вправо -> влево)")]
    public float tiltAngle = 30f;
    [Tooltip("Насколько увеличивается яйцо при обычном ударе (1.25 = +25% к размеру)")]
    public float punchScale = 1.25f;
    [Tooltip("Длительность анимации удара и плавного возврата в норму")]
    public float animationDuration = 0.22f;

    [Header("Эффект тряски при обычных кликах (1–3)")]
    [Tooltip("Сила тряски позиции яйца при клике")]
    public float shakeIntensity = 0.08f;
    [Tooltip("Частота вибрации при тряске")]
    public float shakeFrequency = 45f;

    [Header("Звуки (индексы из SoundLibrary)")]
    [Tooltip("Индекс звука удара/треска яйца при кликах 1–3")]
    public int eggCrackSoundIndex = 10;
    [Tooltip("Индекс звука финального вылупления на 4-м клике")]
    public int eggHatchFinishSoundIndex = 11;

    private int currentClicks = 0;
    private bool isHatching = false;
    private bool isFinishing = false;
    private string pendingPetID;

    private GameObject activeEggObject;
    private Vector3 initialEggPosition;
    private Quaternion initialEggRotation;
    private Vector3 initialEggScale = Vector3.one;
    private Coroutine bounceCoroutine;

    public bool IsHatching => isHatching;

    private void Start()
    {
        if (petManager == null)
            petManager = FindFirstObjectByType<PetManager>(FindObjectsInactive.Include);

        if (uiSoundPlayer == null)
            uiSoundPlayer = FindFirstObjectByType<UISoundPlayer>(FindObjectsInactive.Include);

        if (fullScreenClickButton == null && hatchPanelRoot != null)
            fullScreenClickButton = hatchPanelRoot.GetComponent<Button>();

        if (fullScreenClickButton != null)
            fullScreenClickButton.onClick.AddListener(OnEggClicked);

        if (defaultEggObjectInCamera != null)
            defaultEggObjectInCamera.SetActive(false);

        if (hatchPanelRoot != null)
            hatchPanelRoot.SetActive(false);
    }

    public void StartHatching(GameObject customEggObjectInCamera, string petIDToUnlock)
    {
        if (isHatching) return;

        GameObject targetEgg = customEggObjectInCamera != null ? customEggObjectInCamera : defaultEggObjectInCamera;
        if (targetEgg == null)
        {
            Debug.LogWarning("[EggHatchUI] Не назначен объект яйца в камере!");
            return;
        }

        isHatching = true;
        isFinishing = false;
        currentClicks = 0;
        pendingPetID = petIDToUnlock;

        if (activeEggObject != null)
            activeEggObject.SetActive(false);

        activeEggObject = targetEgg;

        initialEggPosition = activeEggObject.transform.localPosition;
        initialEggRotation = activeEggObject.transform.localRotation;
        initialEggScale = activeEggObject.transform.localScale;

        activeEggObject.SetActive(true);

        if (hatchPanelRoot != null)
            hatchPanelRoot.SetActive(true);
    }

    private void OnEggClicked()
    {
        if (!isHatching || isFinishing) return;

        currentClicks++;

        // Финальный 4-й клик: звук 11, яйцо сразу пропадает, питомец открывается
        if (currentClicks >= clicksRequired)
        {
            isFinishing = true;

            if (uiSoundPlayer != null)
            {
                uiSoundPlayer.PlaySoundByIndex(eggHatchFinishSoundIndex);
            }

            if (bounceCoroutine != null)
            {
                StopCoroutine(bounceCoroutine);
                bounceCoroutine = null;
            }

            FinishHatchImmediately();
            return;
        }

        // Клики 1–3: звук 10 + наклон влево/вправо + прыжок + тряска
        if (uiSoundPlayer != null)
        {
            uiSoundPlayer.PlaySoundByIndex(eggCrackSoundIndex);
        }

        if (activeEggObject != null)
        {
            float directionSign = (currentClicks % 2 == 1) ? 1f : -1f;
            Quaternion targetTiltRotation = initialEggRotation * Quaternion.Euler(0f, 0f, tiltAngle * directionSign);

            if (bounceCoroutine != null)
                StopCoroutine(bounceCoroutine);

            bounceCoroutine = StartCoroutine(SmoothBounceTiltAndShakeRoutine(targetTiltRotation));
        }
    }

    private void FinishHatchImmediately()
    {
        if (petManager == null)
            petManager = FindFirstObjectByType<PetManager>(FindObjectsInactive.Include);

        if (petManager != null && !string.IsNullOrEmpty(pendingPetID))
        {
            petManager.UnlockAndEquipPet(pendingPetID);
        }

        if (activeEggObject != null)
        {
            activeEggObject.transform.localPosition = initialEggPosition;
            activeEggObject.transform.localRotation = initialEggRotation;
            activeEggObject.transform.localScale = initialEggScale;
            activeEggObject.SetActive(false);
            activeEggObject = null;
        }

        if (hatchPanelRoot != null)
            hatchPanelRoot.SetActive(false);

        isHatching = false;
        isFinishing = false;
        pendingPetID = null;
    }

    private IEnumerator SmoothBounceTiltAndShakeRoutine(Quaternion targetTiltRotation)
    {
        if (activeEggObject == null) yield break;

        Transform eggTr = activeEggObject.transform;
        Quaternion startRot = eggTr.localRotation;
        Vector3 startScale = eggTr.localScale;
        Vector3 peakScale = initialEggScale * punchScale;

        float totalDuration = Mathf.Max(0.08f, animationDuration);
        float halfDuration = totalDuration * 0.4f;
        float recoverDuration = totalDuration * 0.6f;
        float totalElapsed = 0f;

        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            if (activeEggObject == null) yield break;

            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            totalElapsed += dt;

            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / halfDuration));

            eggTr.localScale = Vector3.Lerp(startScale, peakScale, t);
            eggTr.localRotation = Quaternion.Slerp(startRot, targetTiltRotation, t);
            ApplyShakeOffset(eggTr, totalElapsed, totalDuration, shakeIntensity, shakeFrequency, true);

            yield return null;
        }

        elapsed = 0f;
        while (elapsed < recoverDuration)
        {
            if (activeEggObject == null) yield break;

            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            totalElapsed += dt;

            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / recoverDuration));

            eggTr.localScale = Vector3.Lerp(peakScale, initialEggScale, t);
            eggTr.localRotation = Quaternion.Slerp(targetTiltRotation, initialEggRotation, t);
            ApplyShakeOffset(eggTr, totalElapsed, totalDuration, shakeIntensity, shakeFrequency, true);

            yield return null;
        }

        if (activeEggObject != null)
        {
            eggTr.localPosition = initialEggPosition;
            eggTr.localRotation = initialEggRotation;
            eggTr.localScale = initialEggScale;
        }

        bounceCoroutine = null;
    }

    private void ApplyShakeOffset(Transform eggTr, float currentTime, float duration, float intensity, float frequency, bool dampOverTime)
    {
        if (intensity <= 0f) return;

        float damper = dampOverTime ? (1f - Mathf.Clamp01(currentTime / duration)) : 1f;
        float offsetX = Mathf.Sin(currentTime * frequency) * intensity * damper;
        float offsetY = Mathf.Cos(currentTime * frequency * 1.3f) * (intensity * 0.5f) * damper;

        eggTr.localPosition = initialEggPosition + new Vector3(offsetX, offsetY, 0f);
    }
}
