using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text contentText;
    [Header("Portrait")]
    [SerializeField] private Image portraitImage;

    private string[] currentLines;
    private int currentIndex;
    private Action onDialogueCompleted;

    private void ApplyLayout(Sprite portrait)
    {
        bool showPortrait = portrait != null;

        if (portraitImage != null)
        {
            portraitImage.sprite = portrait;
            portraitImage.gameObject.SetActive(showPortrait);
        }

        float x = showPortrait ? 55f : 9f;
        float width = showPortrait ? 248f : 294f;

        SetTextLayout(speakerText.rectTransform, x, width);
        SetTextLayout(contentText.rectTransform, x, width);
    }

    private void SetTextLayout(
        RectTransform rect, float x, float width)
    {
        Vector2 position = rect.anchoredPosition;
        position.x = x;
        rect.anchoredPosition = position;

        rect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal, width
        );
    }


    public bool IsOpen { get; private set; }

    private void Awake()
    {
        Close();
    }


    
public void Open(
    string speaker,
    string[] lines,
    Action onCompleted = null,
    Sprite portrait = null)
{
    if (lines == null || lines.Length == 0)
    {
        return;
    }

    currentLines = lines;
    currentIndex = 0;
    onDialogueCompleted = onCompleted;

    ApplyLayout(portrait);

    speakerText.text = speaker;
    contentText.text = currentLines[currentIndex];

    IsOpen = true;
    dialoguePanel.SetActive(true);
}




    public void NextLine()
    {
        if (!IsOpen)
        {
            return;
        }

        currentIndex++;

        if (currentIndex >= currentLines.Length)
        {
            Action callback = onDialogueCompleted;

            Close();

            callback?.Invoke();
            return;
        }

        contentText.text = currentLines[currentIndex];
    }



    public void Close()
    {
        IsOpen = false;
        currentLines = null;
        currentIndex = 0;
        onDialogueCompleted = null;

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }
    }
}
