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

    [Tooltip("此 Flag 已满足时才写入选项结果；留空不限制。")]
    public string resultRequiredFlag;
    [Tooltip("选择此项时停止当前背景音乐；默认不操作音乐。")]
    public bool stopBackgroundMusic;
}

public enum DialogueChoiceCompletion
{
    CompleteInteraction = 0,
    CloseWithoutCompletion = 1
}

public enum ConditionalDialogueCompletion
{
    Inherit = 0,
    Override = 1,
    None = 2
}

[Serializable]
public sealed class ConditionalDialogue
{
    public string requiredFlag;
    public string forbiddenFlag;
    public DialogueLine[] dialogueEntries;
    public DialogueChoice[] dialogueChoices;

    public ConditionalDialogueCompletion completionMode = ConditionalDialogueCompletion.Inherit;
    [Tooltip("Used only in Override mode. An empty value writes no completion flag.")]
    public string completedFlag;

    public bool Matches(GameFlowController flow)
    {
        return flow != null &&
               dialogueEntries != null && dialogueEntries.Length > 0 &&
               flow.HasFlag(requiredFlag) &&
               (string.IsNullOrWhiteSpace(forbiddenFlag) || !flow.HasFlag(forbiddenFlag));
    }
}
