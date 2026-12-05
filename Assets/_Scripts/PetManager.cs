using System;
using System.Collections.Generic;
using UnityEngine;
using YG;

public class PetManager : MonoBehaviour
{
    [Serializable]
    public class PetEntry
    {
        public string petID;
        public GameObject petModel;

        [Header("Бонусы питомца (в %)")]
        public float speedPercent = 0f;
        public float attackDamagePercent = 0f;
        public float defensePercent = 0f;
        public float critChancePercent = 0f;
        public float attackSpeedPercent = 0f;
    }

    [Header("Ссылки")]
    public PlayerStats playerStats;

    [Header("Точки позиционирования (ровно 3 слота вокруг игрока)")]
    public Transform[] petSlots = new Transform[3];

    [Header("Список всех питомцев в игре")]
    public List<PetEntry> allPets = new List<PetEntry>();

    [Header("Текущие активные бонусы от питомцев (как в BuffManager)")]
    public int activePetBonusAtk = 0;
    public int activePetBonusDef = 0;
    public float activePetBonusAtkSpeed = 0f;
    public float activePetBonusSpeed = 0f;
    public float activePetBonusCrit = 0f;

    private readonly Dictionary<string, PetEntry> petLookup = new Dictionary<string, PetEntry>();
    private readonly string[] activeSlotPets = new string[3];
    private int nextSlotToReplace = 0;

    private void Awake()
    {
        BuildLookup();
    }

    private void OnEnable()
    {
        YG2.onGetSDKData += LoadPets;
        SaveToYandex.OnLoadStats += OnPlayerStatsLoaded;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= LoadPets;
        SaveToYandex.OnLoadStats -= OnPlayerStatsLoaded;
    }

    private void Start()
    {
        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (YG2.isSDKEnabled || Application.isEditor || Application.platform != RuntimePlatform.WebGLPlayer)
        {
            LoadPets();
        }
    }

    public void OnPlayerStatsLoaded()
    {
        activePetBonusAtk = 0;
        activePetBonusDef = 0;
        activePetBonusAtkSpeed = 0f;
        activePetBonusSpeed = 0f;
        activePetBonusCrit = 0f;

        ApplyPetBonuses();
    }

    private int RoundHalfUp(float value)
    {
        return Mathf.FloorToInt(value + 0.5f);
    }

    public void RecalculateOnlyPetAttack()
    {
        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (playerStats == null) return;

        float totalAtkPct = 0f;
        for (int i = 0; i < 3; i++)
        {
            string id = activeSlotPets[i];
            if (string.IsNullOrEmpty(id)) continue;

            if (petLookup.TryGetValue(id, out PetEntry entry))
            {
                totalAtkPct += entry.attackDamagePercent;
            }
        }

        int baseAtk = Mathf.Max(1, playerStats.AtkDmg_Player - (playerStats.buffManager != null ? playerStats.buffManager.activeBonusAtk : 0));
        activePetBonusAtk = totalAtkPct > 0f ? RoundHalfUp(baseAtk * (totalAtkPct / 100f)) : 0;

        playerStats.AtkDmg_Player += activePetBonusAtk;
        playerStats.UpdatePlayerStatsUI();
    }

    private void BuildLookup()
    {
        petLookup.Clear();
        for (int i = 0; i < allPets.Count; i++)
        {
            if (allPets[i] != null && !string.IsNullOrEmpty(allPets[i].petID))
            {
                petLookup[allPets[i].petID] = allPets[i];
            }
        }
    }

    public void LoadPets()
    {
        BuildLookup();

        if (YG2.saves.unlockedPets == null)
            YG2.saves.unlockedPets = new List<string>();

        if (YG2.saves.equippedPets == null)
            YG2.saves.equippedPets = new List<string>();

        nextSlotToReplace = Mathf.Clamp(YG2.saves.petRotationIndex, 0, 2);

        foreach (var kvp in petLookup)
        {
            if (kvp.Value != null && kvp.Value.petModel != null)
                kvp.Value.petModel.SetActive(false);
        }

        for (int i = 0; i < 3; i++)
        {
            activeSlotPets[i] = string.Empty;
        }

        int count = Mathf.Min(3, YG2.saves.equippedPets.Count);
        for (int i = 0; i < count; i++)
        {
            string id = YG2.saves.equippedPets[i];
            if (!string.IsNullOrEmpty(id))
            {
                PlacePetInSlot(id, i);
            }
        }

        if (playerStats != null && playerStats.HasLoadedProgress)
        {
            ApplyPetBonuses();
        }
    }

    public bool IsPetUnlocked(string petID)
    {
        if (string.IsNullOrEmpty(petID) || YG2.saves.unlockedPets == null) return false;
        return YG2.saves.unlockedPets.Contains(petID);
    }

    public bool IsPetEquipped(string petID)
    {
        if (string.IsNullOrEmpty(petID)) return false;
        for (int i = 0; i < 3; i++)
        {
            if (activeSlotPets[i] == petID) return true;
        }
        return false;
    }

    public void UnlockAndEquipPet(string petID)
    {
        if (string.IsNullOrEmpty(petID)) return;

        if (YG2.saves.unlockedPets == null)
            YG2.saves.unlockedPets = new List<string>();

        if (!YG2.saves.unlockedPets.Contains(petID))
        {
            YG2.saves.unlockedPets.Add(petID);
        }

        EquipPet(petID);
    }

