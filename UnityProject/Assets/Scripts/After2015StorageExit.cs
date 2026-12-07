using System;
using UnityEngine;

public sealed class After2015StorageExit : SceneExitTrigger
{
    private const string NarrationId = "storageroom_leave_after_2015";
    private const string BooksFlag = "storage_books_after_2015_inspected";
    private const string DepartureFlag = "leave_storage_after_2015_seen";

    private GameFlowController pendingFlow;
    private DialogueUI pendingDialogue;

    protected override void TransitionPlayer()
    {
        GameFlowController flow = GameFlowController.Instance;
        if (flow == null || flow.CurrentStage != StoryStage.HomePresentAfter2015 ||
            !flow.HasFlag(BooksFlag) || flow.HasFlag(DepartureFlag))
        {
            base.TransitionPlayer();
            return;
        }

        if (pendingFlow != null || GameSaveStore.IsRestoring ||
            (StoryEventPlaybackBridge.Instance != null && StoryEventPlaybackBridge.Instance.IsPlaying) ||
            (SceneTransitionController.Instance != null && SceneTransitionController.Instance.IsTransitioning))
            return;

        foreach (DialogueWorldInteractable2D candidate in FindObjectsOfType<DialogueWorldInteractable2D>())
        {
            if (candidate.gameObject.scene != gameObject.scene ||
                !string.Equals(candidate.ObjectId, NarrationId, StringComparison.Ordinal))
                continue;

            DialogueUI dialogue = candidate.DialogueUI;
            if (!candidate.CanInteract || dialogue == null || dialogue.IsOpen) return;
            pendingFlow = flow;
            pendingDialogue = dialogue;
            flow.OnFlagChanged += HandleDeparture;
            candidate.Interact();
            if (!dialogue.IsOpen) ClearPending();
            return;
        }

        Debug.LogError("第二次探索的杂物间离场对白未绑定。", this);
    }

    private void HandleDeparture(string flag, bool value)
    {
        if (flag != DepartureFlag || !value) return;

        ClearPending();
        base.TransitionPlayer();
    }

    private void Update()
    {
        if (pendingFlow != null && (pendingDialogue == null || !pendingDialogue.IsOpen))
            ClearPending();
    }

    private void ClearPending()
    {
        if (pendingFlow != null) pendingFlow.OnFlagChanged -= HandleDeparture;
        pendingFlow = null;
        pendingDialogue = null;
    }

    private void OnDisable() => ClearPending();
}
