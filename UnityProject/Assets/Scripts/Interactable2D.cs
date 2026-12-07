using UnityEngine;
using System;

public class Interactable2D : MonoBehaviour
{
    [SerializeField] private string displayName = "陌生人";

    [SerializeField, TextArea(2, 5)]
    private string[] dialogueLines;
    [Header("Portrait")]
    [SerializeField] private Sprite portrait;
    [Header("Per-line Dialogue (Preferred When Non-empty)")]
    [SerializeField] private DialogueLine[] dialogueEntries;
    [Header("Choices After Dialogue")]
    [SerializeField] private DialogueChoice[] dialogueChoices;

    [Header("Conditional Dialogue (first matching entry wins)")]
    [SerializeField] private ConditionalDialogue[] conditionalDialogue;


    public void Interact(
        DialogueUI dialogueUI,
        Action onCompleted = null)
    {
        OpenDialogue(dialogueUI, FindConditionalDialogue(), onCompleted);
    }

    internal void InteractWithConditionalCompletion(
        DialogueUI dialogueUI,
        Func<ConditionalDialogue, Action> createCompletionCallback)
    {
        ConditionalDialogue variant = FindConditionalDialogue();
        OpenDialogue(dialogueUI, variant, createCompletionCallback(variant));
    }

    private void OpenDialogue(DialogueUI dialogueUI, ConditionalDialogue variant, Action onCompleted)
    {
        if (variant != null)
        {
            dialogueUI.Open(variant.dialogueEntries, variant.dialogueChoices, onCompleted);
            return;
        }

        if (dialogueEntries != null && dialogueEntries.Length > 0)
        {
            dialogueUI.Open(
                dialogueEntries,
                dialogueChoices,
                onCompleted
            );
            return;
        }

        if (dialogueChoices != null && dialogueChoices.Length > 0 &&
            dialogueLines != null && dialogueLines.Length > 0)
        {
            DialogueLine[] legacyLines =
                new DialogueLine[dialogueLines.Length];

            for (int index = 0; index < dialogueLines.Length; index++)
            {
                legacyLines[index] = new DialogueLine
                {
                    speakerName = displayName,
                    text = dialogueLines[index],
                    portrait = portrait
                };
            }

            dialogueUI.Open(
                legacyLines,
                dialogueChoices,
                onCompleted
            );
            return;
        }

        if (dialogueChoices != null && dialogueChoices.Length > 0)
        {
            dialogueUI.Open(Array.Empty<DialogueLine>(), dialogueChoices, onCompleted);
            return;
        }

        dialogueUI.Open(
            displayName,
            dialogueLines,
            onCompleted,
            portrait
        );
    }

    internal ConditionalDialogue FindConditionalDialogue()
    {
        GameFlowController flow = GameFlowController.Instance;
        if (flow == null || conditionalDialogue == null)
            return null;

        foreach (ConditionalDialogue variant in conditionalDialogue)
        {
            if (variant != null && variant.Matches(flow))
                return variant;
        }

        return null;
    }
}
