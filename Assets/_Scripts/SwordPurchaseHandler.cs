using System;
using System.Collections.Generic;
using UnityEngine;
using YG;
using YG.Utils.Pay;

public class SwordPurchaseHandler : MonoBehaviour
{
    [Serializable]
    public class SwordSlot
    {
        public string productID;
        public string trophySaveID;
        public int trophyPrice;

        public GameObject swordModel;
        public GameObject auraObject;
        public Material auraMaterial;
        public int swordDamage;
    }

    [Header("Список всех мечей игрока")]
    public SwordSlot[] swords;
    public PlayerStats playerStats;
    public Sharpening sharpening;

    private void OnEnable()
    {
        YG2.onPurchaseSuccess += OnPurchaseSuccess;
        YG2.onGetSDKData += LoadAndEquipSavedSword;
    }

    private void OnDisable()
    {
        YG2.onPurchaseSuccess -= OnPurchaseSuccess;
        YG2.onGetSDKData -= LoadAndEquipSavedSword;
    }

    private void Start()
    {
        if (YG2.isSDKEnabled || Application.isEditor || Application.platform != RuntimePlatform.WebGLPlayer)
        {
            LoadAndEquipSavedSword();
        }
    }

    public string GetSwordSaveKey(int index)
    {
        if (swords == null || index < 0 || index >= swords.Length) return string.Empty;
        if (!string.IsNullOrEmpty(swords[index].productID)) return swords[index].productID;
        if (!string.IsNullOrEmpty(swords[index].trophySaveID)) return swords[index].trophySaveID;
        return $"sword_index_{index}";
    }

    public bool IsSwordOwned(int index)
    {
        if (swords == null || index < 0 || index >= swords.Length) return false;
        if (index == 0) return true;

        string key = GetSwordSaveKey(index);
        return YG2.saves.boughtSwordsIDs != null && YG2.saves.boughtSwordsIDs.Contains(key);
    }

    public bool IsSwordEquipped(int index)
    {
        return YG2.saves.equippedSwordIndex_Model == index;
    }

    public int GetSwordSharpeningLevel(int index)
    {
        if (YG2.saves.swordSharpeningLevels == null)
            YG2.saves.swordSharpeningLevels = new List<int>();

        while (YG2.saves.swordSharpeningLevels.Count <= index)
        {
            YG2.saves.swordSharpeningLevels.Add(0);
        }

        return Mathf.Max(0, YG2.saves.swordSharpeningLevels[index]);
    }

    public void UnlockAndEquipTrophySword(int index)
    {
        if (swords == null || index < 0 || index >= swords.Length) return;

        if (YG2.saves.boughtSwordsIDs == null)
            YG2.saves.boughtSwordsIDs = new List<string>();

        string key = GetSwordSaveKey(index);
        if (!YG2.saves.boughtSwordsIDs.Contains(key))
        {
            YG2.saves.boughtSwordsIDs.Add(key);
        }

        EquipSwordByIndex(index);
    }

    private void OnPurchaseSuccess(string id)
    {
        if (this == null || swords == null) return;

        for (int i = 0; i < swords.Length; i++)
        {
            if (swords[i].productID == id)
            {
                if (YG2.saves.boughtSwordsIDs == null)
                    YG2.saves.boughtSwordsIDs = new List<string>();

                if (!YG2.saves.boughtSwordsIDs.Contains(id))
                    YG2.saves.boughtSwordsIDs.Add(id);

                EquipSwordByIndex(i);
                break;
            }
        }
    }

    private void LoadAndEquipSavedSword()
    {
        if (this == null || swords == null || swords.Length == 0) return;

        if (YG2.saves.boughtSwordsIDs == null)
            YG2.saves.boughtSwordsIDs = new List<string>();

        for (int i = 0; i < swords.Length; i++)
        {
            string id = swords[i].productID;
            if (string.IsNullOrEmpty(id)) continue;

            Purchase purchase = YG2.PurchaseByID(id);
            if (purchase != null && !purchase.consumed && !YG2.saves.boughtSwordsIDs.Contains(id))
            {
                YG2.saves.boughtSwordsIDs.Add(id);
                YG2.saves.equippedSwordIndex_Model = i;
            }
        }

        int indexToEquip = Mathf.Clamp(YG2.saves.equippedSwordIndex_Model, 0, swords.Length - 1);
        EquipSwordByIndex(indexToEquip);
    }

    public void EquipSwordByIndex(int index)
    {
        if (this == null || swords == null || index < 0 || index >= swords.Length) return;

        for (int i = 0; i < swords.Length; i++)
        {
            if (swords[i].swordModel != null)
            {
                swords[i].swordModel.SetActive(i == index);
            }
        }

        YG2.saves.equippedSwordIndex_Model = index;
        int swordUpgradeLevel = GetSwordSharpeningLevel(index);

        if (sharpening != null)
        {
            if (sharpening.bladeAuraObject != null && sharpening.bladeAuraObject != swords[index].auraObject)
            {
                sharpening.bladeAuraObject.SetActive(false);
            }

            sharpening.bladeAuraObject = swords[index].auraObject;
            sharpening.bladeAuraMaterial = swords[index].auraMaterial;
            sharpening.SwitchToSwordSharpening(index, swordUpgradeLevel);
        }

        RecalculateCurrentSwordDamage();

        if (playerStats != null)
        {
            playerStats.SaveStats();
        }
        else
        {
            SaveToYandex.RequestCloudSave();
        }
    }

    public void RecalculateCurrentSwordDamage()
    {
        if (playerStats == null || swords == null || swords.Length == 0) return;

        int index = Mathf.Clamp(YG2.saves.equippedSwordIndex_Model, 0, swords.Length - 1);
        int swordUpgradeLevel = GetSwordSharpeningLevel(index);
        int bonusPerLvl = (sharpening != null) ? sharpening.bonusPerLevel : 2;
        int tempBuffAtk = (playerStats.buffManager != null) ? playerStats.buffManager.activeBonusAtk : 0;

        int baseDmg = swords[index].swordDamage > 0 ? swords[index].swordDamage : 20;
        playerStats.AtkDmg_Player = Mathf.Max(1, baseDmg + (swordUpgradeLevel * bonusPerLvl) + tempBuffAtk);
        playerStats.UpdatePlayerStatsUI();

        PetManager pm = FindFirstObjectByType<PetManager>();
        if (pm != null)
        {
            pm.RecalculateOnlyPetAttack();
        }
    }
}