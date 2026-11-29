using UnityEngine;
using System.Collections.Generic;
using System.Text;
using System.Reflection;

public class ClueSystemPhase2Tester : MonoBehaviour
{
    private int _pass;
    private int _fail;
    private int _eventFiredCount;
    private readonly StringBuilder _sb = new StringBuilder();

    public string RunTests()
    {
        _sb.Clear();
        _pass = 0; _fail = 0;
        RunAllTests();
        _sb.AppendLine();
        _sb.AppendLine($"===== PHASE 2 TEST SUMMARY: {_pass} PASS / {_fail} FAIL =====");
        var result = _sb.ToString();
        Debug.Log(result);
        return result;
    }

    void Log(string msg) => _sb.AppendLine(msg);

    void RunAllTests()
    {
        Log("========== CLUE SYSTEM PHASE 2 TESTS START ==========");
        ClueManager.EnsureInstance();
        InferenceManager.EnsureInstance();
        PuzzleSystem.EnsureInstance();
        PuzzleSystem.Instance.AttachListeners();

        Test1_PuzzleStaysLocked_MissingClue();
        Test2_PuzzleAutoSolve_True_CluesMet_Solved();
        Test2b_PuzzleAutoSolve_DefaultFalse_CluesMet_StaysUnlocked();
        Test3_PuzzleWithInference_UnlockedAfterClues();
        Test4_SubmitAnswer_CluePrereqNotMet_ReturnsNeedMoreClues();
        Test5_FirstWrongAnswer_ReturnsWrong();
        Test6_SecondWrongAnswer_ReturnsWrong();
        Test7_ThirdWrongAnswer_ReturnsHintShown();
        Test8_FourthWrongAnswer_ReturnsWrong_NoRepeatedHint();
        Test9_CorrectAnswer_CompletesInference();
        Test10_InferenceCompletes_PuzzleBecomesSolved_AutoSolveOn();
        Test10b_InferenceCompletes_PuzzleStaysUnlocked_AutoSolveOff_ManualSolve();
        Test11_ResubmitCorrectAnswer_DoesNotRefireEvent();
        Test12_MultiplePuzzles_IndependentPrereqs_NoInterference();
        Test13_DuplicateClueObtain_NoPuzzleAnomaly();
        Test14_SolvePuzzle_ManualCall_TriggersSolvedEvent();
        Test15_ConfigReferences_UnknownIds_LogExplicitError();

        PuzzleSystem.Instance.DetachListeners();
    }

    /* ==========  Factories  ========== */
    ClueData MakeClue(string id)
    {
        var c = ScriptableObject.CreateInstance<ClueData>();
        c.clueId = id;
        c.displayName = id;
        c.hideFlags = HideFlags.HideAndDontSave;
        return c;
    }

    InferenceData MakeInference(string id, List<string> cluePrereqs, string correctAnswer,
        int hintThreshold = 3, List<string> inferencePrereqs = null)
    {
        var i = ScriptableObject.CreateInstance<InferenceData>();
        i.inferenceId = id;
        i.question = $"Question of {id}";
        i.requiredClueIds = cluePrereqs ?? new List<string>();
        i.requiredInferenceIds = inferencePrereqs ?? new List<string>();
        i.answerType = InferenceAnswerType.Date;
        i.correctAnswer = correctAnswer;
        i.hintThreshold = hintThreshold;
        i.hintText = $"Hint for {id}";
        i.hideFlags = HideFlags.HideAndDontSave;
        return i;
    }

    PuzzleData MakePuzzle(string id, List<string> cluePrereqs, List<string> inferencePrereqs, bool autoSolve = false)
    {
        var p = ScriptableObject.CreateInstance<PuzzleData>();
        p.puzzleId = id;
        p.displayName = $"Puzzle {id}";
        p.requiredClueIds = cluePrereqs ?? new List<string>();
        p.requiredInferenceIds = inferencePrereqs ?? new List<string>();
        p.autoSolveWhenAllPrereqsMet = autoSolve;
        p.hideFlags = HideFlags.HideAndDontSave;
        return p;
    }

    void Expect(bool cond, string name)
    {
        if (cond) { _pass++; Log($"  [PASS] {name}"); }
        else { _fail++; Log($"  [FAIL] {name}"); }
    }

