using System;
using UnityEngine;

[RequireComponent(typeof(Interactable2D))]
public class DialogueWorldInteractable2D : WorldInteractable2D
{
    [SerializeField] private DialogueUI _dialogueUI;
    [SerializeField] private NpcFacing _npcFacing;
    [Header("Story Progress")]
    [Tooltip("留空表示所有剧情阶段均可调查。")]
    [SerializeField] private StoryStage[] _availableStages;
    [Tooltip("启用后使用直接父级的时间组，忽略手动填写的阶段列表。")]
    [SerializeField] private bool _useParentStoryStage;
    [Tooltip("留空表示不要求前置 Flag。")]
    [SerializeField] private string _requiredFlag;
    [Tooltip("该 Flag 已存在时禁止调查；留空表示不使用反向条件。")]
    [SerializeField] private string _forbiddenFlag;
    [Tooltip("仅在对话正常结束时设置；Esc 取消不会设置。")]
    [SerializeField] private string _completedFlag;
    [Tooltip("可选：正常读完后获得物品；已经拥有时不会重复添加。")]
    [SerializeField] private ItemData _rewardItem;
    [SerializeField] private string _rewardFlag;

    private Interactable2D _dialogueInteraction;

    public string RequiredFlag => _requiredFlag;
    public string ForbiddenFlag => _forbiddenFlag;
    public string CompletedFlag => _completedFlag;
    public DialogueUI DialogueUI =>
        _dialogueUI = global::DialogueUI.ResolveActive(_dialogueUI);

    public override bool CanInteract =>
        !GameSaveStore.IsRestoring && base.CanInteract && MeetsStoryConditions();

    private void Awake()
    {
        _dialogueInteraction = GetComponent<Interactable2D>();

        _dialogueUI = global::DialogueUI.ResolveActive(_dialogueUI);
    }

    public override void Interact() => OpenInteraction(null);

    internal void OpenInteraction(Action onCompleted)
    {
        if (!CanInteract)
        {
            return;
        }

        _dialogueUI = global::DialogueUI.ResolveActive(_dialogueUI);

        if (_dialogueUI == null || _dialogueInteraction == null)
        {
            Debug.LogWarning("NPC 对话组件没有配置完整。", this);
            return;
        }

        if (_dialogueUI.IsOpen) return;

        SceneTransitionController transition =
            SceneTransitionController.Instance;

        Transform player = transition != null
            ? transition.PlayerTransform
            : null;

        // 有转向组件时，先面向玩家。
        if (_npcFacing != null && player != null)
        {
            _npcFacing.FaceTowards(player);
        }

        // 调用原有对话逻辑。
        _dialogueInteraction.InteractWithConditionalCompletion(
            _dialogueUI,
            variant => CreateCompletionCallback(variant, onCompleted)
        );
    }

    internal string GetSelectedCompletionFlag() =>
        ResolveCompletionFlag(_dialogueInteraction?.FindConditionalDialogue());

    private Action CreateCompletionCallback(ConditionalDialogue variant, Action onCompleted)
    {
        string completedFlag = ResolveCompletionFlag(variant);
        return () =>
        {
            OnDialogueCompleted(completedFlag);
            onCompleted?.Invoke();
        };
    }

    private string ResolveCompletionFlag(ConditionalDialogue variant)
    {
        string completedFlag = _completedFlag;
        if (variant != null)
        {
            switch (variant.completionMode)
            {
                case ConditionalDialogueCompletion.Override:
                    completedFlag = variant.completedFlag;
                    break;
                case ConditionalDialogueCompletion.None:
                    completedFlag = null;
                    break;
            }
        }

        return completedFlag;
    }

    private void OnDialogueCompleted(string completedFlag)
    {
        if (_rewardItem != null)
        {
            InventoryModel inventory = FindObjectOfType<InventoryModel>();
            bool alreadyOwned = inventory != null && inventory.Contains(_rewardItem);
            if (inventory == null ||
                (!alreadyOwned && !inventory.TryAdd(_rewardItem)))
            {
                Debug.LogWarning("无法获得物品：背包已满或未配置。", this);
                return;
            }
            if (!alreadyOwned)
            {
                DialogueUI?.TryShowItemAcquired(_rewardItem);
                GameAudioController.PlayItemPickup();
            }
            GameFlowController.Instance?.SetFlag(_rewardFlag, true);
        }

        if (string.IsNullOrWhiteSpace(completedFlag))
        {
            return;
        }

        GameFlowController flow =
            GameFlowController.Instance;

        if (flow != null)
        {
            flow.SetFlag(completedFlag, true);
        }
    }

    private bool MeetsStoryConditions()
    {
        bool hasStages =
            _availableStages != null && _availableStages.Length > 0;
        bool hasRequiredFlag =
            !string.IsNullOrWhiteSpace(_requiredFlag);
        bool hasForbiddenFlag =
            !string.IsNullOrWhiteSpace(_forbiddenFlag);

        if (!_useParentStoryStage && !hasStages && !hasRequiredFlag && !hasForbiddenFlag)
        {
            return true;
        }

        GameFlowController flow = GameFlowController.Instance;

        if (flow == null)
        {
            return false;
        }

        if (hasRequiredFlag && !flow.HasFlag(_requiredFlag))
        {
            return false;
        }


        if (hasForbiddenFlag && flow.HasFlag(_forbiddenFlag))
        {
            return false;
        }

        if (_useParentStoryStage)
        {
            Transform stageParent = transform.parent;
            return stageParent != null &&
                StoryStageHierarchy.TryResolve(stageParent.name, out StoryStage stage) &&
                flow.CurrentStage == stage;
        }

        if (!hasStages)
        {
            return true;
        }

        foreach (StoryStage stage in _availableStages)
        {
            if (flow.CurrentStage == stage)
            {
                return true;
            }
        }

        return false;
    }
}
