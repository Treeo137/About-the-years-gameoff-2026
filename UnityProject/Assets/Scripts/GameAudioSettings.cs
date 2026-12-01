using UnityEngine;

public enum StoryAudioCue { None, Book, WashHands, Phone }

[CreateAssetMenu(menuName = "GameOff/音乐音效配置")]
public sealed class GameAudioSettings : ScriptableObject
{
    [Header("背景音乐：日常 / 2015 / 2014 / 2016 / 结局")]
    public AudioClip daily, past2015, past2014, present2016, ending;
    [Header("音效")]
    public AudioClip pickup, menu, travel, typing, washHands, book, ringtone, vibration, plasticBag;
    [Header("音量")]
    [Range(0, 1)] public float musicVolume = 0.45f;
    [Range(0, 1)] public float sfxVolume = 0.7f;
    [Header("播放秒数；0 表示整段")]
    [Min(0)] public float typingSeconds = 0.18f;
    [Min(0)] public float bookSeconds = 0.8f;
    [Min(0)] public float washSeconds = 3f;
    [Min(0)] public float vibrationSeconds = 1.5f;
    [Min(0)] public float ringtoneSeconds = 2f;
    [Min(0)] public float plasticBagSeconds = 2.5f;

    public AudioClip MusicFor(StoryStage stage)
    {
        switch (stage)
        {
            case StoryStage.HomePast2015: return past2015;
            case StoryStage.HomePast2014: return past2014;
            case StoryStage.DormFuture: return daily;
            case StoryStage.Ending: return ending;
            default: return present2016;
        }
    }
}
