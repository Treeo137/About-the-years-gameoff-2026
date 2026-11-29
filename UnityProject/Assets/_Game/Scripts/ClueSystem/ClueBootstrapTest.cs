using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

public class ClueBootstrapTest : MonoBehaviour
{
    [Header("=== TEST MODE SWITCH (set FALSE for production) ===")]
    [SerializeField] private bool enableTestMode = false;

    [Header("TEST bootstrap — auto-loads from Resources/*-TEST folders")]
    [SerializeField] private bool autoObtainTestClues = true;
    [SerializeField] private List<string> clueIdsToObtain = new List<string> { "TEST_CLUE_A", "TEST_CLUE_B" };

    void Awake()
    {
        if (!enableTestMode) return;

        Debug.LogError("[ClueBootstrap-TEST] ⚠️ TEST MODE ENABLED — TEST assets will be registered. DISABLE before production build!");

        if (ClueManager.Instance != null)
        {
            var testClues = Resources.LoadAll<ClueData>("Clues-TEST");
            ClueManager.Instance.RegisterConfigs(testClues);
            Debug.Log($"[ClueBootstrap-TEST] Registered {testClues.Length} test clues");

            if (autoObtainTestClues)
            {
                foreach (var id in clueIdsToObtain)
                    ClueManager.Instance.ObtainClue(id, "TEST");
                Debug.Log($"[ClueBootstrap-TEST] Auto-obtained {clueIdsToObtain.Count} test clues");
            }
        }

        if (InferenceManager.Instance != null)
        {
            var testInfs = Resources.LoadAll<InferenceData>("Inferences-TEST");
            InferenceManager.Instance.RegisterConfigs(testInfs);
            Debug.Log($"[ClueBootstrap-TEST] Registered {testInfs.Length} test inferences");
        }

        if (PuzzleSystem.Instance != null)
        {
            var testPuzzles = Resources.LoadAll<PuzzleData>("Puzzles-TEST");
            PuzzleSystem.Instance.RegisterConfigs(testPuzzles);
            PuzzleSystem.Instance.AttachListeners();
            PuzzleSystem.Instance.OnPuzzleSolved.AddListener(HandlePuzzleSolved);
            Debug.Log($"[ClueBootstrap-TEST] Registered {testPuzzles.Length} test puzzles + subscribed OnPuzzleSolved");
        }

        SeedFatherDialogue();
    }

    void OnDestroy()
    {
        if (PuzzleSystem.Instance != null)
            PuzzleSystem.Instance.OnPuzzleSolved.RemoveListener(HandlePuzzleSolved);
    }

    void HandlePuzzleSolved(PuzzleData puzzle)
    {
        Debug.Log($"[SceneCtrl-TEST] OnPuzzleSolved fired! puzzleId='{puzzle.puzzleId}' → Scene change TRIGGERED (mock)");
    }

    void SeedFatherDialogue()
    {
        var fatherGO = UnityEngine.Object.FindObjectOfType<DialogueStarter>();
        foreach (var ds in UnityEngine.Object.FindObjectsOfType<DialogueStarter>())
        {
            if (ds != null && ds.name.Contains("Father")) { fatherGO = ds; break; }
        }

        if (fatherGO == null)
        {
            Debug.LogWarning("[ClueBootstrap-TEST] Father DialogueStarter not found — skipping dialogue seed");
            return;
        }

        var lines = new List<DialogueLine>
        {
            new DialogueLine
            {
                speakerName = "父亲",
                text = "孩子，有些事情...我一直想告诉你。"
            },
            new DialogueLine
            {
                speakerName = "父亲",
                text = "这个旧年历里藏着一些日子。也许，你能找到真正重要的那一天。",
                rewardClueIds = new List<string> { "TEST_CLUE_A", "TEST_CLUE_B" }
            },
            new DialogueLine
            {
                speakerName = "父亲",
                text = "去吧。找到它。"
            }
        };

        fatherGO.lines = lines;
        Debug.Log($"[ClueBootstrap-TEST] Seeded Father dialogue: {lines.Count} lines, rewards on line[1] = [TEST_CLUE_A, TEST_CLUE_B]");
    }
}
