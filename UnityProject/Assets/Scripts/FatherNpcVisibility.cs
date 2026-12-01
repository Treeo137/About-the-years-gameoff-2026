using UnityEngine;

public class FatherNpcVisibility : MonoBehaviour
{
    [Tooltip("只有明确列出的阶段才出现；为空时始终隐藏。2014 使用可控父亲，不显示此 NPC。")]
    [SerializeField] private StoryStage[] visibleStages = new StoryStage[0];
    [SerializeField] private string requiredFlag;
    [SerializeField] private string forbiddenFlag;
    private GameFlowController flow;

    private void Start()
    {
        flow = GameFlowController.Instance;

        if (flow != null)
        {
            flow.OnWorldContextChanged += RefreshVisibility;
            flow.OnFlagChanged += HandleFlagChanged;
        }

        RefreshVisibility();
    }

    private void OnDestroy()
    {
        if (flow != null)
        {
            flow.OnWorldContextChanged -= RefreshVisibility;
            flow.OnFlagChanged -= HandleFlagChanged;
        }
    }

    private void RefreshVisibility()
    {
        bool visible = flow != null && flow.CurrentStage != StoryStage.HomePast2014 &&
            System.Array.IndexOf(visibleStages, flow.CurrentStage) >= 0 &&
            flow.HasFlag(requiredFlag) &&
            (string.IsNullOrWhiteSpace(forbiddenFlag) || !flow.HasFlag(forbiddenFlag));
        gameObject.SetActive(visible);
    }

    private void HandleFlagChanged(string flag, bool value) => RefreshVisibility();
}
