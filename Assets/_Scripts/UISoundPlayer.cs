using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class UISoundPlayer : MonoBehaviour
{
    [SerializeField] private SoundLibrary soundLibrary;

    [Header("Настройки громкости")]
    [Tooltip("Базовая громкость всех обычных UI-звуков")]
    [Range(0f, 2f)] public float defaultVolume = 1f;

    [Tooltip("Повышенная громкость для звуков яиц и питомцев (индексы 10, 11, 12, 13)")]
    [Range(0f, 3f)] public float petAndEggVolume = 1.5f;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    // Публичный метод с одним аргументом int — Unity UI поддерживает его в OnClick
    public void PlaySoundByIndex(int index)
    {
        if (soundLibrary == null || audioSource == null) return;

        AudioClip clip = soundLibrary.GetSound(index);
        if (clip != null)
        {
            // Для звуков яиц и питомцев (10 — клик по яйцу, 11 — вылупление, 12 — снятие, 13 — надевание) берём повышенную громкость
            bool isPetOrEggSound = (index == 10 || index == 11 || index == 12 || index == 13);
            float volumeToUse = isPetOrEggSound ? petAndEggVolume : defaultVolume;

            audioSource.PlayOneShot(clip, volumeToUse);
        }
    }

    // Перегрузка на случай, если захочется передать точную громкость вручную из любого скрипта
    public void PlaySoundByIndex(int index, float customVolume)
    {
        if (soundLibrary == null || audioSource == null) return;

        AudioClip clip = soundLibrary.GetSound(index);
        if (clip != null)
        {
            audioSource.PlayOneShot(clip, customVolume);
        }
    }

    public void PlaySeccsedSharpeningSounds()
    {
        PlaySoundWithDefaultVolume(3);
    }

    public void PlayFailedSharpeningSounds()
    {
        PlaySoundWithDefaultVolume(5);
    }

    public void PlayPickUpSwordSounds()
    {
        PlaySoundWithDefaultVolume(6);
    }

    public void PlayBuySomeItem()
    {
        PlaySoundWithDefaultVolume(7);
    }

    public void PlayError()
    {
        PlaySoundWithDefaultVolume(8);
    }

    private void PlaySoundWithDefaultVolume(int index)
    {
        if (soundLibrary == null || audioSource == null) return;

        AudioClip clip = soundLibrary.GetSound(index);
        if (clip != null)
        {
            audioSource.PlayOneShot(clip, defaultVolume);
        }
    }
}
