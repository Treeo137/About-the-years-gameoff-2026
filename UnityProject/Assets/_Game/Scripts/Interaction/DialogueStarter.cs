using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Serialization;

public class DialogueStarter : WorldInteractable2D
{
    [SerializeReference] public List<DialogueLine> lines = new List<DialogueLine>();

    public override string Prompt => "Enter 对话";

    public override bool CanInteract =>
        base.CanInteract &&
        DialogueSystem.Instance != null &&
        !DialogueSystem.Instance.IsOpen &&
        lines != null &&
        lines.Count > 0;

    public override void Interact()
    {
        if (!CanInteract) return;
        DialogueSystem.Instance.StartDialogue(lines);
    }
}
