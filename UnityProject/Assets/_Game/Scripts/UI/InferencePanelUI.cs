using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class InferencePanelUI : MonoBehaviour
{
    [Header("References")]
    public GameObject panelRoot;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI questionText;
    public Transform choicesContainer;
    public GameObject choiceButtonPrefab;
    public GameObject feedbackPanel;
    public TextMeshProUGUI feedbackText;
    public TextMeshProUGUI prereqText;

    [Header("Settings")]
    public KeyCode toggleKey = KeyCode.I;

    private InferenceData _currentData;

    private void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        if (feedbackPanel != null) feedbackPanel.SetActive(false);
        panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (InferenceManager.Instance != null)
            InferenceManager.Instance.OnInferenceCompleted.AddListener(HandleCompleted);
    }

    private void OnDisable()
    {
        if (InferenceManager.Instance != null)
            InferenceManager.Instance.OnInferenceCompleted.RemoveListener(HandleCompleted);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            panelRoot.SetActive(!panelRoot.activeSelf);
            if (panelRoot.activeSelf) ShowAvailable();
        }
    }

    public void ShowAvailable()
    {
        if (feedbackPanel != null) feedbackPanel.SetActive(false);

        if (titleText != null) titleText.text = "推理验证";
        if (questionText != null) questionText.text = "按 F5 开始推理测试";

        ClearChoices();

        if (prereqText != null) prereqText.text = "";
    }

    public void ShowInference(InferenceData data)
    {
        _currentData = data;

        if (feedbackPanel != null) feedbackPanel.SetActive(false);

        if (InferenceManager.Instance != null && InferenceManager.Instance.IsSolved(data.inferenceId))
        {
            if (titleText != null) titleText.text = "推理验证（已解决）";
        }
        else
        {
            if (titleText != null) titleText.text = "推理验证";
        }

        if (questionText != null) questionText.text = data.question;

        bool prereqOk = InferenceManager.Instance != null
            && InferenceManager.Instance.CheckPrerequisites(data);

        if (prereqText != null)
        {
            if (prereqOk)
                prereqText.text = "";
            else
                prereqText.text = "（缺少前置条件，无法作答）";
        }

        ClearChoices();
        foreach (var answer in data.answers)
        {
            CreateChoiceButton(answer, prereqOk);
        }
    }

    private void CreateChoiceButton(InferenceAnswer answer, bool interactable)
    {
        GameObject btnGO;
        if (choiceButtonPrefab != null)
        {
            btnGO = Instantiate(choiceButtonPrefab, choicesContainer);
        }
        else
        {
            btnGO = new GameObject("ChoiceBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(choicesContainer, false);
            var layout = btnGO.AddComponent<LayoutElement>();
            layout.minHeight = 48;
            layout.preferredHeight = 48;
            var img = btnGO.GetComponent<Image>();
            img.color = new Color(0.2f, 0.2f, 0.25f, 0.9f);

            var labelGO = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            labelGO.transform.SetParent(btnGO.transform, false);
            var lRT = labelGO.GetComponent<RectTransform>();
            lRT.anchorMin = Vector2.zero; lRT.anchorMax = Vector2.one;
            lRT.offsetMin = new Vector2(12, 4); lRT.offsetMax = new Vector2(-12, -4);
            var tmp = labelGO.GetComponent<TextMeshProUGUI>();
            tmp.text = answer.displayText;
            tmp.fontSize = 20;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
        }

        var btn = btnGO.GetComponent<Button>();
        btn.interactable = interactable;
        var capturedAnswer = answer;
        btn.onClick.AddListener(() => SubmitAnswer(capturedAnswer.answerId));
    }

    private void ClearChoices()
    {
        if (choicesContainer == null) return;
        foreach (Transform child in choicesContainer)
            Destroy(child.gameObject);
    }

    public void SubmitAnswer(string answerId)
    {
        if (_currentData == null || InferenceManager.Instance == null) return;
        InferenceManager.Instance.SubmitAnswer(_currentData.inferenceId, answerId);
    }

    private void HandleCompleted(InferenceData data, InferenceResult result)
    {
        if (_currentData == null || data.inferenceId != _currentData.inferenceId) return;

        if (feedbackPanel != null) feedbackPanel.SetActive(true);
        if (feedbackText != null)
        {
            switch (result)
            {
                case InferenceResult.Correct:
                    feedbackText.text = "✓ 正确！" + (data.successFeedback ?? "");
                    feedbackText.color = new Color(0.3f, 1f, 0.5f);
                    break;
                case InferenceResult.Wrong:
                    feedbackText.text = "✗ 错误。" + (data.failureFeedback ?? "");
                    feedbackText.color = new Color(1f, 0.4f, 0.4f);
                    break;
                case InferenceResult.NeedMoreClues:
                    feedbackText.text = "⚠ 还需要更多线索才能做这个推理。";
                    feedbackText.color = new Color(1f, 0.8f, 0.3f);
                    break;
                case InferenceResult.AlreadySolved:
                    feedbackText.text = "这个推理已经做过了。";
                    feedbackText.color = Color.white;
                    break;
                default:
                    feedbackText.text = "未知结果";
                    feedbackText.color = Color.white;
                    break;
            }
        }
    }
}
