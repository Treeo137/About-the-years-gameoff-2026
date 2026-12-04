
using System.Diagnostics;
using TMPro;
using UnityEngine;

public class TaskUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject taskPanel;
    [SerializeField] private TMP_Text taskNameText;
    [SerializeField] private TMP_Text taskContentText;

    // 显示任务
    public void ShowTask(string taskName, string taskContent)
    {
        if (!CheckReferences())
            return;

        taskNameText.text = taskName;
        taskContentText.text = taskContent;

        taskPanel.SetActive(true);
    }

    // 单独更新任务名称
    public void SetTaskName(string taskName)
    {
        if (taskNameText != null)
            taskNameText.text = taskName;
    }

    // 单独更新任务内容
    public void SetTaskContent(string taskContent)
    {
        if (taskContentText != null)
            taskContentText.text = taskContent;
    }

    // 隐藏任务栏
    public void HideTask()
    {
        if (taskPanel != null)
            taskPanel.SetActive(false);
    }

    // 检查 UI 引用
    private bool CheckReferences()
    {
        if (taskPanel == null ||
            taskNameText == null ||
            taskContentText == null)
        {
            UnityEngine.Debug.LogWarning("TaskUI: UI references are missing.", this);
            return false;
        }

        return true;
    }
}
