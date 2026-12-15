using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum StoryAutoTriggerMode
{
    ManualOnly = 0,
    OnSceneEntered = 1,
    WhenConditionsMet = 2,
    OnPlayerEntered = 3
}

[RequireComponent(typeof(DialogueWorldInteractable2D))]
public class StoryAutoDialogueTrigger : MonoBehaviour
{
    [SerializeField] private StoryAutoTriggerMode triggerMode =
        StoryAutoTriggerMode.ManualOnly;
    [Tooltip("通常填写同物体 DialogueWorldInteractable2D 的 Completed Flag。")]
    [SerializeField] private string completionGuardFlag;
    [SerializeField] private bool automaticOnly;
    [Tooltip("无剧情 Flag 的入区对白，按 Object ID 和阶段记录本局是否已完整播放。")]
    [SerializeField] private bool completeOncePerStageWithoutFlag;

    private static readonly ConditionalWeakTable<GameFlowController,
        HashSet<(StoryStage, string)>> CompletedByFlow = new ConditionalWeakTable<GameFlowController,
        HashSet<(StoryStage, string)>>();

    internal bool AutomaticOnly => automaticOnly;
    [Header("Presentation (Optional)")]
    [Tooltip("留空时直接播放对话；填写后先请求演出，并等待同 ID 的完成通知。")]
    [SerializeField] private string presentationEventId;

    private readonly HashSet<Collider2D> playerColliders = new HashSet<Collider2D>();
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
        RearmFromContext();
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

        if (triggerMode == StoryAutoTriggerMode.OnPlayerEntered &&
            playerColliders.RemoveWhere(collider => collider == null ||
                !collider.enabled || !collider.gameObject.activeInHierarchy) > 0 &&
            playerColliders.Count == 0)
        {
            automaticAttemptPending = false;
        }

        TryTriggerConfigured();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnsubscribeFlow();
        UnsubscribePlaybackBridge();
        playerColliders.Clear();
        triggerInProgress = false;
        presentationPending = false;
        automaticAttemptPending = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!isActiveAndEnabled || triggerMode != StoryAutoTriggerMode.OnPlayerEntered ||
            other.GetComponentInParent<PlayerMovement2D>() == null ||
            !playerColliders.Add(other) || playerColliders.Count != 1)
        {
            return;
        }

        automaticAttemptPending = !completeOncePerStageWithoutFlag ||
            (interaction != null && interaction.CanInteract);
        TryTriggerConfigured();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (playerColliders.Remove(other) && playerColliders.Count == 0)
            automaticAttemptPending = false;
    }

    public bool TryTrigger()
    {
        if (GameSaveStore.IsRestoring ||
            (StoryEventPlaybackBridge.Instance != null && StoryEventPlaybackBridge.Instance.IsPlaying) ||
            (SceneTransitionController.Instance != null &&
             SceneTransitionController.Instance.IsTransitioning)) return false;
        if (triggerInProgress || presentationPending || interaction == null ||
            !interaction.CanInteract || !MeetsAutomaticCompletionConditions())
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
            !MeetsAutomaticCompletionConditions())
        {
            return false;
        }

        DialogueUI dialogueUI = interaction.DialogueUI;
        if (dialogueUI != null && dialogueUI.IsOpen)
        {
            return false;
        }

        if (completeOncePerStageWithoutFlag)
        {
            GameFlowController flow = GameFlowController.Instance;
            var key = (flow.CurrentStage, interaction.ObjectId);
            interaction.OpenInteraction(() => CompletedByFlow.GetOrCreateValue(flow).Add(key));
        }
        else
        {
            interaction.Interact();
        }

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

    private bool MeetsAutomaticCompletionConditions()
    {
        string guard = string.IsNullOrWhiteSpace(completionGuardFlag)
            ? interaction.CompletedFlag
            : completionGuardFlag;
        GameFlowController flow = GameFlowController.Instance;
        if (completeOncePerStageWithoutFlag)
        {
            return triggerMode == StoryAutoTriggerMode.OnPlayerEntered && flow != null &&
                playerColliders.Count > 0 && !string.IsNullOrWhiteSpace(interaction.ObjectId) &&
                string.IsNullOrWhiteSpace(guard) &&
                string.IsNullOrWhiteSpace(interaction.GetSelectedCompletionFlag()) &&
                !CompletedByFlow.GetOrCreateValue(flow).Contains((flow.CurrentStage, interaction.ObjectId));
        }

        if (triggerMode == StoryAutoTriggerMode.OnPlayerEntered)
        {
            string selectedFlag = interaction.GetSelectedCompletionFlag();
            if (playerColliders.Count == 0 || flow == null ||
                string.IsNullOrWhiteSpace(guard) || string.IsNullOrWhiteSpace(selectedFlag) ||
                !string.Equals(guard.Trim(), selectedFlag.Trim(), System.StringComparison.Ordinal))
            {
                return false;
            }
        }

        return string.IsNullOrWhiteSpace(guard) || flow == null || !flow.HasFlag(guard);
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

    private void RearmFromContext()
    {
        if (triggerMode == StoryAutoTriggerMode.OnPlayerEntered) return;
        if (triggerMode == StoryAutoTriggerMode.OnSceneEntered)
            sceneEntryPending = true;
        automaticAttemptPending = triggerMode != StoryAutoTriggerMode.ManualOnly;
    }

    private void HandleWorldChanged()
    {
        RearmFromContext();
        TryTriggerConfigured();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        RearmFromContext();
        SubscribeFlow();
        TryTriggerConfigured();
    }
}
