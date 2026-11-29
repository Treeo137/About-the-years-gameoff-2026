using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "SO_CLUE_", menuName = "Game/Clue")]
public class ClueData : ScriptableObject
{
    [Header("Identification")]
    public string clueId;

    [Header("Display")]
    public string displayName;
    public string description;
    public string sourceDescription;
    public Sprite icon;

    [Header("Category")]
    public ClueCategory category;
    public int sortOrder;
    public List<string> tags = new List<string>();

    [Header("Flags")]
    public bool isRedHerring;
}
