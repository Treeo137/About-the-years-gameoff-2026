using UnityEngine;

public class StoryExitInteraction : WorldInteractable2D
{
    [SerializeField] private string _exitId;

    [Tooltip("勾选：走入触发框自动离开；不勾选：Enter离开")]
    [SerializeField] private bool _automatic;

    [Header("可穿越阶段的大门提示")]
    [SerializeField, TextArea(2, 4)] private string _travelStageExitMessage = "还不需要离开。";
    [SerializeField, TextArea(2, 4)] private string _unfinishedExplorationExitMessage = "好像还有没注意到的地方，再看看吧。";

    public override bool CanInteract =>
        base.CanInteract && !_automatic;

    public override void Interact()
    {
        UseExit();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!_automatic)
        {
            return;
        }

        if (other.GetComponentInParent<PlayerMovement2D>() == null)
        {
            return;
        }

        UseExit();
    }

    private void UseExit()
    {
        GameFlowController flow = GameFlowController.Instance;

        if (flow == null)
        {
            return;
        }

        if (_exitId == "HomeOutside" && HasCalendarTravel(flow))
        {
            DialogueUI dialogue = DialogueUI.ResolveActive();
            if (dialogue == null || dialogue.IsOpen ||
                (SceneTransitionController.Instance != null && SceneTransitionController.Instance.IsTransitioning) ||
                (StoryEventPlaybackBridge.Instance != null && StoryEventPlaybackBridge.Instance.IsPlaying)) return;

            TravelValidationCoordinator travel = flow.GetComponent<TravelValidationCoordinator>();
            bool explored = travel != null && travel.TryEvaluateExploration(flow.CurrentStage,
                out ExplorationEvaluation evaluation) && evaluation.ExplorationComplete;
            dialogue.Open(string.Empty, new[] { explored ? _travelStageExitMessage : _unfinishedExplorationExitMessage });
            return;
        }

        // 仅最终阶段的家大门启动结局演出。
        if (_exitId == "HomeOutside" &&
            flow.CurrentStage == StoryStage.HomePresentAfter2014)
        {
            if (!flow.HasFlag("ending_narration_complete") ||
                !flow.HasFlag("ending_item_review_complete") ||
                !flow.HasFlag("final_exit_ready") ||
                !flow.CanUseExit(_exitId)) return;

            EndingSequenceController ending =
                flow.GetComponent<EndingSequenceController>();

            if (ending != null)
            {
                if (ending.Begin())
                    flow.SetFlag("ending_departure_started", true);
            }
            else
            {
                Debug.LogError("GameRoot上没有结局演出组件。", this);
            }

            return;
        }

        if (!flow.TryUseExit(_exitId, out string message))
        {
            // 暂时使用 Console，之后接正常反馈界面。
            Debug.Log(message, this);
        }
    }

    private static bool HasCalendarTravel(GameFlowController flow)
    {
        foreach (CalendarTravelRule rule in flow.CalendarTravelRules)
            if (rule != null && rule.fromStage == flow.CurrentStage) return true;
        return false;
    }
}
