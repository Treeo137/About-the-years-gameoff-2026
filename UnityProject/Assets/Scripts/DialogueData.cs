using System;
using UnityEngine;

[Serializable]
public class DialogueLine
{
    public string speakerName;

    [TextArea(2, 5)]
    public string text;

    public Sprite portrait;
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
}

public enum DialogueChoiceCompletion
{
    CompleteInteraction = 0,
    CloseWithoutCompletion = 1
}
