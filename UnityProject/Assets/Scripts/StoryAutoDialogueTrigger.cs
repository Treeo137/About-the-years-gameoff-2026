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

    private DialogueWorldInteractable2D interaction;
    private GameFlowController subscribedFlow;
    private bool sceneEntryPending;
    private bool automaticAttemptPending;
    private bool triggerInProgress;

    private void Awake()
    {
        interaction = GetComponent<DialogueWorldInteractable2D>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        SubscribeFlow();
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
        triggerInProgress = false;
        automaticAttemptPending = false;
    }

    public bool TryTrigger()
    {
        if (triggerInProgress || interaction == null ||
            !interaction.CanInteract || IsAlreadyCompleted())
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