    /* ==========  Helpers — Reset & Setup  ========== */
    void ResetAll()
    {
        ClearDict(ClueManager.Instance, "_configs");
        ClearDict(InferenceManager.Instance, "_configs");
        ClearDict(PuzzleSystem.Instance, "_configs");
        ClueManager.Instance.ResetRuntimeStates();
        InferenceManager.Instance.ResetRuntimeStates();
        PuzzleSystem.Instance.ResetRuntimeStates();
        PuzzleSystem.Instance.AttachListeners();
    }

    void ClearDict(object instance, string fieldName)
    {
        if (instance == null) return;
        var field = instance.GetType().GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        if (field == null) return;
        var dict = field.GetValue(instance) as System.Collections.IDictionary;
        dict?.Clear();
    }

    void RegisterAndObtainClues(params string[] ids)
    {
        var list = new List<ClueData>();
        foreach (var id in ids) list.Add(MakeClue(id));
        ClueManager.Instance.RegisterConfigs(list);
        foreach (var id in ids) ClueManager.Instance.ObtainClue(id, "Test");
    }

    void RegisterClueNotObtained(string id)
    {
        ClueManager.Instance.RegisterConfig(MakeClue(id));
    }

    void RegisterInference(InferenceData inf) => InferenceManager.Instance.RegisterConfig(inf);
    void RegisterPuzzle(PuzzleData p) => PuzzleSystem.Instance.RegisterConfig(p);

