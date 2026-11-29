using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;

public class ClueManager : MonoBehaviour
{
    public static ClueManager Instance { get; private set; }

    [Header("Event")]
    public UnityEvent<ClueData> OnClueObtained = new UnityEvent<ClueData>();

    private Dictionary<string, ClueData> _configs = new Dictionary<string, ClueData>();
    private Dictionary<string, ClueState> _states = new Dictionary<string, ClueState>();

    public IReadOnlyDictionary<string, ClueData> Configs => _configs;
    public IReadOnlyDictionary<string, ClueState> States => _states;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public static ClueManager EnsureInstance()
    {
        if (Instance != null) return Instance;
        var go = new GameObject("ClueManager");
        Instance = go.AddComponent<ClueManager>();
        return Instance;
    }

    public void RegisterConfig(ClueData config)
    {
        if (config == null)
        {
            Debug.LogError("[ClueManager] RegisterConfig: config is null");
            return;
        }
        if (string.IsNullOrEmpty(config.clueId))
        {
            Debug.LogError($"[ClueManager] RegisterConfig: config '{config.displayName}' has empty clueId");
            return;
        }

        if (_configs.TryGetValue(config.clueId, out var existing))
        {
            if (existing == config)
            {
                Debug.LogWarning($"[ClueManager] RegisterConfig: same config '{config.clueId}' registered more than once (ignored)");
                return;
            }
            Debug.LogError($"[ClueManager] RegisterConfig: duplicate clueId '{config.clueId}' — already registered by '{existing.displayName}' (asset={existing.name}), cannot overwrite with '{config.displayName}' (asset={config.name}). The second config is SILENTLY DISCARDED.");
            return;
        }

        _configs[config.clueId] = config;
    }

    public void RegisterConfigs(IEnumerable<ClueData> configs)
    {
        if (configs == null) return;

        var seenInBatch = new HashSet<string>();
        foreach (var c in configs)
        {
            if (c == null) continue;
            if (string.IsNullOrEmpty(c.clueId)) continue;

            if (!seenInBatch.Add(c.clueId))
            {
                Debug.LogError($"[ClueManager] RegisterConfigs: duplicate clueId '{c.clueId}' FOUND IN THE SAME BATCH (asset={c.name}). Second occurrence discarded.");
                continue;
            }
            RegisterConfig(c);
        }
    }

    public bool ObtainClue(string clueId, string obtainedFrom = null)
    {
        if (string.IsNullOrEmpty(clueId)) return false;
        if (!_configs.ContainsKey(clueId)) return false;

        if (_states.TryGetValue(clueId, out var existing) && existing.obtained)
            return false;

        var state = new ClueState
        {
            clueId = clueId,
            obtained = true,
            obtainTimestamp = Time.time,
            obtainedFrom = obtainedFrom
        };
        _states[clueId] = state;

        OnClueObtained?.Invoke(_configs[clueId]);
        return true;
    }

    public bool IsObtained(string clueId)
    {
        return _states.TryGetValue(clueId, out var s) && s.obtained;
    }

    public bool TryGetConfig(string clueId, out ClueData config)
    {
        return _configs.TryGetValue(clueId, out config);
    }

    public List<ClueData> GetObtainedConfigs()
    {
        var result = new List<ClueData>();
        foreach (var kv in _states)
        {
            if (kv.Value.obtained && _configs.TryGetValue(kv.Key, out var c))
                result.Add(c);
        }
        result.Sort((a, b) => a.sortOrder.CompareTo(b.sortOrder));
        return result;
    }

    public bool HasAllClues(IEnumerable<string> clueIds)
    {
        if (clueIds == null) return true;
        foreach (var id in clueIds)
            if (!IsObtained(id)) return false;
        return true;
    }

    public void ResetRuntimeStates()
    {
        _states.Clear();
    }

    [System.Obsolete("Use ResetRuntimeStates() instead. This method only clears runtime player states (ClueState), NOT static ClueData configs.")]
    public void ResetAll() => ResetRuntimeStates();
}
