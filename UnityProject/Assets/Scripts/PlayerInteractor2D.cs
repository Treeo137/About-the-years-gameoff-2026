using UnityEngine;

public class PlayerInteractor2D : MonoBehaviour
{
    [Header("检测")]
    [SerializeField] private float interactionRadius = 1f;
    [SerializeField] private LayerMask interactionLayers;

    [Header("界面：打开时禁止场景交互")]
    [SerializeField] private DialogueUI dialogueUI;
    [SerializeField] private InventoryUI inventoryUI;

    private WorldInteractable2D currentTarget;
    private int effectiveInteractionLayers;

    private void Awake()
    {
        // Older GameRoot prefabs can deserialize this field as Nothing after
        // project layer changes. Story interactions use Default, so keep those
        // scenes playable without requiring every placed object to be edited.
        effectiveInteractionLayers = interactionLayers.value != 0
            ? interactionLayers.value
            : 1 << LayerMask.NameToLayer("Default");

        if (dialogueUI == null)
        {
            dialogueUI = FindObjectOfType<DialogueUI>(true);
        }

        if (inventoryUI == null)
        {
            inventoryUI = FindObjectOfType<InventoryUI>(true);
        }
    }

    private void Update()
    {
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
            effectiveInteractionLayers
        );

        foreach (Collider2D hit in hits)
        {
            WorldInteractable2D target =
                hit.GetComponentInParent<WorldInteractable2D>();

            if (target == null || !target.CanInteract)
            {
                continue;
            }

            Vector2 nearestPoint = hit.ClosestPoint(transform.position);
            float distance = (nearestPoint - (Vector2)transform.position)
                .sqrMagnitude;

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
