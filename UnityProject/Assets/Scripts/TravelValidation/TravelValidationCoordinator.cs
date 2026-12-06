using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class TravelValidationStageConfiguration
{
    public StoryStage stage;
    public string puzzleId;
    public string[] requiredFlags;
    public bool checkItemCollection;
    public ItemData[] requiredItems;

    [TextArea(2, 5)]
    public string hintText;

    public ExplorationStageRule ToExplorationRule()
    {
        return new ExplorationStageRule
        {
            stage = stage,
            puzzleId = puzzleId,
            requiredFlags = requiredFlags,
            checkItemCollection = checkItemCollection,
            requiredItems = requiredItems
        };
    }
}

public sealed class TravelValidationCoordinator : MonoBehaviour
{
    [Header("现有系统引用")]
    [SerializeField] private GameFlowController flow;
    [SerializeField] private InventoryModel inventory;

    [Header("按剧情阶段配置；每个阶段只能有一项")]
    [SerializeField]
    private TravelValidationStageConfiguration[] stageConfigurations;

    [SerializeField, Min(1)]
    private int hintThreshold = TravelValidator.DefaultHintThreshold;

    private TravelValidator validator;

    public TravelFailureState[] ExportFailures()
    {
        return TryInitialize() ? validator.ExportFailures() : Array.Empty<TravelFailureState>();
    }

    public bool IsReady => TryInitialize();

    // Read-only evaluation: visiting the front door must not count as a failed answer.
    public bool TryEvaluateExploration(StoryStage stage, out ExplorationEvaluation evaluation)
    {
        evaluation = null;
        if (!TryPrepareStage(stage)) return false;
        TravelValidationStageConfiguration configuration = FindSingleStageConfiguration(stage, out _);
        evaluation = new ExplorationEvaluator(new GameFlowFlagReader(flow),
            new InventoryItemReader(inventory)).Evaluate(configuration.ToExplorationRule());
        return true;
    }
    public bool HasConfigurationError { get; private set; }
    public string LastError { get; private set; }

    private void Awake()
    {
        TryInitialize();
    }

    public TravelValidationResult Evaluate(
        StoryStage stage,
        ItemData relic,
        int year,
        int month,
        int day)
    {
        if (!TryPrepareStage(stage))
        {
            return Blocked();
        }

        TravelValidationResult result = validator.Evaluate(
            stage, relic, year, month, day);

        SetBlockedFeedback(result);
        return result;
    }

    public TravelValidationResult SubmitAnswer(
        string submissionId,
        StoryStage stage,
        ItemData relic,
        int year,
        int month,
        int day)
    {
        if (!TryPrepareStage(stage))
        {
            return Blocked();
        }

        TravelValidationResult result = validator.SubmitAnswer(
            submissionId, stage, relic, year, month, day);

        SetBlockedFeedback(result);
        return result;
    }

    public bool TryConfirmTravel(
        TravelValidationResult pendingResult,
        StoryStage currentStage,
        ItemData selectedRelic,
        int year,
        int month,
        int day,
        out CalendarTravelRule matchedRule)
    {
        matchedRule = null;

        if (!TryPrepareStage(currentStage))
        {
            return false;
        }

        bool confirmed = validator.TryConfirmTravel(
            pendingResult,
            currentStage,
            selectedRelic,
            year,
            month,
            day,
            out matchedRule);

        if (!confirmed)
        {
            LastError = "穿越条件已经发生变化，请重新确认。";
        }

        return confirmed;
    }

    public void CancelConfirmation(TravelValidationResult pendingResult)
    {
        if (validator != null)
        {
            validator.CancelConfirmation(pendingResult);
        }
    }

    public void ResetFailuresAfterSuccess(StoryStage originalStage)
    {
        if (TryInitialize())
        {
            validator.ResetFailuresAfterSuccess(originalStage);
        }
    }

    public string GetHint(StoryStage stage)
    {
        TravelValidationStageConfiguration configuration =
            FindSingleStageConfiguration(stage, out bool duplicate);

        if (!duplicate && configuration != null &&
            !string.IsNullOrWhiteSpace(configuration.hintText))
        {
            return configuration.hintText;
        }

        return "也许应该再仔细调查一下。";
    }

