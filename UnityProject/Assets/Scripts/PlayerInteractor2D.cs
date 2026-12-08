using UnityEngine;

public class PlayerInteractor2D : MonoBehaviour
{
    [Header("检测")]
    [SerializeField] private float interactionRadius = 1f;
    [Tooltip("调查对象所在物理层。旧数据为Nothing时，运行时自动回退到所有层，再只筛选可交互组件。")]
    [SerializeField] private LayerMask interactionLayers = Physics2D.AllLayers;

    [Header("界面：打开时禁止场景交互")]
    [SerializeField] private DialogueUI dialogueUI;
    [SerializeField] private InventoryUI inventoryUI;

    private WorldInteractable2D currentTarget;
    private void Awake()
    {
        if (interactionLayers.value == 0)
        {
            interactionLayers = Physics2D.AllLayers;
            Debug.LogWarning("玩家交互检测层为Nothing，已自动回退到所有层。请保存Prefab的交互层配置。", this);
        }
        ResolveInterfaces();
    }

    private void ResolveInterfaces()
    {
        dialogueUI = DialogueUI.ResolveActive(dialogueUI);
        if (inventoryUI == null || !inventoryUI.isActiveAndEnabled)
            inventoryUI = FindObjectOfType<InventoryUI>();
    }

    private void Update()
    {
        ResolveInterfaces();
        bool blocked =
            (dialogueUI != null && dialogueUI.IsOpen) ||
            (inventoryUI != null && inventoryUI.IsOpen) ||
            (StoryEventPlaybackBridge.Instance != null &&
             StoryEventPlaybackBridge.Instance.IsPlaying);

        if (blocked ||
            Input.GetKeyDown(KeyCode.F) ||
            Input.GetKeyDown(KeyCode.Escape))
        {
            currentTarget = null;
            return;
        }

        FindNearestTarget();

        bool confirmPressed =
            Input.GetKeyDown(KeyCode.Return) ||
            Input.GetKeyDown(KeyCode.KeypadEnter);

        if (confirmPressed && currentTarget != null)
        {
            currentTarget.Interact();
            currentTarget = null;
        }
    }

    private void FindNearestTarget()
    {
        currentTarget = null;
        float nearestDistance = float.PositiveInfinity;

        Collider2D[] hits = Physics2D.OverlapCircleAll(
            transform.position,
            interactionRadius,
            interactionLayers.value == 0 ? Physics2D.AllLayers : interactionLayers.value
        );

        foreach (Collider2D hit in hits)
        {
            WorldInteractable2D target =
                hit.GetComponentInParent<WorldInteractable2D>();

            if (target == null || !target.CanInteract ||
                (target.TryGetComponent(out StoryAutoDialogueTrigger automaticTrigger) && automaticTrigger.AutomaticOnly))
            {
                continue;
            }

            // Furniture pivots can be far from their accessible trigger edge.
            float distance = (hit.ClosestPoint(transform.position) -
                (Vector2)transform.position).sqrMagnitude;

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                currentTarget = target;
            }
        }
    }

    private void OnDisable()
    {
        currentTarget = null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            transform.position,
            interactionRadius
        );
    }
}
