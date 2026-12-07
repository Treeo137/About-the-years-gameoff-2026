using System.Collections;
using UnityEngine;

public sealed class DormPhoneInteraction : DialogueWorldInteractable2D
{
    [SerializeField] private string ringingFlag;

    private AudioSource phoneAudio;
    private Coroutine ringing;
    private InventoryUI inventoryUI;
    private bool answeringByPhoneKey;

    // The world interactor cannot target this event with Enter.
    public override bool CanInteract => answeringByPhoneKey && IsCallPending;

    private bool IsCallPending
    {
        get
        {
            GameFlowController flow = GameFlowController.Instance;
            return base.CanInteract && flow != null &&
                   !string.IsNullOrWhiteSpace(ringingFlag) &&
                   !string.IsNullOrWhiteSpace(CompletedFlag) && !flow.HasFlag(CompletedFlag);
        }
    }

    private void Update()
    {
        if (!IsCallPending)
        {
            StopRinging();
            return;
        }

        DialogueUI dialogue = DialogueUI;
        if (dialogue == null || dialogue.IsOpen ||
            (SceneTransitionController.Instance != null && SceneTransitionController.Instance.IsTransitioning) ||
            (StoryEventPlaybackBridge.Instance != null && StoryEventPlaybackBridge.Instance.IsPlaying))
            return;

        if (inventoryUI == null)
            inventoryUI = FindObjectOfType<InventoryUI>();
        if (inventoryUI != null && inventoryUI.IsOpen)
            return;

        if (GameFlowController.Instance.HasFlag(ringingFlag))
        {
            if (Input.GetKeyDown(KeyCode.L))
                AnswerCall();
            return;
        }

        GameAudioController audio = GameAudioController.Instance;
        if (ringing != null || audio == null) return;

        if (phoneAudio == null)
        {
            phoneAudio = gameObject.AddComponent<AudioSource>();
            phoneAudio.playOnAwake = false;
        }

        if (audio.TryCreateDormPhoneCue(phoneAudio, HandleRingtoneStarted, out IEnumerator cue))
            ringing = StartCoroutine(PlayRinging(cue));
    }

    private IEnumerator PlayRinging(IEnumerator cue)
    {
        yield return cue;
        ringing = null;
    }

    private void HandleRingtoneStarted()
    {
        if (IsCallPending)
            GameFlowController.Instance.SetFlag(ringingFlag, true);
    }

    private void AnswerCall()
    {
        answeringByPhoneKey = true;
        try
        {
            base.Interact();
        }
        finally
        {
            answeringByPhoneKey = false;
        }
    }

    private void OnDisable() => StopRinging();

    private void StopRinging()
    {
        if (ringing == null) return;
        StopCoroutine(ringing);
        ringing = null;
        if (phoneAudio != null)
            phoneAudio.Stop();
    }
}
