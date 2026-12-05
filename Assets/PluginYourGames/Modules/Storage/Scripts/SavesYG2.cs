using System.Collections.Generic;
using UnityEngine;

namespace YG
{
    [System.Serializable]
    public partial class SavesYG
    {
        public int idSave;
        public List<string> boughtSwordsIDs = new List<string>();
        public int equippedSwordIndex_Model = 0;
        public int currentSharpening_index = 0;
        public List<int> swordSharpeningLevels = new List<int>();

        public int level = 1;
        public int skillPoints = 0;
        public int currentExp = 0;
        public int expToNextLevel = 50;
        public int AtkDmg_Player = 20;
        public int Def_Player = 10;
        public float AtkSpped_Player = 1f;
        public float Speed_Player = 25f;

        public int current_money = 0;
        public int current_trophy = 0;
        public bool hasMoneySave = false;
        public bool ticketOfTrophyPurchased = false;

        public int bestGearScore = 0;
        public float totalOnlineSeconds = 0f;
        public int bestLevel = 0;

        public int bestTrophy = 0;
        public int upgradeScrolls = 0; // Количество свитков улучшения

        public System.Collections.Generic.List<string> unlockedPets = new System.Collections.Generic.List<string>();
public System.Collections.Generic.List<string> equippedPets = new System.Collections.Generic.List<string>();
public int petRotationIndex = 0;


        public string equippedPetID = "";
        public List<string> boughtAutoFarmZones = new List<string>();



    }
}
