
using TMPro;
using UnityEngine;

public class TaskUI : MonoBehaviour
{
    [Header("Task UI References")]
    [SerializeField] private GameObject taskPanel;
    [SerializeField] private TMP_Text taskTitle;
    [SerializeField] private TMP_Text taskContent;

    public bool IsVisible =>
        taskPanel != null && taskPanel.activeSelf;

    private void Awake()
    {
        Hide();
    }

    public void Show(string title, string content)
    {
        if (taskPanel == null ||
            taskTitle == null ||
            taskContent == null)
        {
            UnityEngine.Debug.LogWarning("TaskUI references are missing.", this);
            return;
        }

        taskTitle.text = title;
        taskContent.text = content;
        taskPanel.SetActive(true);
    }

    public void UpdateContent(string content)
    {
        if (taskContent != null)
        {
            taskContent.text = content;
        }
    }

    public void Hide()
    {
        if (taskPanel != null)
        {
            taskPanel.SetActive(false);
        }
    }

    [ContextMenu("Test Show Task")]
    public void TestShow()
    {
        Show("\u4efb\u52a1", "\u53bb\u6d17\u624b\u95f4");
    }

    [ContextMenu("Test Hide Task")]
    public void TestHide()
    {
        Hide();
    }
}
