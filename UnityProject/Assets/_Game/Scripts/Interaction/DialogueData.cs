using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Serialization;

[System.Serializable]
public class DialogueLine
{
    public string speakerName;
    public Sprite speakerAvatar;
    [TextArea(3, 10)]
    public string text;
    [SerializeReference] public List<DialogueChoice> choices;
    public List<string> rewardClueIds = new List<string>();
}

[System.Serializable]
public class DialogueChoice
{
    public string text;
    [SerializeReference] public List<DialogueLine> nextLines;
}
