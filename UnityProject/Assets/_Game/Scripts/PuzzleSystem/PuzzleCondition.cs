using System;

[Serializable]
public class PuzzleCondition
{
    public ConditionType type;
    public string targetId;
    public bool expectedBool;
    public string expectedString;
}
