using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class CluePanelUI : MonoBehaviour
{
    [Header("Panel References")]
    public GameObject panelRoot;
    public RectTransform contentArea;
    public GameObject listItemPrefab;

    [Header("Detail References")]
    public TextMeshProUGUI detailNameText;
    public TextMeshProUGUI detailCategoryText;
    public TextMeshProUGUI detailDescText;
    public TextMeshProUGUI detailSourceText;
    public Image detailIconImage;

    [Header("Settings")]
    public KeyCode toggleKey = KeyCode.Tab;

    private readonly List<ClueData> _items = new List<ClueData>();

    private void Awake()
    {
        if (panelRoot == null) panelRoot = gameObject;
        panelRoot.SetActive(false);
    }

    private void OnEnable()
    {
        if (ClueManager.Instance != null)
            ClueManager.Instance.OnClueObtained.AddListener(HandleClueObtained);
    }

    private void OnDisable()
    {
        if (ClueManager.Instance != null)
            ClueManager.Instance.OnClueObtained.RemoveListener(HandleClueObtained);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            Toggle();
        }
    }

    private void HandleClueObtained(ClueData clue)
    {
        RefreshList();
    }

    public void Toggle()
    {
        panelRoot.SetActive(!panelRoot.activeSelf);
        if (panelRoot.activeSelf) RefreshList();
    }

    public void RefreshList()
    {
        if (ClueManager.Instance == null) return;

        foreach (Transform child in contentArea)
            Destroy(child.gameObject);

        _items.Clear();
        _items.AddRange(ClueManager.Instance.GetObtainedConfigs());

        foreach (var clue in _items)
            CreateListItem(clue);
    }

    private void CreateListItem(ClueData clue)
    {
        GameObject itemGO;
        if (listItemPrefab != null)
        {
            itemGO = Instantiate(listItemPrefab, contentArea);
        }
        else
        {
            itemGO = new GameObject("ClueItem_" + clue.clueId,
                typeof(RectTransform), typeof(Image), typeof(Button));
            itemGO.transform.SetParent(contentArea, false);

            var bg = itemGO.GetComponent<Image>();
            bg.color = GetCategoryBg(clue.category);

            var layout = itemGO.AddComponent<LayoutElement>();
            layout.minHeight = 44;
            layout.preferredHeight = 44;

            var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(itemGO.transform, false);
            var icRT = iconGO.GetComponent<RectTransform>();
            icRT.anchorMin = new Vector2(0, 0.5f); icRT.anchorMax = new Vector2(0, 0.5f);
            icRT.pivot = new Vector2(0, 0.5f);
            icRT.anchoredPosition = new Vector2(8, 0);
            icRT.sizeDelta = new Vector2(28, 28);
            var icImg = iconGO.GetComponent<Image>();
            icImg.sprite = clue.icon;
            icImg.enabled = clue.icon != null;

            var nameGO = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
            nameGO.transform.SetParent(itemGO.transform, false);
            var nRT = nameGO.GetComponent<RectTransform>();
            nRT.anchorMin = Vector2.zero; nRT.anchorMax = Vector2.one;
            nRT.offsetMin = new Vector2(44, 4); nRT.offsetMax = new Vector2(-12, -4);
            var tmp = nameGO.GetComponent<TextMeshProUGUI>();
            tmp.text = clue.displayName;
            tmp.fontSize = 18;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.MidlineLeft;
        }

        var btn = itemGO.GetComponent<Button>();
        if (btn == null) btn = itemGO.AddComponent<Button>();
        var capturedClue = clue;
        btn.onClick.AddListener(() => ShowDetail(capturedClue));
    }

    public void ShowDetail(ClueData clue)
    {
        if (detailNameText != null) detailNameText.text = clue.displayName;
        if (detailCategoryText != null) detailCategoryText.text = $"类别：{clue.category}";
        if (detailDescText != null) detailDescText.text = clue.description;
        if (detailSourceText != null) detailSourceText.text = $"来源：{clue.sourceDescription}";
        if (detailIconImage != null)
        {
            detailIconImage.sprite = clue.icon;
            detailIconImage.gameObject.SetActive(clue.icon != null);
        }
    }

    private Color GetCategoryBg(ClueCategory cat)
    {
        switch (cat)
        {
            case ClueCategory.Character: return new Color(0.2f, 0.4f, 0.8f, 0.6f);
            case ClueCategory.Object: return new Color(0.8f, 0.5f, 0.2f, 0.6f);
            case ClueCategory.Location: return new Color(0.2f, 0.6f, 0.3f, 0.6f);
            case ClueCategory.Event: return new Color(0.6f, 0.2f, 0.7f, 0.6f);
            default: return new Color(0.3f, 0.3f, 0.3f, 0.6f);
        }
    }
}
