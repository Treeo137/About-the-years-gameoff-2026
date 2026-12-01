using System;
using UnityEngine;

[Serializable]
public class DialogueLine
{
    public string speakerName;

    [TextArea(2, 5)]
    public string text;

    public Sprite portrait;

    [Tooltip("该页显示时播放；具体音量和时长在 Resources/GameAudioSettings 调整。")]
    public StoryAudioCue audioCue;

    [Tooltip("该句确认结束后先播放指定演出；演出完成后才进入下一句或完成回调。")]
    public string presentationEventIdAfter;
}

[Serializable]
public class DialogueChoice
{
    public string text;
    public DialogueLine[] followUpLines;

    [Tooltip("默认保持旧行为；可配置为只关闭对话、不执行外层完成回调。")]
    public DialogueChoiceCompletion completion =
        DialogueChoiceCompletion.CompleteInteraction;

    [Tooltip("选项及 Follow Up Lines 正常播放完成后写入；留空表示不写 Flag。")]
    public string resultFlag;
    [Tooltip("选择此项时停止当前背景音乐；默认不操作音乐。")]
    public bool stopBackgroundMusic;
}

public enum DialogueChoiceCompletion
{
    CompleteInteraction = 0,
    CloseWithoutCompletion = 1
}
