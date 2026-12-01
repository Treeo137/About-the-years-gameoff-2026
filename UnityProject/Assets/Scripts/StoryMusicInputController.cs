using UnityEngine;

/// <summary>
/// Handles the one story-level music action that is not a world interaction.
/// It writes only the configured flag; audio/animation remains owned by the
/// presentation layer.
/// </summary>
public sealed class StoryMusicInputController : MonoBehaviour
{
    [SerializeField] private StoryStage availableStage = StoryStage.HomePast2015;
    [SerializeField] private KeyCode playKey = KeyCode.L;
    [SerializeField] private string requiredFlag = "homework_2015_attempted";
    [SerializeField] private string completedFlag = "music_2015_started";

    private void Update()
    {
        if (!Input.GetKeyDown(playKey))
        {
            return;
        }

        if (StoryEventPlaybackBridge.Instance != null &&
            StoryEventPlaybackBridge.Instance.IsPlaying)
        {
            return;
        }

        DialogueUI dialogue = FindObjectOfType<DialogueUI>(true);
        InventoryUI inventory = FindObjectOfType<InventoryUI>(true);
        if ((dialogue != null && dialogue.IsOpen) ||
            (inventory != null && inventory.IsOpen))
        {
            return;
        }

        GameFlowController flow = GameFlowController.Instance;
        if (flow == null || flow.CurrentStage != availableStage ||
            !flow.HasFlag(requiredFlag) || flow.HasFlag(completedFlag))
        {
            return;
        }

        GameAudioController.PlayBackgroundMusic();
        flow.SetFlag(completedFlag, true);
    }
}
