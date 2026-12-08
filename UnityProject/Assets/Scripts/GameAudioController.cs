using UnityEngine;
using System;
using System.Collections;
using UnityEngine.SceneManagement;

public sealed class GameAudioController : MonoBehaviour
{
    public static GameAudioController Instance { get; private set; }
    public bool IsBackgroundMusicPlaying => musicSource != null && musicSource.isPlaying;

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
    [SerializeField] private GameAudioSettings settings;
    private AudioSource typingSource, storySource;
    private Coroutine typingRoutine, storyRoutine;
    private GameFlowController flow;
    private StoryStage? musicStage;
    private bool endingMusicActive;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void InstallTitleAudio()
    {
        SceneManager.sceneLoaded -= HandleTitleScene;
        SceneManager.sceneLoaded += HandleTitleScene;
        HandleTitleScene(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private static void HandleTitleScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "SCN_Title" && (Instance == null || Instance.gameObject.scene.name != "SCN_Title"))
            new GameObject("TitleAudio").AddComponent<GameAudioController>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            if (Instance.gameObject.scene.name == "SCN_Title" || gameObject.scene.name == "SCN_Title")
            {
                Instance.musicSource?.Stop();
                Instance.enabled = false;
            }
            else { enabled = false; return; }
        }

        Instance = this;
        EnsureSources();
        if (settings == null) settings = Resources.Load<GameAudioSettings>("GameAudioSettings");
        if (settings != null)
        {
            musicSource.volume = settings.musicVolume;
            sfxSource.volume = typingSource.volume = storySource.volume = settings.sfxVolume;
            choiceMove = choiceConfirm = settings.menu;
            itemPickup = settings.pickup;
            sceneTransition = settings.travel;
            backgroundMusic = settings.daily;
        }

        if (backgroundMusic != null && musicSource != null)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            if (!GameSaveStore.IsRestoring && !musicSource.isPlaying)
            {
                musicSource.Play();
            }
        }
    }

    private void Start()
    {
        flow = GetComponent<GameFlowController>();
        if (flow != null)
        {
            flow.OnWorldContextChanged += RefreshMusic;
            RefreshMusic();
        }
    }

    private void RefreshMusic()
    {
        if (endingMusicActive || flow == null || settings == null || musicStage == flow.CurrentStage) return;
        musicStage = flow.CurrentStage;
        SetMusic(settings.MusicFor(flow.CurrentStage));
    }

    public static void PlayEndingMusic()
    {
        GameAudioController audio = Instance;
        if (audio == null || audio.settings == null || audio.musicSource == null) return;

        AudioClip clip = audio.settings.MusicFor(StoryStage.Ending);
        if (clip == null || audio.endingMusicActive) return;

        audio.endingMusicActive = true;
        audio.SetMusic(clip);
    }

    private void SetMusic(AudioClip clip)
    {
        musicSource.Stop();
        musicSource.clip = clip;
        if (!GameSaveStore.IsRestoring && clip != null) musicSource.Play();
    }

    private void OnDestroy()
    {
        if (flow != null) flow.OnWorldContextChanged -= RefreshMusic;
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
        typingSource = gameObject.AddComponent<AudioSource>();
        storySource = gameObject.AddComponent<AudioSource>();
        typingSource.playOnAwake = storySource.playOnAwake = false;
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
        if (Instance == null) return;
        if (Instance.settings == null) { Instance.Play(Instance.dialogueAdvance); return; }
        if (Instance.typingRoutine != null) Instance.StopCoroutine(Instance.typingRoutine);
        Instance.typingRoutine = Instance.StartCoroutine(Instance.PlayTimed(
            Instance.typingSource, Instance.settings.typing, Instance.settings.typingSeconds));
    }

    private IEnumerator PlayTimed(AudioSource source, AudioClip clip, float seconds, Action onStarted = null)
    {
        source.Stop();
        if (clip == null) yield break;
        source.clip = clip;
        source.Play();
        onStarted?.Invoke();
        yield return new WaitForSecondsRealtime(seconds > 0 ? Mathf.Min(seconds, clip.length) : clip.length);
        source.Stop();
    }

    public static void PlayStoryCue(StoryAudioCue cue)
    {
        if (Instance == null || Instance.settings == null || cue == StoryAudioCue.None) return;
        if (Instance.storyRoutine != null) Instance.StopCoroutine(Instance.storyRoutine);
        Instance.storyRoutine = Instance.StartCoroutine(Instance.StoryCue(cue));
    }

    public static void StopDialogueSounds()
    {
        if (Instance == null) return;
        if (Instance.typingRoutine != null) Instance.StopCoroutine(Instance.typingRoutine);
        if (Instance.storyRoutine != null) Instance.StopCoroutine(Instance.storyRoutine);
        Instance.typingSource?.Stop();
        Instance.storySource?.Stop();
    }

    private IEnumerator StoryCue(StoryAudioCue cue)
    {
        switch (cue)
        {
            case StoryAudioCue.Book:
                yield return PlayTimed(storySource, settings.book, settings.bookSeconds); break;
            case StoryAudioCue.WashHands:
                yield return PlayTimed(storySource, settings.washHands, settings.washSeconds); break;
            case StoryAudioCue.Phone:
                yield return PlayPhoneCue(storySource); break;
        }
    }

    internal bool TryCreateDormPhoneCue(AudioSource source, Action onRingtoneStarted, out IEnumerator cue)
    {
        cue = null;
        if (source == null || settings == null || settings.ringtone == null)
            return false;

        source.volume = settings.sfxVolume;
        cue = PlayPhoneCue(source, onRingtoneStarted);
        return true;
    }

    private IEnumerator PlayPhoneCue(AudioSource source, Action onRingtoneStarted = null)
    {
        yield return PlayTimed(source, settings.vibration, settings.vibrationSeconds);
        yield return PlayTimed(source, settings.ringtone, settings.ringtoneSeconds, onRingtoneStarted);
    }

    internal bool TryPlayAfter2015WashLoop(AudioSource source)
    {
        if (source == null || settings == null || settings.washHands == null)
            return false;

        source.clip = settings.washHands;
        source.volume = settings.sfxVolume;
        source.loop = true;
        source.Play();
        return true;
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
        {
            Instance.musicSource.Stop();
            Instance.musicSource.clip = clip;
        }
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
