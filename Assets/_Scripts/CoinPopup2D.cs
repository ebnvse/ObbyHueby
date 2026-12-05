using UnityEngine;
using TMPro;

[RequireComponent(typeof(CanvasGroup))]
public class CoinPopup2D : MonoBehaviour
{
    [Header("Ссылка на текст внутри префаба (найдётся сам, если оставить пустым)")]
    public TextMeshProUGUI amountText;

    [Header("Настройки цвета текста")]
    public Color coinTextColor = new Color(1f, 0.85f, 0.15f, 1f);

    [Header("Увеличенный разброс точки появления")]
    [Tooltip("Большое случайное смещение от точки спавна по X и Y в пикселях")]
    public Vector2 spawnOffsetRange = new Vector2(120f, 65f);

    [Header("Настройки дуги (подскок и падение)")]
    public bool randomizeSide = true;
    public float initialVelocityX = 240f;
    public float horizontalDrag = 60f;
    public float initialVelocityY = 340f;
    public float gravity = 650f;

    [Header("Исчезновение")]
    public float lifetime = 1.2f;
    public float fadeStartTime = 0.45f;

    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Vector2 velocity;
    private float timer;
    private float moveDirection = 1f;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();

        if (amountText == null)
            amountText = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void Setup(int coinAmount)
    {
        if (rectTransform != null)
        {
            float offsetX = Random.Range(-spawnOffsetRange.x, spawnOffsetRange.x);
            float offsetY = Random.Range(-spawnOffsetRange.y, spawnOffsetRange.y);
            rectTransform.anchoredPosition += new Vector2(offsetX, offsetY);
        }

        if (amountText != null)
        {
            amountText.text = $"+{coinAmount}";
            Color c = coinTextColor;
            c.a = 1f;
            amountText.color = c;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 1f;
        }

        moveDirection = (randomizeSide && Random.value < 0.5f) ? -1f : 1f;

        float randomSpeedX = Random.Range(initialVelocityX * 0.85f, initialVelocityX * 1.15f);
        velocity = new Vector2(randomSpeedX * moveDirection, initialVelocityY);
    }

    private void Update()
    {
        velocity.x -= horizontalDrag * moveDirection * Time.deltaTime;
        velocity.y -= gravity * Time.deltaTime;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition += velocity * Time.deltaTime;
        }

        timer += Time.deltaTime;
        if (timer >= fadeStartTime && canvasGroup != null)
        {
            float fadeProgress = (timer - fadeStartTime) / Mathf.Max(0.01f, (lifetime - fadeStartTime));
            canvasGroup.alpha = Mathf.Lerp(1f, 0f, fadeProgress);
        }

        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
