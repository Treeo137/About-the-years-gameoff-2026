using UnityEngine;

public class StoryExitInteraction : WorldInteractable2D
{
    [SerializeField] private string _exitId;

    [Tooltip("勾选：走入触发框自动离开；不勾选：Enter离开")]
    [SerializeField] private bool _automatic;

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

        // 仅最终阶段的家大门启动结局演出。
        if (_exitId == "HomeOutside" &&
            flow.CurrentStage == StoryStage.HomePresentAfter2014)
        {
            EndingSequenceController ending =
                flow.GetComponent<EndingSequenceController>();

            if (ending != null)
            {
                ending.Begin();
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
}
