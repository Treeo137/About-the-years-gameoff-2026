using UnityEngine;

public sealed class GameAudioController : MonoBehaviour
{
    public static GameAudioController Instance { get; private set; }

    [Header("Sources (optional; created automatically when empty)")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Music")]
    [SerializeField] private AudioClip backgroundMusic;

    [Header("UI and Story SFX")]
    [SerializeField] private AudioClip dialogueAdvance;
    [SerializeField] private AudioClip choiceMove;
    [SerializeField] private AudioClip choiceConfirm;
    [SerializeField] private AudioClip itemPickup;
    [SerializeField] private AudioClip calendarCorrect;
    [SerializeField] private AudioClip calendarIncorrect;
    [SerializeField] private AudioClip sceneTransition;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;
        EnsureSources();

        if (backgroundMusic != null && musicSource != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            if (!musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void EnsureSources()
    {
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
        }

        musicSource.playOnAwake = false;
        musicSource.loop = true;
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
    }

    private void Play(AudioClip clip)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    public static void PlayDialogueAdvance()
    {
        Instance?.Play(Instance.dialogueAdvance);
    }

    public static void PlayChoiceMove()
    {
        Instance?.Play(Instance.choiceMove);
    }

    public static void PlayChoiceConfirm()
    {
        Instance?.Play(Instance.choiceConfirm);
    }

    public static void PlayItemPickup()
    {
        Instance?.Play(Instance.itemPickup);
    }

    public static void PlayCalendarCorrect()
    {
        Instance?.Play(Instance.calendarCorrect);
    }

    public static void PlayCalendarIncorrect()
    {
        Instance?.Play(Instance.calendarIncorrect);
    }

    public static void PlaySceneTransition()
    {
        Instance?.Play(Instance.sceneTransition);
    }

    public static void PlayBackgroundMusic(AudioClip clip = null)
    {
        if (Instance == null || Instance.musicSource == null)
            return;
        if (clip != null && Instance.musicSource.clip != clip)
            Instance.musicSource.clip = clip;
        if (Instance.musicSource.clip != null &&
            !Instance.musicSource.isPlaying)
            Instance.musicSource.Play();
    }

    public static void StopBackgroundMusic()
    {
        Instance?.musicSource?.Stop();
    }

    public static void PauseBackgroundMusic()
    {
        Instance?.musicSource?.Pause();
    }

    public static void ResumeBackgroundMusic()
    {
        if (Instance?.musicSource != null &&
            Instance.musicSource.clip != null)
            Instance.musicSource.UnPause();
    }
}