    private bool TryInitialize()
    {
        if (validator != null)
        {
            return true;
        }

        if (flow == null)
        {
            flow = GetComponent<GameFlowController>() ?? GameFlowController.Instance;
        }
        if (inventory == null) inventory = GetComponentInChildren<InventoryModel>(true);

        if (flow == null || inventory == null)
        {
            SetConfigurationError(
                "穿越检验未配置：请绑定 GameFlowController 和 InventoryModel。");
            return false;
        }

        var explorationRules = new List<ExplorationStageRule>();

        if (stageConfigurations != null)
        {
            foreach (TravelValidationStageConfiguration configuration
                     in stageConfigurations)
            {
                if (configuration != null)
                {
                    explorationRules.Add(configuration.ToExplorationRule());
                }
            }
        }

        validator = new TravelValidator(
            flow.CalendarTravelRules,
            explorationRules,
            new GameFlowFlagReader(flow),
            new InventoryItemReader(inventory),
            hintThreshold);

        if (GameSaveStore.PendingRestore != null)
            validator.RestoreFailures(GameSaveStore.PendingRestore.travelFailures);

        ClearError();
        return true;
    }

    private bool TryPrepareStage(StoryStage stage)
    {
        if (!TryInitialize())
        {
            return false;
        }

        TravelValidationStageConfiguration configuration =
            FindSingleStageConfiguration(stage, out bool duplicate);

        if (duplicate)
        {
            SetConfigurationError(
                "穿越检验配置错误：同一剧情阶段配置了多条探索规则。");
            return false;
        }

        if (configuration == null)
        {
            SetConfigurationError(
                "穿越检验配置错误：当前剧情阶段没有探索规则。");
            return false;
        }

        bool hasCalendarRule = false;

        foreach (CalendarTravelRule rule in flow.CalendarTravelRules)
        {
            if (rule != null && rule.fromStage == stage)
            {
                hasCalendarRule = true;
                if (rule.requiredRelic == null)
                {
                    SetConfigurationError("穿越检验配置错误：" + stage + " 的年历信物为空或资源引用丢失。");
                    return false;
                }
                try { new DateTime(rule.year, rule.month, rule.day); }
                catch (ArgumentOutOfRangeException)
                {
                    SetConfigurationError("穿越检验配置错误：" + stage + " 的年历日期无效。");
                    return false;
                }
            }
        }

        if (!hasCalendarRule)
        {
            SetConfigurationError(
                "穿越检验配置错误：当前剧情阶段没有年历答案规则。");
            return false;
        }

        ClearError();
        return true;
    }

    private TravelValidationStageConfiguration FindSingleStageConfiguration(
        StoryStage stage,
        out bool duplicate)
    {
        duplicate = false;
        TravelValidationStageConfiguration found = null;

        if (stageConfigurations == null)
        {
            return null;
        }

        foreach (TravelValidationStageConfiguration configuration
                 in stageConfigurations)
        {
            if (configuration == null || configuration.stage != stage)
            {
                continue;
            }

            if (found != null)
            {
                duplicate = true;
                return null;
            }

            found = configuration;
        }

        return found;
    }

    private void SetBlockedFeedback(TravelValidationResult result)
    {
        if (result.Type == TravelValidationResultType.Blocked &&
            string.IsNullOrWhiteSpace(LastError))
        {
            if (result.MatchedRule == null)
            {
                SetConfigurationError(
                    "穿越检验配置错误：当前阶段的探索或年历规则无效。");
            }
            else
            {
                LastError = "现在还不能前往这个时间。";
            }
        }
    }

    private void SetConfigurationError(string message)
    {
        HasConfigurationError = true;
        LastError = message;
    }

    private void ClearError()
    {
        HasConfigurationError = false;
        LastError = string.Empty;
    }

    private static TravelValidationResult Blocked()
    {
        return new TravelValidationResult(
            TravelValidationResultType.Blocked,
            null,
            null,
            0);
    }
}
