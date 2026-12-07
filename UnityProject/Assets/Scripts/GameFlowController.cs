using System;
using System.Collections.Generic;
using UnityEngine;

public enum StoryStage
{
    HomePresentInitial = 0,
    HomePast2015 = 1,
    HomePresentAfter2015 = 2,
    DormFuture = 3,
    HomePresentAfterDorm = 4,
    HomePast2014 = 5,
    Ending = 6,
    HomePresentAfter2014 = 7
}


[Serializable]
public class CalendarTravelRule
{
    public StoryStage fromStage;

    public ItemData requiredRelic;

    [Tooltip("留空表示暂不检查额外剧情条件")]
    public string requiredFlag;

    public int year;
    public int month;
    public int day;

    public StoryStage toStage;

    public string targetSceneName;
    public string targetEntryId;
}

[Serializable]
public class StoryExitRule
{
    [Tooltip("例如 HomeOutside 或 DormOutside")]
    public string exitId;

    public StoryStage fromStage;

    [Tooltip("留空表示暂不检查额外剧情条件")]
    public string requiredFlag;

    public StoryStage toStage;

    public int targetYear;

    public string targetSceneName;
    public string targetEntryId;
}

public class GameFlowController : MonoBehaviour
{
    public static GameFlowController Instance
    {
        get;
        private set;
    }

    [Header("原型初始状态，之后由统一状态或存档提供")]
    [SerializeField]
    private StoryStage _currentStage =
        StoryStage.HomePresentInitial;

    [SerializeField] private int _currentYear = 2016;

    [Header("年历穿越规则")]
    [SerializeField] private CalendarTravelRule[] _calendarRules;

    [Header("剧情出口规则")]
    [SerializeField] private StoryExitRule[] _exitRules;

    [Header("仅用于当前原型测试的已满足条件")]
    [SerializeField] private string[] _initialFlags;

    private readonly HashSet<string> _flags =
        new HashSet<string>();

    public StoryStage CurrentStage => _currentStage;
    public int CurrentYear => _currentYear;
    public string[] ExportFlags()
    {
        var result = new List<string>(_flags);
        result.Sort(StringComparer.Ordinal);
        return result.ToArray();
    }

    public void RestoreState(StoryStage stage, int year, string[] flags)
    {
        _currentStage = stage;
        _currentYear = year;
        _flags.Clear();
        if (flags != null)
            foreach (string flag in flags)
                if (!string.IsNullOrWhiteSpace(flag)) _flags.Add(flag.Trim());
        OnWorldContextChanged?.Invoke();
    }
    public IReadOnlyList<CalendarTravelRule> CalendarTravelRules =>
        _calendarRules ?? Array.Empty<CalendarTravelRule>();

    // 房间外观等模块可以订阅这个事件。
    public event Action OnWorldContextChanged;
    public event Action<string, bool> OnFlagChanged;
    public event Action<StoryStage, StoryStage> OnContextTransitionCompleted;
    public event Action<StoryStage, string> OnContextTransitionFailed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;

        if (GameSaveStore.PendingRestore != null)
        {
            GameSnapshot snapshot = GameSaveStore.PendingRestore;
            RestoreState(snapshot.stage, snapshot.year, snapshot.flags);
            return;
        }

