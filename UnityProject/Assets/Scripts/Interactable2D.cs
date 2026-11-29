using UnityEngine;
using System;

public class Interactable2D : MonoBehaviour
{
    [SerializeField] private string displayName = "陌生人";

    [SerializeField, TextArea(2, 5)]
    private string[] dialogueLines;
    [Header("Portrait")]
    [SerializeField] private Sprite portrait;


    public void Interact(
        DialogueUI dialogueUI,
        Action onCompleted = null)
    {
        dialogueUI.Open(
            displayName,
            dialogueLines,
            onCompleted,
            portrait
        );
    }
}
