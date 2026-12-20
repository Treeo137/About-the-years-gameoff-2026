using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventoryUI : MonoBehaviour
{
    [Header("逻辑对象")]
    [SerializeField] private InventoryModel inventory;
    [SerializeField] private PlayerMovement2D playerMovement;
    [SerializeField] private DialogueUI dialogueUI;
    [SerializeField] private GameSettingsController settingsController;
    [SerializeField] private TravelValidationCoordinator travelCoordinator;

    [Header("整体界面")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private TMP_Text infoText;

    [Header("栏目：物品、年历、设置")]
    [SerializeField] private TMP_Text[] tabTexts = new TMP_Text[3];

    [Header("进入年历后的剧情说明")]
    [Tooltip("初次回忆：HomePresentInitial，可前往2015年。")]
    [SerializeField, TextArea(2, 4)] private string calendarInitialDescription = "那些熟悉的物件，还记得你与父亲共度的日子。";
    [Tooltip("前往宿舍：HomePresentAfter2015。")]
    [SerializeField, TextArea(2, 4)] private string calendarAfter2015Description = "离家的那一天，或许还留在随身带走的物件里。";
    [Tooltip("再次回忆：HomePresentAfterDorm，可前往2014年。")]
    [SerializeField, TextArea(2, 4)] private string calendarAfterDormDescription = "循着母亲留下的痕迹，再翻回那段旧时光。";

    [Header("物品八栏位")]
    [SerializeField] private GameObject slotsRoot;
    [SerializeField] private TMP_Text[] slotTexts = new TMP_Text[8];
    [SerializeField] private Image itemDescriptionIcon;

    [Header("年历")]
    [SerializeField] private GameObject calendarRoot;
    [SerializeField] private Image relicBox;
    [SerializeField] private Image relicIcon;
    [SerializeField] private TMP_Text[] digitTexts = new TMP_Text[6];
    [SerializeField] private Image[] digitBoxes = new Image[6];

    [Header("设置：显示、音量、键位介绍、返回标题")]
    [SerializeField] private GameObject settingsRoot;
    [SerializeField] private TMP_Text[] settingTexts = new TMP_Text[4];

    [Header("颜色")]
    [Tooltip("左侧栏目未选中时的颜色")]
    [SerializeField] private Color normalTextColor = Color.white;

    [Tooltip("物品、设置、年历数字和底部说明的普通文字颜色")]
    [SerializeField] private Color contentTextColor = Color.black;

    [SerializeField]
    private Color selectedTextColor =
        new Color(1f, 0.85f, 0.25f);

    [SerializeField] private Color normalBoxColor = Color.white;

    [SerializeField]
    private Color selectedBoxColor =
        new Color(1f, 0.9f, 0.65f);

    private const string KEY_BINDINGS_TEXT =
        "WASD/方向键：移动与选择\n" +
        "Enter：交互/确认  F：背包\n" +
        "Esc：返回/关闭界面";

    private const string TAB_GUIDE_TEXT =
        "按enter进入栏目，WSAD选择对应物品，esc退出当前栏目";

    private const float TabGuideFontScale = 0.875f;
    private const int NoSelectedSlot = -1;

    public event Action OnOpened;
    public bool IsOpen { get; private set; }
    private bool reviewManagedByTask;
    private bool taskReviewActive;
    private bool showTaskReviewDescriptions;

    private readonly ItemReviewProgress reviewProgress = new ItemReviewProgress();
    public ItemReviewProgress ReviewProgress => reviewProgress;

    // 0：物品；1：年历；2：设置
    private int selectedTab;
    private bool inContent;
    private int selectedSlot = NoSelectedSlot;

    // 0：物品框；1～6：六个日期数字
    private int calendarFocus;
    private int selectedCalendarItem;
    private readonly int[] digits = new int[6];

    private int selectedSetting;
    private bool movementWasEnabled;
    private Vector4 infoTextBaseMargin;
    private float infoTextBaseFontSize;

    private TravelValidationResult pendingTravelResult;
    private StoryStage pendingTravelStage;
    private ItemData pendingTravelItem;
    private int pendingTravelYear;
    private int pendingTravelMonth;
    private int pendingTravelDay;
    private int pendingCalendarFocus;

    private void Awake()
    {
        // Prefer this persistent UI's model over old scene-instance overrides.
        inventory = GetComponent<InventoryModel>() ?? inventory;
        PixelTextRendering.Configure(infoText);
        if (infoText != null)
        {
            infoTextBaseMargin = infoText.margin;
            infoTextBaseFontSize = infoText.fontSize;
        }
        if (relicBox != null)
        {
            // InventoryUI owns keyboard confirmation. A Button also receives
            // EventSystem Submit, so only pointer clicks enter through this route.
            Button oldButton = relicBox.GetComponent<Button>();
            if (oldButton != null) oldButton.enabled = false;
            EventTrigger trigger = relicBox.GetComponent<EventTrigger>() ?? relicBox.gameObject.AddComponent<EventTrigger>();
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(data =>
            {
                if (!(data is PointerEventData pointer) || pointer.button != PointerEventData.InputButton.Left) return;
                if (!IsOpen || !inContent || selectedTab != 1 || (dialogueUI != null && dialogueUI.IsOpen)) return;
                calendarFocus = 0;
                Refresh();
            });
            trigger.triggers.Add(click);
        }
        if (inventoryPanel != null)
        {
            inventoryPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (inventory != null)
        {
            inventory.Changed += HandleInventoryChanged;
        }
    }

    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.Changed -= HandleInventoryChanged;
        }

        Close();
        CancelPendingTravel();
    }

    private void Update()
    {
        // A travel confirmation owns these same keys until it closes.
        if (IsOpen && dialogueUI != null && dialogueUI.IsOpen) return;
        if (StoryEventPlaybackBridge.Instance != null &&
            StoryEventPlaybackBridge.Instance.IsPlaying)
        {
            return;
        }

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
                selectedSlot = NoSelectedSlot;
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
            return;
        }

        switch (selectedTab)
        {
            case 0:
                HandleSlotInput();
                break;

            case 1:
                HandleCalendarInput();
                break;

            case 2:
                HandleSettingsInput();
                break;
        }
    }

    public void Open()
    {
        if (IsOpen || !isActiveAndEnabled ||
            (StoryEventPlaybackBridge.Instance != null &&
             StoryEventPlaybackBridge.Instance.IsPlaying) ||
            (dialogueUI != null && dialogueUI.IsOpen))
        {
            return;
        }

        if (playerMovement == null ||
            inventory == null ||
            inventoryPanel == null ||
            settingsRoot == null || settingsController == null ||
            slotsRoot == null || calendarRoot == null || infoText == null ||
            tabTexts == null || tabTexts.Length < 3 || Array.Exists(tabTexts, text => text == null) ||
            slotTexts == null || slotTexts.Length < InventoryModel.Capacity ||
            Array.Exists(slotTexts, text => text == null))
        {
            Debug.LogError(
                "InventoryUI 的逻辑对象或界面引用没有绑定完整。",
                this
            );

            return;
        }

        movementWasEnabled = playerMovement.enabled;
        playerMovement.enabled = false;

        selectedTab = 0;
        inContent = false;
        ResetContentFocus();

        IsOpen = true;
        inventoryPanel.SetActive(true);
        if (!inventoryPanel.activeInHierarchy)
        {
            Close();
            return;
        }

        Refresh();
        if (IsOpen && inventoryPanel.activeInHierarchy)
            OnOpened?.Invoke();
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;

        if (inventoryPanel != null)
        {
            inventoryPanel.SetActive(false);
        }

        if (playerMovement != null)
        {
            playerMovement.enabled = movementWasEnabled;
        }
    }

    private void HandleTabInput()
    {
        if (UpPressed())
        {
            selectedTab = (selectedTab + 2) % 3;
            ResetContentFocus();
            Refresh();
        }
        else if (DownPressed())
        {
            selectedTab = (selectedTab + 1) % 3;
            ResetContentFocus();
            Refresh();
        }
        else if (ConfirmPressed())
        {
            ResetContentFocus();
            if (selectedTab == 0) selectedSlot = 0;
            inContent = true;
            Refresh();
        }
    }

    private void ResetContentFocus()
    {
        selectedSlot = NoSelectedSlot;
        calendarFocus = 0;
        selectedSetting = 0;
    }

    private void HandleSlotInput()
    {
        int row = selectedSlot / 2;
        int column = selectedSlot % 2;

        if (UpPressed())
        {
            row = (row + 3) % 4;
        }
        else if (DownPressed())
        {
            row = (row + 1) % 4;
        }
        else if (LeftPressed() || RightPressed())
        {
            column = 1 - column;
        }
        else if (ConfirmPressed())
        {
            ConfirmSelectedItemReview();
            return;
        }
        else
        {
            return;
        }

        selectedSlot = row * 2 + column;
        Refresh();
    }

    internal void BeginTaskReview()
    {
        reviewProgress.BeginReview(inventory.GetAllItems());
    }

    internal void SetTaskReviewState(bool managed, bool active, bool showEndingDescriptions)
    {
        reviewManagedByTask = managed;
        taskReviewActive = active;
        if (showTaskReviewDescriptions == showEndingDescriptions) return;

        showTaskReviewDescriptions = showEndingDescriptions;
        if (IsOpen && inContent && selectedTab == 0)
            RefreshSlots();
    }

    private void ConfirmSelectedItemReview()
    {
        if (GameSaveStore.IsRestoring || !taskReviewActive || inventory == null)
        {
            return;
        }

        ItemData item = inventory.GetItem(selectedSlot);
        reviewProgress.TryConfirmReview(inventory, item);
    }

    private void HandleCalendarInput()
    {
        if (LeftPressed())
        {
            calendarFocus = (calendarFocus + 6) % 7;
            Refresh();
        }
        else if (RightPressed())
        {
            calendarFocus = (calendarFocus + 1) % 7;
            Refresh();
        }
        else if (UpPressed() || DownPressed())
        {
            int direction = UpPressed() ? 1 : -1;

            if (calendarFocus == 0)
            {
                List<ItemData> items = inventory.GetAllItems();

                if (items.Count > 0)
                {
                    selectedCalendarItem =
                        (selectedCalendarItem - direction + items.Count)
                        % items.Count;
                }
            }
            else
            {
                int index = calendarFocus - 1;

                digits[index] =
                    (digits[index] + direction + 10) % 10;
            }

            Refresh();
        }
        else if (ConfirmPressed())
        {
            CheckDate();
        }
    }

    private void HandleSettingsInput()
    {
        if (UpPressed())
        {
            selectedSetting = (selectedSetting + 3) % 4;
            Refresh();
        }
        else if (DownPressed())
        {
            selectedSetting = (selectedSetting + 1) % 4;
            Refresh();
        }
        else if (LeftPressed() || RightPressed())
        {
            int direction = RightPressed() ? 1 : -1;

            if (selectedSetting == 0)
            {
                settingsController.ChangeDisplay(direction);
            }
            else if (selectedSetting == 1)
            {
                settingsController.ChangeVolume(direction);
            }

            Refresh();
        }
        else if (ConfirmPressed())
        {
            if (selectedSetting == 0 || selectedSetting == 1)
            {
                infoText.text = "使用左右键调整。";
            }
            else if (selectedSetting == 2)
            {
                infoText.text = KEY_BINDINGS_TEXT;
            }
            else
            {
                ReturnToTitle();
            }
        }
    }

    private void ReturnToTitle()
    {
        Close();

        if (!GameRoot.TryReturnToTitle(
                "SCN_Title",
                out string message))
        {
            Open();

            if (!IsOpen)
            {
                return;
            }

            selectedTab = 2;
            selectedSetting = 3;
            inContent = true;

            Refresh();
            infoText.text = message;
        }
    }

    private void Refresh()
    {
        infoText.color = contentTextColor;
        infoText.fontSize = inContent ? infoTextBaseFontSize : infoTextBaseFontSize * TabGuideFontScale;

        for (int i = 0; i < tabTexts.Length; i++)
        {
            tabTexts[i].color = i == selectedTab
                ? selectedTextColor
                : normalTextColor;
        }

        slotsRoot.SetActive(selectedTab == 0);
        calendarRoot.SetActive(selectedTab == 1);
        settingsRoot.SetActive(selectedTab == 2);

        switch (selectedTab)
        {
            case 0:
                RefreshSlots();
                break;

            case 1:
                SetItemDescriptionIcon(null);
                RefreshCalendar();
                break;

            case 2:
                SetItemDescriptionIcon(null);
                RefreshSettings();
                break;
        }

        if (!inContent)
            infoText.text = TAB_GUIDE_TEXT;
    }

    private void RefreshSlots()
    {
        for (int i = 0; i < slotTexts.Length; i++)
        {
            ItemData item = inventory.GetItem(i);

            slotTexts[i].text = item == null
                ? "-"
                : item.displayName;

            slotTexts[i].color =
                inContent && i == selectedSlot
                    ? selectedTextColor
                    : contentTextColor;
        }

        ItemData selectedItem = inContent ? inventory.GetItem(selectedSlot) : null;
        SetItemDescriptionIcon(selectedItem != null ? selectedItem.icon : null);
        infoText.text = selectedItem != null
            ? selectedItem.displayName + "：" + GetItemDescription(selectedItem)
            : string.Empty;
    }

    private void SetItemDescriptionIcon(Sprite icon)
    {
        if (itemDescriptionIcon == null) return;

        itemDescriptionIcon.sprite = icon;
        itemDescriptionIcon.enabled = icon != null;

        Vector4 margin = infoTextBaseMargin;
        if (icon != null)
            margin.x += itemDescriptionIcon.rectTransform.rect.width + 6f;
        if (infoText.margin != margin)
            infoText.margin = margin;
    }

    private string GetItemDescription(ItemData item)
    {
        GameFlowController flow = GameFlowController.Instance;
        bool useEndingDescription = reviewManagedByTask
            ? showTaskReviewDescriptions && ItemReviewProgress.IsTargetItem(item.itemId)
            : flow != null && flow.CurrentStage == StoryStage.Ending;
        if (useEndingDescription && !string.IsNullOrWhiteSpace(item.endingDescription))
        {
            return item.endingDescription;
        }

        return item.description;
    }

    private ItemData GetSelectedCalendarItem()
    {
        List<ItemData> items = inventory.GetAllItems();

        if (items.Count == 0)
        {
            selectedCalendarItem = 0;
            return null;
        }

        selectedCalendarItem = Mathf.Clamp(
            selectedCalendarItem,
            0,
            items.Count - 1
        );

        return items[selectedCalendarItem];
    }

    private string GetCalendarDescription()
    {
        GameFlowController flow = GameFlowController.Instance;
        if (flow == null) return string.Empty;

        switch (flow.CurrentStage)
        {
            case StoryStage.HomePresentInitial: return calendarInitialDescription;
            case StoryStage.HomePresentAfter2015: return calendarAfter2015Description;
            case StoryStage.HomePresentAfterDorm: return calendarAfterDormDescription;
            default: return string.Empty;
        }
    }

    private void RefreshCalendar()
    {
        ItemData item = GetSelectedCalendarItem();

        relicIcon.sprite = item == null ? null : item.icon;
        relicIcon.enabled = item != null && item.icon != null;

        relicBox.color =
            inContent && calendarFocus == 0
                ? selectedBoxColor
                : normalBoxColor;

        for (int i = 0; i < digits.Length; i++)
        {
            digitTexts[i].text = digits[i].ToString();

            bool selected =
                inContent && calendarFocus == i + 1;

            digitBoxes[i].color = selected
                ? selectedBoxColor
                : normalBoxColor;

            digitTexts[i].color = selected
                ? selectedTextColor
                : contentTextColor;
        }

        string description = GetCalendarDescription();
        if (item == null)
        {
            const string emptyRelicText = "暂无可选物品，探索获得物品后可在这里切换。";
            infoText.text = string.IsNullOrEmpty(description)
                ? emptyRelicText
                : description + "\n" + emptyRelicText;
        }
        else
        {
            infoText.text = string.IsNullOrEmpty(description) ? item.description : description;
        }

        if (inContent && travelCoordinator != null &&
            item != null &&
            TryGetCalendarDate(
                out int year,
                out int month,
                out int day))
        {
            TravelValidationResult preview =
                travelCoordinator.Evaluate(
                    GetCurrentStage(),
                    item,
                    year,
                    month,
                    day
                );

            if (preview.Type == TravelValidationResultType.Blocked &&
                travelCoordinator.HasConfigurationError)
            {
                infoText.text = travelCoordinator.LastError;
            }
        }
    }

    private void RefreshSettings()
    {
        settingTexts[0].text =
            "显示  < " + settingsController.DisplayLabel + " >";

        settingTexts[1].text =
            "音量  < " +
            Mathf.RoundToInt(
                settingsController.MasterVolume * 100f
            ) +
            "% >";

        settingTexts[2].text = "键位介绍";
        settingTexts[3].text = "返回标题";

        for (int i = 0; i < settingTexts.Length; i++)
        {
            settingTexts[i].color =
                inContent && i == selectedSetting
                    ? selectedTextColor
                    : contentTextColor;
        }

        switch (selectedSetting)
        {
            case 0:
                infoText.text =
                    "左右键选择窗口大小或无边框全屏。";
                break;

            case 1:
                infoText.text =
                    "左右键调整主音量，每次改变10%。";
                break;

            case 2:
                infoText.text = KEY_BINDINGS_TEXT;
                break;

            case 3:
                // 保存行为由GameRoot.TryReturnToTitle负责。
                // 这里不假定自动存档已经实现。
                infoText.text =
                    "按Enter返回标题，请确认进度已保存。";
                break;
        }
    }

    private void CheckDate()
    {
        ItemData item = GetSelectedCalendarItem();

        if (item == null)
        {
            infoText.text = "等待你往其中放入什么";
            return;
        }

        if (!TryGetCalendarDate(
                out int year,
                out int month,
                out int day))
        {
            infoText.text = "这不是一个有效的日期。";
            return;
        }

        GameFlowController flow = GameFlowController.Instance;

        if (flow == null)
        {
            infoText.text = "穿越系统尚未配置。";
            return;
        }

        if (travelCoordinator == null)
        {
            infoText.text =
                "穿越检验未配置：请绑定TravelValidationCoordinator。";
            return;
        }

        int previousFocus = calendarFocus;
        StoryStage originalStage = flow.CurrentStage;
        string submissionId = Guid.NewGuid().ToString("N");

        TravelValidationResult result =
            travelCoordinator.SubmitAnswer(
                submissionId,
                originalStage,
                item,
                year,
                month,
                day
            );

        HandleTravelResult(
            result,
            originalStage,
            item,
            year,
            month,
            day,
            previousFocus
        );
    }

    private void HandleTravelResult(
        TravelValidationResult result,
        StoryStage originalStage,
        ItemData item,
        int year,
        int month,
        int day,
        int previousFocus)
    {
        switch (result.Type)
        {
            case TravelValidationResultType.Success:
                GameAudioController.PlayCalendarCorrect();

                Close();

                ExecuteTravel(
                    originalStage,
                    item,
                    year,
                    month,
                    day,
                    previousFocus
                );
                break;

            case TravelValidationResultType.IncorrectAnswer:
                GameAudioController.PlayCalendarIncorrect();

                infoText.text =
                    "这个物品与日期没有产生变化。";
                break;

            case TravelValidationResultType.ShowHint:
                GameAudioController.PlayCalendarIncorrect();

                infoText.text =
                    travelCoordinator.GetHint(originalStage);
                break;

            case TravelValidationResultType.Blocked:
                infoText.text = string.IsNullOrWhiteSpace(
                    travelCoordinator.LastError)
                    ? "现在还不能前往这个时间。"
                    : travelCoordinator.LastError;
                break;

            case TravelValidationResultType.ExplorationIncomplete:
                BeginTravelConfirmation(
                    result,
                    originalStage,
                    item,
                    year,
                    month,
                    day,
                    previousFocus
                );
                break;
        }
    }

    private void BeginTravelConfirmation(
        TravelValidationResult result,
        StoryStage stage,
        ItemData item,
        int year,
        int month,
        int day,
        int previousFocus)
    {
        pendingTravelResult = result;
        pendingTravelStage = stage;
        pendingTravelItem = item;
        pendingTravelYear = year;
        pendingTravelMonth = month;
        pendingTravelDay = day;
        pendingCalendarFocus = previousFocus;

        Close();

        bool opened =
            dialogueUI != null &&
            dialogueUI.OpenChoices(
                new[] { "再看看", "继续穿越" },
                HandleTravelConfirmationChoice,
                CancelPendingTravel,
                "年历",
                "似乎还有一些地方没有调查，要不要再看看？"
            );

        if (!opened)
        {
            CancelPendingTravel();

            RestoreCalendarFeedback(
                "无法打开穿越确认，请检查DialogueChoiceUI配置。",
                previousFocus
            );
        }
    }

    private void HandleTravelConfirmationChoice(int selectedIndex)
    {
        if (selectedIndex != 1)
        {
            CancelPendingTravel();
            return;
        }

        TravelValidationResult result = pendingTravelResult;
        StoryStage stage = pendingTravelStage;
        ItemData item = pendingTravelItem;

        int year = pendingTravelYear;
        int month = pendingTravelMonth;
        int day = pendingTravelDay;
        int previousFocus = pendingCalendarFocus;

        bool confirmed =
            result != null &&
            travelCoordinator != null &&
            travelCoordinator.TryConfirmTravel(
                result,
                GetCurrentStage(),
                item,
                year,
                month,
                day,
                out CalendarTravelRule matchedRule
            ) &&
            matchedRule != null;

        ClearPendingTravel();

        if (!confirmed)
        {
            string message =
                travelCoordinator == null ||
                string.IsNullOrWhiteSpace(travelCoordinator.LastError)
                    ? "穿越条件已经发生变化，请重新确认。"
                    : travelCoordinator.LastError;

            RestoreCalendarFeedback(
                message,
                previousFocus
            );

            return;
        }

        ExecuteTravel(
            stage,
            item,
            year,
            month,
            day,
            previousFocus
        );
    }

    private void ExecuteTravel(
        StoryStage originalStage,
        ItemData item,
        int year,
        int month,
        int day,
        int previousFocus)
    {
        GameFlowController flow = GameFlowController.Instance;

        if (flow == null)
        {
            RestoreCalendarFeedback(
                "穿越系统尚未配置。",
                previousFocus
            );

            return;
        }

        bool accepted = flow.TryCalendarTravel(
            item,
            year,
            month,
            day,
            (succeeded, failureMessage) =>
            {
                // 异步切换结束时，这个UI可能已经被销毁。
                if (this == null)
                {
                    return;
                }

                if (succeeded)
                {
                    if (travelCoordinator != null)
                    {
                        travelCoordinator.ResetFailuresAfterSuccess(
                            originalStage
                        );
                    }

                    return;
                }

                RestoreCalendarFeedback(
                    string.IsNullOrWhiteSpace(failureMessage)
                        ? "穿越失败，已返回原地图。"
                        : failureMessage,
                    previousFocus
                );
            },
            out string message
        );

        if (accepted)
        {
            return;
        }

        RestoreCalendarFeedback(
            message,
            previousFocus
        );
    }

    private void RestoreCalendarFeedback(
        string message,
        int previousFocus)
    {
        if (!IsOpen)
        {
            Open();
        }

        if (!IsOpen)
        {
            return;
        }

        selectedTab = 1;
        calendarFocus = previousFocus;
        inContent = true;

        Refresh();
        infoText.text = message;
    }

    private void CancelPendingTravel()
    {
        if (travelCoordinator != null &&
            pendingTravelResult != null)
        {
            travelCoordinator.CancelConfirmation(
                pendingTravelResult
            );
        }

        ClearPendingTravel();
    }

    private void ClearPendingTravel()
    {
        pendingTravelResult = null;
        pendingTravelStage = default;
        pendingTravelItem = null;
        pendingTravelYear = 0;
        pendingTravelMonth = 0;
        pendingTravelDay = 0;
        pendingCalendarFocus = 0;
    }

    private StoryStage GetCurrentStage()
    {
        GameFlowController flow = GameFlowController.Instance;

        return flow != null
            ? flow.CurrentStage
            : pendingTravelStage;
    }

    private bool TryGetCalendarDate(
        out int year,
        out int month,
        out int day)
    {
        year = 2000 + digits[0] * 10 + digits[1];
        month = digits[2] * 10 + digits[3];
        day = digits[4] * 10 + digits[5];

        try
        {
            new DateTime(year, month, day);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private void HandleInventoryChanged()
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
