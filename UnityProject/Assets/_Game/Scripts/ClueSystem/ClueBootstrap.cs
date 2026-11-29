using UnityEngine;
using System.Collections.Generic;

public class ClueBootstrap : MonoBehaviour
{
    void Awake()
    {
        EnsureManagers();

        var clueList = LoadAll<ClueData>("Clues");
        var inferenceList = LoadAll<InferenceData>("Inferences");
        var puzzleList = LoadAll<PuzzleData>("Puzzles");

        RegisterAll(clueList, inferenceList, puzzleList);
    }

    static List<T> LoadAll<T>(string path) where T : Object
    {
        var found = Resources.LoadAll<T>(path);
        var list = new List<T>(found);
        if (list.Count == 0)
        {
            Debug.LogWarning($"[ClueBootstrap] No {typeof(T).Name} assets found at Resources/{path}/.");
        }
        else
        {
            Debug.Log($"[ClueBootstrap] Loaded {list.Count} {typeof(T).Name} from Resources/{path}/");
        }
        return list;
    }

    void EnsureManagers()
    {
        if (ClueManager.Instance == null)
        {
            var go = new GameObject("ClueManager");
            go.AddComponent<ClueManager>();
        }
        if (InferenceManager.Instance == null)
        {
            var go = new GameObject("InferenceManager");
            go.AddComponent<InferenceManager>();
        }
        if (PuzzleSystem.Instance == null)
        {
            var go = new GameObject("PuzzleSystem");
            go.AddComponent<PuzzleSystem>();
        }
    }

    void RegisterAll(List<ClueData> clueList, List<InferenceData> inferenceList, List<PuzzleData> puzzleList)
    {
        ValidateIdList(clueList, c => c.clueId, "clue");
        if (ClueManager.Instance != null)
        {
            ClueManager.Instance.RegisterConfigs(clueList);
            Debug.Log($"[ClueBootstrap] Registered {clueList.Count} clues");
        }

        ValidateIdList(inferenceList, c => c.inferenceId, "inference");
        if (InferenceManager.Instance != null)
        {
            InferenceManager.Instance.RegisterConfigs(inferenceList);
            Debug.Log($"[ClueBootstrap] Registered {inferenceList.Count} inferences");
        }

        ValidateIdList(puzzleList, c => c.puzzleId, "puzzle");
        if (PuzzleSystem.Instance != null)
        {
            PuzzleSystem.Instance.RegisterConfigs(puzzleList);
            Debug.Log($"[ClueBootstrap] Registered {puzzleList.Count} puzzles");
            PuzzleSystem.Instance.AttachListeners();
        }
    }

    static void ValidateIdList<T>(IList<T> list, System.Func<T, string> getId, string kind) where T : Object
    {
        if (list == null) return;
        var seen = new HashSet<string>();
        for (int i = 0; i < list.Count; i++)
        {
            var item = list[i];
            if (item == null)
            {
                Debug.LogError($"[ClueBootstrap] {kind} config at index {i} is null");
                continue;
            }
            var id = getId(item);
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogError($"[ClueBootstrap] {kind} asset '{item.name}' has empty id");
                continue;
            }
            if (!seen.Add(id))
            {
                Debug.LogError($"[ClueBootstrap] DUPLICATE {kind} id '{id}' in bootstrap list — asset '{item.name}' (index {i}) is a duplicate.");
            }
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F8))
        {
            PrintState();
        }
    }

    void PrintState()
    {
        Debug.Log("====== CLUE SYSTEM STATE ======");
        if (ClueManager.Instance != null)
        {
            var obtained = ClueManager.Instance.GetObtainedConfigs();
            Debug.Log($"Clues: {obtained.Count}/{ClueManager.Instance.Configs.Count} obtained");
            foreach (var c in obtained)
                Debug.Log($"  [OBTAINED] {c.clueId} - {c.displayName}");
        }
        if (PuzzleSystem.Instance != null)
        {
            Debug.Log("Puzzles:");
            foreach (var kv in new string[] { "PUZZLE_001", "PUZZLE_002", "PUZZLE_003" })
            {
                var s = PuzzleSystem.Instance.GetState(kv);
                Debug.Log($"  {kv}: {s}");
            }
        }
    }
}
