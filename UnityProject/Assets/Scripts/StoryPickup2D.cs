using UnityEngine;
using UnityEngine.SceneManagement;

public enum StoryPickupMode
{
    Direct,
    AfterInspectionDialogue
}

public class StoryPickup2D : WorldInteractable2D
{
    [Header("Pickup")]
    [SerializeField] private StoryPickupMode pickupMode;
    [SerializeField] private ItemData item;

    [Tooltip("可留空；运行时会跨场景查找持久化背包。")]
    [SerializeField] private InventoryModel inventory;

    [Tooltip("调查模式使用；可留空，运行时会跨场景查找。")]
    [SerializeField] private DialogueUI dialogueUI;

    [Tooltip("调查模式使用；默认读取同物体上的组件。")]
    [SerializeField] private Interactable2D inspectionDialogue;

    [Header("Prompt")]
    [SerializeField] private string directPrompt = "Enter 获取";
    [SerializeField] private string inspectionPrompt = "Enter 调查";

    [Header("Visibility Conditions")]
    [Tooltip("留空表示所有阶段均可出现。")]
    [SerializeField] private StoryStage[] visibleStages;

    [Tooltip("留空表示不要求可见性 Flag。")]
    [SerializeField] private string visibilityRequiredFlag;
    [Tooltip("该 Flag 已存在时隐藏物品；留空表示不使用反向条件。")]
    [SerializeField] private string visibilityForbiddenFlag;

    [Header("Pickup Conditions")]
    [Tooltip("留空表示所有可见阶段均可拾取。")]
    [SerializeField] private StoryStage[] pickupStages;

    [Tooltip("留空表示不要求拾取前置 Flag。")]
    [SerializeField] private string pickupRequiredFlag;
    [Tooltip("该 Flag 已存在时禁止拾取；留空表示不使用反向条件。")]
    [SerializeField] private string pickupForbiddenFlag;

    [Header("Completion")]
    [Tooltip("拾取成功后设置；留空表示不设置。")]
    [SerializeField] private string completedFlag;

    [Header("Visibility")]
    [Tooltip(
        "可选。建议绑定不包含 StoryPickup2D 的子视觉根节点；" +
        "留空时自动切换子级 Renderer 与 Collider2D。"
    )]
    [SerializeField] private GameObject visibilityRoot;

    private GameFlowController flow;
    private GameFlowController subscribedFlow;
    private InventoryModel subscribedInventory;

    private Renderer[] renderers;
    private bool[] rendererInitialStates;
    private Collider2D[] colliders;
    private bool[] colliderInitialStates;

    private bool awaitingDialogue;
    private bool pickupInProgress;
    private bool isVisible;

    public override string Prompt
    {
        get
        {
            string configuredPrompt = pickupMode ==
                StoryPickupMode.AfterInspectionDialogue
                ? inspectionPrompt
                : directPrompt;

            if (!string.IsNullOrWhiteSpace(configuredPrompt))
            {
                return configuredPrompt;
            }

            return item == null
                ? base.Prompt
                : "Enter 获取：" + item.displayName;
        }
    }

    public override bool CanInteract =>
        base.CanInteract &&
        isVisible &&
        !awaitingDialogue &&
        !pickupInProgress &&
        HasRequiredDependencies() &&
        MeetsPickupConditions() &&
        !inventory.Contains(item);

    private void Awake()
    {
        if (inspectionDialogue == null)
        {
            inspectionDialogue = GetComponent<Interactable2D>();
        }

        CacheVisibilityComponents();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
        ResolveDependencies();
        RefreshState();
    }

    private void Start()
    {
        ResolveDependencies();
        RefreshState();
    }

    private void Update()
    {
        if (NeedsDependencyRefresh())
        {
            ResolveDependencies();
            RefreshState();
        }

        // DialogueUI 只在正常结束时执行完成回调。
        // Esc 或其他主动关闭路径在这里解除等待，但不会拾取。
        if (awaitingDialogue &&
            (dialogueUI == null || !dialogueUI.IsOpen))
        {
            awaitingDialogue = false;
            RefreshState();
        }
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnsubscribeFlow();
        UnsubscribeInventory();
        awaitingDialogue = false;
        pickupInProgress = false;
    }

