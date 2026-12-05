using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

public class AttackController : MonoBehaviour
{
    public PlayerStats playerStats;
    public ParryController parryController;
    public Money money;

    [Header("Награда монетами за убийство моба")]
    [Tooltip("Базовое количество монет на 1-м уровне игрока")]
    [SerializeField] private int baseCoinsReward = 10;
    [Tooltip("Сколько дополнительных монет даётся за каждый уровень игрока")]
    [SerializeField] private int coinsBonusPerPlayerLevel = 5;

    [Header("Звуки")]
    [Tooltip("Звук взмаха при начале атаки (AtackPlayer)")]
    [SerializeField] private SoundEvent attackSwingSound;
    [Tooltip("Звук попадания по врагу (PlayerTakeHit)")]
    [SerializeField] private SoundEvent attackHitSound;
    [SerializeField] private SoundEvent playerTakeSelfSoundAtack;
    [SerializeField] private SoundEvent playerTakeSelfSoundUlt;
    [SerializeField] private SoundEvent FlameSound;
    [Tooltip("ScriptableObject HealAbility: 0 - чтение, 1 - подтверждение, 2 - прибавление ХП")]
    [SerializeField] private SoundEvent healAbilitySound;

    [Header("Управление (Мышь и Клавиатура)")]
    [SerializeField] public bool allowMouseClickAttack = false;
    [SerializeField] public bool allowKeyboardAttack = true;
    [SerializeField] public Key keyboardAttackKey = Key.F;
    [SerializeField] public bool allowKeyboardAbility = true;
    [SerializeField] public Key keyboardAbilityKey = Key.Digit1;
    [Tooltip("Клавиша второй абилки (лечения) на ПК")]
    [SerializeField] public Key keyboardHealAbilityKey = Key.Digit2;

    [Header("Управление (Геймпад)")]
    [SerializeField] public bool allowGamepadAttack = true;
    [Tooltip("Кнопка геймпада для обычной атаки (Квадрат / X)")]
    [SerializeField] public GamepadButton gamepadAttackButton = GamepadButton.West;
    [Tooltip("Кнопка геймпада для первой абилки (Треугольник / Y)")]
    [SerializeField] public GamepadButton gamepadAbilityButton = GamepadButton.North;
    [Tooltip("Кнопка геймпада для второй абилки лечения (Кружок / B)")]
    [SerializeField] public GamepadButton gamepadHealAbilityButton = GamepadButton.East;

    public event System.Action OnAttackStarted;
    public event System.Action OnAbilityAttackStarted;
    public event System.Action OnHealAbilityStarted;
    public event System.Action OnHealConfirmStarted;
    public event System.Action<float> OnAbilityCooldownStarted;
    public event System.Action<float> OnHealAbilityCooldownStarted;

    private bool isAttacking;
    private bool isAbilityOnCooldown;
    private float abilityCooldownTimer;

    private bool isHealAbilityOnCooldown;
    private float healAbilityCooldownTimer;
    private bool isCastingHeal;
    private Coroutine currentHealCoroutine;

    private Coroutine currentAttackCoroutine;
    private Coroutine currentResetCoroutine;

    public bool IsAbilityOnCooldown => isAbilityOnCooldown;
    public float AbilityCooldownRemaining => Mathf.Max(0f, abilityCooldownTimer);
    public float AbilityCooldownProgress => abilityCooldown > 0f ? Mathf.Clamp01(1f - (abilityCooldownTimer / abilityCooldown)) : 1f;

    public bool IsHealAbilityOnCooldown => isHealAbilityOnCooldown;
    public float HealAbilityCooldownRemaining => Mathf.Max(0f, healAbilityCooldownTimer);
    public float HealAbilityCooldownProgress => healAbilityCooldown > 0f ? Mathf.Clamp01(1f - (healAbilityCooldownTimer / healAbilityCooldown)) : 1f;
    public bool IsCastingHeal => isCastingHeal;

    [Header("Настройки обычной атаки")]
    [SerializeField] private Transform rayOrigin;
    [SerializeField] private float maxDistance = 15f;
    [SerializeField] public float attackCooldown = 0.5f;
    [SerializeField] private float normalDamageDelay = 0.3f;
    [Range(2, 50)]
    [SerializeField] private int rayCount = 5;
    [SerializeField] private float spreadAngle = 45f;

