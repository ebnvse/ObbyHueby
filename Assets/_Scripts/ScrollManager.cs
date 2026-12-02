using UnityEngine;
using TMPro;
using YG;

public class ScrollManager : MonoBehaviour
{
    public int currentScrolls = 0;
    public TextMeshProUGUI scrollsText;

    private void OnEnable()
    {
        YG2.onGetSDKData += LoadData;
    }

    private void OnDisable()
    {
        YG2.onGetSDKData -= LoadData;
    }

    private void Start()
    {
        if (YG2.isSDKEnabled || Application.isEditor || Application.platform != RuntimePlatform.WebGLPlayer)
        {
            LoadData();
        }
    }

    public void LoadData()
    {
        currentScrolls = Mathf.Max(0, YG2.saves.upgradeScrolls);
        RefreshUI();
    }

    public void WriteScrollsToSaves()
    {
        YG2.saves.upgradeScrolls = Mathf.Max(0, currentScrolls);
    }

    public void SaveData()
    {
        WriteScrollsToSaves();
        YG2.SaveProgress();
    }

    // Основная функция для выдачи любого количества свитков (можно вешать на кнопки в UI)
    public void AddScrolls(int amount)
    {
        if (amount <= 0) return;

        currentScrolls += amount;
        RefreshUI();
        SaveData();
    }

    // Удобная функция без параметров — добавляет ровно 1 свиток
    public void AddOneScroll()
    {
        AddScrolls(1);
    }

    // Синоним на случай, если уже вызываешь GiveScrolls
    public void GiveScrolls(int amount)
    {
        AddScrolls(amount);
    }

    public bool TryTakeScrolls(int amount = 1)
    {
        if (amount <= 0) return true;
        if (currentScrolls < amount) return false;

        currentScrolls -= amount;
        RefreshUI();
        SaveData();
        return true;
    }

    public void RefreshUI()
    {
        if (scrollsText != null)
        {
            scrollsText.text = currentScrolls.ToString();
        }
    }
}
