using UnityEngine;
using UnityEngine.SceneManagement;

public enum StoryAutoTriggerMode
{
    ManualOnly = 0,
    OnSceneEntered = 1,
    WhenConditionsMet = 2
}

[RequireComponent(typeof(DialogueWorldInteractable2D))]
public class StoryAutoDialogueTrigger : MonoBehaviour
{
    [SerializeField] private StoryAutoTriggerMode triggerMode =
        StoryAutoTriggerMode.ManualOnly;
    [Tooltip("通常填写同物体 DialogueWorldInteractable2D 的 Completed Flag。")]
    [SerializeField] private string completionGuardFlag;
    [Header("Presentation (Optional)")]
    [Tooltip("留空时直接播放对话；填写后先请求演出，并等待同 ID 的完成通知。")]
    [SerializeField] private string presentationEventId;

    private DialogueWorldInteractable2D interaction;
    private GameFlowController subscribedFlow;
    private StoryEventPlaybackBridge playbackBridge;
    private bool sceneEntryPending;
    private bool automaticAttemptPending;
    private bool presentationPending;
    private bool triggerInProgress;

    private void Awake()
    {
        interaction = GetComponent<DialogueWorldInteractable2D>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        SubscribeFlow();
        SubscribePlaybackBridge();
        sceneEntryPending = triggerMode == StoryAutoTriggerMode.OnSceneEntered;
        automaticAttemptPending = triggerMode != StoryAutoTriggerMode.ManualOnly;
    }

    private void Start()
    {
        SubscribeFlow();
        TryTriggerConfigured();
    }

    private void Update()
    {
        SubscribeFlow();
        if (triggerInProgress &&
            (interaction == null || interaction.DialogueUI == null ||
             !interaction.DialogueUI.IsOpen))
        {
            triggerInProgress = false;
        }

        TryTriggerConfigured();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnsubscribeFlow();
        UnsubscribePlaybackBridge();
        triggerInProgress = false;
        presentationPending = false;
        automaticAttemptPending = false;
    }

    public bool TryTrigger()
    {
        if (GameSaveStore.IsRestoring ||
            (StoryEventPlaybackBridge.Instance != null && StoryEventPlaybackBridge.Instance.IsPlaying) ||
            (SceneTransitionController.Instance != null &&
             SceneTransitionController.Instance.IsTransitioning)) return false;
        if (triggerInProgress || presentationPending || interaction == null ||
            !interaction.CanInteract || IsAlreadyCompleted())
        {
            return false;
        }

        InventoryUI inventory = FindObjectOfType<InventoryUI>(true);
        if (inventory != null && inventory.IsOpen)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(presentationEventId))
        {
            SubscribePlaybackBridge();
            if (playbackBridge == null)
            {
                Debug.LogWarning(
                    "自动剧情配置了演出 ID，但场景中没有 StoryEventPlaybackBridge。",
                    this);
                return OpenDialogue();
            }

            if (!playbackBridge.CanPlayEvent(presentationEventId))
            {
                Debug.LogWarning(
                    "演出系统尚未接入，自动剧情将直接继续对话：" +
                    presentationEventId,
                    this);
                return OpenDialogue();
            }

            presentationPending = true;
            playbackBridge.PlayEvent(presentationEventId);
            return true;
        }

        return OpenDialogue();
    }

    private bool OpenDialogue()
    {
        if (interaction == null || !interaction.CanInteract ||
            IsAlreadyCompleted())
        {
            return false;
        }

        DialogueUI dialogueUI = interaction.DialogueUI;
        if (dialogueUI != null && dialogueUI.IsOpen)
        {
            return false;
        }

        interaction.Interact();
        triggerInProgress = dialogueUI != null && dialogueUI.IsOpen;
        return triggerInProgress;
    }

    private void SubscribePlaybackBridge()
    {
        StoryEventPlaybackBridge bridge =
            FindObjectOfType<StoryEventPlaybackBridge>(true);
        if (playbackBridge == bridge)
        {
            return;
        }

        UnsubscribePlaybackBridge();
        playbackBridge = bridge;
        if (playbackBridge != null)
        {
            playbackBridge.OnEventCompleted += HandlePresentationCompleted;
            playbackBridge.OnEventCancelled += HandlePresentationCancelled;
        }
    }

    private void UnsubscribePlaybackBridge()
    {
        if (playbackBridge != null)
        {
            playbackBridge.OnEventCompleted -= HandlePresentationCompleted;
            playbackBridge.OnEventCancelled -= HandlePresentationCancelled;
            playbackBridge = null;
        }
    }

    private void HandlePresentationCompleted(string eventId)
    {
        if (!presentationPending || eventId != presentationEventId)
        {
            return;
        }

        presentationPending = false;
        OpenDialogue();
    }

    private void HandlePresentationCancelled(string eventId)
    {
        if (eventId != presentationEventId) return;
        presentationPending = false;
        // A later story/world change may retry; cancellation never writes flags.
        automaticAttemptPending = false;
    }

    private void TryTriggerConfigured()
    {
        if (triggerMode == StoryAutoTriggerMode.ManualOnly)
        {
            return;
        }

        if (!automaticAttemptPending)
        {
            return;
        }

        if (triggerMode == StoryAutoTriggerMode.OnSceneEntered &&
            !sceneEntryPending)
        {
            return;
        }

        if (TryTrigger())
        {
            sceneEntryPending = false;
            // A completed or cancelled automatic dialogue must not reopen every
            // frame. A later flag/world/scene change explicitly rearms it.
            automaticAttemptPending = false;
        }
    }

    private bool IsAlreadyCompleted()
    {
        string guard = string.IsNullOrWhiteSpace(completionGuardFlag)
            ? interaction.CompletedFlag
            : completionGuardFlag;
        return !string.IsNullOrWhiteSpace(guard) &&
               GameFlowController.Instance != null &&
               GameFlowController.Instance.HasFlag(guard);
    }

    private void SubscribeFlow()
    {
        GameFlowController flow = GameFlowController.Instance;
        if (subscribedFlow == flow) return;
        UnsubscribeFlow();
        subscribedFlow = flow;
        if (subscribedFlow != null)
        {
            subscribedFlow.OnFlagChanged += HandleFlagChanged;
            subscribedFlow.OnWorldContextChanged += HandleWorldChanged;
        }
    }

    private void UnsubscribeFlow()
    {
        if (subscribedFlow == null) return;
        subscribedFlow.OnFlagChanged -= HandleFlagChanged;
        subscribedFlow.OnWorldContextChanged -= HandleWorldChanged;
        subscribedFlow = null;
    }

    private void HandleFlagChanged(string flag, bool value)
    {
        if (value && triggerMode == StoryAutoTriggerMode.WhenConditionsMet)
        {
            automaticAttemptPending = true;
            TryTriggerConfigured();
        }
    }

    private void HandleWorldChanged()
    {
        if (triggerMode == StoryAutoTriggerMode.OnSceneEntered)
            sceneEntryPending = true;
        automaticAttemptPending = triggerMode != StoryAutoTriggerMode.ManualOnly;
        TryTriggerConfigured();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (triggerMode == StoryAutoTriggerMode.OnSceneEntered)
            sceneEntryPending = true;
        automaticAttemptPending = triggerMode != StoryAutoTriggerMode.ManualOnly;
        SubscribeFlow();
        TryTriggerConfigured();
    }
}
