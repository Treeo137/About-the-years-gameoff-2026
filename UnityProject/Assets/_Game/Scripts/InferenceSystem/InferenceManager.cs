using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using System.Linq;

public class InferenceManager : MonoBehaviour
{
    public static InferenceManager Instance { get; private set; }

    [Header("Event — fired ONLY once on first correct answer. AlreadySolved / HintShown / Wrong / NeedMoreClues do NOT fire this event.")]
    public UnityEvent<InferenceData, InferenceResult> OnInferenceCompleted = new UnityEvent<InferenceData, InferenceResult>();

    private Dictionary<string, InferenceData> _configs = new Dictionary<string, InferenceData>();
    private Dictionary<string, InferenceState> _states = new Dictionary<string, InferenceState>();

    public IReadOnlyDictionary<string, InferenceData> Configs => _configs;
    public IReadOnlyDictionary<string, InferenceState> States => _states;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static InferenceManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("InferenceManager");
        Instance = go.AddComponent<InferenceManager>();
        return Instance;
    }

    public void RegisterConfig(InferenceData config)
    {
        if (config == null)
        {
            Debug.LogError("[InferenceManager] RegisterConfig: config is null");
            return;
        }
        if (string.IsNullOrEmpty(config.inferenceId))
        {
            Debug.LogError($"[InferenceManager] RegisterConfig: config '{config.name}' has empty inferenceId");
            return;
        }

        if (_configs.TryGetValue(config.inferenceId, out var existing))
        {
            if (existing == config)
            {
                Debug.LogWarning($"[InferenceManager] RegisterConfig: same config '{config.inferenceId}' registered more than once (ignored)");
                return;
            }
            Debug.LogError($"[InferenceManager] RegisterConfig: duplicate inferenceId '{config.inferenceId}' — already registered by '{existing.name}' (asset={existing.name}), cannot overwrite with '{config.name}' (asset={config.name}). Second config DISCARDED.");
            return;
        }

        _configs[config.inferenceId] = config;
    }

    public void RegisterConfigs(IEnumerable<InferenceData> configs)
    {
        if (configs == null) return;

        var seenInBatch = new HashSet<string>();
        foreach (var c in configs)
        {
            if (c == null) continue;
            if (string.IsNullOrEmpty(c.inferenceId)) continue;

            if (!seenInBatch.Add(c.inferenceId))
            {
                Debug.LogError($"[InferenceManager] RegisterConfigs: duplicate inferenceId '{c.inferenceId}' FOUND IN THE SAME BATCH (asset={c.name}). Second occurrence discarded.");
                continue;
            }
            RegisterConfig(c);
        }
    }

    public InferenceResult SubmitAnswer(string inferenceId, string submittedAnswer)
    {
        if (string.IsNullOrEmpty(inferenceId)) return InferenceResult.Locked;
        if (!_configs.TryGetValue(inferenceId, out var config)) return InferenceResult.Locked;

        if (!_states.TryGetValue(inferenceId, out var state))
        {
            state = new InferenceState { inferenceId = inferenceId };
            _states[inferenceId] = state;
        }

        if (state.isSolved)
        {
            return InferenceResult.AlreadySolved;
        }

        if (!CheckPrerequisites(config))
        {
            return InferenceResult.NeedMoreClues;
        }

        state.attemptCount++;

        bool isCorrect = EvaluateAnswer(config, submittedAnswer);

        if (isCorrect)
        {
            state.isSolved = true;
            state.lastResult = submittedAnswer;
            OnInferenceCompleted?.Invoke(config, InferenceResult.Correct);
            return InferenceResult.Correct;
        }

        if (!state.hasShownHint && state.attemptCount >= config.hintThreshold)
        {
            state.hasShownHint = true;
            return InferenceResult.HintShown;
        }

        return InferenceResult.Wrong;
    }

    bool EvaluateAnswer(InferenceData config, string submittedAnswer)
    {
        switch (config.answerType)
        {
            case InferenceAnswerType.Date:
                if (string.IsNullOrEmpty(config.correctAnswer)) return false;
                if (string.IsNullOrEmpty(submittedAnswer)) return false;
                return submittedAnswer.Trim() == config.correctAnswer.Trim();

            case InferenceAnswerType.MultipleChoice:
                if (config.answers == null) return false;
                var correct = config.answers.FirstOrDefault(a => a != null && a.isCorrect);
                if (correct == null) return false;
                if (string.IsNullOrEmpty(submittedAnswer)) return false;
                return submittedAnswer.Trim() == correct.answerId.Trim();

            default:
                return false;
        }
    }

    public bool CheckPrerequisites(InferenceData config)
    {
        if (config == null) return false;

        if (config.requiredClueIds != null && config.requiredClueIds.Count > 0)
        {
            if (ClueManager.Instance == null) return false;
            if (!ClueManager.Instance.HasAllClues(config.requiredClueIds)) return false;
        }

        if (config.requiredInferenceIds != null && config.requiredInferenceIds.Count > 0)
        {
            foreach (var id in config.requiredInferenceIds)
            {
                if (!IsSolved(id)) return false;
            }
        }

        return true;
    }

    public bool IsSolved(string inferenceId)
    {
        return _states.TryGetValue(inferenceId, out var s) && s.isSolved;
    }

    public bool TryGetConfig(string inferenceId, out InferenceData config)
    {
        return _configs.TryGetValue(inferenceId, out config);
    }

    public bool IsPrerequisiteMet(string inferenceId)
    {
        if (!_configs.TryGetValue(inferenceId, out var config)) return false;
        return CheckPrerequisites(config);
    }

    public bool TryGetState(string inferenceId, out InferenceState state)
    {
        return _states.TryGetValue(inferenceId, out state);
    }

    public void ResetRuntimeStates()
    {
        _states.Clear();
    }

    [System.Obsolete("Use ResetRuntimeStates() instead. Only clears runtime InferenceState, NOT static InferenceData configs.")]
    public void ResetAll() => ResetRuntimeStates();
}