    public override void Interact()
    {
        ResolveDependencies();
        RefreshState();

        if (!CanInteract)
        {
            return;
        }

        if (pickupMode == StoryPickupMode.Direct)
        {
            TryPickup();
            return;
        }

        if (dialogueUI.IsOpen)
            return;

        awaitingDialogue = true;
        inspectionDialogue.Interact(
            dialogueUI,
            HandleInspectionCompleted
        );

        // 没有有效对话数据时 Open 不会打开，不能因此获得物品。
        if (!dialogueUI.IsOpen)
        {
            awaitingDialogue = false;
            RefreshState();
        }
    }

    public void RefreshState()
    {
        ResolveDependencies();

        bool shouldBeVisible =
            item != null &&
            inventory != null &&
            !inventory.Contains(item) &&
            MeetsVisibilityConditions();

        SetVisible(shouldBeVisible);
    }

    private void HandleInspectionCompleted()
    {
        if (!awaitingDialogue)
        {
            return;
        }

        awaitingDialogue = false;
        TryPickup();
    }

    private void TryPickup()
    {
        if (pickupInProgress)
        {
            return;
        }

        pickupInProgress = true;
        ResolveDependencies();

        if (!HasRequiredDependencies() ||
            !MeetsVisibilityConditions() ||
            !MeetsPickupConditions())
        {
            pickupInProgress = false;
            RefreshState();
            return;
        }

        if (inventory.Contains(item))
        {
            pickupInProgress = false;
            RefreshState();
            return;
        }

        bool success = inventory.TryAdd(item);

        if (!success)
        {
            pickupInProgress = false;
            RefreshState();
            Debug.LogWarning(
                "无法获得物品：背包已满或物品配置无效。",
                this
            );
            return;
        }

        DialogueUI.ResolveActive(dialogueUI)?.TryShowItemAcquired(item);
        GameAudioController.PlayItemPickup();

        if (!string.IsNullOrWhiteSpace(completedFlag))
        {
            flow.SetFlag(completedFlag, true);
        }

        pickupInProgress = false;
        RefreshState();

        Debug.Log("获得：" + item.displayName, this);
    }

    private bool HasRequiredDependencies()
    {
        if (inventory == null || item == null)
        {
            return false;
        }

        if (RequiresFlow() && flow == null)
        {
            return false;
        }

        if (pickupMode == StoryPickupMode.AfterInspectionDialogue &&
            (dialogueUI == null || inspectionDialogue == null))
        {
            return false;
        }

        return true;
    }

    private bool MeetsVisibilityConditions()
    {
        return MeetsStageCondition(visibleStages) &&
               MeetsFlagCondition(visibilityRequiredFlag) &&
               MeetsForbiddenFlagCondition(visibilityForbiddenFlag);
    }

    private bool MeetsPickupConditions()
    {
        return MeetsVisibilityConditions() &&
               MeetsStageCondition(pickupStages) &&
               MeetsFlagCondition(pickupRequiredFlag) &&
               MeetsForbiddenFlagCondition(pickupForbiddenFlag);
    }

    private bool MeetsStageCondition(StoryStage[] stages)
    {
        if (stages == null || stages.Length == 0)
        {
            return true;
        }

        if (flow == null)
        {
            return false;
        }

        foreach (StoryStage stage in stages)
        {
            if (flow.CurrentStage == stage)
            {
                return true;
            }
        }

        return false;
    }

    private bool MeetsFlagCondition(string requiredFlag)
    {
        if (string.IsNullOrWhiteSpace(requiredFlag))
        {
            return true;
        }

        return flow != null && flow.HasFlag(requiredFlag);
    }

    private bool MeetsForbiddenFlagCondition(string forbiddenFlag)
    {
        return string.IsNullOrWhiteSpace(forbiddenFlag) ||
               (flow != null && !flow.HasFlag(forbiddenFlag));
    }

