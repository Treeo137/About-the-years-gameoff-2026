#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public sealed class TravelValidatorTests
{
    private const StoryStage Stage = StoryStage.HomePresentInitial;
    private const string PuzzleId = "home-calendar";
    private ItemData relic;
    private ItemData item;
    private FakeFlags flags;
    private FakeInventory inventory;

    [SetUp]
    public void SetUp()
    {
        relic = ScriptableObject.CreateInstance<ItemData>();
        relic.itemId = "relic";
        item = ScriptableObject.CreateInstance<ItemData>();
        item.itemId = "item";
        flags = new FakeFlags();
        inventory = new FakeInventory();
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(relic);
        Object.DestroyImmediate(item);
    }

    [Test]
    public void EvaluateAndValidate_IncorrectAnswer_DoNotIncrementFailures()
    {
        TravelValidator validator = CreateValidator();
        AssertType(TravelValidationResultType.IncorrectAnswer,
            validator.Evaluate(Stage, relic, 2015, 1, 3));
        AssertType(TravelValidationResultType.IncorrectAnswer,
            validator.Validate(Stage, relic, 2015, 1, 3));
        Assert.AreEqual(0, validator.GetFailureCount(PuzzleId));
    }

    [Test]
    public void SubmitAnswer_IncorrectAnswer_IncrementsOnce()
    {
        TravelValidationResult result = CreateValidator().SubmitAnswer(
            "attempt-1", Stage, relic, 2015, 1, 3);
        AssertType(TravelValidationResultType.IncorrectAnswer, result);
        Assert.AreEqual(1, result.FailureCount);
    }

    [Test]
    public void SubmitAnswer_DuplicateSubmissionId_DoesNotIncrementAgain()
    {
        TravelValidator validator = CreateValidator();
        TravelValidationResult first = validator.SubmitAnswer(
            "attempt-1", Stage, relic, 2015, 1, 3);
        TravelValidationResult duplicate = validator.SubmitAnswer(
            "attempt-1", Stage, relic, 2015, 1, 3);
        Assert.AreSame(first, duplicate);
        Assert.AreEqual(1, validator.GetFailureCount(PuzzleId));
    }

    [Test]
    public void SubmitAnswer_ReusedIdWithDifferentInput_IsBlockedWithoutIncrement()
    {
        TravelValidator validator = CreateValidator();
        validator.SubmitAnswer("attempt-1", Stage, relic, 2015, 1, 3);
        AssertType(TravelValidationResultType.Blocked,
            validator.SubmitAnswer("attempt-1", Stage, relic, 2015, 1, 4));
        Assert.AreEqual(1, validator.GetFailureCount(PuzzleId));
    }

    [Test]
    public void ThirdAndLaterIncorrectSubmission_WhenExplored_ReturnsShowHint()
    {
        flags.Values.Add("investigated");
        TravelValidator validator = CreateValidator();
        validator.SubmitAnswer("1", Stage, relic, 2015, 1, 3);
        validator.SubmitAnswer("2", Stage, relic, 2015, 1, 3);
        AssertType(TravelValidationResultType.ShowHint,
            validator.SubmitAnswer("3", Stage, relic, 2015, 1, 3));
        AssertType(TravelValidationResultType.ShowHint,
            validator.SubmitAnswer("4", Stage, relic, 2015, 1, 3));
    }

    [Test]
    public void HistoricalFailures_TriggerHintAfterExplorationCompletes()
    {
        TravelValidator validator = CreateValidator();
        validator.SubmitAnswer("1", Stage, relic, 2015, 1, 3);
        validator.SubmitAnswer("2", Stage, relic, 2015, 1, 3);
        validator.SubmitAnswer("3", Stage, relic, 2015, 1, 3);
        flags.Values.Add("investigated");
        AssertType(TravelValidationResultType.ShowHint,
            validator.Evaluate(Stage, relic, 2015, 1, 3));
    }

    [Test]
    public void MissingExplorationRule_IsBlocked()
    {
        TravelValidator validator = CreateValidator(
            explorationRules: new ExplorationStageRule[0]);
        AssertType(TravelValidationResultType.Blocked,
            validator.SubmitAnswer("1", Stage, relic, 2015, 1, 3));
    }

    [Test]
    public void MissingCalendarRule_IsBlockedWithoutIncrement()
    {
        TravelValidator validator = CreateValidator(
            travelRules: new CalendarTravelRule[0]);
        AssertType(TravelValidationResultType.Blocked,
            validator.SubmitAnswer("1", Stage, relic, 2015, 1, 3));
        Assert.AreEqual(0, validator.GetFailureCount(PuzzleId));
    }

    [Test]
    public void DuplicateExplorationRulesForStage_AreBlocked()
    {
        TravelValidator validator = CreateValidator(explorationRules: new[]
        {
            CreateExplorationRule(), CreateExplorationRule()
        });
        AssertType(TravelValidationResultType.Blocked,
            validator.SubmitAnswer("1", Stage, relic, 2015, 1, 3));
    }

    [Test]
    public void DuplicateCalendarAnswersForStage_AreBlocked()
    {
        TravelValidator validator = CreateValidator(travelRules: new[]
        {
            CreateAnswer(), CreateAnswer()
        });
        AssertType(TravelValidationResultType.Blocked,
            validator.SubmitAnswer("1", Stage, relic, 2015, 1, 3));
    }

    [Test]
    public void EmptyExplorationFlags_MeanNoExplorationRequirement()
    {
        AssertType(TravelValidationResultType.Success,
            CreateValidator(requiredFlags: new string[0]).Evaluate(
                Stage, relic, 2015, 1, 2));
    }

    [Test]
    public void EmptyItemList_DoesNotCompleteCollection()
    {
        TravelValidationResult result = CreateValidator(
            requiredItems: new ItemData[0]).Evaluate(Stage, relic, 2015, 1, 2);
        Assert.IsFalse(result.Exploration.ItemCollectionComplete);
        AssertType(TravelValidationResultType.ExplorationIncomplete, result);
    }

    [Test]
    public void CorrectAnswer_WhenExplored_ReturnsSuccess()
    {
        flags.Values.Add("investigated");
        AssertType(TravelValidationResultType.Success,
            CreateValidator().SubmitAnswer("1", Stage, relic, 2015, 1, 2));
    }

    [Test]
    public void CorrectAnswer_WhenItemsHeld_ReturnsSuccess()
    {
        inventory.Values.Add(item);
        AssertType(TravelValidationResultType.Success,
            CreateValidator().SubmitAnswer("1", Stage, relic, 2015, 1, 2));
    }

    [Test]
    public void ItemsHeld_DoNotBypassAnswerOrRequiredFlag()
    {
        inventory.Values.Add(item);
        TravelValidator validator = CreateValidator(requiredStoryFlag: "forced");
        AssertType(TravelValidationResultType.IncorrectAnswer,
            validator.SubmitAnswer("wrong", Stage, relic, 2015, 1, 3));
        AssertType(TravelValidationResultType.Blocked,
            validator.SubmitAnswer("right", Stage, relic, 2015, 1, 2));
    }

    [Test]
    public void ExplorationIncomplete_PreservesRuleAndCanBeConfirmedOnce()
    {
        TravelValidator validator = CreateValidator();
        TravelValidationResult pending = validator.SubmitAnswer(
            "1", Stage, relic, 2015, 1, 2);
        AssertType(TravelValidationResultType.ExplorationIncomplete, pending);
        Assert.NotNull(pending.MatchedRule);
        Assert.IsTrue(validator.TryConfirmTravel(
            pending, Stage, relic, 2015, 1, 2, out CalendarTravelRule rule));
        Assert.AreSame(pending.MatchedRule, rule);
        Assert.IsFalse(validator.TryConfirmTravel(
            pending, Stage, relic, 2015, 1, 2, out _));
        Assert.AreEqual(0, validator.GetFailureCount(PuzzleId));
    }

    [Test]
    public void Confirmation_ContextChangeRequiresNewSubmission()
    {
        TravelValidator validator = CreateValidator();
        TravelValidationResult pending = validator.SubmitAnswer(
            "1", Stage, relic, 2015, 1, 2);
        Assert.IsFalse(validator.TryConfirmTravel(
            pending, StoryStage.HomePast2015, relic, 2015, 1, 2, out _));
        Assert.IsFalse(validator.TryConfirmTravel(
            pending, Stage, relic, 2015, 1, 2, out _));
    }

    [Test]
    public void Confirmation_RequiredFlagChangeRequiresNewSubmission()
    {
        flags.Values.Add("forced");
        TravelValidator validator = CreateValidator(requiredStoryFlag: "forced");
        TravelValidationResult pending = validator.SubmitAnswer(
            "1", Stage, relic, 2015, 1, 2);
        flags.Values.Remove("forced");
        Assert.IsFalse(validator.TryConfirmTravel(
            pending, Stage, relic, 2015, 1, 2, out _));
    }

    [Test]
    public void SuccessDoesNotResetUntilExplicitActualSuccessReset()
    {
        TravelValidator validator = CreateValidator();
        validator.SubmitAnswer("wrong", Stage, relic, 2015, 1, 3);
        flags.Values.Add("investigated");
        AssertType(TravelValidationResultType.Success,
            validator.SubmitAnswer("right", Stage, relic, 2015, 1, 2));
        Assert.AreEqual(1, validator.GetFailureCount(PuzzleId));
        validator.ResetFailuresAfterSuccess(Stage);
        Assert.AreEqual(0, validator.GetFailureCount(PuzzleId));
    }

    [Test]
    public void CancelConfirmation_DoesNotResetFailures()
    {
        TravelValidator validator = CreateValidator();
        validator.SubmitAnswer("wrong", Stage, relic, 2015, 1, 3);
        TravelValidationResult pending = validator.SubmitAnswer(
            "right", Stage, relic, 2015, 1, 2);
        validator.CancelConfirmation(pending);
        Assert.AreEqual(1, validator.GetFailureCount(PuzzleId));
    }

    private TravelValidator CreateValidator(string[] requiredFlags = null,
        ItemData[] requiredItems = null, string requiredStoryFlag = null,
        CalendarTravelRule[] travelRules = null,
        ExplorationStageRule[] explorationRules = null)
    {
        return new TravelValidator(
            travelRules ?? new[] { CreateAnswer(requiredStoryFlag) },
            explorationRules ?? new[] { CreateExplorationRule(requiredFlags, requiredItems) },
            flags, inventory);
    }

    private ExplorationStageRule CreateExplorationRule(
        string[] requiredFlags = null, ItemData[] requiredItems = null)
    {
        return new ExplorationStageRule
        {
            stage = Stage,
            puzzleId = PuzzleId,
            requiredFlags = requiredFlags ?? new[] { "investigated" },
            checkItemCollection = true,
            requiredItems = requiredItems ?? new[] { item }
        };
    }

    private CalendarTravelRule CreateAnswer(string requiredStoryFlag = null)
    {
        return new CalendarTravelRule
        {
            fromStage = Stage,
            requiredRelic = relic,
            requiredFlag = requiredStoryFlag,
            year = 2015,
            month = 1,
            day = 2
        };
    }

    private static void AssertType(TravelValidationResultType expected,
        TravelValidationResult result)
    {
        Assert.AreEqual(expected, result.Type);
    }

    private sealed class FakeFlags : ITravelFlagReader
    {
        public readonly HashSet<string> Values = new HashSet<string>();
        public bool HasFlag(string flag)
        {
            return string.IsNullOrWhiteSpace(flag) || Values.Contains(flag);
        }
    }

    private sealed class FakeInventory : ITravelInventoryReader
    {
        public readonly HashSet<ItemData> Values = new HashSet<ItemData>();
        public bool Contains(ItemData value) { return Values.Contains(value); }
    }
}
#endif
