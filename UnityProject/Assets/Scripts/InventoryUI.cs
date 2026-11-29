using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryUI : MonoBehaviour
{
    [Header("逻辑对象")]
    [SerializeField] private InventoryModel inventory;
    [SerializeField] private PlayerMovement2D playerMovement;
    [SerializeField] private DialogueUI dialogueUI;

    [Header("整体界面")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private TMP_Text infoText;

    [Header("栏目：物品、信物、线索、年历")]
    [SerializeField] private TMP_Text[] tabTexts = new TMP_Text[4];

    [Header("八个栏位，按从左到右、从上到下绑定")]
    [SerializeField] private GameObject slotsRoot;
    [SerializeField] private TMP_Text[] slotTexts = new TMP_Text[8];

    [Header("年历")]
    [SerializeField] private GameObject calendarRoot;
    [SerializeField] private Image relicBox;
    [SerializeField] private Image relicIcon;

    [Tooltip("年份十位、年份个位、月份、日期")]
    [SerializeField] private TMP_Text[] digitTexts = new TMP_Text[4];

    [SerializeField] private Image[] digitBoxes = new Image[4];

    [Header("推理")]
    [SerializeField] private string calendarInferenceId;

    [Header("颜色")]
    [SerializeField] private Color normalTextColor = Color.white;

    [SerializeField]
    private Color selectedTextColor =
        new Color(1f, 0.85f, 0.25f);

    [SerializeField]
    private Color normalBoxColor =
        new Color(0.15f, 0.17f, 0.2f, 1f);

    [SerializeField]
    private Color selectedBoxColor =
        new Color(0.5f, 0.4f, 0.12f, 1f);

    public bool IsOpen { get; private set; }

    // 0：物品，1：信物，2：线索，3：年历
    private int selectedTab;

    // false：左侧栏目；true：右侧内容
    private bool inContent;

    private int selectedSlot;

    // 0：信物框，1～4：四个数字
    private int calendarFocus;

    // 初始四个数字全部为 0。
    private readonly int[] digits = new int[4];

    private bool movementWasEnabled;

    private void Awake()
    {
        inventoryPanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (inventory != null)
        {
            inventory.Changed += HandleInventoryChanged;
        }

        if (ClueManager.Instance != null)
        {
            ClueManager.Instance.OnClueObtained.AddListener(HandleClueObtained);
        }
    }

    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.Changed -= HandleInventoryChanged;
        }

        if (ClueManager.Instance != null)
        {
            ClueManager.Instance.OnClueObtained.RemoveListener(HandleClueObtained);
        }

        if (IsOpen)
        {
            Close();
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F))
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }

            // 打开这帧不再继续处理其他菜单输入。
            return;
        }

        if (!IsOpen)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (inContent)
            {
                inContent = false;
                Refresh();
            }
            else
            {
                Close();
            }

            return;
        }

        if (!inContent)
        {
            HandleTabInput();
        }
        else if (selectedTab == 3)
        {
            HandleCalendarInput();
        }
        else
        {
            HandleSlotInput();
        }
    }

    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        // 对话期间暂时不允许打开背包。
        if (dialogueUI != null && dialogueUI.IsOpen)
        {
            return;
        }

        if (playerMovement == null)
        {
            Debug.LogError(
                "InventoryUI 没有绑定 Player Movement。",
                this
            );

            return;
        }

        movementWasEnabled = playerMovement.enabled;
        playerMovement.enabled = false;

        selectedTab = 0;
        selectedSlot = 0;
        calendarFocus = 0;
        inContent = false;

        IsOpen = true;
        inventoryPanel.SetActive(true);

        Refresh();
    }


    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;

        // 退出播放或销毁场景时，面板可能已经不存在。
        if (inventoryPanel != null)
        {
            inventoryPanel.SetActive(false);
        }

        // 人物也可能已随场景一起销毁。
        if (playerMovement != null)
        {
            playerMovement.enabled = movementWasEnabled;
        }
    }



    private void HandleTabInput()
    {
        if (UpPressed())
        {
            selectedTab = (selectedTab + 3) % 4;
            selectedSlot = 0;
            calendarFocus = 0;
            Refresh();
        }
        else if (DownPressed())
        {
            selectedTab = (selectedTab + 1) % 4;
            selectedSlot = 0;
            calendarFocus = 0;
            Refresh();
        }
        else if (ConfirmPressed())
        {
            inContent = true;
            Refresh();
        }
    }

    private void HandleSlotInput()
    {
        int row = selectedSlot / 2;
        int column = selectedSlot % 2;

        bool changed = false;

        if (UpPressed())
        {
            row = (row + 3) % 4;
            changed = true;
        }
        else if (DownPressed())
        {
            row = (row + 1) % 4;
            changed = true;
        }
        else if (LeftPressed() || RightPressed())
        {
            column = 1 - column;
            changed = true;
        }

        if (changed)
        {
            selectedSlot = row * 2 + column;
            Refresh();
        }

        // 暂时只浏览，不在这里实现使用或送礼。
        if (ConfirmPressed())
        {
            Refresh();
        }
    }

    private void HandleCalendarInput()
    {
        if (LeftPressed())
        {
            calendarFocus = (calendarFocus + 4) % 5;
            Refresh();
        }
        else if (RightPressed())
        {
            calendarFocus = (calendarFocus + 1) % 5;
            Refresh();
        }
        else if (calendarFocus > 0 && UpPressed())
        {
            int index = calendarFocus - 1;
            digits[index] = (digits[index] + 1) % 10;
            Refresh();
        }
        else if (calendarFocus > 0 && DownPressed())
        {
            int index = calendarFocus - 1;
            digits[index] = (digits[index] + 9) % 10;
            Refresh();
        }
        else if (ConfirmPressed())
        {
            if (calendarFocus == 0)
            {
                Refresh();
            }
            else
            {
                CheckDate();
            }
        }
    }

    private void Refresh()
    {
        for (int i = 0; i < tabTexts.Length; i++)
        {
            tabTexts[i].color = i == selectedTab
                ? selectedTextColor
                : normalTextColor;
        }

        bool calendarSelected = selectedTab == 3;

        slotsRoot.SetActive(!calendarSelected);
        calendarRoot.SetActive(calendarSelected);

        if (calendarSelected)
        {
            RefreshCalendar();
        }
        else
        {
            RefreshSlots();
        }
    }

    private void RefreshSlots()
    {
        ClueData selectedClue = null;

        if (selectedTab == 2)
        {
            var clues = ClueManager.Instance != null
                ? ClueManager.Instance.GetObtainedConfigs()
                : new List<ClueData>();

            for (int i = 0; i < slotTexts.Length; i++)
            {
                slotTexts[i].text = i < clues.Count ? clues[i].displayName : "—";
                slotTexts[i].color =
                    inContent && i == selectedSlot
                        ? selectedTextColor
                        : normalTextColor;
            }

            if (selectedSlot < clues.Count)
                selectedClue = clues[selectedSlot];

            infoText.text = selectedClue == null
                ? "还没有获得任何线索。"
                : selectedClue.description +
                    (string.IsNullOrEmpty(selectedClue.sourceDescription)
                        ? ""
                        : $"\n（来源：{selectedClue.sourceDescription}）");
        }
        else
        {
            ItemCategory category = selectedTab == 0
                ? ItemCategory.Item
                : ItemCategory.Relic;

            for (int i = 0; i < slotTexts.Length; i++)
            {
                ItemData item = inventory.GetItem(category, i);

                slotTexts[i].text = item == null
                    ? "—"
                    : item.displayName;

                slotTexts[i].color =
                    inContent && i == selectedSlot
                        ? selectedTextColor
                        : normalTextColor;
            }

            ItemData selectedItem =
                inventory.GetItem(category, selectedSlot);

            infoText.text = selectedItem == null
                ? "这个栏位还没有东西。"
                : selectedItem.description;
        }
    }

    private void RefreshCalendar()
    {
        ItemData relic = inventory.CalendarRelic;

        relicIcon.sprite = relic == null ? null : relic.icon;

        // 没有图标时隐藏，避免 Image 显示一个白方块。
        relicIcon.enabled =
            relic != null && relic.icon != null;

        relicBox.color =
            inContent && calendarFocus == 0
                ? selectedBoxColor
                : normalBoxColor;

        for (int i = 0; i < digits.Length; i++)
        {
            digitTexts[i].text = digits[i].ToString();

            digitBoxes[i].color =
                inContent && calendarFocus == i + 1
                    ? selectedBoxColor
                    : normalBoxColor;

            digitTexts[i].color =
                inContent && calendarFocus == i + 1
                    ? selectedTextColor
                    : normalTextColor;
        }

        infoText.text = relic == null
            ? "等待你往其中放入什么"
            : relic.description;
    }

    private void CheckDate()
    {
        ItemData relic = inventory.CalendarRelic;

        if (relic == null)
        {
            infoText.text = "等待你往其中放入什么";
            return;
        }

        int year = 2000 + digits[0] * 10 + digits[1];
        int month = digits[2];
        int day = digits[3];

        try
        {
            DateTime date = new DateTime(year, month, day);
        }
        catch (ArgumentOutOfRangeException)
        {
            infoText.text = "这不是一个有效的日期。";
            return;
        }

        string dateStr = $"{year:0000}-{month:00}-{day:00}";

        if (string.IsNullOrEmpty(calendarInferenceId))
        {
            infoText.text = "日期已输入，但没有配置推理 ID。";
            Debug.LogWarning("[InventoryUI] calendarInferenceId 未配置");
            return;
        }

        if (InferenceManager.Instance == null)
        {
            infoText.text = "推理系统尚未就绪。";
            return;
        }

        InferenceResult result = InferenceManager.Instance.SubmitAnswer(
            calendarInferenceId, dateStr);

        ApplyInferenceFeedback(result, dateStr);
    }

    private void ApplyInferenceFeedback(InferenceResult result, string dateStr)
    {
        if (InferenceManager.Instance.TryGetConfig(calendarInferenceId, out var config))
        {
            InferenceManager.Instance.TryGetState(calendarInferenceId, out var state);
            int attempts = state?.attemptCount ?? 0;

            switch (result)
            {
                case InferenceResult.Correct:
                    infoText.text = $"日期正确：{dateStr}。穿越功能即将接入。"
                        + (config.successFeedback ?? "");
                    Debug.Log($"[InventoryUI] ✓ 推理正确：{dateStr} ({calendarInferenceId}), 总尝试 {attempts} 次");
                    return;

                case InferenceResult.Wrong:
                    infoText.text = $"这个日期没有发生什么。"
                        + (config.failureFeedback ?? "")
                        + $"\n（已尝试 {attempts} 次）";
                    Debug.Log($"[InventoryUI] ✗ 推理错误：{dateStr} ({calendarInferenceId}), 尝试 {attempts}");
                    return;

                case InferenceResult.HintShown:
                    infoText.text = $"这个日期还是不对。"
                        + (config.hintText ?? "")
                        + $"\n（这是一个提示）";
                    Debug.Log($"[InventoryUI] 💡 已显示提示，尝试次数={attempts}");
                    return;

                case InferenceResult.NeedMoreClues:
                    infoText.text = "还缺少线索，暂时无法判断这个日期是否正确。";
                    Debug.Log($"[InventoryUI] ⚠ 需要更多线索才能提交推理");
                    return;

                case InferenceResult.AlreadySolved:
                    infoText.text = "这个推理已经验证过了。";
                    return;

                case InferenceResult.Locked:
                    infoText.text = "这个推理目前无法提交。";
                    Debug.LogWarning($"[InventoryUI] InferenceResult.Locked — inferenceId='{calendarInferenceId}' 未注册或状态异常");
                    return;
            }
        }
        else
        {
            switch (result)
            {
                case InferenceResult.Correct:
                    infoText.text = $"日期正确：{dateStr}。穿越功能即将接入。";
                    break;
                case InferenceResult.Wrong:
                    infoText.text = $"这个日期没有发生什么。";
                    break;
                case InferenceResult.HintShown:
                    infoText.text = $"这个日期还是不对。";
                    break;
                case InferenceResult.NeedMoreClues:
                    infoText.text = "还缺少线索，暂时无法判断。";
                    break;
                case InferenceResult.AlreadySolved:
                    infoText.text = "这个推理已经验证过了。";
                    break;
                default:
                    infoText.text = $"提交结果：{result}";
                    break;
            }
        }
    }

    private void HandleInventoryChanged()
    {
        if (IsOpen)
        {
            Refresh();
        }
    }

    private void HandleClueObtained(ClueData clue)
    {
        if (IsOpen)
        {
            Refresh();
        }
    }

    private bool UpPressed()
    {
        return Input.GetKeyDown(KeyCode.W) ||
               Input.GetKeyDown(KeyCode.UpArrow);
    }

    private bool DownPressed()
    {
        return Input.GetKeyDown(KeyCode.S) ||
               Input.GetKeyDown(KeyCode.DownArrow);
    }

    private bool LeftPressed()
    {
        return Input.GetKeyDown(KeyCode.A) ||
               Input.GetKeyDown(KeyCode.LeftArrow);
    }

    private bool RightPressed()
    {
        return Input.GetKeyDown(KeyCode.D) ||
               Input.GetKeyDown(KeyCode.RightArrow);
    }

    private bool ConfirmPressed()
    {
        return Input.GetKeyDown(KeyCode.Return) ||
               Input.GetKeyDown(KeyCode.KeypadEnter);
    }
}
