using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EnemyStats : MonoBehaviour
{
    [Header("Уровень")]
    public int EnemyLevel = 1;

    [Header("Здоровье врага")]
    public int maxHealth = 100;
    public int currentHealth;
    public bool isDead;
    public TextMeshProUGUI textEnemyLevel;

    [Header("UI Здоровья врага")]
    [Tooltip("Родительский объект всей полоски ХП (Canvas или фон), который прячется до первого удара")]
    public GameObject healthBarObject; 
    public Image healthFillImage;        // Image с типом Filled над головой врага
    public TextMeshProUGUI healthText;   // Текст здоровья врага

    [Header("Характеристики врага")]
    public int AtkDmg_Enemy = 15;
    public int Def_Enemy = 5;
    public int AtkSpped_Enemy = 1;
    public int Speed_Enemy = 5;

    [Header("Звуки врага")]
    public AudioSource audioSource;        // Найдется сам, если висит на враге
    public AudioClip[] enemyHurtSounds;    // Звуки получения урона врагом
    public AudioClip[] enemyDeathSounds;   // Звуки смерти врага

    public int placeIndexEnemy;

    private Enemy enemyAI;
    private bool isInitializedBySpawner = false;

    private void Awake()
    {
        enemyAI = GetComponentInParent<Enemy>();

        if (audioSource == null)
        {
            audioSource = GetComponentInChildren<AudioSource>();
        }
    }

    private void Start()
    {
        // Если враг не был настроен спавнером (например, стоит вручную на сцене)
        if (!isInitializedBySpawner)
        {
            currentHealth = maxHealth;
            UpdateHealthUI();
            UpdateLevelText();
        }

        if (healthBarObject != null)
        {
            healthBarObject.SetActive(true);
        }
    }

    // Вызывается из Spawner сразу после создания врага
    public void SetupStatsForStage(int stageIndex, bool useMultiplier, float hpMult, float dmgMult, int hpStep, int dmgStep)
    {
        isInitializedBySpawner = true;
        placeIndexEnemy = stageIndex;
        EnemyLevel = stageIndex + 1;

        if (stageIndex > 0)
        {
            if (useMultiplier)
            {
                maxHealth = Mathf.RoundToInt(maxHealth * Mathf.Pow(hpMult, stageIndex));
                AtkDmg_Enemy = Mathf.RoundToInt(AtkDmg_Enemy * Mathf.Pow(dmgMult, stageIndex));
            }
            else
            {
                maxHealth += stageIndex * hpStep;
                AtkDmg_Enemy += stageIndex * dmgStep;
            }
        }

        currentHealth = maxHealth;
        UpdateHealthUI();
        UpdateLevelText();
    }

    public void UpdateLevelText()
    {
        if (textEnemyLevel == null) return;

        textEnemyLevel.gameObject.SetActive(true);
        textEnemyLevel.text = $"Уровень {EnemyLevel}";
    }

    public int CalculationAtackDamageEnemy(int Enemy_Atack, int Player_Def)
    {
        float safeDef = Mathf.Max(0f, Player_Def);
        // При 100 защиты урон режется на 50%, при 300 — на 75% и т.д.
        float damageMultiplier = 100f / (100f + safeDef);
        int finalDamage = Mathf.RoundToInt(Enemy_Atack * damageMultiplier);

        return Mathf.Max(1, finalDamage);
    }



    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);

        if (healthBarObject != null && !healthBarObject.activeSelf)
        {
            healthBarObject.SetActive(true);
        }

        UpdateHealthUI();

        if (enemyAI != null)
        {
            enemyAI.OnTakeDamage();
        }

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            PlayHurtSound();
        }
    }

    private void PlayHurtSound()
    {
        if (enemyHurtSounds != null && enemyHurtSounds.Length > 0)
        {
            AudioClip clip = enemyHurtSounds[Random.Range(0, enemyHurtSounds.Length)];

            if (audioSource != null)
            {
                audioSource.PlayOneShot(clip);
            }
            else
            {
                AudioSource.PlayClipAtPoint(clip, transform.position);
            }
        }
    }

    public void UpdateHealthUI()
    {
        if (healthFillImage != null)
        {
            healthFillImage.fillAmount = (float)currentHealth / maxHealth;
        }

        if (healthText != null)
        {
            healthText.text = $"{FormatNumber(currentHealth)} / {FormatNumber(maxHealth)}";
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

    private void Die()
    {
        isDead = true;

        if (enemyDeathSounds != null && enemyDeathSounds.Length > 0)
        {
            AudioClip clip = enemyDeathSounds[Random.Range(0, enemyDeathSounds.Length)];
            AudioSource.PlayClipAtPoint(clip, transform.position);
        }

        Destroy(gameObject);
    }
}
