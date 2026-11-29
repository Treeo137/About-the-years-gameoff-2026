using System;
using System.Collections.Generic;

public enum TravelValidationResultType
{
    Success,
    IncorrectAnswer,
    ExplorationIncomplete,
    ShowHint,
    Blocked
}

[Serializable]
public sealed class ExplorationStageRule
{
    public StoryStage stage;
    public string puzzleId;
    public string[] requiredFlags;
    public bool checkItemCollection;
    public ItemData[] requiredItems;
}

public sealed class ExplorationEvaluation
{
    public ExplorationEvaluation(bool explorationComplete, bool itemCollectionComplete,
        IReadOnlyList<string> missingFlags, IReadOnlyList<ItemData> missingItems)
    {
        ExplorationComplete = explorationComplete;
        ItemCollectionComplete = itemCollectionComplete;
        MissingFlags = missingFlags;
        MissingItems = missingItems;
    }

    public bool ExplorationComplete { get; }
    public bool ItemCollectionComplete { get; }
    public IReadOnlyList<string> MissingFlags { get; }
    public IReadOnlyList<ItemData> MissingItems { get; }
}

public sealed class TravelValidationResult
{
    public TravelValidationResult(TravelValidationResultType type,
        ExplorationEvaluation exploration, CalendarTravelRule matchedRule, int failureCount)
    {
        Type = type;
        Exploration = exploration;
        MatchedRule = matchedRule;
        FailureCount = failureCount;
    }

    public TravelValidationResultType Type { get; }
    public ExplorationEvaluation Exploration { get; }
    public CalendarTravelRule MatchedRule { get; }
    public int FailureCount { get; }
    public bool CanTravel => Type == TravelValidationResultType.Success;
    public bool RequiresConfirmation =>
        Type == TravelValidationResultType.ExplorationIncomplete &&
        MatchedRule != null;
}

public interface ITravelFlagReader { bool HasFlag(string flag); }
public interface ITravelInventoryReader { bool Contains(ItemData item); }
