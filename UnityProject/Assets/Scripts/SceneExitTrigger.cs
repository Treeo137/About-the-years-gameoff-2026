using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class SceneExitTrigger : MonoBehaviour
{
    [SerializeField] private string _targetSceneName;
    [SerializeField] private string _targetEntryId;

    private void Awake()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log(
    $"出口 {gameObject.name} 检测到：{other.gameObject.name}",
    this
);

        if (other.GetComponentInParent<PlayerMovement2D>() == null)
        {
            return;
        }

        TransitionPlayer();
    }

    protected virtual void TransitionPlayer()
    {
        SceneTransitionController controller =
            SceneTransitionController.Instance;

        if (controller == null)
        {
            return;
        }

        controller.TryTransition(
            _targetSceneName,
            _targetEntryId
        );
    }
}
