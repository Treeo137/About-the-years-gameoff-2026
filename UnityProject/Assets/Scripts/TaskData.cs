
using UnityEngine;

public enum TaskCompletionMode
{
    StoryFlag = 0,
    InventoryOpened = 1,
    ItemReview = 2,
    StageExit = 3
}

[CreateAssetMenu(
    fileName = "CFG_Task_New",
    menuName = "GameOff/Task Data"
)]
public class TaskData : ScriptableObject
{
    [Header("Task Information")]
    [SerializeField] private string taskId;
    [SerializeField] private string taskName;

    [TextArea(2, 5)]
    [SerializeField] private string taskContent;

    [Header("Story Conditions")]
    [SerializeField] private StoryStage stage;

    [Tooltip("任务出现时需要满足的 Flag")]
    [SerializeField] private string triggerFlag;

    [Tooltip("任务完成时需要满足的 Flag")]
    [SerializeField] private string completedFlag;

    [SerializeField] private TaskCompletionMode completionMode;

    public TaskCompletionMode CompletionMode => completionMode;
    public string TaskId => taskId;
    public string TaskName => taskName;
    public string TaskContent => taskContent;
    public StoryStage Stage => stage;
    public string TriggerFlag => triggerFlag;
    public string CompletedFlag => completedFlag;
}