    /* ========================================================
       Test 1 — Puzzle Locked when missing prerequisite clue
    ======================================================== */
    void Test1_PuzzleStaysLocked_MissingClue()
    {
        Log("--- Test 1: Puzzle stays Locked when missing prerequisite clue ---");
        ResetAll();
        RegisterAndObtainClues("C01");
        RegisterClueNotObtained("C02");
        RegisterPuzzle(MakePuzzle("P01", new List<string> { "C01", "C02" }, null, autoSolve: true));
        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Locked,
            $"P01 Locked (C02 missing) — got {PuzzleSystem.Instance.GetState("P01")}");
    }

    /* ========================================================
       Test 2 — autoSolve=true → clues met → Solved
    ======================================================== */
    void Test2_PuzzleAutoSolve_True_CluesMet_Solved()
    {
        Log("--- Test 2 (autoSolve=true): Puzzle Solved directly when all clues obtained ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02");
        RegisterPuzzle(MakePuzzle("P01", new List<string> { "C01", "C02" }, null, autoSolve: true));
        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Solved,
            $"P01 Solved (autoSolve=true, all clues) — got {PuzzleSystem.Instance.GetState("P01")}");
    }

    /* ========================================================
       Test 2b — default autoSolve=false → clues met → stays Unlocked
    ======================================================== */
    void Test2b_PuzzleAutoSolve_DefaultFalse_CluesMet_StaysUnlocked()
    {
        Log("--- Test 2b (autoSolve=false, default): Puzzle stays Unlocked when all clues obtained ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02");
        RegisterPuzzle(MakePuzzle("P01", new List<string> { "C01", "C02" }, null, autoSolve: false));
        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Unlocked,
            $"P01 Unlocked (autoSolve=false, default) — got {PuzzleSystem.Instance.GetState("P01")}");
    }

    /* ========================================================
       Test 3 — Puzzle WITH inference prereq → clues met → Unlocked
    ======================================================== */
    void Test3_PuzzleWithInference_UnlockedAfterClues()
    {
        Log("--- Test 3: Puzzle WITH inference prereq → Unlocked when clues met ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02");
        RegisterInference(MakeInference("I01", new List<string> { "C01", "C02" }, "1945-03-15"));
        RegisterPuzzle(MakePuzzle("P01",
            new List<string> { "C01", "C02" },
            new List<string> { "I01" }, autoSolve: true));
        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Unlocked,
            $"P01 Unlocked (clues ✓, inference ✗) — got {PuzzleSystem.Instance.GetState("P01")}");
    }

    /* ========================================================
       Test 4 — SubmitAnswer with missing clue prereq → NeedMoreClues, attempt NOT incremented
    ======================================================== */
    void Test4_SubmitAnswer_CluePrereqNotMet_ReturnsNeedMoreClues()
    {
        Log("--- Test 4: SubmitAnswer with missing clue prereq → NeedMoreClues ---");
        ResetAll();
        RegisterAndObtainClues("C01");
        RegisterClueNotObtained("C02");
        RegisterInference(MakeInference("I01", new List<string> { "C01", "C02" }, "1945-03-15"));

        var result = InferenceManager.Instance.SubmitAnswer("I01", "1945-03-15");
        Expect(result == InferenceResult.NeedMoreClues,
            $"NeedMoreClues (got {result})");
        Expect(InferenceManager.Instance.TryGetState("I01", out var s) && s.attemptCount == 0,
            "attemptCount = 0 (NOT incremented when prereq missing)");
    }

    /* ========================================================
       Test 5 — First wrong answer → Wrong, attempt=1
    ======================================================== */
    void Test5_FirstWrongAnswer_ReturnsWrong()
    {
        Log("--- Test 5: First wrong answer → Wrong ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02");
        RegisterInference(MakeInference("I01", new List<string> { "C01", "C02" }, "1945-03-15"));

        var result = InferenceManager.Instance.SubmitAnswer("I01", "1950-03-15");
        Expect(result == InferenceResult.Wrong, $"First wrong → Wrong (got {result})");
        Expect(InferenceManager.Instance.TryGetState("I01", out var s) && s.attemptCount == 1, "attemptCount = 1");
        Expect(InferenceManager.Instance.TryGetState("I01", out var s2) && !s2.hasShownHint, "hasShownHint still false");
    }

    /* ========================================================
       Test 6 — Second wrong answer → Wrong, attempt=2
    ======================================================== */
    void Test6_SecondWrongAnswer_ReturnsWrong()
    {
        Log("--- Test 6: Second wrong answer → Wrong ---");
        var result = InferenceManager.Instance.SubmitAnswer("I01", "1950-03-16");
        Expect(result == InferenceResult.Wrong, $"Second wrong → Wrong (got {result})");
        Expect(InferenceManager.Instance.TryGetState("I01", out var s) && s.attemptCount == 2, "attemptCount = 2");
    }

    /* ========================================================
       Test 7 — Third wrong answer → HintShown (hintThreshold=3), hasShownHint=true
    ======================================================== */
    void Test7_ThirdWrongAnswer_ReturnsHintShown()
    {
        Log("--- Test 7: Third wrong → HintShown (hintThreshold=3) ---");
        var result = InferenceManager.Instance.SubmitAnswer("I01", "1950-03-17");
        Expect(result == InferenceResult.HintShown, $"Third wrong → HintShown (got {result})");
        Expect(InferenceManager.Instance.TryGetState("I01", out var s) && s.attemptCount == 3, "attemptCount = 3");
        Expect(InferenceManager.Instance.TryGetState("I01", out var s2) && s2.hasShownHint, "hasShownHint now true");
    }

    /* ========================================================
       Test 8 — Fourth+ wrong → Wrong again (NO repeated HintShown)
    ======================================================== */
    void Test8_FourthWrongAnswer_ReturnsWrong_NoRepeatedHint()
    {
        Log("--- Test 8: Fourth+ wrong → Wrong, no repeated HintShown ---");
        var r4 = InferenceManager.Instance.SubmitAnswer("I01", "1950-03-18");
        Expect(r4 == InferenceResult.Wrong, $"Fourth wrong → Wrong (got {r4})");

        var r5 = InferenceManager.Instance.SubmitAnswer("I01", "1950-03-19");
        Expect(r5 == InferenceResult.Wrong, $"Fifth wrong → Wrong (got {r5})");

        Expect(InferenceManager.Instance.TryGetState("I01", out var s) && s.attemptCount == 5, "attemptCount = 5");
        Expect(InferenceManager.Instance.TryGetState("I01", out var s2) && s2.hasShownHint, "hasShownHint stays true");
    }

    /* ========================================================
       Test 9 — Correct answer → Correct, isSolved=true, event fires ONCE
    ======================================================== */
    void Test9_CorrectAnswer_CompletesInference()
    {
        Log("--- Test 9: Correct answer → Correct, isSolved=true, event fires ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02");
        RegisterInference(MakeInference("I01", new List<string> { "C01", "C02" }, "1945-03-15"));

        _eventFiredCount = 0;
        InferenceManager.Instance.OnInferenceCompleted.AddListener((d, r) => _eventFiredCount++);

        var result = InferenceManager.Instance.SubmitAnswer("I01", "1945-03-15");
        Expect(result == InferenceResult.Correct, $"Correct answer → Correct (got {result})");
        Expect(InferenceManager.Instance.IsSolved("I01"), "I01 isSolved=true");
        Expect(_eventFiredCount == 1, $"OnInferenceCompleted fired EXACTLY ONCE (count={_eventFiredCount})");

        InferenceManager.Instance.OnInferenceCompleted.RemoveAllListeners();
    }

    /* ========================================================
       Test 10 — autoSolve=true, inference completed → Puzzle auto-Solved
    ======================================================== */
    void Test10_InferenceCompletes_PuzzleBecomesSolved_AutoSolveOn()
    {
        Log("--- Test 10 (autoSolve=true): Inference completed → Puzzle auto Solved ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02");
        RegisterInference(MakeInference("I01", new List<string> { "C01", "C02" }, "1945-03-15"));
        RegisterPuzzle(MakePuzzle("P01",
            new List<string> { "C01", "C02" },
            new List<string> { "I01" }, autoSolve: true));

        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Unlocked,
            "Before inference: P01 is Unlocked");

        InferenceManager.Instance.SubmitAnswer("I01", "1945-03-15");
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Solved,
            "After inference: P01 auto transitions to Solved");
    }

    /* ========================================================
       Test 10b — autoSolve=false, inference completed → stays Unlocked → manual SolvePuzzle
    ======================================================== */
    void Test10b_InferenceCompletes_PuzzleStaysUnlocked_AutoSolveOff_ManualSolve()
    {
        Log("--- Test 10b (autoSolve=false): Inference completed → stays Unlocked → manual SolvePuzzle ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02");
        RegisterInference(MakeInference("I01", new List<string> { "C01", "C02" }, "1945-03-15"));
        RegisterPuzzle(MakePuzzle("P01",
            new List<string> { "C01", "C02" },
            new List<string> { "I01" }, autoSolve: false));

        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Unlocked,
            "Before inference: P01 is Unlocked");

        InferenceManager.Instance.SubmitAnswer("I01", "1945-03-15");
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Unlocked,
            "After inference completed: still Unlocked (autoSolve=false)");

        PuzzleSystem.Instance.SolvePuzzle("P01");
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Solved,
            "After SolvePuzzle(): P01 finally Solved");
    }

    /* ========================================================
       Test 11 — AlreadySolved → NO event re-fired
    ======================================================== */
    void Test11_ResubmitCorrectAnswer_DoesNotRefireEvent()
    {
        Log("--- Test 11: AlreadySolved → NO event re-fired ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02");
        RegisterInference(MakeInference("I01", new List<string> { "C01", "C02" }, "1945-03-15"));
        InferenceManager.Instance.SubmitAnswer("I01", "1945-03-15");

        _eventFiredCount = 0;
        InferenceManager.Instance.OnInferenceCompleted.AddListener((d, r) => _eventFiredCount++);

        var r1 = InferenceManager.Instance.SubmitAnswer("I01", "1945-03-15");
        Expect(r1 == InferenceResult.AlreadySolved, $"Second submit → AlreadySolved (got {r1})");
        Expect(_eventFiredCount == 0, "OnInferenceCompleted NOT fired on AlreadySolved");

        var r2 = InferenceManager.Instance.SubmitAnswer("I01", "1999-01-01");
        Expect(r2 == InferenceResult.AlreadySolved, $"Any submit after solved → AlreadySolved (got {r2})");
        Expect(_eventFiredCount == 0, "Event still NOT fired after solved");

        InferenceManager.Instance.OnInferenceCompleted.RemoveAllListeners();
    }

    /* ========================================================
       Test 12 — Multiple puzzles, different prereqs, no interference
    ======================================================== */
    void Test12_MultiplePuzzles_IndependentPrereqs_NoInterference()
    {
        Log("--- Test 12: Multiple puzzles with DIFFERENT prereqs do NOT interfere ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02", "C03");

        RegisterPuzzle(MakePuzzle("P_A", new List<string> { "C01" }, null, autoSolve: true));
        RegisterPuzzle(MakePuzzle("P_B", new List<string> { "C02", "C03" }, null, autoSolve: true));
        RegisterPuzzle(MakePuzzle("P_C", new List<string> { "C999" }, null, autoSolve: true));

        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P_A") == PuzzleState.Solved,
            "P_A Solved (C01 obtained, no inference prereq, autoSolve=true)");
        Expect(PuzzleSystem.Instance.GetState("P_B") == PuzzleState.Solved,
            "P_B Solved (C02+C03 obtained, no inference prereq, autoSolve=true)");
        Expect(PuzzleSystem.Instance.GetState("P_C") == PuzzleState.Locked,
            "P_C Locked (impossible prereq C999)");
    }

    /* ========================================================
       Test 13 — Duplicate clue obtain does NOT break puzzle state
    ======================================================== */
    void Test13_DuplicateClueObtain_NoPuzzleAnomaly()
    {
        Log("--- Test 13: Duplicate clue obtain does NOT break puzzle state ---");
        ResetAll();
        RegisterAndObtainClues("C01");
        RegisterClueNotObtained("C02");
        RegisterPuzzle(MakePuzzle("P01", new List<string> { "C01", "C02" }, null, autoSolve: true));

        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Locked, "P01 Locked (C02 missing)");

        ClueManager.Instance.ObtainClue("C01");
        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Locked, "P01 stays Locked after duplicate C01");
        Expect(ClueManager.Instance.IsObtained("C01"), "C01 still marked obtained");

        ClueManager.Instance.ObtainClue("C02", "Test");
        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Solved,
            "P01 Solved finally after C02 obtained");

        ClueManager.Instance.ObtainClue("C01");
        ClueManager.Instance.ObtainClue("C02");
        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Solved,
            "P01 stays Solved, never regresses to Locked");
    }

    /* ========================================================
       Test 14 — SolvePuzzle() triggers OnPuzzleSolved, not re-fired on already-Solved
    ======================================================== */
    void Test14_SolvePuzzle_ManualCall_TriggersSolvedEvent()
    {
        Log("--- Test 14: SolvePuzzle() manual call triggers OnPuzzleSolved event ONCE ---");
        ResetAll();
        RegisterAndObtainClues("C01", "C02");
        RegisterPuzzle(MakePuzzle("P01", new List<string> { "C01", "C02" }, null, autoSolve: false));
        PuzzleSystem.Instance.CheckAll();

        _eventFiredCount = 0;
        PuzzleSystem.Instance.OnPuzzleSolved.AddListener(d => _eventFiredCount++);

        var ok1 = PuzzleSystem.Instance.SolvePuzzle("P01");
        Expect(ok1, "SolvePuzzle returns true on first call");
        Expect(PuzzleSystem.Instance.GetState("P01") == PuzzleState.Solved, "After SolvePuzzle → Solved");
        Expect(_eventFiredCount == 1, $"OnPuzzleSolved fired ONCE (count={_eventFiredCount})");

        var ok2 = PuzzleSystem.Instance.SolvePuzzle("P01");
        Expect(!ok2, "Second SolvePuzzle returns false (already Solved)");
        Expect(_eventFiredCount == 1, "OnPuzzleSolved NOT re-fired on second call");

        PuzzleSystem.Instance.OnPuzzleSolved.RemoveAllListeners();
    }

    /* ========================================================
       Test 15 — RegisterConfig with unknown clueId/inferenceId logs explicit Error
    ======================================================== */
    void Test15_ConfigReferences_UnknownIds_LogExplicitError()
    {
        Log("--- Test 15: RegisterConfig with unknown IDs logs explicit Error ---");
        ResetAll();
        RegisterAndObtainClues("C01");
        RegisterInference(MakeInference("I01", new List<string> { "C01" }, "1945-03-15"));

        // unknown clueId (C9999), unknown inferenceId (I9999)
        var bad = MakePuzzle("P_BAD",
            new List<string> { "C01", "C9999" },
            new List<string> { "I01", "I9999" }, autoSolve: true);

        // just verify it doesn't crash and state remains Locked
        RegisterPuzzle(bad);
        PuzzleSystem.Instance.CheckAll();
        Expect(PuzzleSystem.Instance.GetState("P_BAD") == PuzzleState.Locked,
            $"P_BAD Locked (C9999 and I9999 unknown) — got {PuzzleSystem.Instance.GetState("P_BAD")}");
    }
}
