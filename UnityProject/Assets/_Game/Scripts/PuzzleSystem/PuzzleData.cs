using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "SO_PUZZLE_", menuName = "Game/Puzzle")]
public class PuzzleData : ScriptableObject
{
    [Header("Identification")]
    public string puzzleId;

    [Header("Display")]
    public string displayName;
    [TextArea] public string puzzleDescription;
    [TextArea] public string hintText;

    [Header("Prerequisites — Simple mode")]
    public List<string> requiredClueIds = new List<string>();
    public List<string> requiredInferenceIds = new List<string>();

    [Header("Prerequisites — Advanced mode (takes precedence if non-empty)")]
    public List<PuzzleCondition> conditions = new List<PuzzleCondition>();

    [Header("Completion")]
    [Tooltip("If true, the puzzle auto-transitions to Solved as soon as ALL prerequisites (clues + inferences) are met.\n" +
             "If false (default), the puzzle stays at Unlocked and waits for external logic (e.g. scene trigger, dialogue, or explicit SolvePuzzle call) to mark it Solved.\n" +
             "Recommended for puzzles whose resolution is only narrative, not gameplay-driven.")]
    public bool autoSolveWhenAllPrereqsMet = false;
}
