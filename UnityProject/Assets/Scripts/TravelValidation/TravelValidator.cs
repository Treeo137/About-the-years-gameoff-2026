using System;
using System.Collections.Generic;

public sealed class TravelValidator
{
    public const int DefaultHintThreshold = 3;
    private readonly IReadOnlyList<CalendarTravelRule> travelRules;
    private readonly IReadOnlyList<ExplorationStageRule> explorationRules;
    private readonly ExplorationEvaluator evaluator;
    private readonly ITravelFlagReader flags;
    private readonly bool dependenciesAvailable;
    private readonly Dictionary<string, int> failures = new Dictionary<string, int>();
    private readonly Dictionary<string, SubmissionRecord> submissions =
        new Dictionary<string, SubmissionRecord>();
    private readonly Dictionary<TravelValidationResult, ConfirmationRecord> confirmations =
        new Dictionary<TravelValidationResult, ConfirmationRecord>();

    public TravelValidator(IReadOnlyList<CalendarTravelRule> travelRules,
        IReadOnlyList<ExplorationStageRule> explorationRules, ITravelFlagReader flags,
        ITravelInventoryReader inventory, int hintThreshold = DefaultHintThreshold)
    {
        this.travelRules = travelRules;
        this.explorationRules = explorationRules;
        this.flags = flags;
        dependenciesAvailable = flags != null && inventory != null;
        evaluator = new ExplorationEvaluator(flags, inventory);
        HintThreshold = hintThreshold > 0 ? hintThreshold : DefaultHintThreshold;
    }

    public int HintThreshold { get; }

    public TravelFailureState[] ExportFailures()
    {
        var result = new List<TravelFailureState>();
        foreach (var pair in failures)
            result.Add(new TravelFailureState { puzzleId = pair.Key, count = pair.Value });
        result.Sort((a, b) => StringComparer.Ordinal.Compare(a.puzzleId, b.puzzleId));
        return result.ToArray();
    }

    public void RestoreFailures(TravelFailureState[] state)
    {
        failures.Clear();
        submissions.Clear();
        confirmations.Clear();
        if (state == null) return;
        foreach (TravelFailureState entry in state)
            if (entry != null && !string.IsNullOrWhiteSpace(entry.puzzleId) && entry.count > 0)
                failures[entry.puzzleId] = entry.count;
    }

    // Compatibility entry point. Validation is intentionally side-effect free.
    public TravelValidationResult Validate(StoryStage stage, ItemData relic,
        int year, int month, int day)
    {
        return Evaluate(stage, relic, year, month, day);
    }

    public TravelValidationResult Evaluate(StoryStage stage, ItemData relic,
        int year, int month, int day)
    {
        if (!TryGetStageConfiguration(stage, out ExplorationStageRule stageRule))
            return Result(TravelValidationResultType.Blocked, null, null, 0);

        ExplorationEvaluation exploration = evaluator.Evaluate(stageRule);
        string puzzleId = GetPuzzleId(stageRule);
        CalendarTravelRule answer = FindAnswer(stage, relic, year, month, day);
        if (answer == null)
        {
            int count = GetFailureCount(puzzleId);
            var type = exploration.ExplorationComplete && count >= HintThreshold
                ? TravelValidationResultType.ShowHint
                : TravelValidationResultType.IncorrectAnswer;
            return Result(type, exploration, null, count);
        }

        if (flags == null || !flags.HasFlag(answer.requiredFlag))
            return Result(TravelValidationResultType.Blocked, exploration, answer,
                GetFailureCount(puzzleId));

        var successType = exploration.ExplorationComplete || exploration.ItemCollectionComplete
            ? TravelValidationResultType.Success
            : TravelValidationResultType.ExplorationIncomplete;
        return Result(successType, exploration, answer, GetFailureCount(puzzleId));
    }

