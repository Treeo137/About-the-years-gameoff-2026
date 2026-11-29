using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class DialogueSystem : MonoBehaviour
{
    public static DialogueSystem Instance { get; private set; }

    [Header("References")]
    public GameObject dialogBox;
    public Image avatarImage;
    public TextMeshProUGUI nameText;
    public TextMeshProUGUI contentText;
    public TextMeshProUGUI hintText;
    public Transform choiceContainer;
    public GameObject choiceButtonPrefab;

    [Header("Settings")]
    public float typeSpeed = 0.03f;
    public bool skipTyping = false;

    private List<DialogueLine> currentLines;
    private int currentLineIndex = 0;
    private bool isOpen = false;
    private bool isTyping = false;
    private bool waitingForChoice = false;
    private Coroutine typeCoroutine;
    private HashSet<int> rewardGrantedIndices = new HashSet<int>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void Start()
    {
        if (dialogBox != null) dialogBox.SetActive(false);
        HideChoices();
        UpdateHint();
    }

    public bool IsOpen => isOpen;

    public void StartDialogue(List<DialogueLine> lines)
    {
        if (lines == null || lines.Count == 0) return;

        currentLines = lines;
        currentLineIndex = 0;
        isOpen = true;
        waitingForChoice = false;
        rewardGrantedIndices.Clear();

        if (dialogBox != null) dialogBox.SetActive(true);

        PreloadAllChars();
        ShowCurrentLine();
    }

    void ShowCurrentLine()
    {
        if (currentLineIndex >= currentLines.Count) { Close(); return; }

        var line = currentLines[currentLineIndex];

        if (avatarImage != null)
        {
            avatarImage.sprite = line.speakerAvatar;
            avatarImage.gameObject.SetActive(line.speakerAvatar != null);
        }
        if (nameText != null) nameText.text = line.speakerName ?? "";

        StartTypeLine(line.text);
    }

    void GrantLineRewards(DialogueLine line, int lineIndex)
    {
        if (line.rewardClueIds == null || line.rewardClueIds.Count == 0) return;
        if (!rewardGrantedIndices.Add(lineIndex)) return;
        if (ClueManager.Instance == null) return;

        string source = !string.IsNullOrEmpty(line.speakerName)
            ? $"对话: {line.speakerName}"
            : "对话";

        foreach (var id in line.rewardClueIds)
        {
            if (string.IsNullOrEmpty(id)) continue;
            if (!ClueManager.Instance.TryGetConfig(id, out var config))
            {
                Debug.LogError($"[DialogueSystem] rewardClueIds 引用了不存在的 clueId: '{id}'  (lineIndex={lineIndex})");
                continue;
            }
            ClueManager.Instance.ObtainClue(id, source);
        }
    }

    void StartTypeLine(string fullText)
    {
        HideChoices();
        UpdateHint();
        if (skipTyping)
        {
            if (contentText != null) contentText.text = fullText;
            isTyping = false;
            return;
        }
        if (contentText != null) contentText.text = "";
        isTyping = true;
        if (typeCoroutine != null) StopCoroutine(typeCoroutine);
        typeCoroutine = StartCoroutine(TypeText(fullText));
    }

    IEnumerator TypeText(string fullText)
    {
        foreach (char c in fullText)
        {
            if (contentText != null) contentText.text += c;
            yield return new WaitForSeconds(typeSpeed);
        }
        isTyping = false;
        UpdateHint();
    }

    public void Advance()
    {
        if (!isOpen) return;

        if (isTyping)
        {
            if (typeCoroutine != null) StopCoroutine(typeCoroutine);
            if (contentText != null && currentLineIndex < currentLines.Count)
                contentText.text = currentLines[currentLineIndex].text;
            isTyping = false;
            UpdateHint();
            return;
        }

        if (waitingForChoice) return;

        var line = currentLines[currentLineIndex];
        if (line.choices != null && line.choices.Count > 0)
        {
            ShowChoices(line.choices);
            return;
        }

        GrantLineRewards(currentLines[currentLineIndex], currentLineIndex);
        NextLine();
    }

    void NextLine()
    {
        currentLineIndex++;
        if (currentLineIndex >= currentLines.Count)
        {
            Close();
        }
        else
        {
            ShowCurrentLine();
        }
    }

    void ShowChoices(List<DialogueChoice> choices)
    {
        waitingForChoice = true;
        UpdateHint();

        if (choiceContainer == null) return;

        foreach (Transform child in choiceContainer)
            Destroy(child.gameObject);

        var fontAsset = nameText != null ? nameText.font : null;

        foreach (var choice in choices)
        {
            var btnGO = new GameObject("ChoiceBtn_" + choice.text);
            btnGO.transform.SetParent(choiceContainer, false);

            var img = btnGO.AddComponent<Image>();
            img.color = new Color(0.15f, 0.15f, 0.2f, 0.9f);

            var btn = btnGO.AddComponent<Button>();
            string label = choice.text;
            btn.onClick.AddListener(() => OnChoiceSelected(choice));

            var tmGO = new GameObject("Label");
            tmGO.transform.SetParent(btnGO.transform, false);
            var tmp = tmGO.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 28;
            tmp.color = new Color(1f, 0.9f, 0.5f);
            tmp.alignment = TextAlignmentOptions.Center;
            if (fontAsset != null) tmp.font = fontAsset;
            var tRT = tmGO.GetComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = Vector2.zero;
            tRT.offsetMax = Vector2.zero;

            var rt = btnGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0, 50);
        }
    }

    void OnChoiceSelected(DialogueChoice choice)
    {
        waitingForChoice = false;
        HideChoices();

        GrantLineRewards(currentLines[currentLineIndex], currentLineIndex);

        if (choice.nextLines != null && choice.nextLines.Count > 0)
        {
            var remaining = currentLines.GetRange(currentLineIndex + 1, currentLines.Count - currentLineIndex - 1);
            var combined = new List<DialogueLine>(choice.nextLines);
            combined.AddRange(remaining);
            currentLines = combined;
            currentLineIndex = 0;
            ShowCurrentLine();
        }
        else
        {
            NextLine();
        }
    }

    void HideChoices()
    {
        if (choiceContainer == null) return;
        foreach (Transform child in choiceContainer)
            Destroy(child.gameObject);
        waitingForChoice = false;
    }

    void UpdateHint()
    {
        if (hintText == null) return;
        if (currentLines == null || currentLines.Count == 0)
        {
            hintText.text = "";
            return;
        }
        if (waitingForChoice)
            hintText.text = "";
        else if (isTyping)
            hintText.text = "[ Enter ] 跳过";
        else if (currentLineIndex < currentLines.Count - 1)
            hintText.text = "[ Enter ] 下一句";
        else
            hintText.text = "[ Enter ] 结束";
    }

    void PreloadAllChars()
    {
        if (currentLines == null) return;
        var all = new System.Text.StringBuilder();
        foreach (var l in currentLines)
        {
            if (!string.IsNullOrEmpty(l.speakerName)) all.Append(l.speakerName);
            if (!string.IsNullOrEmpty(l.text)) all.Append(l.text);
            if (l.choices != null)
                foreach (var c in l.choices)
                    all.Append(c.text);
        }
        var font = contentText != null ? contentText.font : null;
        if (font != null) font.TryAddCharacters(all.ToString());
    }

    public void Close()
    {
        isOpen = false;
        waitingForChoice = false;
        HideChoices();
        if (dialogBox != null) dialogBox.SetActive(false);
    }
}