    [Header("Настройки 1-й спец. атаки (360°)")]
    [SerializeField] public float abilityDamageMultiplier = 2f;
    [SerializeField] public float abilityCooldown = 5f;
    [SerializeField] private float abilityAnimationLock = 0.6f;
    [SerializeField] private float abilityDistance = 15f;
    [SerializeField] private float abilityDamageDelay = 0.3f;
    [Range(12, 72)]
    [SerializeField] private int abilityRayCount = 36;
    [SerializeField] private float abilitySpreadAngle = 360f;

    [Header("Эффект 1-й спец. атаки (VFX)")]
    [SerializeField] private GameObject abilityEffectPrefab;
    [SerializeField] private Transform abilityEffectSpawnPoint;
    [SerializeField] private bool attachEffectToPlayer = false;
    [SerializeField] private float abilityEffectDuration = 3f;

    [Header("Настройки 2-й абилки (Лечение 10% HP)")]
    [Range(0.01f, 1f)]
    [SerializeField] public float healPercent = 0.1f;
    [SerializeField] public float healAbilityCooldown = 2f;
    [Tooltip("Задержка между звуком чтения (0) и подтверждением заклинания (1)")]
    [SerializeField] public float delayBeforeConfirm = 1.0f;
    [Tooltip("Задержка после подтверждения (1) до звука исцеления (2) и восполнения ХП")]
    [SerializeField] public float delayAfterConfirmToHeal = 0.25f;
    [SerializeField] private GameObject healEffectPrefab;
    [SerializeField] private Transform healEffectSpawnPoint;
    [SerializeField] private bool attachHealEffectToPlayer = true;
    [SerializeField] private float healEffectDuration = 2f;
    [HideInInspector] public bool isAutoAttacking = false;


    private readonly HashSet<EnemyStats> hitEnemies = new HashSet<EnemyStats>();

    private void Start()
    {
        if (money == null)
        {
            money = FindFirstObjectByType<Money>();
        }
    }

    private void Update()
    {
        if (isAutoAttacking && !isAttacking && !isCastingHeal)
        {
            Attack();
        }
        if (isAbilityOnCooldown)
        {
            abilityCooldownTimer -= Time.deltaTime;
            if (abilityCooldownTimer <= 0f)
            {
                abilityCooldownTimer = 0f;
                isAbilityOnCooldown = false;
            }
        }

        if (isHealAbilityOnCooldown)
        {
            healAbilityCooldownTimer -= Time.deltaTime;
            if (healAbilityCooldownTimer <= 0f)
            {
                healAbilityCooldownTimer = 0f;
                isHealAbilityOnCooldown = false;
            }
        }

        if (playerStats != null && playerStats.isDead)
        {
            CancelHealCast();
            return;
        }

        if (allowMouseClickAttack && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (IsPointerOverUI())
                return;

            Attack();
        }

        if (Keyboard.current != null)
        {
            if (allowKeyboardAttack && keyboardAttackKey != Key.None && Keyboard.current[keyboardAttackKey].wasPressedThisFrame)
            {
                Attack();
            }

            if (allowKeyboardAbility && keyboardAbilityKey != Key.None)
            {
                bool abilityPressed = Keyboard.current[keyboardAbilityKey].wasPressedThisFrame ||
                                      (keyboardAbilityKey == Key.Digit1 && Keyboard.current.numpad1Key.wasPressedThisFrame);

                if (abilityPressed)
                {
                    AttackAbility();
                }
            }

            if (allowKeyboardAbility && keyboardHealAbilityKey != Key.None)
            {
                bool healPressed = Keyboard.current[keyboardHealAbilityKey].wasPressedThisFrame ||
                                   (keyboardHealAbilityKey == Key.Digit2 && Keyboard.current.numpad2Key.wasPressedThisFrame);

                if (healPressed)
                {
                    UseHealAbility();
                }
            }
        }

        if (allowGamepadAttack && Gamepad.current != null)
        {
            if (Gamepad.current[gamepadAttackButton].wasPressedThisFrame)
            {
                Attack();
            }
            else if (Gamepad.current[gamepadAbilityButton].wasPressedThisFrame)
            {
                AttackAbility();
            }
            else if (Gamepad.current[gamepadHealAbilityButton].wasPressedThisFrame)
            {
                UseHealAbility();
            }
        }
    }

