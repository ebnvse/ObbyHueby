using UnityEngine;
using YG;

public class TrophySwordShopManager : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public TrophyManager trophyManager;
    public SwordPurchaseHandler swordHandler;
    public UISoundPlayer uiSoundPlayer;

    [Header("Автопоиск триггеров (необязательно)")]
    [Tooltip("Перетащи сюда родительский объект, внутри которого лежат все стенды с мечами")]
    public Transform triggersParent;

    private TrophySwordTrigger[] allTriggers;

    private void OnEnable()
    {
        YG2.onGetSDKData += RefreshAllStandsUI;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= RefreshAllStandsUI;
    }

    private void Start()
    {
        if (triggersParent != null)
        {
            allTriggers = triggersParent.GetComponentsInChildren<TrophySwordTrigger>(true);
            for (int i = 0; i < allTriggers.Length; i++)
            {
                allTriggers[i].shopManager = this;
            }
        }
        else
        {
            allTriggers = FindObjectsByType<TrophySwordTrigger>(FindObjectsSortMode.None);
            for (int i = 0; i < allTriggers.Length; i++)
            {
                if (allTriggers[i].shopManager == null)
                    allTriggers[i].shopManager = this;
            }
        }

        RefreshAllStandsUI();
    }

    public void TryBuyOrEquipInstant(int swordIndex, int customPrice = -1)
    {
        if (swordHandler == null || swordHandler.swords == null) return;
        if (swordIndex < 0 || swordIndex >= swordHandler.swords.Length) return;

        // Если этот меч уже надет прямо сейчас — ничего не делаем
        if (swordHandler.IsSwordEquipped(swordIndex)) return;

        // Если меч уже был куплен раньше — просто бесплатно экипируем его
        if (swordHandler.IsSwordOwned(swordIndex))
        {
            swordHandler.EquipSwordByIndex(swordIndex);
            RefreshAllStandsUI();

            if (uiSoundPlayer != null)
            {
                uiSoundPlayer.PlayPickUpSwordSounds();
            }

            return;
        }

        // Если меч ещё не куплен — проверяем, хватает ли трофеев
        int price = (customPrice >= 0) ? customPrice : swordHandler.swords[swordIndex].trophyPrice;
        if (trophyManager != null && trophyManager.currenTrophy >= price)
        {
            // Списываем трофеи, выдаём и сохраняем меч
            trophyManager.Take(price);
            swordHandler.UnlockAndEquipTrophySword(swordIndex);
        }
        else
        {
            if (uiSoundPlayer != null)
            {
                uiSoundPlayer.PlayError();
            }
            return;
        }

        if (uiSoundPlayer != null)
        {
            uiSoundPlayer.PlayBuySomeItem();
            uiSoundPlayer.PlayPickUpSwordSounds();
        }

        RefreshAllStandsUI();
    }

    public void RefreshAllStandsUI()
    {
        if (allTriggers == null) return;

        for (int i = 0; i < allTriggers.Length; i++)
        {
            if (allTriggers[i] != null)
            {
                allTriggers[i].UpdateStandUI();
            }
        }
    }
}
