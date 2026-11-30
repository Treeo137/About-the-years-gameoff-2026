
using System;
using UnityEngine;

public class TaskManager : MonoBehaviour
{
    [Serializable]
    public class TaskRule
    {
        public string taskId;
        public StoryStage stage;

        public string title;

        [TextArea(2, 4)]
        public string content;

        public string[] requiredFlags;
        public string[] completionFlags;
    }

    [Header("References")]
    [SerializeField] private TaskUI taskUI;

    [Header("Task Rules")]
    [SerializeField] private TaskRule[] tasks;

    private GameFlowController flow;

    private void Start()
    {
        flow = GameFlowController.Instance;

        if (flow == null || taskUI == null)
        {
            UnityEngine.Debug.LogWarning(
                "TaskManager references are missing.",
                this
            );
            return;
        }

        flow.OnFlagChanged += HandleFlagChanged;
        flow.OnWorldContextChanged += RefreshTask;

        RefreshTask();
    }

    private void OnDestroy()
    {
        if (flow != null)
        {
            flow.OnFlagChanged -= HandleFlagChanged;
            flow.OnWorldContextChanged -= RefreshTask;
        }
    }

    private void HandleFlagChanged(
        string flag, bool isSatisfied)
    {
        RefreshTask();
    }

    private bool AllFlagsSatisfied(string[] flags)
    {
        if (flags == null || flags.Length == 0)
        {
            return false;
        }

        foreach (string flag in flags)
        {
            if (string.IsNullOrWhiteSpace(flag) ||
                !flow.HasFlag(flag))
            {
                return false;
            }
        }

        return true;
    }

    public void RefreshTask()
    {
        if (flow == null || taskUI == null)
        {
            return;
        }

        if (tasks != null)
        {
            foreach (TaskRule task in tasks)
            {
                if (task == null ||
                    task.stage != flow.CurrentStage)
                {
                    continue;
                }

                if (!AllFlagsSatisfied(task.requiredFlags))
                {
                    continue;
                }

                if (AllFlagsSatisfied(task.completionFlags))
                {
                    continue;
                }

                taskUI.Show(task.title, task.content);
                return;
            }
        }

        taskUI.Hide();
    }
}
