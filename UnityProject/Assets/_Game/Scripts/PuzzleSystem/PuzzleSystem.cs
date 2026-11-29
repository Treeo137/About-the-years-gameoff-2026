using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

public class PuzzleSystem : MonoBehaviour
{
    public static PuzzleSystem Instance { get; private set; }

    [Header("Events")]
    public UnityEvent<PuzzleData, PuzzleState> OnPuzzleStateChanged = new UnityEvent<PuzzleData, PuzzleState>();
    public UnityEvent<PuzzleData> OnPuzzleUnlocked = new UnityEvent<PuzzleData>();
    public UnityEvent<PuzzleData> OnPuzzleSolved = new UnityEvent<PuzzleData>();

    private Dictionary<string, PuzzleData> _configs = new Dictionary<string, PuzzleData>();
    private Dictionary<string, PuzzleState> _states = new Dictionary<string, PuzzleState>();

    public IReadOnlyDictionary<string, PuzzleData> Configs => _configs;
    public IReadOnlyDictionary<string, PuzzleState> States => _states;

    private bool _listenersAttached;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static PuzzleSystem EnsureInstance()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("PuzzleSystem");
        Instance = go.AddComponent<PuzzleSystem>();
        return Instance;
    }

    public void AttachListeners()
    {
        DetachListeners();

        if (ClueManager.Instance != null)
            ClueManager.Instance.OnClueObtained.AddListener(HandleClueObtained);
        if (InferenceManager.Instance != null)
            InferenceManager.Instance.OnInferenceCompleted.AddListener(HandleInferenceCompleted);

        _listenersAttached = true;
    }

    public void DetachListeners()
    {
        if (!_listenersAttached) return;

        if (ClueManager.Instance != null)
            ClueManager.Instance.OnClueObtained.RemoveListener(HandleClueObtained);
        if (InferenceManager.Instance != null)
            InferenceManager.Instance.OnInferenceCompleted.RemoveListener(HandleInferenceCompleted);

        _listenersAttached = false;
    }

    private void HandleClueObtained(ClueData clue)
    {
        CheckAll();
    }

    private void HandleInferenceCompleted(InferenceData inference, InferenceResult result)
    {
        if (result == InferenceResult.Correct)
            CheckAll();
    }

    public void RegisterConfig(PuzzleData config)
    {
        if (config == null)
        {
            Debug.LogError("[PuzzleSystem] RegisterConfig: config is null");
            return;
        }
        if (string.IsNullOrEmpty(config.puzzleId))
        {
            Debug.LogError($"[PuzzleSystem] RegisterConfig: config '{config.name}' has empty puzzleId");
            return;
        }

        if (_configs.TryGetValue(config.puzzleId, out var existing))
        {
            if (existing == config)
            {
                Debug.LogWarning($"[PuzzleSystem] RegisterConfig: same config '{config.puzzleId}' registered more than once (ignored)");
                return;
            }
            Debug.LogError($"[PuzzleSystem] RegisterConfig: duplicate puzzleId '{config.puzzleId}' — already registered by '{existing.name}' (asset={existing.name}), cannot overwrite with '{config.name}' (asset={config.name}). Second config DISCARDED.");
            return;
        }

        _configs[config.puzzleId] = config;
        _states[config.puzzleId] = PuzzleState.Locked;

        ValidateConfigReferences(config);
    }

    void ValidateConfigReferences(PuzzleData config)
    {
        if (config == null) return;

        bool usesAdvanced = config.conditions != null && config.conditions.Count > 0;

        if (usesAdvanced)
        {
            foreach (var cond in config.conditions)
            {
                if (cond == null) continue;
                if (cond.type == ConditionType.ClueObtained)
                {
                    if (ClueManager.Instance != null && !ClueManager.Instance.TryGetConfig(cond.targetId, out _))
                        Debug.LogError($"[PuzzleSystem] Puzzle '{config.puzzleId}' ({config.name}): condition references UNKNOWN clueId '{cond.targetId}' — check ClueManager.RegisterConfigs or typo in PuzzleData.conditions.");
                }
                else if (cond.type == ConditionType.InferenceCorrect)
                {
                    if (InferenceManager.Instance != null && !InferenceManager.Instance.TryGetConfig(cond.targetId, out _))
                        Debug.LogError($"[PuzzleSystem] Puzzle '{config.puzzleId}' ({config.name}): condition references UNKNOWN inferenceId '{cond.targetId}' — check InferenceManager.RegisterConfigs or typo in PuzzleData.conditions.");
                }
            }
        }
        else
        {
            if (config.requiredClueIds != null)
            {
                foreach (var id in config.requiredClueIds)
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    if (ClueManager.Instance != null && !ClueManager.Instance.TryGetConfig(id, out _))
                        Debug.LogError($"[PuzzleSystem] Puzzle '{config.puzzleId}' ({config.name}): requiredClueIds references UNKNOWN clueId '{id}' — check ClueManager.RegisterConfigs or typo in PuzzleData.requiredClueIds.");
                }
            }

            if (config.requiredInferenceIds != null)
            {
                foreach (var id in config.requiredInferenceIds)
                {
                    if (string.IsNullOrEmpty(id)) continue;
                    if (InferenceManager.Instance != null && !InferenceManager.Instance.TryGetConfig(id, out _))
                        Debug.LogError($"[PuzzleSystem] Puzzle '{config.puzzleId}' ({config.name}): requiredInferenceIds references UNKNOWN inferenceId '{id}' — check InferenceManager.RegisterConfigs or typo in PuzzleData.requiredInferenceIds.");
                }
            }
        }
    }

    public void RegisterConfigs(IEnumerable<PuzzleData> configs)
    {
        if (configs == null) return;

        var seenInBatch = new HashSet<string>();
        foreach (var c in configs)
        {
            if (c == null) continue;
            if (string.IsNullOrEmpty(c.puzzleId)) continue;

            if (!seenInBatch.Add(c.puzzleId))
            {
                Debug.LogError($"[PuzzleSystem] RegisterConfigs: duplicate puzzleId '{c.puzzleId}' FOUND IN THE SAME BATCH (asset={c.name}). Second occurrence discarded.");
                continue;
            }
            RegisterConfig(c);
        }
    }

    public void CheckAll()
    {
        foreach (var kv in _configs)
        {
            EvaluateState(kv.Key);
        }
    }

    void EvaluateState(string puzzleId)
    {
        if (!_configs.TryGetValue(puzzleId, out var config)) return;
        if (!_states.TryGetValue(puzzleId, out var currentState)) return;

        bool allCluesMet = CheckCluePrerequisites(config);
        bool allInferencesMet = CheckInferencePrerequisites(config);

        PuzzleState newState;

        if (allCluesMet && allInferencesMet)
        {
            newState = config.autoSolveWhenAllPrereqsMet
                ? PuzzleState.Solved
                : PuzzleState.Unlocked;
        }
        else if (allCluesMet)
        {
            newState = PuzzleState.Unlocked;
        }
        else
        {
            newState = PuzzleState.Locked;
        }

        if (newState == currentState) return;

        _states[puzzleId] = newState;
        OnPuzzleStateChanged?.Invoke(config, newState);

        if (newState == PuzzleState.Unlocked)
        {
            OnPuzzleUnlocked?.Invoke(config);
        }
        else if (newState == PuzzleState.Solved)
        {
            OnPuzzleSolved?.Invoke(config);
        }
    }

    bool CheckCluePrerequisites(PuzzleData config)
    {
        if (config == null) return true;

        if (config.conditions != null && config.conditions.Count > 0)
        {
            foreach (var cond in config.conditions)
            {
                if (cond == null) continue;
                if (cond.type == ConditionType.ClueObtained)
                {
                    if (ClueManager.Instance == null) return false;
                    if (!ClueManager.Instance.IsObtained(cond.targetId)) return false;
                }
            }
            return true;
        }

        if (config.requiredClueIds != null && config.requiredClueIds.Count > 0)
        {
            if (ClueManager.Instance == null) return false;
            if (!ClueManager.Instance.HasAllClues(config.requiredClueIds)) return false;
        }

        return true;
    }

    bool CheckInferencePrerequisites(PuzzleData config)
    {
        if (config == null) return true;

        if (config.conditions != null && config.conditions.Count > 0)
        {
            foreach (var cond in config.conditions)
            {
                if (cond == null) continue;
                if (cond.type == ConditionType.InferenceCorrect)
                {
                    if (InferenceManager.Instance == null) return false;
                    if (!InferenceManager.Instance.IsSolved(cond.targetId)) return false;
                }
            }
            return true;
        }

        if (config.requiredInferenceIds != null && config.requiredInferenceIds.Count > 0)
        {
            if (InferenceManager.Instance == null) return false;
            foreach (var id in config.requiredInferenceIds)
            {
                if (!InferenceManager.Instance.IsSolved(id)) return false;
            }
        }

        return true;
    }

    public bool IsConditionMet(PuzzleCondition cond)
    {
        if (cond == null) return false;
        switch (cond.type)
        {
            case ConditionType.ClueObtained:
                return ClueManager.Instance != null
                    && ClueManager.Instance.IsObtained(cond.targetId);

            case ConditionType.InferenceCorrect:
                return InferenceManager.Instance != null
                    && InferenceManager.Instance.IsSolved(cond.targetId);

            case ConditionType.ObjectState:
                return cond.expectedBool;

            case ConditionType.TimeOfDay:
                return true;

            case ConditionType.DialogueVisited:
                return true;

            case ConditionType.Custom:
                return cond.expectedBool;

            default:
                return false;
        }
    }

    public PuzzleState GetState(string puzzleId)
    {
        return _states.TryGetValue(puzzleId, out var s) ? s : PuzzleState.Locked;
    }

    public bool IsUnlocked(string puzzleId)
    {
        var s = GetState(puzzleId);
        return s == PuzzleState.Unlocked || s == PuzzleState.Solved;
    }

    public bool IsSolved(string puzzleId)
    {
        return GetState(puzzleId) == PuzzleState.Solved;
    }

    public bool TryGetConfig(string puzzleId, out PuzzleData config)
    {
        return _configs.TryGetValue(puzzleId, out config);
    }

    public void ResetRuntimeStates()
    {
        foreach (var kv in _configs)
            _states[kv.Key] = PuzzleState.Locked;
    }

    public bool SolvePuzzle(string puzzleId)
    {
        if (!_configs.TryGetValue(puzzleId, out var config))
        {
            Debug.LogError($"[PuzzleSystem] SolvePuzzle: puzzleId '{puzzleId}' not registered");
            return false;
        }
        if (!_states.TryGetValue(puzzleId, out var currentState)) return false;
        if (currentState == PuzzleState.Solved) return false;

        _states[puzzleId] = PuzzleState.Solved;
        OnPuzzleStateChanged?.Invoke(config, PuzzleState.Solved);
        OnPuzzleSolved?.Invoke(config);
        return true;
    }

    [System.Obsolete("Use ResetRuntimeStates() instead. Only clears runtime PuzzleState, NOT static PuzzleData configs.")]
    public void ResetAll() => ResetRuntimeStates();
}
