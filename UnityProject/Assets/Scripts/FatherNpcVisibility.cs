using UnityEngine;

public class FatherNpcVisibility : MonoBehaviour
{
    private GameFlowController flow;

    private void Start()
    {
        flow = GameFlowController.Instance;

        if (flow != null)
        {
            flow.OnWorldContextChanged += RefreshVisibility;
        }

        RefreshVisibility();
    }

    private void OnDestroy()
    {
        if (flow != null)
        {
            flow.OnWorldContextChanged -= RefreshVisibility;
        }
    }

    private void RefreshVisibility()
    {
        if (flow != null &&
            flow.CurrentStage == StoryStage.HomePast2014)
        {
            gameObject.SetActive(false);
        }
    }
}
