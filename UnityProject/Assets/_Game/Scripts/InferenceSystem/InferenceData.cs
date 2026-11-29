using UnityEngine;
using System.Collections.Generic;

public enum InferenceAnswerType
{
    MultipleChoice,
    Date
}

[CreateAssetMenu(fileName = "SO_INFER_", menuName = "Game/Inference")]
public class InferenceData : ScriptableObject
{
    [Header("Identification")]
    public string inferenceId;

    [Header("Question")]
    [TextArea] public string question;

    [Header("Prerequisites")]
    public List<string> requiredClueIds = new List<string>();
    public List<string> requiredInferenceIds = new List<string>();

    [Header("Answer")]
    public InferenceAnswerType answerType = InferenceAnswerType.Date;
    [TextArea] public string correctAnswer;
    public List<InferenceAnswer> answers = new List<InferenceAnswer>();

    [Header("Feedback")]
    [TextArea] public string successFeedback;
    [TextArea] public string failureFeedback;

    [Header("Hint")]
    [TextArea] public string hintText;
    [Min(1)] public int hintThreshold = 3;
}
