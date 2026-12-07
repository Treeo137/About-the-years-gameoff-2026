using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DialogueUI : MonoBehaviour
{
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text speakerText;
    [SerializeField] private TMP_Text contentText;
    [Header("位图字体字号")]
    [Tooltip("勾选时使用字体原生12像素。取消勾选后可在 ContentText / SpeakerText 的 TMP Font Size 中调整；建议使用12的整数倍。")]
    [SerializeField] private bool useNativeBitmapFontSize = true;
    [Header("Portrait")]
    [SerializeField] private Image portraitImage;
    [Header("文字区域布局")]
    [Tooltip("无头像时文字距对话框左侧的距离。上下位置和高度在 ContentText / SpeakerText 的 Rect Transform 中调整。")]
    [SerializeField] private float textLeftWithoutPortrait = 9f;
    [Min(1f), Tooltip("无头像时正文和说话人文字区域的宽度。")]
    [SerializeField] private float textWidthWithoutPortrait = 294f;
    [Tooltip("有头像时文字距对话框左侧的距离。")]
    [SerializeField] private float textLeftWithPortrait = 55f;
    [Min(1f), Tooltip("有头像时正文和说话人文字区域的宽度。")]
    [SerializeField] private float textWidthWithPortrait = 248f;
    [Header("Choices (Optional)")]
    [SerializeField] private DialogueChoiceUI choiceUI;

    private DialogueLine[] currentLines;
    private DialogueChoice[] currentChoices;
    private int currentIndex;
    private Action onDialogueCompleted;
    private Action onDialogueCancelled;

    private bool completionPending;
    private bool choiceResolutionPending;
    private int pendingChoiceIndex = -1;
    private bool presentationPending;
    private string pendingPresentationEventId;
    private Action afterPresentation;
    private bool presentationDialogueResumed;
    private Action presentationDialogueCompleted;
    private Action presentationDialogueCancelled;
    private StoryEventPlaybackBridge playbackBridge;
    private DialogueChoiceCompletion pendingChoiceCompletion =
        DialogueChoiceCompletion.CompleteInteraction;
    private string pendingChoiceResultFlag;
    private string pendingChoiceResultRequiredFlag;

    private bool standaloneChoicePromptPending;
    private string[] standaloneChoiceLabels;
    private Action<int> standaloneChoiceSelected;
    private int openedFrame = -1;
    private bool configurationErrorReported;

    public bool IsConfigured => dialoguePanel != null &&
        speakerText != null && contentText != null;

    // Ignore disabled scene copies; prefer the persistent UI after a room change.
    public static DialogueUI ResolveActive(DialogueUI current = null)
    {
        if (current != null && current.isActiveAndEnabled && current.IsConfigured)
            return current;
        DialogueUI fallback = null;
        foreach (DialogueUI candidate in FindObjectsOfType<DialogueUI>())
        {
            if (!candidate.isActiveAndEnabled || !candidate.IsConfigured) continue;
            if (candidate.gameObject.scene.name == "DontDestroyOnLoad") return candidate;
            if (fallback == null) fallback = candidate;
        }
        return fallback;
    }

    private bool EnsureConfigured()
    {
        if (IsConfigured) return true;
        if (!configurationErrorReported)
        {
            configurationErrorReported = true;
            Debug.LogError("对话界面缺少面板、说话人文字或正文文字引用，请检查 UIManager 的 DialogueUI 组件。", this);
        }
        return false;
    }

    private void ApplyLayout(Sprite portrait)
    {
        bool showPortrait = portrait != null;

        if (portraitImage != null)
        {
            portraitImage.sprite = portrait;
            portraitImage.gameObject.SetActive(showPortrait);
        }

        float x = showPortrait ? textLeftWithPortrait : textLeftWithoutPortrait;
        float width = showPortrait ? textWidthWithPortrait : textWidthWithoutPortrait;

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
    public bool IsWaitingForPresentation => presentationPending && !presentationDialogueResumed;

    private void Awake()
    {
        PixelTextRendering.Configure(speakerText, !useNativeBitmapFontSize);
        PixelTextRendering.Configure(contentText, !useNativeBitmapFontSize);
        CloseInternal(false);
    }

    private void LateUpdate()
    {
        if (choiceResolutionPending)
        {
            ResolveConfiguredChoice();
        }

        if (completionPending)
        {
            CompleteDialogue();
        }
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

        DialogueLine[] convertedLines = new DialogueLine[lines.Length];

        for (int index = 0; index < lines.Length; index++)
        {
            convertedLines[index] = new DialogueLine
            {
                speakerName = speaker,
                text = lines[index],
                portrait = portrait
            };
        }

        Open(convertedLines, null, onCompleted);
    }

    public void Open(
        DialogueLine[] lines,
        DialogueChoice[] choices = null,
        Action onCompleted = null)
    {
        bool hasLines = lines != null && lines.Length > 0;
        if (!hasLines && (choices == null || choices.Length == 0))
        {
            return;
        }

        if (!EnsureConfigured()) return;
        Close();

        currentLines = lines ?? Array.Empty<DialogueLine>();
        currentChoices = choices;
        currentIndex = 0;
        onDialogueCompleted = onCompleted;

        IsOpen = true;
        openedFrame = Time.frameCount;
        dialoguePanel.SetActive(true);
        SetDialogueContentVisible(true);
        if (hasLines)
            ShowCurrentLine();
        else
            ShowConfiguredChoicesOrComplete();
    }

    public bool TryShowItemAcquired(ItemData item)
    {
        if (item == null || IsOpen || !isActiveAndEnabled || !IsConfigured)
            return false;

        Open(new[]
        {
            new DialogueLine
            {
                speakerName = item.displayName,
                text = item.description,
                portrait = item.DetailSprite
            }
        });
        return IsOpen;
    }

    public bool ShowChoices(
        IReadOnlyList<string> choices,
        Action<int> onSelected)
    {
        if (!IsOpen || completionPending || choiceResolutionPending ||
            standaloneChoicePromptPending ||
            choiceUI == null || choiceUI.IsOpen)
        {
            return false;
        }

        return ShowChoicePage(choices, onSelected, null);
    }

    public bool OpenChoices(
        IReadOnlyList<string> choices,
        Action<int> onSelected)
    {
        return OpenChoices(
            choices,
            onSelected,
            null,
            null,
            null
        );
    }

    public bool OpenChoices(
        IReadOnlyList<string> choices,
        Action<int> onSelected,
        Action onCancelled = null,
        string title = null,
        string body = null)
    {
        if (!EnsureConfigured() || completionPending || choiceResolutionPending ||
            standaloneChoicePromptPending ||
            (choiceUI != null && choiceUI.IsOpen) ||
            choiceUI == null || !choiceUI.IsConfigured ||
            choices == null || choices.Count == 0)
        {
            return false;
        }

        Close();

        IsOpen = true;
        openedFrame = Time.frameCount;
        onDialogueCancelled = onCancelled;
        dialoguePanel.SetActive(true);
        SetDialogueContentVisible(true);
        ApplyLayout(null);
        speakerText.text = title ?? string.Empty;
        contentText.text = body ?? string.Empty;

        standaloneChoiceLabels = CopyChoices(choices);
        standaloneChoiceSelected = selectedIndex =>
        {
            onDialogueCompleted = () =>
                onSelected?.Invoke(selectedIndex);

            RequestCompletion();
        };

        bool hasPrompt =
            !string.IsNullOrWhiteSpace(title) ||
            !string.IsNullOrWhiteSpace(body);

        if (hasPrompt)
        {
            standaloneChoicePromptPending = true;
            return true;
        }

        bool shown = ShowChoicePage(
            standaloneChoiceLabels,
            standaloneChoiceSelected,
            Close
        );

        if (!shown)
        {
            CloseInternal(false);
        }

        return shown;
    }

    private string[] CopyChoices(IReadOnlyList<string> choices)
    {
        string[] result = new string[choices.Count];

        for (int index = 0; index < choices.Count; index++)
        {
            result[index] = choices[index];
        }

        return result;
    }

    private bool ShowChoicePage(
        IReadOnlyList<string> choices,
        Action<int> onSelected,
        Action onCancelled)
    {
        if (!IsOpen || choiceUI == null || choiceUI.IsOpen)
        {
            return false;
        }

        SetDialogueContentVisible(false);

        bool shown = choiceUI.Show(
            choices,
            onSelected,
            onCancelled
        );

        if (!shown)
        {
            SetDialogueContentVisible(true);
        }

        return shown;
    }

    private void ShowStandaloneChoicePage()
    {
        if (!standaloneChoicePromptPending)
        {
            return;
        }

        bool shown = ShowChoicePage(
            standaloneChoiceLabels,
            standaloneChoiceSelected,
            Close
        );

        if (shown)
        {
            standaloneChoicePromptPending = false;
        }
        else
        {
            Debug.LogWarning(
                "无法显示对话选项，请检查 DialogueChoiceUI 配置。",
                this
            );
        }
    }



    public void NextLine()
    {
        // The interaction and movement scripts may receive Enter in either
        // order. The key that opens dialogue must never also advance it.
        if (!IsOpen || openedFrame == Time.frameCount ||
            completionPending || choiceResolutionPending ||
            (presentationPending && !presentationDialogueResumed) ||
            (choiceUI != null && choiceUI.IsOpen))
        {
            return;
        }

        if (standaloneChoicePromptPending)
        {
            ShowStandaloneChoicePage();
            return;
        }

        if (currentLines == null || currentLines.Length == 0)
        {
            return;
        }

        DialogueLine currentLine = currentLines[currentIndex];
        string eventId = currentLine != null
            ? currentLine.presentationEventIdAfter
            : null;
        if (TryWaitForPresentation(eventId, AdvanceLine))
        {
            return;
        }

        AdvanceLine();
    }

    private void AdvanceLine()
    {
        currentIndex++;

        if (currentIndex >= currentLines.Length)
        {
            ShowConfiguredChoicesOrComplete();
            return;
        }

        ShowCurrentLine();
    }

    private bool TryWaitForPresentation(string eventId, Action onCompleted)
    {
        if (string.IsNullOrWhiteSpace(eventId))
        {
            return false;
        }

        playbackBridge = StoryEventPlaybackBridge.Instance;
        if (playbackBridge == null || !playbackBridge.CanPlayEvent(eventId))
        {
            Debug.LogWarning(
                "演出未注册，对话将直接继续：" + eventId,
                this);
            return false;
        }

        presentationPending = true;
        pendingPresentationEventId = eventId;
        afterPresentation = onCompleted;
        playbackBridge.OnEventCompleted += HandlePresentationCompleted;
        playbackBridge.OnEventCancelled += HandlePresentationCancelled;
        // Keep the story dialogue state, but close its visual panel while the
        // actor moves. The same dialogue resumes after the presentation.
        dialoguePanel.SetActive(false);
        playbackBridge.PlayEvent(eventId);
        return true;
    }

    // The departure owns input until the original story narration closes.
    // Resume that narration without opening a second copy of the dialogue.
    public bool ResumePresentationDialogue(string eventId, Action onCompleted, Action onCancelled)
    {
        if (!IsOpen || !IsWaitingForPresentation || eventId != pendingPresentationEventId ||
            currentLines == null || currentIndex + 1 >= currentLines.Length)
            return false;
        presentationDialogueResumed = true;
        presentationDialogueCompleted = onCompleted;
        presentationDialogueCancelled = onCancelled;
        afterPresentation = null;
        dialoguePanel.SetActive(true);
        AdvanceLine();
        return true;
    }

    private void HandlePresentationCancelled(string eventId)
    {
        if (presentationPending && eventId == pendingPresentationEventId)
            Close();
    }

    private void HandlePresentationCompleted(string eventId)
    {
        if (!presentationPending || eventId != pendingPresentationEventId)
        {
            return;
        }

        Action continuation = afterPresentation;
        ClearPresentationWait();
        if (IsOpen) dialoguePanel.SetActive(true);
        continuation?.Invoke();
    }

    private void ClearPresentationWait()
    {
        if (playbackBridge != null)
        {
            playbackBridge.OnEventCompleted -= HandlePresentationCompleted;
            playbackBridge.OnEventCancelled -= HandlePresentationCancelled;
        }
        playbackBridge = null;
        presentationPending = false;
        pendingPresentationEventId = null;
        afterPresentation = null;
        presentationDialogueResumed = false;
    }

    private void ShowCurrentLine()
    {
        if (currentLines == null ||
            currentIndex < 0 || currentIndex >= currentLines.Length)
        {
            return;
        }

        DialogueLine line = currentLines[currentIndex];
        GameAudioController.PlayDialogueAdvance();
        GameAudioController.PlayStoryCue(line != null ? line.audioCue : StoryAudioCue.None);
        Sprite linePortrait = line != null ? line.portrait : null;

        SetDialogueContentVisible(true);
        ApplyLayout(linePortrait);
        speakerText.text = line != null ? line.speakerName : string.Empty;
        contentText.text = line != null ? line.text : string.Empty;
    }

    private void ShowConfiguredChoicesOrComplete()
    {
        if (currentChoices == null || currentChoices.Length == 0)
        {
            RequestCompletion();
            return;
        }

        string[] labels = new string[currentChoices.Length];

        for (int index = 0; index < currentChoices.Length; index++)
        {
            DialogueChoice choice = currentChoices[index];
            labels[index] = choice != null ? choice.text : string.Empty;
        }

        bool shown = ShowChoicePage(
            labels,
            SelectConfiguredChoice,
            Close
        );

        if (!shown)
        {
            if (currentLines.Length == 0)
            {
                Close();
            }
            else
            {
                currentIndex = currentLines.Length - 1;
                SetDialogueContentVisible(true);
                ShowCurrentLine();
            }

            Debug.LogWarning(
                "对话包含选项，但 DialogueChoiceUI 未正确绑定或正在使用。",
                this
            );
        }
    }

    private void SelectConfiguredChoice(int index)
    {
        if (!IsOpen || currentChoices == null ||
            index < 0 || index >= currentChoices.Length)
        {
            return;
        }

        choiceResolutionPending = true;
        pendingChoiceIndex = index;
    }

    private void ResolveConfiguredChoice()
    {
        int selectedIndex = pendingChoiceIndex;
        choiceResolutionPending = false;
        pendingChoiceIndex = -1;
        ClearPresentationWait();

        if (!IsOpen || currentChoices == null ||
            selectedIndex < 0 || selectedIndex >= currentChoices.Length)
        {
            return;
        }

        DialogueChoice choice = currentChoices[selectedIndex];
        if (choice != null && choice.stopBackgroundMusic)
            GameAudioController.StopBackgroundMusic();
        DialogueLine[] followUpLines = choice != null
            ? choice.followUpLines
            : null;

        currentChoices = null;
        pendingChoiceCompletion = choice != null
            ? choice.completion
            : DialogueChoiceCompletion.CompleteInteraction;
        pendingChoiceResultFlag = choice != null
            ? choice.resultFlag
            : null;
        pendingChoiceResultRequiredFlag = choice?.resultRequiredFlag;

        if (followUpLines == null || followUpLines.Length == 0)
        {
            RequestCompletion();
            return;
        }

        currentLines = followUpLines;
        currentIndex = 0;
        SetDialogueContentVisible(true);
        ShowCurrentLine();
    }

    private void RequestCompletion()
    {
        if (!IsOpen || completionPending)
        {
            return;
        }

        completionPending = true;
    }

    private void CompleteDialogue()
    {
        if (!IsOpen || !completionPending)
        {
            return;
        }

        Action callback = pendingChoiceCompletion ==
            DialogueChoiceCompletion.CompleteInteraction
            ? onDialogueCompleted
            : null;
        string resultFlag = pendingChoiceResultFlag;
        string resultRequiredFlag = pendingChoiceResultRequiredFlag;
        Action presentationFinished = presentationDialogueCompleted;
        CloseInternal(false);

        GameFlowController flow = GameFlowController.Instance;
        if (flow != null && !string.IsNullOrWhiteSpace(resultFlag) && flow.HasFlag(resultRequiredFlag))
            flow.SetFlag(resultFlag, true);

        callback?.Invoke();
        presentationFinished?.Invoke();
    }


    public void Close()
    {
        CloseInternal(true);
    }

    private void CloseInternal(bool invokeCancelled)
    {
        if (IsOpen) GameAudioController.StopDialogueSounds();
        Action cancelled = invokeCancelled
            ? onDialogueCancelled
            : null;
        Action presentationCancelled = invokeCancelled ? presentationDialogueCancelled : null;
        StoryEventPlaybackBridge pendingBridge = playbackBridge;
        string pendingEvent = pendingPresentationEventId;
        ClearPresentationWait();
        presentationDialogueCompleted = null;
        presentationDialogueCancelled = null;

        IsOpen = false;
        openedFrame = -1;
        currentLines = null;
        currentChoices = null;
        currentIndex = 0;
        onDialogueCompleted = null;
        onDialogueCancelled = null;
        completionPending = false;
        choiceResolutionPending = false;
        pendingChoiceIndex = -1;
        pendingChoiceCompletion =
            DialogueChoiceCompletion.CompleteInteraction;
        pendingChoiceResultFlag = null;
        pendingChoiceResultRequiredFlag = null;
        standaloneChoicePromptPending = false;
        standaloneChoiceLabels = null;
        standaloneChoiceSelected = null;

        if (choiceUI != null)
        {
            choiceUI.Hide();
        }

        if (dialoguePanel != null)
        {
            dialoguePanel.SetActive(false);
        }

        cancelled?.Invoke();
        presentationCancelled?.Invoke();
        if (invokeCancelled && pendingBridge != null) pendingBridge.CancelEvent(pendingEvent);
    }

    private void OnDisable() { CloseInternal(true); }

    private void SetDialogueContentVisible(bool visible)
    {
        if (speakerText != null)
        {
            speakerText.gameObject.SetActive(visible);
        }

        if (contentText != null)
        {
            contentText.gameObject.SetActive(visible);
        }

        if (!visible)
        {
            if (portraitImage != null)
            {
                portraitImage.gameObject.SetActive(false);
            }

            return;
        }

        Sprite portrait = null;

        if (currentLines != null &&
            currentIndex >= 0 && currentIndex < currentLines.Length &&
            currentLines[currentIndex] != null)
        {
            portrait = currentLines[currentIndex].portrait;
        }

        ApplyLayout(portrait);
    }
}
