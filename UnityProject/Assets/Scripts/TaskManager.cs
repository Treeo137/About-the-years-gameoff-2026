using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class TaskManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TaskUI taskUI;

    [Header("Task Configurations")]
    [SerializeField] private TaskData[] tasks;

    // A room can recreate TaskManager while the same GameFlowController
    // continues the run. Keep superseded tasks scoped to that flow instance.
    private static readonly ConditionalWeakTable<GameFlowController, HashSet<TaskData>>
        supersededByFlow = new ConditionalWeakTable<GameFlowController, HashSet<TaskData>>();

    private GameFlowController flow;
    private HashSet<TaskData> supersededTasks;
    private TaskData currentTask;
    private bool started;

    private void Start()
    {
        started = true;
        BindFlow();
    }

    private void OnEnable()
    {
        if (started)
            BindFlow();
    }

    private void OnDisable()
    {
        if (!ReferenceEquals(flow, null))
        {
            flow.OnFlagChanged -= HandleFlagChanged;
            flow.OnWorldContextChanged -= RestoreTaskFromFlags;
        }

        flow = null;
        supersededTasks = null;
    }

    private void BindFlow()
    {
        if (flow != null)
            return;

        GameFlowController activeFlow = GameFlowController.Instance;
        if (activeFlow == null || taskUI == null)
        {
            ShowTask(null);
            Debug.LogWarning("TaskManager: Missing references.", this);
            return;
        }

        flow = activeFlow;
        supersededTasks = supersededByFlow.GetValue(flow, _ => new HashSet<TaskData>());
        flow.OnFlagChanged += HandleFlagChanged;
        flow.OnWorldContextChanged += RestoreTaskFromFlags;
        RestoreTaskFromFlags();
    }

    private void HandleFlagChanged(string flag, bool isSatisfied)
    {
        if (isSatisfied)
        {
            TaskData nextTask = FindEligibleTask(flag);
            if (nextTask != null && nextTask != currentTask)
            {
                if (currentTask != null)
                    supersededTasks.Add(currentTask);

                ShowTask(nextTask);
                return;
            }
        }

        if (CanShow(currentTask))
            return;

        // A revoked completion can reopen its own task if no task is active.
        ShowTask(isSatisfied ? null : FindEligibleTask(flag, matchCompletedFlag: true));
    }

    private bool CanShow(TaskData task)
    {
        return task != null &&
               flow != null &&
               task.Stage == flow.CurrentStage &&
               !supersededTasks.Contains(task) &&
               !string.IsNullOrWhiteSpace(task.TriggerFlag) &&
               !string.IsNullOrWhiteSpace(task.CompletedFlag) &&
               flow.HasFlag(task.TriggerFlag) &&
               !flow.HasFlag(task.CompletedFlag);
    }

    private TaskData FindEligibleTask(string changedFlag = null, bool matchCompletedFlag = false)
    {
        if (tasks == null)
            return null;

        foreach (TaskData task in tasks)
        {
            if (!CanShow(task))
                continue;

            string taskFlag = matchCompletedFlag ? task.CompletedFlag : task.TriggerFlag;
            if (changedFlag == null ||
                string.Equals(taskFlag.Trim(), changedFlag, StringComparison.Ordinal))
                return task;
        }

        return null;
    }

    private void RestoreTaskFromFlags()
    {
        ShowTask(CanShow(currentTask) ? currentTask : FindEligibleTask());
    }

    private void ShowTask(TaskData task)
    {
        currentTask = task;
        if (taskUI == null)
            return;

        if (task == null)
            taskUI.HideTask();
        else
            taskUI.ShowTask(task.TaskName, task.TaskContent);
    }
}