    public void EquipPet(string petID)
    {
        if (string.IsNullOrEmpty(petID)) return;
        if (IsPetEquipped(petID)) return;

        int targetSlot = -1;
        for (int i = 0; i < 3; i++)
        {
            if (string.IsNullOrEmpty(activeSlotPets[i]))
            {
                targetSlot = i;
                break;
            }
        }

        if (targetSlot == -1)
        {
            targetSlot = nextSlotToReplace;
            string oldPetID = activeSlotPets[targetSlot];

            if (!string.IsNullOrEmpty(oldPetID) && petLookup.TryGetValue(oldPetID, out PetEntry oldEntry) && oldEntry.petModel != null)
            {
                oldEntry.petModel.SetActive(false);
            }

            nextSlotToReplace = (nextSlotToReplace + 1) % 3;
        }

        PlacePetInSlot(petID, targetSlot);
        ApplyPetBonuses();
        SavePets();
    }

    private void PlacePetInSlot(string petID, int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= 3) return;

        activeSlotPets[slotIndex] = petID;

        if (petLookup.TryGetValue(petID, out PetEntry entry) && entry.petModel != null)
        {
            if (petSlots != null && slotIndex < petSlots.Length && petSlots[slotIndex] != null)
            {
                entry.petModel.transform.SetPositionAndRotation(
                    petSlots[slotIndex].position,
                    petSlots[slotIndex].rotation
                );
            }

            entry.petModel.SetActive(true);
        }
    }

    public void ApplyPetBonuses()
    {
        if (playerStats == null)
            playerStats = FindFirstObjectByType<PlayerStats>();

        if (playerStats == null) return;

        playerStats.AtkDmg_Player -= activePetBonusAtk;
        playerStats.Def_Player -= activePetBonusDef;
        playerStats.AtkSpped_Player -= activePetBonusAtkSpeed;
        playerStats.Speed_Player -= activePetBonusSpeed;
        playerStats.Critical_Chance -= activePetBonusCrit;

        if (playerStats.playerController != null)
            playerStats.playerController.runSpeed -= activePetBonusSpeed;

        float totalSpeedPct = 0f;
        float totalAtkPct = 0f;
        float totalDefPct = 0f;
        float totalCritPct = 0f;
        float totalAtkSpeedPct = 0f;

        for (int i = 0; i < 3; i++)
        {
            string id = activeSlotPets[i];
            if (string.IsNullOrEmpty(id)) continue;

            if (petLookup.TryGetValue(id, out PetEntry entry))
            {
                totalSpeedPct += entry.speedPercent;
                totalAtkPct += entry.attackDamagePercent;
                totalDefPct += entry.defensePercent;
                totalCritPct += entry.critChancePercent;
                totalAtkSpeedPct += entry.attackSpeedPercent;
            }
        }

        int baseAtk = Mathf.Max(1, playerStats.AtkDmg_Player - (playerStats.buffManager != null ? playerStats.buffManager.activeBonusAtk : 0));
        int baseDef = Mathf.Max(0, playerStats.Def_Player - (playerStats.buffManager != null ? playerStats.buffManager.activeBonusDef : 0));
        float baseAtkSpeed = Mathf.Max(0.01f, playerStats.AtkSpped_Player - (playerStats.buffManager != null ? playerStats.buffManager.activeBonusAtkSpeed : 0f));
        float baseSpeed = Mathf.Max(0.01f, playerStats.Speed_Player - (playerStats.buffManager != null ? playerStats.buffManager.activeBonusSpeed : 0f));
        float baseCrit = Mathf.Clamp01(playerStats.Critical_Chance);

        activePetBonusAtk = totalAtkPct > 0f ? RoundHalfUp(baseAtk * (totalAtkPct / 100f)) : 0;
        activePetBonusDef = totalDefPct > 0f ? RoundHalfUp(baseDef * (totalDefPct / 100f)) : 0;
        activePetBonusAtkSpeed = totalAtkSpeedPct > 0f ? baseAtkSpeed * (totalAtkSpeedPct / 100f) : 0f;
        activePetBonusSpeed = totalSpeedPct > 0f ? baseSpeed * (totalSpeedPct / 100f) : 0f;
        activePetBonusCrit = totalCritPct > 0f ? baseCrit * (totalCritPct / 100f) : 0f;

        playerStats.AtkDmg_Player += activePetBonusAtk;
        playerStats.Def_Player += activePetBonusDef;
        playerStats.AtkSpped_Player += activePetBonusAtkSpeed;
        playerStats.Speed_Player += activePetBonusSpeed;
        playerStats.Critical_Chance = Mathf.Clamp01(playerStats.Critical_Chance + activePetBonusCrit);

        if (playerStats.playerController != null)
            playerStats.playerController.runSpeed += activePetBonusSpeed;

        playerStats.ApplyAttackSpeed();
        playerStats.UpdatePlayerStatsUI();
    }

    private void SavePets()
    {
        if (YG2.saves.equippedPets == null)
            YG2.saves.equippedPets = new List<string>();

        YG2.saves.equippedPets.Clear();
        for (int i = 0; i < 3; i++)
        {
            YG2.saves.equippedPets.Add(activeSlotPets[i] ?? string.Empty);
        }

        YG2.saves.petRotationIndex = nextSlotToReplace;
        SaveToYandex.RequestCloudSave();
    }
    public void UnequipAllPets()
    {
        for (int i = 0; i < 3; i++)
        {
            string id = activeSlotPets[i];
            if (!string.IsNullOrEmpty(id) && petLookup.TryGetValue(id, out PetEntry entry) && entry.petModel != null)
            {
                entry.petModel.SetActive(false);
            }

            activeSlotPets[i] = string.Empty;
        }

        nextSlotToReplace = 0;
        ApplyPetBonuses();
        SavePets();
    }

}