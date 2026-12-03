using UnityEngine;
using TMPro;

public class DamagePopup2D : MonoBehaviour
{
    [Header("Настройки цветов")]
    public Color normalDamageColor = Color.white;
    public Color critDamageColor = Color.red;

    [Header("Разброс точки появления")]
    [Tooltip("Максимальное случайное смещение от точки спавна по X и Y в пикселях")]
    public Vector2 spawnOffsetRange = new Vector2(45f, 25f);

    [Header("Настройки дуги (подскок и падение)")]
    [Tooltip("Если включено — текст случайно летит либо вправо, либо влево")]
    public bool randomizeSide = true;
    public float initialVelocityX = 180f;     // Начальный рывок в сторону
    public float horizontalDrag = 50f;        // Сила торможения по горизонтали при падении
    public float initialVelocityY = 300f;     // Начальный подскок вверх
    public float gravity = 650f;              // Сила падения вниз
    public float critScaleMultiplier = 1.35f; // Увеличение размера при крите

    [Header("Исчезновение")]
    public float lifetime = 1.1f;             // Сколько секунд живет текст
    public float fadeStartTime = 0.4f;        // Когда начинает плавно исчезать

    private TextMeshProUGUI textMesh;
    private RectTransform rectTransform;
    private Vector2 velocity;
    private float timer;
    private float moveDirection = 1f; // 1 = вправо, -1 = влево

    private void Awake()
    {
        textMesh = GetComponentInChildren<TextMeshProUGUI>();
        rectTransform = GetComponent<RectTransform>();
    }

    public void Setup(int damageAmount, bool isCrit)
    {
        if (textMesh == null) return;

        // 1. Добавляем случайное смещение от заданной точки спавна
        if (rectTransform != null)
        {
            float offsetX = Random.Range(-spawnOffsetRange.x, spawnOffsetRange.x);
            float offsetY = Random.Range(-spawnOffsetRange.y, spawnOffsetRange.y);
            rectTransform.anchoredPosition += new Vector2(offsetX, offsetY);
        }

        textMesh.text = damageAmount.ToString();

        // Берем выбранный цвет и принудительно делаем его 100% непрозрачным
        Color chosenColor = isCrit ? critDamageColor : normalDamageColor;
        chosenColor.a = 1f;
        textMesh.color = chosenColor;
        textMesh.alpha = 1f;

        if (isCrit && rectTransform != null)
        {
            rectTransform.localScale *= critScaleMultiplier;
        }

        // 2. Выбираем сторону полета: вправо (1) или влево (-1)
        moveDirection = (randomizeSide && Random.value < 0.5f) ? -1f : 1f;

        // Небольшой разброс скорости, чтобы цифры не накладывались друг на друга
        float randomSpeedX = Random.Range(initialVelocityX * 0.85f, initialVelocityX * 1.15f);
        velocity = new Vector2(randomSpeedX * moveDirection, initialVelocityY);
    }

    private void Update()
    {
        // 1. Движение по дуге в выбранную сторону (вправо или влево)
        velocity.x -= horizontalDrag * moveDirection * Time.deltaTime;
        velocity.y -= gravity * Time.deltaTime;

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition += velocity * Time.deltaTime;
        }

        // 2. Плавное выцветание (меняем только Alpha, не трогая сам цвет RGB)
        timer += Time.deltaTime;
        if (timer >= fadeStartTime && textMesh != null)
        {
            float fadeProgress = (timer - fadeStartTime) / (lifetime - fadeStartTime);
            textMesh.alpha = Mathf.Lerp(1f, 0f, fadeProgress);
        }

        // 3. Удаление объекта
        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