    public TravelValidationResult SubmitAnswer(string submissionId,
        StoryStage stage, ItemData relic, int year, int month, int day)
    {
        if (string.IsNullOrWhiteSpace(submissionId))
            return Result(TravelValidationResultType.Blocked, null, null, 0);

        var fingerprint = new SubmissionFingerprint(stage, relic, year, month, day);
        if (submissions.TryGetValue(submissionId, out SubmissionRecord previous))
        {
            return previous.Fingerprint.Equals(fingerprint)
                ? previous.Result
                : Result(TravelValidationResultType.Blocked, null, null, 0);
        }

        if (!TryGetStageConfiguration(stage, out ExplorationStageRule stageRule))
            return Result(TravelValidationResultType.Blocked, null, null, 0);

        ExplorationEvaluation exploration = evaluator.Evaluate(stageRule);
        string puzzleId = GetPuzzleId(stageRule);
        CalendarTravelRule answer = FindAnswer(stage, relic, year, month, day);
        TravelValidationResult result;

        if (answer == null)
        {
            int count = IncrementFailure(puzzleId);
            var type = exploration.ExplorationComplete && count >= HintThreshold
                ? TravelValidationResultType.ShowHint
                : TravelValidationResultType.IncorrectAnswer;
            result = Result(type, exploration, null, count);
            submissions[submissionId] = new SubmissionRecord(
                puzzleId, fingerprint, result);
            return result;
        }

        if (flags == null || !flags.HasFlag(answer.requiredFlag))
        {
            result = Result(TravelValidationResultType.Blocked, exploration, answer,
                GetFailureCount(puzzleId));
            submissions[submissionId] = new SubmissionRecord(
                puzzleId, fingerprint, result);
            return result;
        }

        var successType = exploration.ExplorationComplete || exploration.ItemCollectionComplete
            ? TravelValidationResultType.Success
            : TravelValidationResultType.ExplorationIncomplete;
        result = Result(successType, exploration, answer, GetFailureCount(puzzleId));
        submissions[submissionId] = new SubmissionRecord(puzzleId, fingerprint, result);

        if (result.RequiresConfirmation)
        {
            confirmations[result] = new ConfirmationRecord(
                puzzleId, stage, relic, year, month, day, answer);
        }

        return result;
    }

    public bool TryConfirmTravel(TravelValidationResult pendingResult,
        StoryStage currentStage, ItemData selectedRelic,
        int year, int month, int day,
        out CalendarTravelRule matchedRule)
    {
        matchedRule = null;
        if (pendingResult == null || !pendingResult.RequiresConfirmation ||
            !confirmations.TryGetValue(pendingResult, out ConfirmationRecord pending))
            return false;

        bool unchanged = pending.Stage == currentStage &&
            pending.Relic == selectedRelic && pending.Year == year &&
            pending.Month == month && pending.Day == day &&
            FindAnswer(currentStage, selectedRelic, year, month, day) == pending.Rule &&
            flags != null && flags.HasFlag(pending.Rule.requiredFlag);

        // Confirmation results are one-shot. Any context change requires a new submission.
        confirmations.Remove(pendingResult);
        if (!unchanged) return false;

        matchedRule = pending.Rule;
        return true;
    }

    public void CancelConfirmation(TravelValidationResult pendingResult)
    {
        if (pendingResult != null) confirmations.Remove(pendingResult);
    }

    public int GetFailureCount(string puzzleId)
    {
        return !string.IsNullOrWhiteSpace(puzzleId) && failures.TryGetValue(puzzleId, out int count)
            ? count : 0;
    }

    public void ResetFailures(string puzzleId)
    {
        if (string.IsNullOrWhiteSpace(puzzleId)) return;

        failures.Remove(puzzleId);
        RemoveRecordsForPuzzle(puzzleId);
    }

    public void ResetFailuresAfterSuccess(StoryStage stage)
    {
        if (TryGetExplorationRule(stage, out ExplorationStageRule rule))
            ResetFailures(GetPuzzleId(rule));
    }

    private CalendarTravelRule FindAnswer(StoryStage stage, ItemData relic,
        int year, int month, int day)
    {
        if (travelRules == null) return null;
        foreach (CalendarTravelRule rule in travelRules)
            if (rule != null && rule.fromStage == stage && rule.requiredRelic == relic &&
                rule.year == year && rule.month == month && rule.day == day) return rule;
        return null;
    }

    private bool TryGetStageConfiguration(StoryStage stage,
        out ExplorationStageRule stageRule)
    {
        stageRule = null;
        if (!dependenciesAvailable) return false;
        if (!TryGetExplorationRule(stage, out stageRule)) return false;
        if (travelRules == null) return false;

        bool foundRule = false;
        var answers = new HashSet<AnswerKey>();
        foreach (CalendarTravelRule rule in travelRules)
        {
            if (rule == null || rule.fromStage != stage) continue;
            if (!IsValidRule(rule)) return false;

            foundRule = true;
            if (!answers.Add(new AnswerKey(rule))) return false;
        }

        return foundRule;
    }

