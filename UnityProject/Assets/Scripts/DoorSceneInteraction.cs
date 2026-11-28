using UnityEngine;

public class DoorSceneInteraction : WorldInteractable2D
{
    [Header("目标地图")]
    [SerializeField] private string _targetSceneName;
    [SerializeField] private string _targetEntryId;

    [Header("可选开门动画")]
    [SerializeField] private Animator _doorAnimator;
    [SerializeField] private string _openTrigger = "Open";

    [Tooltip("等待开门动画播放的时间，没有动画时设为 0")]
    [SerializeField] private float _openingDuration;

    public override string Prompt => "Enter 开门";

    public override void Interact()
    {
        SceneTransitionController controller =
            SceneTransitionController.Instance;

        if (controller == null)
        {
            Debug.LogWarning("没有找到地图切换控制器。", this);
            return;
        }

        controller.TryTransition(
            _targetSceneName,
            _targetEntryId,
            _doorAnimator,
            _openTrigger,
            _openingDuration
        );
    }
}
