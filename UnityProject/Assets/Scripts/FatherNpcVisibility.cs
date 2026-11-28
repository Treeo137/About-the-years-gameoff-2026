using UnityEngine;

public class FatherNpcVisibility : MonoBehaviour
{
    private void Start()
    {
        GameFlowController flow = GameFlowController.Instance;

        if (flow != null &&
            flow.CurrentStage == StoryStage.HomePast2014)
        {
            gameObject.SetActive(false);
        }
    }
}