    private bool TryGetExplorationRule(StoryStage stage,
        out ExplorationStageRule foundRule)
    {
        foundRule = null;
        if (explorationRules == null) return false;

        foreach (ExplorationStageRule rule in explorationRules)
        {
            if (rule == null || rule.stage != stage) continue;
            if (foundRule != null) return false;
            foundRule = rule;
        }

        return foundRule != null;
    }

    private int IncrementFailure(string puzzleId)
    {
        int count = GetFailureCount(puzzleId) + 1;
        failures[puzzleId] = count;
        return count;
    }

    private static string GetPuzzleId(ExplorationStageRule rule)
    {
        return !string.IsNullOrWhiteSpace(rule.puzzleId) ? rule.puzzleId : rule.stage.ToString();
    }

    private static TravelValidationResult Result(TravelValidationResultType type,
        ExplorationEvaluation exploration, CalendarTravelRule rule, int failures)
    {
        return new TravelValidationResult(type, exploration, rule, failures);
    }

    private static bool IsValidRule(CalendarTravelRule rule)
    {
        if (rule.requiredRelic == null) return false;
        try
        {
            new DateTime(rule.year, rule.month, rule.day);
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private void RemoveRecordsForPuzzle(string puzzleId)
    {
        var submissionIds = new List<string>();
        foreach (KeyValuePair<string, SubmissionRecord> pair in submissions)
            if (pair.Value.PuzzleId == puzzleId) submissionIds.Add(pair.Key);
        foreach (string submissionId in submissionIds) submissions.Remove(submissionId);

        var pendingResults = new List<TravelValidationResult>();
        foreach (KeyValuePair<TravelValidationResult, ConfirmationRecord> pair in confirmations)
            if (pair.Value.PuzzleId == puzzleId) pendingResults.Add(pair.Key);
        foreach (TravelValidationResult result in pendingResults) confirmations.Remove(result);
    }

    private readonly struct SubmissionFingerprint : IEquatable<SubmissionFingerprint>
    {
        public SubmissionFingerprint(StoryStage stage, ItemData relic,
            int year, int month, int day)
        {
            Stage = stage; Relic = relic; Year = year; Month = month; Day = day;
        }

        private StoryStage Stage { get; }
        private ItemData Relic { get; }
        private int Year { get; }
        private int Month { get; }
        private int Day { get; }

        public bool Equals(SubmissionFingerprint other)
        {
            return Stage == other.Stage && Relic == other.Relic &&
                Year == other.Year && Month == other.Month && Day == other.Day;
        }
    }

    private sealed class SubmissionRecord
    {
        public SubmissionRecord(string puzzleId, SubmissionFingerprint fingerprint,
            TravelValidationResult result)
        {
            PuzzleId = puzzleId; Fingerprint = fingerprint; Result = result;
        }

        public string PuzzleId { get; }
        public SubmissionFingerprint Fingerprint { get; }
        public TravelValidationResult Result { get; }
    }

    private sealed class ConfirmationRecord
    {
        public ConfirmationRecord(string puzzleId, StoryStage stage, ItemData relic,
            int year, int month, int day, CalendarTravelRule rule)
        {
            PuzzleId = puzzleId; Stage = stage; Relic = relic;
            Year = year; Month = month; Day = day; Rule = rule;
        }

        public string PuzzleId { get; }
        public StoryStage Stage { get; }
        public ItemData Relic { get; }
        public int Year { get; }
        public int Month { get; }
        public int Day { get; }
        public CalendarTravelRule Rule { get; }
    }

    private readonly struct AnswerKey : IEquatable<AnswerKey>
    {
        public AnswerKey(CalendarTravelRule rule)
        {
            Relic = rule.requiredRelic;
            Year = rule.year; Month = rule.month; Day = rule.day;
        }

        private ItemData Relic { get; }
        private int Year { get; }
        private int Month { get; }
        private int Day { get; }

        public bool Equals(AnswerKey other)
        {
            return Relic == other.Relic && Year == other.Year &&
                Month == other.Month && Day == other.Day;
        }

        public override bool Equals(object obj)
        {
            return obj is AnswerKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = Relic != null ? Relic.GetHashCode() : 0;
                hash = (hash * 397) ^ Year;
                hash = (hash * 397) ^ Month;
                return (hash * 397) ^ Day;
            }
        }
    }
}