    public void ClickMobileButtonAttack()
    {
        Attack();
    }

    public void ClickMobileButtonAbility()
    {
        AttackAbility();
    }

    public void ClickMobileButtonHealAbility()
    {
        UseHealAbility();
    }

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null)
            return false;

        if (EventSystem.current.IsPointerOverGameObject())
            return true;

        if (Touchscreen.current != null)
        {
            foreach (var touch in Touchscreen.current.touches)
            {
                if (touch.press.wasPressedThisFrame &&
                    EventSystem.current.IsPointerOverGameObject(touch.touchId.ReadValue()))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void Attack()
    {
        if (parryController != null && parryController.IsParrying) return;
        if (playerStats != null && playerStats.isDead) return;
        if (isAttacking) return;
        if (rayOrigin == null) return;

        CancelHealCast();

        isAttacking = true;
        OnAttackStarted?.Invoke();

        if (attackSwingSound != null)
        {
            attackSwingSound.Play(transform.position);
            if (playerTakeSelfSoundAtack != null) playerTakeSelfSoundAtack.Play(transform.position);
        }

        currentAttackCoroutine = StartCoroutine(NormalAttackRoutine());
        currentResetCoroutine = StartCoroutine(ResetAttackRoutine(attackCooldown));
    }

    private void AttackAbility()
    {
        if (parryController != null && parryController.IsParrying) return;
        if (playerStats != null && playerStats.isDead) return;
        if (isAbilityOnCooldown) return;
        if (rayOrigin == null) return;

        CancelHealCast();

        if (currentAttackCoroutine != null) StopCoroutine(currentAttackCoroutine);
        if (currentResetCoroutine != null) StopCoroutine(currentResetCoroutine);

        isAttacking = true;
        isAbilityOnCooldown = true;
        abilityCooldownTimer = abilityCooldown;

        OnAbilityAttackStarted?.Invoke();
        OnAbilityCooldownStarted?.Invoke(abilityCooldown);

        SpawnVFX(abilityEffectPrefab, abilityEffectSpawnPoint, attachEffectToPlayer, abilityEffectDuration);

        if (playerTakeSelfSoundUlt != null) playerTakeSelfSoundUlt.Play(transform.position);
        if (FlameSound != null) FlameSound.Play(transform.position);

        currentAttackCoroutine = StartCoroutine(AbilityAttackRoutine());
        currentResetCoroutine = StartCoroutine(ResetAttackRoutine(abilityAnimationLock));
    }

    public void UseHealAbility()
    {
        if (parryController != null && parryController.IsParrying) return;
        if (playerStats == null || playerStats.isDead) return;
        if (isHealAbilityOnCooldown || isCastingHeal) return;

        isHealAbilityOnCooldown = true;
        healAbilityCooldownTimer = healAbilityCooldown;
        isCastingHeal = true;

        OnHealAbilityStarted?.Invoke();
        OnHealAbilityCooldownStarted?.Invoke(healAbilityCooldown);

        if (currentHealCoroutine != null)
        {
            StopCoroutine(currentHealCoroutine);
        }
        currentHealCoroutine = StartCoroutine(HealAbilityRoutine());
    }

    public void CancelHealCast()
    {
        if (!isCastingHeal) return;

        isCastingHeal = false;
        if (currentHealCoroutine != null)
        {
            StopCoroutine(currentHealCoroutine);
            currentHealCoroutine = null;
        }
    }

    private IEnumerator HealAbilityRoutine()
    {
        if (healAbilitySound != null)
        {
            healAbilitySound.PlayClipByIndex(0, transform.position);
        }

        if (delayBeforeConfirm > 0f)
        {
            yield return new WaitForSeconds(delayBeforeConfirm);
        }

        if (playerStats == null || playerStats.isDead)
        {
            isCastingHeal = false;
            yield break;
        }

        OnHealConfirmStarted?.Invoke();

        if (healAbilitySound != null)
        {
            healAbilitySound.PlayClipByIndex(1, transform.position);
        }

        if (delayAfterConfirmToHeal > 0f)
        {
            yield return new WaitForSeconds(delayAfterConfirmToHeal);
        }

        if (playerStats == null || playerStats.isDead)
        {
            isCastingHeal = false;
            yield break;
        }

        if (healAbilitySound != null)
        {
            healAbilitySound.PlayClipByIndex(2, transform.position);
        }

        playerStats.HealPercent(healPercent);
        SpawnVFX(healEffectPrefab, healEffectSpawnPoint, attachHealEffectToPlayer, healEffectDuration);

        isCastingHeal = false;
        currentHealCoroutine = null;
    }

    private void SpawnVFX(GameObject prefab, Transform customSpawnPoint, bool attachToPlayer, float duration)
    {
        if (prefab == null) return;

        Transform spawnTransform = customSpawnPoint != null ? customSpawnPoint : transform;
        GameObject effectInstance = Instantiate(prefab, spawnTransform.position, spawnTransform.rotation);

        if (attachToPlayer)
        {
            effectInstance.transform.SetParent(spawnTransform);
        }

        if (duration > 0f)
        {
            Destroy(effectInstance, duration);
        }
    }

    private IEnumerator ResetAttackRoutine(float cooldown)
    {
        yield return new WaitForSeconds(cooldown);
        isAttacking = false;
    }

    private IEnumerator NormalAttackRoutine()
    {
        yield return new WaitForSeconds(normalDamageDelay);
        ExecuteRayCastDamage(rayCount, spreadAngle, maxDistance, 1f, true);
    }

    private IEnumerator AbilityAttackRoutine()
    {
        yield return new WaitForSeconds(abilityDamageDelay);
        ExecuteRayCastDamage(abilityRayCount, abilitySpreadAngle, abilityDistance, abilityDamageMultiplier, false);
    }

    private void ExecuteRayCastDamage(int rays, float angleSpread, float distance, float damageMultiplier, bool canCrit)
    {
        if (playerStats != null && playerStats.isDead)
            return;

        hitEnemies.Clear();

        int count = Mathf.Max(2, rays);
        float startAngle = -angleSpread * 0.5f;
        float angleStep = (angleSpread >= 360f) ? (360f / count) : (angleSpread / (count - 1));

        float critChance = canCrit ? playerStats.Critical_Chance : 0f;

        for (int i = 0; i < count; i++)
        {
            float angle = startAngle + angleStep * i;
            Vector3 direction = Quaternion.AngleAxis(angle, rayOrigin.up) * rayOrigin.forward;

            if (Physics.Raycast(rayOrigin.position, direction, out RaycastHit hit, distance))
            {
                Debug.DrawLine(rayOrigin.position, hit.point, Color.red, 1f);

                EnemyStats enemyStats = hit.collider.GetComponentInParent<EnemyStats>();

                if (enemyStats != null && !enemyStats.isDead && hitEnemies.Add(enemyStats))
                {
                    int finalDamage = playerStats.CalculationAtackDamagePlayer(
                        enemyStats.Def_Enemy,
                        playerStats.AtkDmg_Player,
                        critChance,
                        playerStats.Critical_Chance_multiplier,
                        damageMultiplier
                    );

                    enemyStats.TakeDamage(finalDamage);

                    if (enemyStats.isDead)
                    {
                        playerStats.AddExpToPlayer();

                        if (money != null)
                        {
                            int playerLvl = Mathf.Max(1, playerStats.currentLevelPlayer);
                            int coinsToGive = Mathf.Max(1, baseCoinsReward + (playerLvl - 1) * coinsBonusPerPlayerLevel);
                            money.AddMoney(coinsToGive);
                        }
                    }

                    if (attackHitSound != null)
                    {
                        attackHitSound.Play(hit.point);
                    }
                }
            }
            else
            {
                Debug.DrawRay(rayOrigin.position, direction * distance, Color.red, 1f);
            }
        }
    }
}