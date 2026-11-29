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


    public void Interact(
        DialogueUI dialogueUI,
        Action onCompleted = null)
    {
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

        dialogueUI.Open(
            displayName,
            dialogueLines,
            onCompleted,
            portrait
        );
    }
}
