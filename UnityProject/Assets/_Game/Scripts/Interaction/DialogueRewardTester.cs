using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using System.Text;

public class DialogueRewardTester : MonoBehaviour
{
    private int pass;
    private int fail;
    private StringBuilder sb = new StringBuilder();

    const string CLUE_A = "CLUE_C01";
    const string CLUE_B = "CLUE_C02";
    const string CLUE_C = "CLUE_C03";
    const string CLUE_D = "CLUE_C04";

    void Start()
    {
        StartCoroutine(RunAll());
    }

    IEnumerator RunAll()
    {
        pass = 0; fail = 0; sb.Clear();
        sb.AppendLine("========== Dialogue Reward Tests ==========");

        yield return new WaitUntil(() => ClueManager.Instance != null &&
                                        DialogueSystem.Instance != null);

        var realClues = Resources.LoadAll<ClueData>("Clues");
        if (realClues.Length > 0)
        {
            ClueManager.Instance.RegisterConfigs(realClues);
            sb.AppendLine($"[Setup] Reloaded {realClues.Length} real clues from Resources/Clues");
        }
        else
        {
            sb.AppendLine("[SKIP] Resources/Clues 为空，无法加载真实线索");
            Debug.Log(sb.ToString());
            yield break;
        }

        ClueManager.Instance.ResetRuntimeStates();

        yield return RunCase("Case1: 无 rewardClueIds → 不发",
            BuildLine("测试员甲", "这是一句普通对话。", null),
            expectedNewCount: 0);

        ClueManager.Instance.ResetRuntimeStates();
        yield return RunCase("Case2: 一行一个 rewardClueId → 发1条",
            BuildLine("测试员乙", "这里有一个线索。", new[] { CLUE_A }),
            expectedNewCount: 1);

        ClueManager.Instance.ResetRuntimeStates();
        yield return RunCase("Case3: 一行两个 rewardClueId → 发2条",
            BuildLine("测试员丙", "这里有两个线索。", new[] { CLUE_A, CLUE_B }),
            expectedNewCount: 2);

        ClueManager.Instance.ResetRuntimeStates();
        string nonexistentId = "CLUE_THAT_DOES_NOT_EXIST_999";
        yield return RunCase("Case4: 不存在的 clueId → Error 且不发",
            BuildLine("测试员丁", "这里有假线索ID。", new[] { nonexistentId }),
            expectedNewCount: 0,
            expectError: true);

        ClueManager.Instance.ResetRuntimeStates();
        yield return RunTwoLineCase("Case5: 多行、只有第二行发线索",
            BuildLine("测试员戊", "第一行。", null),
            BuildLine("测试员戊", "第二行带奖励。", new[] { CLUE_A }),
            expectedDeltaAfterLine1: 0,
            expectedDeltaAfterLine2: 1);

        ClueManager.Instance.ResetRuntimeStates();
        var multiLines = new List<DialogueLine>
        {
            BuildLine("测试员己", "第一行。", new[] { CLUE_A }),
            BuildLine("测试员己", "第二行。", null),
        };
        DialogueSystem.Instance.StartDialogue(multiLines);
        yield return AutoAdvanceAll();
        Assert("Case6: 翻页多次不重复发放同一条",
            ClueManager.Instance.GetObtainedConfigs().Count == 1,
            $"ObtainedCount={ClueManager.Instance.GetObtainedConfigs().Count} (expected 1)");

        ClueManager.Instance.ResetRuntimeStates();
        var repeatLines = new List<DialogueLine>
        {
            BuildLine("测试员庚", "就一句话带奖励。", new[] { CLUE_A, CLUE_B, CLUE_C }),
        };
        DialogueSystem.Instance.StartDialogue(repeatLines);
        yield return AutoAdvanceAll();
        int firstCount = ClueManager.Instance.GetObtainedConfigs().Count;
        Assert("Case7a: 第一次对话，获得3条",
            firstCount == 3,
            $"count={firstCount}");

        DialogueSystem.Instance.StartDialogue(repeatLines);
        yield return AutoAdvanceAll();
        int secondCount = ClueManager.Instance.GetObtainedConfigs().Count;
        Assert("Case7b: 重复进入同一已完成节点，不重复获得",
            secondCount == 3,
            $"count={secondCount} (still 3)");

        sb.AppendLine($"========== RESULT: {pass}/{pass + fail} PASS ==========");
        Debug.Log(sb.ToString());
    }

    IEnumerator RunCase(string name, DialogueLine line, int expectedNewCount,
        bool expectError = false)
    {
        int before = ClueManager.Instance.GetObtainedConfigs().Count;
        DialogueSystem.Instance.StartDialogue(
            new List<DialogueLine> { line });
        yield return AutoAdvanceAll();
        int after = ClueManager.Instance.GetObtainedConfigs().Count;
        int delta = after - before;
        Assert(name, delta == expectedNewCount,
            expectError
                ? (delta == 0 ? "Error log checked by Console (zero delta)" : $"delta={delta}")
                : $"before={before} after={after} delta={delta} (expected {expectedNewCount})");
    }

    IEnumerator RunTwoLineCase(string name, DialogueLine line1, DialogueLine line2,
        int expectedDeltaAfterLine1, int expectedDeltaAfterLine2)
    {
        int before = ClueManager.Instance.GetObtainedConfigs().Count;
        var lines = new List<DialogueLine> { line1, line2 };
        DialogueSystem.Instance.StartDialogue(lines);

        yield return WaitForTypingEnd();
        yield return AutoAdvanceOnce();

        int mid = ClueManager.Instance.GetObtainedConfigs().Count;
        int midDelta = mid - before;

        yield return WaitForTypingEnd();
        yield return AutoAdvanceOnce();

        int after = ClueManager.Instance.GetObtainedConfigs().Count;
        int afterDelta = after - before;

        Assert(name + " (after line1)", midDelta == expectedDeltaAfterLine1,
            $"before={before} mid={mid} delta={midDelta} (expected {expectedDeltaAfterLine1})");
        Assert(name + " (after line2)", afterDelta == expectedDeltaAfterLine2,
            $"before={before} after={after} delta={afterDelta} (expected {expectedDeltaAfterLine2})");
    }

    IEnumerator AutoAdvanceAll()
    {
        int safety = 0;
        while (DialogueSystem.Instance != null && DialogueSystem.Instance.IsOpen && safety < 50)
        {
            DialogueSystem.Instance.Advance();
            yield return null;
            DialogueSystem.Instance.Advance();
            yield return null;
            safety++;
        }
    }

    IEnumerator WaitForTypingEnd()
    {
        yield return new WaitForSeconds(0.05f);
    }

    IEnumerator AutoAdvanceOnce()
    {
        DialogueSystem.Instance.Advance();
        yield return null;
        DialogueSystem.Instance.Advance();
        yield return null;
    }

    DialogueLine BuildLine(string speaker, string text, string[] rewardIds)
    {
        var line = new DialogueLine
        {
            speakerName = speaker,
            text = text,
            rewardClueIds = new List<string>()
        };
        if (rewardIds != null)
        {
            line.rewardClueIds.AddRange(rewardIds);
        }
        return line;
    }

    void Assert(string name, bool cond, string detail = "")
    {
        if (cond)
        {
            pass++;
            sb.AppendLine($"[PASS] {name}");
        }
        else
        {
            fail++;
            sb.AppendLine($"[FAIL] {name}  {detail}");
        }
    }
}
