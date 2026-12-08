using UnityEngine;

// Runs the existing departure lines after the review UI releases input.
[RequireComponent(typeof(DialogueWorldInteractable2D))]
public sealed class EndingDepartureDialogue : MonoBehaviour
{
    [SerializeField] private InventoryUI inventory;

    private DialogueWorldInteractable2D interaction;
    private bool playing;
    private float retryAt;

    private void Awake()
    {
        interaction = GetComponent<DialogueWorldInteractable2D>();
    }

    private void Update()
    {
        GameFlowController flow = GameFlowController.Instance;
        if (flow == null || inventory == null || interaction == null ||
            !interaction.CanInteract || flow.HasFlag(interaction.CompletedFlag) ||
            Time.timeScale == 0f)
        {
            return;
        }

        DialogueUI dialogue = interaction.DialogueUI;
        if (dialogue == null || dialogue.IsOpen) return;

        if (playing)
        {
            // Normal completion is handled by the dialogue's configured Flag.
            // An interruption gets one fresh attempt once input settles.
            playing = false;
            retryAt = Time.unscaledTime + 1f;
        }

        if (Time.unscaledTime < retryAt ||
            (SceneTransitionController.Instance != null && SceneTransitionController.Instance.IsTransitioning) ||
            (StoryEventPlaybackBridge.Instance != null && StoryEventPlaybackBridge.Instance.IsPlaying) ||
            Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) ||
            Input.GetKey(KeyCode.Escape) || Input.GetKey(KeyCode.F))
        {
            return;
        }

        if (inventory.IsOpen)
        {
            inventory.Close();
            // Carry out the handoff in two frames so neither UI shares the input.
            return;
        }

        interaction.Interact();
        playing = dialogue.IsOpen;
    }
}
