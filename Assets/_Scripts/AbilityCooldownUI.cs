using UnityEngine;
using UnityEngine.UI;

public class AbilityCooldownUI : MonoBehaviour
{
    public enum AbilitySlot
    {
        FirstAttackAbility,
        SecondHealAbility
    }

    [Header("Ссылки")]
    public AttackController attackController;
    public Image cooldownImage;

    [Header("Какую абилку отслеживать")]
    public AbilitySlot abilitySlot = AbilitySlot.FirstAttackAbility;

    private void Awake()
    {
        if (cooldownImage == null)
        {
            cooldownImage = GetComponent<Image>();
        }
    }

    private void Update()
    {
        if (attackController == null || cooldownImage == null)
            return;

        if (abilitySlot == AbilitySlot.FirstAttackAbility)
        {
            cooldownImage.fillAmount = attackController.AbilityCooldownProgress;
        }
        else
        {
            cooldownImage.fillAmount = attackController.HealAbilityCooldownProgress;
        }
    }
}