using System;
using UnityEngine;

public sealed class ExplorationCompletionTracker : MonoBehaviour
{
    [SerializeField] private StoryStage stage;
    [SerializeField] private string[] requiredFlags;
    [SerializeField] private string completionFlag;

    private GameFlowController flow;
    private bool started;
    private bool writingCompletion;

    private void Start()
    {
        started = true;
        BindFlow();
    }

    private void OnEnable()
    {
        if (started)
            BindFlow();
    }

    private void OnDisable()
    {
        if (!ReferenceEquals(flow, null))
        {
            flow.OnFlagChanged -= HandleFlagChanged;
            flow.OnWorldContextChanged -= EvaluateCompletion;
        }

        flow = null;
    }

    private void BindFlow()
    {
        if (flow != null)
            return;

        flow = GameFlowController.Instance;
        if (flow == null)
            return;

        flow.OnFlagChanged += HandleFlagChanged;
        flow.OnWorldContextChanged += EvaluateCompletion;
        EvaluateCompletion();
    }

    private void HandleFlagChanged(string flag, bool isSatisfied)
    {
        if (!isSatisfied || writingCompletion || requiredFlags == null)
            return;

        foreach (string required in requiredFlags)
        {
            if (required != null && string.Equals(required.Trim(), flag, StringComparison.Ordinal))
            {
                EvaluateCompletion();
                return;
            }
        }
    }

    private void EvaluateCompletion()
    {
        if (writingCompletion || GameSaveStore.IsRestoring || flow == null ||
            flow.CurrentStage != stage || string.IsNullOrWhiteSpace(completionFlag) ||
            requiredFlags == null || requiredFlags.Length == 0)
            return;

        string result = completionFlag.Trim();
        if (flow.HasFlag(result))
            return;

        foreach (string required in requiredFlags)
        {
            if (string.IsNullOrWhiteSpace(required) ||
                string.Equals(required.Trim(), result, StringComparison.Ordinal) ||
                !flow.HasFlag(required))
                return;
        }

        writingCompletion = true;
        try
        {
            flow.SetFlag(result, true);
        }
        finally
        {
            writingCompletion = false;
        }
    }
}
