
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

public class TaskUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject taskPanel;
    [FormerlySerializedAs("taskTitle")]
    [SerializeField] private TMP_Text taskNameText;
    [FormerlySerializedAs("taskContent")]
    [SerializeField] private TMP_Text taskContentText;

    private const float TitleTop = 3.2f;
    private const float ContentTop = 19f;
    private const float TitleInset = 4f;
    private const float ContentInset = 9f;
    private const float BottomInset = 4f;
    private const float TextGap = 2f;

    private float minimumPanelHeight;

    public bool IsVisible => taskPanel != null && taskPanel.activeSelf;

    private void Awake()
    {
        PixelTextRendering.Configure(taskNameText);
        PixelTextRendering.Configure(taskContentText);
        if (taskPanel != null && taskPanel.transform is RectTransform panel)
            minimumPanelHeight = panel.rect.height;
        HideTask();
    }

    // 显示任务
    public void ShowTask(string taskName, string taskContent)
    {
        if (!CheckReferences())
            return;

        taskNameText.text = taskName;
        taskContentText.text = taskContent;

        taskPanel.SetActive(true);
        LayoutText();
    }

    // 单独更新任务名称
    public void SetTaskName(string taskName)
    {
        if (taskNameText == null) return;
        taskNameText.text = taskName;
        if (IsVisible) LayoutText();
    }

    // 单独更新任务内容
    public void SetTaskContent(string taskContent)
    {
        if (taskContentText == null) return;
        taskContentText.text = taskContent;
        if (IsVisible) LayoutText();
    }

    private void LayoutText()
    {
        if (taskNameText == null || taskContentText == null ||
            !(taskPanel.transform is RectTransform panel)) return;

        float width = panel.rect.width;
        if (width <= 2f * ContentInset) return;

        float titleHeight = PlaceText(taskNameText, width, TitleInset, TitleTop);
        float contentTop = Mathf.Max(ContentTop, TitleTop + titleHeight + TextGap);
        float contentHeight = PlaceText(taskContentText, width, ContentInset, contentTop);
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
            Mathf.Max(minimumPanelHeight, contentTop + contentHeight + BottomInset));
    }

    private static float PlaceText(TMP_Text label, float panelWidth, float inset, float top)
    {
        label.enableWordWrapping = true;
        label.enableAutoSizing = false;
        float width = panelWidth - 2f * inset;
        float height = Mathf.Ceil(label.GetPreferredValues(label.text, width, float.PositiveInfinity).y);

        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(inset, -top);
        rect.sizeDelta = new Vector2(width, height);
        return height;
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
