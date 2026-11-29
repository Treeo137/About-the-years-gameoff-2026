using UnityEngine;
using System.Collections.Generic;

public class ClueCollector : WorldInteractable2D
{
    [Header("Clues to Obtain")]
    public List<ClueData> clues = new List<ClueData>();
    public string obtainSource;

    [Header("Options")]
    public bool disableAfterCollect = true;

    private bool _alreadyCollected;
    private Collider2D _col;

    public override string Prompt
    {
        get
        {
            if (_alreadyCollected) return null;
            string firstName = clues.Count > 0 && clues[0] != null ? clues[0].displayName : "线索";
            return $"[Enter] 调查 {firstName}";
        }
    }

    public override bool CanInteract => base.CanInteract && !_alreadyCollected;

    private void Awake()
    {
        _col = GetComponent<Collider2D>();
    }

    private void OnEnable()
    {
        if (ClueManager.Instance != null)
        {
            foreach (var c in clues)
            {
                if (ClueManager.Instance.IsObtained(c != null ? c.clueId : null))
                {
                    _alreadyCollected = true;
                    break;
                }
            }
        }
    }

    public override void Interact()
    {
        if (_alreadyCollected) return;
        if (ClueManager.Instance == null)
        {
            Debug.LogWarning("[ClueCollector] ClueManager not initialized");
            return;
        }

        string sourceName = string.IsNullOrEmpty(obtainSource)
            ? gameObject.name
            : obtainSource;

        foreach (var clue in clues)
        {
            if (clue == null || string.IsNullOrEmpty(clue.clueId)) continue;
            ClueManager.Instance.ObtainClue(clue.clueId, sourceName);
        }

        _alreadyCollected = true;

        if (disableAfterCollect)
        {
            if (_col != null) _col.enabled = false;
            enabled = false;
        }
    }
}
