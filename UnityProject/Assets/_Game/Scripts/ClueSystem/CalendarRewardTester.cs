using System.Collections.Generic;
using UnityEngine;

public class CalendarRewardTester : MonoBehaviour
{
    [Header("=== TEST MODE SWITCH (set FALSE for production) ===")]
    [SerializeField] private bool enableTestMode = false;

    [Header("Config")]
    [SerializeField] private string inferenceId = "TEST_INF_DATE";
    [SerializeField] private string puzzleId = "TEST_PUZZLE";
    [SerializeField] private string[] requiredClueIds = { "TEST_CLUE_A", "TEST_CLUE_B" };
    [SerializeField] private string correctAnswer = "2001-06-15";
    [SerializeField] private string[] wrongDates = { "1990-01-01", "1995-02-28", "2003-04-10", "1998-05-20" };

    void Start()
    {
        if (!enableTestMode) return;

        Debug.LogError("[CalendarRewardTester-TEST] ⚠️ TEST MODE ENABLED — TEST assets will be registered. DISABLE before production build!");
        RunAllTests();
    }

    void RunAllTests()
    {
        int passed = 0, failed = 0;
        var R = new List<string>();

        R.Add("==== CALENDAR REWARD PHASE 4.1 E2E TESTS START ====");

        if (ClueManager.Instance == null || InferenceManager.Instance == null || PuzzleSystem.Instance == null)
        {
            R.Add("[FAIL] Managers missing — aborting");
            Print(R, passed, failed);
            return;
        }
        R.Add("[PASS] Managers all present"); passed++;

        // ===== Part 1: Dialogue 发放线索 =====

        // 1.1 Father DialogueStarter 已由 ClueBootstrapTest 种子化
        DialogueStarter father = null;
        foreach (var ds in UnityEngine.Object.FindObjectsOfType<DialogueStarter>(true))
            if (ds != null && ds.name.Contains("Father")) { father = ds; break; }

        if (father != null && father.lines != null && father.lines.Count >= 2
            && father.lines[1].rewardClueIds != null
            && father.lines[1].rewardClueIds.Contains("TEST_CLUE_A"))
        {
            R.Add($"[PASS] 1.1 Father dialogue seeded ({father.lines.Count} lines, rewards on line[1])"); passed++;
        }
        else
        {
            R.Add($"[FAIL] 1.1 Father dialogue not properly seeded father={father!=null}"); failed++;
        }

        // 1.2 模拟没有线索的初始状态
        bool noneBefore = true;
        foreach (var id in requiredClueIds)
            if (ClueManager.Instance.IsObtained(id)) { noneBefore = false; break; }
        if (noneBefore) { R.Add("[PASS] 1.2 TEST 线索均未获得（干净起点）"); passed++; }
        else { R.Add("[FAIL] 1.2 已有 TEST 线索被获得"); failed++; }

        // 1.3 启动 Father 对话并逐行 Advance
        if (father != null && DialogueSystem.Instance != null)
        {
            DialogueSystem.Instance.StartDialogue(father.lines);
            int advanceCount = 0;
            while (DialogueSystem.Instance.IsOpen && advanceCount < 20)
            {
                DialogueSystem.Instance.Advance();
                advanceCount++;
            }
            R.Add($"[INFO] 1.3 Father 对话走完 ({advanceCount} advances)");

            // 1.4 验证线索已通过对话获得
            bool allObtained = true;
            foreach (var id in requiredClueIds)
                if (!ClueManager.Instance.IsObtained(id)) allObtained = false;

            if (allObtained) { R.Add("[PASS] 1.4 对话→线索发放链路通！"); passed++; }
            else { R.Add("[FAIL] 1.4 对话后线索未全部获得"); failed++; }
        }
        else
        {
            R.Add("[WARN] 1.3/1.4 跳过（Father/DialogueSystem 不可用）");
        }

        // ===== Part 2: Puzzle 状态：集齐线索但推理未做 → Locked 还是 Unlocked? =====
        // 注意：PuzzleData 配了 requiredClueIds=[A,B] + requiredInferenceIds=[TEST_INF_DATE] + autoSolve=True
        // 逻辑：allCluesMet → Unlocked, allCluesMet && allInferencesMet && autoSolve → Solved
        // 所以集齐线索但推理未做时应该是 Unlocked

        var psMid = PuzzleSystem.Instance.GetState(puzzleId);
        if (psMid == PuzzleState.Unlocked)
        { R.Add($"[PASS] 2.1 集齐线索后 Puzzle = Unlocked"); passed++; }
        else { R.Add($"[FAIL] 2.1 expect Unlocked got {psMid}"); failed++; }

        // ===== Part 3: 日历推理 —— 缺前置测试 =====
        // 现在线索已经齐了（通过对话），直接测推理

        // 3.1 第1次错误
        var r1 = InferenceManager.Instance.SubmitAnswer(inferenceId, wrongDates[0]);
        if (r1 == InferenceResult.Wrong) { R.Add($"[PASS] 3.1 第1次错 → Wrong"); passed++; }
        else { R.Add($"[FAIL] 3.1 expect Wrong got {r1}"); failed++; }

        // 3.2 第2次错误
        var r2 = InferenceManager.Instance.SubmitAnswer(inferenceId, wrongDates[1]);
        if (r2 == InferenceResult.Wrong) { R.Add($"[PASS] 3.2 第2次错 → Wrong"); passed++; }
        else { R.Add($"[FAIL] 3.2 expect Wrong got {r2}"); failed++; }

        // 3.3 第3次 → HintShown
        var r3 = InferenceManager.Instance.SubmitAnswer(inferenceId, wrongDates[2]);
        if (r3 == InferenceResult.HintShown) { R.Add($"[PASS] 3.3 第3次 → HintShown"); passed++; }
        else { R.Add($"[FAIL] 3.3 expect HintShown got {r3}"); failed++; }

        InferenceState s3; InferenceManager.Instance.TryGetState(inferenceId, out s3);
        if (s3.hasShownHint) { R.Add("[PASS] 3.4 hasShownHint = true"); passed++; }
        else { R.Add("[FAIL] 3.4 hasShownHint not set"); failed++; }

        // 3.5 第4次 → Wrong
        var r5 = InferenceManager.Instance.SubmitAnswer(inferenceId, wrongDates[3]);
        if (r5 == InferenceResult.Wrong) { R.Add($"[PASS] 3.5 第4次 → Wrong（不重复提示）"); passed++; }
        else { R.Add($"[FAIL] 3.5 expect Wrong got {r5}"); failed++; }

        // ===== Part 4: 正确答案 → 推理完成 =====

        var rOK = InferenceManager.Instance.SubmitAnswer(inferenceId, correctAnswer);
        if (rOK == InferenceResult.Correct) { R.Add($"[PASS] 4.1 正确答案 → Correct"); passed++; }
        else { R.Add($"[FAIL] 4.1 expect Correct got {rOK}"); failed++; }

        InferenceState sOK; InferenceManager.Instance.TryGetState(inferenceId, out sOK);
        if (sOK.isSolved) { R.Add("[PASS] 4.2 state.isSolved = true"); passed++; }
        else { R.Add("[FAIL] 4.2 isSolved not set"); failed++; }

        // ===== Part 5: Puzzle 自动 Solved + 场景变化 =====

        var psFinal = PuzzleSystem.Instance.GetState(puzzleId);
        if (psFinal == PuzzleState.Solved) { R.Add($"[PASS] 5.1 Puzzle = Solved"); passed++; }
        else { R.Add($"[FAIL] 5.1 expect Solved got {psFinal}"); failed++; }

        // 5.2 订阅 OnPuzzleSolved 事件 —— 此时应该已经触发过了，看能否通过额外验证
        int sceneTriggerCount = 0;
        PuzzleSystem.Instance.OnPuzzleSolved.AddListener((PuzzleData d) => sceneTriggerCount++);
        // 但刚才已经 Solved 过了，不会再触发，所以 sceneTriggerCount=0 正常
        R.Add($"[INFO] 5.2 OnPuzzleSolved subscribed (Puzzle 已 Solved 所以不会再触发)");

        // 5.3 重复提交 → AlreadySolved + 事件不重复
        int infEvt = 0;
        InferenceManager.Instance.OnInferenceCompleted.AddListener((InferenceData d, InferenceResult r) => infEvt++);
        var rDup = InferenceManager.Instance.SubmitAnswer(inferenceId, correctAnswer);
        if (rDup == InferenceResult.AlreadySolved) { R.Add($"[PASS] 5.3 重复提交 → AlreadySolved"); passed++; }
        else { R.Add($"[FAIL] 5.3 expect AlreadySolved got {rDup}"); failed++; }
        if (infEvt == 0) { R.Add($"[PASS] 5.4 OnInferenceCompleted 未重复触发 (count={infEvt})"); passed++; }
        else { R.Add($"[FAIL] 5.4 expect 0 got {infEvt}"); failed++; }

        // ===== Part 6: 重复获得线索 =====
        bool dupObtain = ClueManager.Instance.ObtainClue(requiredClueIds[0], "DUPLICATE_TEST");
        if (!dupObtain) { R.Add("[PASS] 6.1 重复 ObtainClue 返回 false"); passed++; }
        else { R.Add("[FAIL] 6.1 expect false got true"); failed++; }

        // ===== 快照 =====
        R.Add($"  Snapshot: inf.attemptCount={sOK.attemptCount} inf.isSolved={sOK.isSolved} puzzle.state={psFinal}");

        R.Add($"\n===== E2E SUMMARY: {passed} PASS / {failed} FAIL =====");
        Print(R, passed, failed);
    }

    void Print(List<string> R, int p, int f)
    {
        foreach (var l in R) Debug.Log(l);
    }
}