    private bool RequiresFlow()
    {
        return HasConfiguredStages(visibleStages) ||
               HasConfiguredStages(pickupStages) ||
               !string.IsNullOrWhiteSpace(visibilityRequiredFlag) ||
               !string.IsNullOrWhiteSpace(visibilityForbiddenFlag) ||
               !string.IsNullOrWhiteSpace(pickupRequiredFlag) ||
               !string.IsNullOrWhiteSpace(pickupForbiddenFlag) ||
               !string.IsNullOrWhiteSpace(completedFlag);
    }

    private bool HasConfiguredStages(StoryStage[] stages)
    {
        return stages != null && stages.Length > 0;
    }

    private bool NeedsDependencyRefresh()
    {
        return inventory == null ||
               (pickupMode == StoryPickupMode.AfterInspectionDialogue &&
                dialogueUI == null) ||
               (RequiresFlow() && flow == null);
    }

    private void ResolveDependencies()
    {
        if (inventory == null)
        {
            inventory = FindObjectOfType<InventoryModel>(true);
        }

        if (pickupMode == StoryPickupMode.AfterInspectionDialogue)
        {
            dialogueUI = DialogueUI.ResolveActive(dialogueUI);
        }

        flow = GameFlowController.Instance;

        SubscribeFlow(flow);
        SubscribeInventory(inventory);
    }

    private void SubscribeFlow(GameFlowController currentFlow)
    {
        if (subscribedFlow == currentFlow)
        {
            return;
        }

        UnsubscribeFlow();
        subscribedFlow = currentFlow;

        if (subscribedFlow != null)
        {
            subscribedFlow.OnWorldContextChanged += HandleWorldChanged;
            subscribedFlow.OnFlagChanged += HandleFlagChanged;
        }
    }

    private void UnsubscribeFlow()
    {
        if (subscribedFlow == null)
        {
            return;
        }

        subscribedFlow.OnWorldContextChanged -= HandleWorldChanged;
        subscribedFlow.OnFlagChanged -= HandleFlagChanged;
        subscribedFlow = null;
    }

    private void SubscribeInventory(InventoryModel currentInventory)
    {
        if (subscribedInventory == currentInventory)
        {
            return;
        }

        UnsubscribeInventory();
        subscribedInventory = currentInventory;

        if (subscribedInventory != null)
        {
            subscribedInventory.Changed += HandleInventoryChanged;
        }
    }

    private void UnsubscribeInventory()
    {
        if (subscribedInventory == null)
        {
            return;
        }

        subscribedInventory.Changed -= HandleInventoryChanged;
        subscribedInventory = null;
    }

    private void HandleWorldChanged()
    {
        RefreshState();
    }

    private void HandleFlagChanged(string flag, bool isSatisfied)
    {
        RefreshState();
    }

    private void HandleInventoryChanged()
    {
        RefreshState();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ResolveDependencies();
        RefreshState();
    }

    private void CacheVisibilityComponents()
    {
        renderers = GetComponentsInChildren<Renderer>(true);
        rendererInitialStates = new bool[renderers.Length];

        for (int index = 0; index < renderers.Length; index++)
        {
            rendererInitialStates[index] = renderers[index].enabled;
        }

        colliders = GetComponentsInChildren<Collider2D>(true);
        colliderInitialStates = new bool[colliders.Length];

        for (int index = 0; index < colliders.Length; index++)
        {
            colliderInitialStates[index] = colliders[index].enabled;
        }
    }

    private void SetVisible(bool visible)
    {
        isVisible = visible;

        if (visibilityRoot != null && visibilityRoot != gameObject)
        {
            visibilityRoot.SetActive(visible);
            return;
        }

        for (int index = 0; index < renderers.Length; index++)
        {
            if (renderers[index] != null)
            {
                renderers[index].enabled =
                    visible && rendererInitialStates[index];
            }
        }

        for (int index = 0; index < colliders.Length; index++)
        {
            if (colliders[index] != null)
            {
                colliders[index].enabled =
                    visible && colliderInitialStates[index];
            }
        }
    }
}
