using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class ClueToastUI : MonoBehaviour
{
    [Header("References (leave empty to auto-create)")]
    public RectTransform panel;
    public Image backgroundImage;
    public Image iconImage;
    public TextMeshProUGUI titleText;
    public TextMeshProUGUI subtitleText;

    [Header("Settings")]
    public float displayDuration = 3f;
    public float fadeInDuration = 0.3f;
    public float fadeOutDuration = 0.5f;
    public Vector2 anchoredPos = new Vector2(400, -100);
    public Vector2 panelSize = new Vector2(360, 80);

    private Queue<ClueData> _queue = new Queue<ClueData>();
    private bool _isShowing;
    private CanvasGroup _canvasGroup;

    private void Awake()
    {
        if (panel == null) panel = GetComponent<RectTransform>();
        if (panel == null) panel = gameObject.AddComponent<RectTransform>();

        _canvasGroup = gameObject.GetComponent<CanvasGroup>();
        if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
        _canvasGroup.alpha = 0f;
        _canvasGroup.interactable = false;

        EnsureChildren();
    }

    private void OnEnable()
    {
        RegisterListener();
    }

    private void Start()
    {
        RegisterListener();
    }

    private void RegisterListener()
    {
        if (ClueManager.Instance != null)
            ClueManager.Instance.OnClueObtained.AddListener(HandleClueObtained);
    }

    private void OnDisable()
    {
        if (ClueManager.Instance != null)
            ClueManager.Instance.OnClueObtained.RemoveListener(HandleClueObtained);
    }

    private void HandleClueObtained(ClueData clue)
    {
        _queue.Enqueue(clue);
        if (!_isShowing) StartCoroutine(ProcessQueue());
    }

    private IEnumerator ProcessQueue()
    {
        _isShowing = true;
        while (_queue.Count > 0)
        {
            var clue = _queue.Dequeue();
            yield return ShowToast(clue);
        }
        _isShowing = false;
    }

    private IEnumerator ShowToast(ClueData clue)
    {
        gameObject.SetActive(true);

        if (backgroundImage != null)
            backgroundImage.color = GetCategoryColor(clue.category);

        if (iconImage != null)
        {
            iconImage.sprite = clue.icon;
            iconImage.gameObject.SetActive(clue.icon != null);
        }

        if (titleText != null) titleText.text = $"★ 发现线索：{clue.displayName}";
        if (subtitleText != null) subtitleText.text = clue.sourceDescription ?? "";

        panel.anchoredPosition = anchoredPos;
        panel.sizeDelta = panelSize;

        yield return FadeCanvas(0f, 1f, fadeInDuration);
        yield return new WaitForSeconds(displayDuration);
        yield return FadeCanvas(1f, 0f, fadeOutDuration);

        gameObject.SetActive(false);
    }

    private IEnumerator FadeCanvas(float from, float to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _canvasGroup.alpha = Mathf.Lerp(from, to, elapsed / duration);
            yield return null;
        }
        _canvasGroup.alpha = to;
    }

    private Color GetCategoryColor(ClueCategory cat)
    {
        switch (cat)
        {
            case ClueCategory.Character: return new Color(0.2f, 0.4f, 0.8f, 0.95f);
            case ClueCategory.Object: return new Color(0.8f, 0.5f, 0.2f, 0.95f);
            case ClueCategory.Location: return new Color(0.2f, 0.6f, 0.3f, 0.95f);
            case ClueCategory.Event: return new Color(0.6f, 0.2f, 0.7f, 0.95f);
            default: return new Color(0.3f, 0.3f, 0.3f, 0.95f);
        }
    }

    private void EnsureChildren()
    {
        if (backgroundImage == null)
        {
            var bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(transform, false);
            backgroundImage = bgGO.GetComponent<Image>();
            var bgRT = bgGO.GetComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero; bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = Vector2.zero; bgRT.offsetMax = Vector2.zero;
        }

        if (iconImage == null)
        {
            var icGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icGO.transform.SetParent(transform, false);
            iconImage = icGO.GetComponent<Image>();
            var icRT = icGO.GetComponent<RectTransform>();
            icRT.anchorMin = new Vector2(0, 0.5f); icRT.anchorMax = new Vector2(0, 0.5f);
            icRT.pivot = new Vector2(0, 0.5f);
            icRT.anchoredPosition = new Vector2(16, 0);
            icRT.sizeDelta = new Vector2(48, 48);
            iconImage.color = Color.white;
        }

        if (titleText == null)
        {
            var tGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            tGO.transform.SetParent(transform, false);
            titleText = tGO.GetComponent<TextMeshProUGUI>();
            var tRT = tGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0, 0.7f); tRT.anchorMax = new Vector2(1, 1);
            tRT.offsetMin = new Vector2(72, 4); tRT.offsetMax = new Vector2(-12, -4);
            titleText.fontSize = 22;
            titleText.fontStyle = FontStyles.Bold;
            titleText.color = Color.white;
            titleText.alignment = TextAlignmentOptions.MidlineLeft;
        }

        if (subtitleText == null)
        {
            var sGO = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
            sGO.transform.SetParent(transform, false);
            subtitleText = sGO.GetComponent<TextMeshProUGUI>();
            var sRT = sGO.GetComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0, 0); sRT.anchorMax = new Vector2(1, 0.7f);
            sRT.offsetMin = new Vector2(72, 4); sRT.offsetMax = new Vector2(-12, -4);
            subtitleText.fontSize = 16;
            subtitleText.color = new Color(0.9f, 0.9f, 0.9f);
            subtitleText.alignment = TextAlignmentOptions.MidlineLeft;
        }
    }
}
