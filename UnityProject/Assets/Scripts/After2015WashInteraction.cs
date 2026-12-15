using System.Runtime.CompilerServices;
using UnityEngine;

// Retain the existing serialized component identity for all bathroom sinks.
public sealed class After2015WashInteraction : DialogueWorldInteractable2D
{
    private const string EventId = "household_wash_hands";
    private const float WashSeconds = 5f;
    private static readonly string[] Choices = { "是", "否" };

    [SerializeField] private string completionRequiredFlag;

    private sealed class WashProgress
    {
        public float Elapsed;
        public StoryStage Stage;
        public string RequiredFlag;
        public string CompletedFlag;
    }

    private static readonly ConditionalWeakTable<GameFlowController, WashProgress> ProgressByFlow =
        new ConditionalWeakTable<GameFlowController, WashProgress>();

    private StoryEventPlaybackBridge bridge;
    private AudioSource washAudio;
    private WashProgress progress;
    private GameFlowController activeFlow;
    private bool audioPaused;

    private static bool IsPaused => Time.timeScale == 0f || AudioListener.pause;

    public override void Interact()
    {
        if (!CanInteract || bridge != null || IsPaused ||
            (StoryEventPlaybackBridge.Instance != null && StoryEventPlaybackBridge.Instance.IsPlaying))
            return;

        GameFlowController flow = GameFlowController.Instance;
        DialogueUI dialogue = DialogueUI;
        if (flow == null || dialogue == null || dialogue.IsOpen) return;

        WashProgress state = ProgressByFlow.GetValue(flow, _ => new WashProgress());
        if (state.Stage != flow.CurrentStage) state.Elapsed = 0f;
        if (state.Elapsed >= WashSeconds)
            ShowFeedback(flow, state);
        else
            dialogue.OpenChoices(Choices, choice =>
            {
                if (choice == 0) BeginWash(flow, state);
            }, body: "要不要洗手？");
    }

    private void BeginWash(GameFlowController flow, WashProgress state)
    {
        StoryEventPlaybackBridge player = StoryEventPlaybackBridge.Instance;
        if (!CanInteract || IsPaused || flow != GameFlowController.Instance || player == null ||
            player.IsPlaying || player.CanPlayEvent(EventId))
            return;

        state.Elapsed = 0f;
        state.Stage = flow.CurrentStage;
        state.RequiredFlag = completionRequiredFlag;
        state.CompletedFlag = !string.IsNullOrWhiteSpace(completionRequiredFlag) &&
            flow.HasFlag(completionRequiredFlag) && !string.IsNullOrWhiteSpace(CompletedFlag) &&
            !flow.HasFlag(CompletedFlag) ? CompletedFlag : null;
        bridge = player;
        activeFlow = flow;
        progress = state;
        bridge.RegisterHandler(EventId, StartAudio);
        bridge.PlayEvent(EventId);
    }

    private void StartAudio(string eventId)
    {
        if (washAudio == null)
        {
            washAudio = gameObject.AddComponent<AudioSource>();
            washAudio.playOnAwake = false;
        }

        GameAudioController audio = GameAudioController.Instance;
        if (audio == null || !audio.TryPlayAfter2015WashLoop(washAudio))
        {
            Debug.LogError("洗手音效未绑定，未推进剧情。", this);
            EndWash(false);
        }
    }

    private void Update()
    {
        if (bridge == null) return;
        if (bridge.CurrentEventId != EventId || activeFlow != GameFlowController.Instance ||
            activeFlow.CurrentStage != progress.Stage || !CanInteract)
        {
            EndWash(false);
            return;
        }

        bool paused = IsPaused;
        if (audioPaused != paused)
        {
            audioPaused = paused;
            if (paused) washAudio.Pause();
            else washAudio.UnPause();
        }

        if (paused) return;
        progress.Elapsed += Time.unscaledDeltaTime;
        if (progress.Elapsed >= WashSeconds)
            EndWash(true);
    }

    private void EndWash(bool completed)
    {
        StoryEventPlaybackBridge player = bridge;
        GameFlowController flow = activeFlow;
        WashProgress state = progress;
        bridge = null;
        activeFlow = null;
        progress = null;
        audioPaused = false;
        if (washAudio != null) washAudio.Stop();

        if (player != null)
        {
            player.UnregisterHandler(EventId, StartAudio);
            if (completed) player.ReportEventCompleted(EventId);
            else player.CancelEvent(EventId);
        }

        if (completed)
            ShowFeedback(flow, state);
        else if (state != null)
            state.Elapsed = 0f;
    }

    private void ShowFeedback(GameFlowController flow, WashProgress state)
    {
        DialogueUI dialogue = DialogueUI;
        if (dialogue == null || dialogue.IsOpen || !CanInteract) return;

        dialogue.Open(string.Empty, new[] { "你感到好多了" }, () =>
        {
            if (flow != GameFlowController.Instance || state.Elapsed < WashSeconds) return;

            if (flow.CurrentStage == state.Stage && !string.IsNullOrWhiteSpace(state.CompletedFlag) &&
                flow.HasFlag(state.RequiredFlag))
                flow.SetFlag(state.CompletedFlag, true);

            state.Elapsed = 0f;
        });
    }

    private void OnDisable() => EndWash(false);
}
