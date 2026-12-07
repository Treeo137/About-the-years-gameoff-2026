using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class TaskManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TaskUI taskUI;
    [SerializeField] private InventoryUI inventoryUI;

    [Header("Task Configurations")]
    [SerializeField] private TaskData[] tasks;

    // A room can recreate TaskManager while the same GameFlowController
    // continues the run. Keep superseded tasks scoped to that flow instance.
    private static readonly ConditionalWeakTable<GameFlowController, HashSet<TaskData>>
        supersededByFlow = new ConditionalWeakTable<GameFlowController, HashSet<TaskData>>();

    private GameFlowController flow;
    private HashSet<TaskData> supersededTasks;
    private TaskData currentTask;
    private TaskData startedReviewTask;
    private InventoryUI subscribedInventory;
    private bool managesReview;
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

        if (subscribedInventory != null)
        {
            subscribedInventory.OnOpened -= HandleInventoryOpened;
            subscribedInventory.ReviewProgress.OnItemReviewed -= HandleItemReviewed;
            subscribedInventory.SetTaskReviewState(managesReview, false, false);
        }
        subscribedInventory = null;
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
        BindInventory();
        RestoreTaskFromFlags();
    }

    private void BindInventory()
    {
        managesReview = tasks != null && Array.Exists(tasks, task => task != null &&
            task.CompletionMode == TaskCompletionMode.ItemReview &&
            !string.IsNullOrWhiteSpace(task.TriggerFlag) && !string.IsNullOrWhiteSpace(task.CompletedFlag));

        GameRoot root = GetComponentInParent<GameRoot>();
        subscribedInventory = inventoryUI != null ? inventoryUI :
            root != null ? root.GetComponentInChildren<InventoryUI>(true) : null;
        if (subscribedInventory == null) return;

        subscribedInventory.OnOpened += HandleInventoryOpened;
        subscribedInventory.ReviewProgress.OnItemReviewed += HandleItemReviewed;
    }

    private void HandleInventoryOpened()
    {
        if (GameSaveStore.IsRestoring || !CanShow(currentTask)) return;

        if (currentTask.CompletionMode == TaskCompletionMode.InventoryOpened)
        {
            flow.SetFlag(currentTask.CompletedFlag, true);
        }
        else if (currentTask.CompletionMode == TaskCompletionMode.ItemReview &&
                 startedReviewTask != currentTask)
        {
            startedReviewTask = currentTask;
            RefreshReviewState();
            UpdateReviewProgress();
        }
    }

    private void HandleItemReviewed(string itemId)
    {
        if (!GameSaveStore.IsRestoring && currentTask == startedReviewTask && CanShow(currentTask))
            UpdateReviewProgress();
    }

    private void UpdateReviewProgress()
    {
        ItemReviewProgress progress = subscribedInventory.ReviewProgress;
        taskUI.SetTaskContent($"回顾八件旧物 {progress.ReviewedCount}/8");
        if (progress.AllReviewed)
            flow.SetFlag(currentTask.CompletedFlag, true);
    }

    private void RefreshReviewState()
    {
        if (subscribedInventory == null) return;

        bool active = startedReviewTask != null && startedReviewTask == currentTask && CanShow(currentTask);
        bool showDescriptions = active || (startedReviewTask != null && flow != null &&
            flow.CurrentStage == startedReviewTask.Stage && flow.HasFlag(startedReviewTask.TriggerFlag) &&
            flow.HasFlag(startedReviewTask.CompletedFlag));
        subscribedInventory.SetTaskReviewState(managesReview, active, showDescriptions);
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
        {
            RefreshReviewState();
            return;
        }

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
        RefreshReviewState();
        if (taskUI == null)
            return;

        if (task == null)
            taskUI.HideTask();
        else if (task.CompletionMode == TaskCompletionMode.ItemReview)
        {
            string content = task == startedReviewTask && subscribedInventory != null
                ? $"回顾八件旧物 {subscribedInventory.ReviewProgress.ReviewedCount}/8"
                : "再重新看看那些重要的物品吧【按F打开背包】";
            taskUI.ShowTask(task.TaskName, content);
        }
        else
            taskUI.ShowTask(task.TaskName, task.TaskContent);
    }
}
