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
}
