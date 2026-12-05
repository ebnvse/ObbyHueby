using UnityEngine;

public class PetUnequipTrigger : MonoBehaviour
{
    [Header("Ссылки на системы")]
    public PetManager petManager;
    public UISoundPlayer uiSoundPlayer;

    [Header("Звук при снятии питомцев")]
    public bool playSound = true;
    [Tooltip("Индекс звука из SoundLibrary (по умолчанию 12)")]
    public int unequipSoundIndex = 12;

    private bool isPlayerInside = false;

    private void Start()
    {
        if (petManager == null)
            petManager = FindFirstObjectByType<PetManager>(FindObjectsInactive.Include);

        if (uiSoundPlayer == null)
            uiSoundPlayer = FindFirstObjectByType<UISoundPlayer>(FindObjectsInactive.Include);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || isPlayerInside) return;
        isPlayerInside = true;

        UnequipAll();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        isPlayerInside = false;
    }

    public void UnequipAll()
    {
        if (petManager == null)
            petManager = FindFirstObjectByType<PetManager>(FindObjectsInactive.Include);

        if (petManager == null) return;

        // Проверяем, надет ли хоть один питомец, чтобы не спамить звуком и сохранениями
        bool hasAnyEquipped = false;
        for (int i = 0; i < petManager.allPets.Count; i++)
        {
            if (petManager.allPets[i] != null && petManager.IsPetEquipped(petManager.allPets[i].petID))
            {
                hasAnyEquipped = true;
                break;
            }
        }

        if (!hasAnyEquipped) return;

        petManager.UnequipAllPets();

        if (playSound && uiSoundPlayer != null && unequipSoundIndex >= 0)
        {
            uiSoundPlayer.PlaySoundByIndex(unequipSoundIndex);
        }
    }
}