        if (_initialFlags != null)
        {
            foreach (string flag in _initialFlags)
            {
                if (!string.IsNullOrWhiteSpace(flag))
                {
                    _flags.Add(flag.Trim());
                }
            }
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool HasFlag(string flag)
    {
        return string.IsNullOrWhiteSpace(flag) ||
               _flags.Contains(flag.Trim());
    }

    // 临时对接入口：由剧情系统通知条件变化。

    public void SetFlag(string flag, bool isSatisfied)
    {
        if (string.IsNullOrWhiteSpace(flag))
        {
            return;
        }

        flag = flag.Trim();

        bool changed;

        if (isSatisfied)
        {
            changed = _flags.Add(flag);
        }
        else
        {
            changed = _flags.Remove(flag);
        }

        if (changed)
        {
            OnFlagChanged?.Invoke(flag, isSatisfied);
        }
    }


    public bool TryCalendarTravel(
        ItemData relic,
        int year,
        int month,
        int day,
        out string message)
    {
        return TryCalendarTravel(
            relic, year, month, day, null, out message);
    }

    public bool TryCalendarTravel(
        ItemData relic,
        int year,
        int month,
        int day,
        Action<bool, string> onCompleted,
        out string message)
    {
        if (_calendarRules != null)
        {
            foreach (CalendarTravelRule rule in _calendarRules)
            {
                if (rule.fromStage != _currentStage ||
                    rule.requiredRelic != relic ||
                    rule.year != year ||
                    rule.month != month ||
                    rule.day != day)
                {
                    continue;
                }

                if (!HasFlag(rule.requiredFlag))
                {
                    message = "现在还不能前往这个时间。";
                    return false;
                }

                return TryChangeContext(
                    rule.toStage,
                    rule.year,
                    rule.targetSceneName,
                    rule.targetEntryId,
                    onCompleted,
                    out message
                );
            }
        }

        message = "这个信物与日期没有产生变化。";
        return false;
    }

    public bool TryUseExit(string exitId, out string message)
    {
        StoryExitRule rule = FindAllowedExit(exitId);
        if (rule == null)
        {
            message = "现在还不能离开这里。";
            return false;
        }

        return TryChangeContext(
            rule.toStage, rule.targetYear, rule.targetSceneName, rule.targetEntryId, null, out message);
    }

    public bool CanUseExit(string exitId) => FindAllowedExit(exitId) != null;

    private StoryExitRule FindAllowedExit(string exitId)
    {
        if (GameSaveStore.IsRestoring || _exitRules == null || string.IsNullOrWhiteSpace(exitId))
            return null;

        foreach (StoryExitRule rule in _exitRules)
        {
            if (rule != null && rule.exitId == exitId && rule.fromStage == _currentStage)
                return HasFlag(rule.requiredFlag) ? rule : null;
        }

        return null;
    }

    private bool TryChangeContext(
        StoryStage nextStage,
        int nextYear,
        string sceneName,
        string entryId,
        Action<bool, string> callerCompletion,
        out string message)
    {
        SceneTransitionController transition =
            SceneTransitionController.Instance;

        if (transition == null)
        {
            message = "没有找到地图切换控制器。";
            return false;
        }

        StoryStage previousStage = _currentStage;
        int previousYear = _currentYear;

        // 新地图的 Start() 可以读取到新的阶段和年份。
        _currentStage = nextStage;
        _currentYear = nextYear;

        bool accepted = transition.TryTransition(
            sceneName,
            entryId,
            null,
            "Open",
            0f,
            (succeeded, failureMessage) =>
            {
                if (succeeded)
                {
                    OnWorldContextChanged?.Invoke();
                    OnContextTransitionCompleted?.Invoke(
                        previousStage, nextStage);
                    callerCompletion?.Invoke(true, string.Empty);
                    return;
                }

                _currentStage = previousStage;
                _currentYear = previousYear;
                transition.RefreshCharacterAppearance();
                OnWorldContextChanged?.Invoke();
                OnContextTransitionFailed?.Invoke(
                    previousStage,
                    string.IsNullOrWhiteSpace(failureMessage)
                        ? "地图切换失败，已返回原地图。"
                        : failureMessage);
                callerCompletion?.Invoke(
                    false,
                    string.IsNullOrWhiteSpace(failureMessage)
                        ? "地图切换失败，已返回原地图。"
                        : failureMessage);
            }
        );

        if (!accepted)
        {
            _currentStage = previousStage;
            _currentYear = previousYear;

            message = "暂时无法切换，请检查场景配置。";
            return false;
        }

        message = "";
        GameAudioController.PlaySceneTransition();
        return true;
    }
}
