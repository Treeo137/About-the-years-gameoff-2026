using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;

public static class ClueSystemSetup
{
    [MenuItem("Game/Clue System/🚀 One-Click Full Setup (新场景+线索)")]
    public static void OneClickFullSetup()
    {
        EditorApplication.isPlaying = false;

        string newScenePath = "Assets/SCN_L01_LivingRoom.unity";
        if (System.IO.File.Exists(newScenePath))
        {
            EditorSceneManager.OpenScene(newScenePath);
            Debug.Log($"[OneClick] Opened: {newScenePath}");
        }
        else
        {
            Debug.LogError("[OneClick] SCN_L01_LivingRoom.unity not found!");
            return;
        }

        EnsureEventSystem();
        SetupBuildSettings();
        SetupBootstrap();
        SetupCanvasUI();
        SetupTester();

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("====== 🚀 ONE-CLICK FULL SETUP DONE! ======");
        Debug.Log("  Play → F5 跑测试 / Tab 线索面板 / I 推理面板");
    }

    [MenuItem("Game/Clue System/Setup All (Phase 3)")]
    public static void SetupAll()
    {
        EditorApplication.isPlaying = false;
        SetupBootstrap();
        SetupCanvasUI();
        SetupTester();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("====== Clue System Phase 3 Setup Complete! ======");
    }

    static void EnsureEventSystem()
    {
        if (GameObject.Find("EventSystem") != null) return;

        var esGO = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
        esGO.transform.SetParent(null);
        Debug.Log("[OneClick] Created EventSystem");
    }

    static void SetupBuildSettings()
    {
        var scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/SCN_L01_LivingRoom.unity", true)
        };
        EditorBuildSettings.scenes = scenes;
        Debug.Log("[OneClick] Build Settings → SCN_L01_LivingRoom (index 0)");
    }

    static void SetupTester()
    {
        Debug.Log("[SetupTester] Phase 1 does not require ClueSystemTester — skipped. Will be reintroduced in Phase 3.");
    }

    [MenuItem("Game/Clue System/Setup Bootstrap")]
    public static void SetupBootstrap()
    {
        var scene = SceneManager.GetActiveScene();

        var existing = GameObject.Find("ClueBootstrap");
        if (existing != null)
        {
            Object.DestroyImmediate(existing);
        }

        var bootstrapGO = new GameObject("ClueBootstrap");
        bootstrapGO.AddComponent<ClueBootstrap>();

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[SetupBootstrap] ClueBootstrap created — formal assets auto-loaded from Resources/Clues/, Resources/Inferences/, Resources/Puzzles/ at runtime.");
    }

    [MenuItem("Game/Clue System/Setup Canvas UI")]
    public static void SetupCanvasUI()
    {
        var canvas = GameObject.Find("Canvas");
        if (canvas == null)
        {
            Debug.LogWarning("Canvas not found. Creating one...");
            canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var c = canvas.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
        }

        SetupToast(canvas.transform);
        SetupCluePanel(canvas.transform);
        SetupInferencePanel(canvas.transform);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("[SetupCanvasUI] Toast + CluePanel + InferencePanel created");
    }

    static void SetupToast(Transform canvasT)
    {
        var existing = canvasT.Find("ClueToastUI");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var go = new GameObject("ClueToastUI", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        go.transform.SetParent(canvasT, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1, 1);
        rt.anchorMax = new Vector2(1, 1);
        rt.pivot = new Vector2(1, 1);
        rt.anchoredPosition = new Vector2(-40, -40);
        rt.sizeDelta = new Vector2(360, 80);

        var bg = go.GetComponent<Image>();
        bg.color = new Color(0.2f, 0.4f, 0.8f, 0.95f);

        var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGO.transform.SetParent(go.transform, false);
        var icRT = iconGO.GetComponent<RectTransform>();
        icRT.anchorMin = new Vector2(0, 0.5f); icRT.anchorMax = new Vector2(0, 0.5f);
        icRT.pivot = new Vector2(0, 0.5f); icRT.anchoredPosition = new Vector2(16, 0); icRT.sizeDelta = new Vector2(48, 48);

        var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGO.transform.SetParent(go.transform, false);
        var tRT = titleGO.GetComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0, 0.7f); tRT.anchorMax = new Vector2(1, 1);
        tRT.offsetMin = new Vector2(72, 4); tRT.offsetMax = new Vector2(-12, -4);
        var titleTMP = titleGO.GetComponent<TextMeshProUGUI>();
        titleTMP.fontSize = 22; titleTMP.fontStyle = FontStyles.Bold; titleTMP.color = Color.white; titleTMP.text = "★ 发现线索";

        var subGO = new GameObject("Subtitle", typeof(RectTransform), typeof(TextMeshProUGUI));
        subGO.transform.SetParent(go.transform, false);
        var sRT = subGO.GetComponent<RectTransform>();
        sRT.anchorMin = new Vector2(0, 0); sRT.anchorMax = new Vector2(1, 0.7f);
        sRT.offsetMin = new Vector2(72, 4); sRT.offsetMax = new Vector2(-12, -4);
        var subTMP = subGO.GetComponent<TextMeshProUGUI>();
        subTMP.fontSize = 16; subTMP.color = new Color(0.9f, 0.9f, 0.9f); subTMP.text = "";

        var toast = go.AddComponent<ClueToastUI>();
        toast.panel = rt;
        toast.backgroundImage = bg;
        toast.iconImage = iconGO.GetComponent<Image>();
        toast.titleText = titleTMP;
        toast.subtitleText = subTMP;
    }

    static void SetupCluePanel(Transform canvasT)
    {
        var existing = canvasT.Find("CluePanelUI");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var root = new GameObject("CluePanelUI", typeof(RectTransform));
        root.transform.SetParent(canvasT, false);
        var rootRT = root.GetComponent<RectTransform>();
        rootRT.anchorMin = new Vector2(0, 0); rootRT.anchorMax = new Vector2(1, 1);
        rootRT.offsetMin = Vector2.zero; rootRT.offsetMax = Vector2.zero;
        root.SetActive(false);

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        var pRT = panel.GetComponent<RectTransform>();
        pRT.anchorMin = new Vector2(0, 0); pRT.anchorMax = new Vector2(0, 1);
        pRT.pivot = new Vector2(0, 0.5f);
        pRT.anchoredPosition = new Vector2(0, 0); pRT.sizeDelta = new Vector2(520, 0);
        panel.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.97f);

        var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGO.transform.SetParent(panel.transform, false);
        var tRT = titleGO.GetComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0, 1); tRT.anchorMax = new Vector2(1, 1);
        tRT.pivot = new Vector2(0.5f, 1); tRT.anchoredPosition = new Vector2(0, -24); tRT.sizeDelta = new Vector2(0, 32);
        var titleTMP = titleGO.GetComponent<TextMeshProUGUI>();
        titleTMP.text = "📋 线索收藏 [Tab 切换]"; titleTMP.fontSize = 26; titleTMP.color = new Color(0.9f, 0.85f, 0.4f); titleTMP.alignment = TextAlignmentOptions.Center;

        var scrollGO = new GameObject("ScrollRect", typeof(RectTransform));
        scrollGO.transform.SetParent(panel.transform, false);
        var scRT = scrollGO.GetComponent<RectTransform>();
        scRT.anchorMin = new Vector2(0, 0); scRT.anchorMax = new Vector2(1, 1);
        scRT.offsetMin = new Vector2(12, 120); scRT.offsetMax = new Vector2(-12, -70);
        var scrollRect = scrollGO.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;

        var contentGO = new GameObject("Content", typeof(RectTransform));
        contentGO.transform.SetParent(scrollGO.transform, false);
        var cRT = contentGO.GetComponent<RectTransform>();
        cRT.anchorMin = new Vector2(0, 1); cRT.anchorMax = new Vector2(1, 1);
        cRT.pivot = new Vector2(0.5f, 1);
        cRT.sizeDelta = new Vector2(0, 0);
        var vlg = contentGO.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.spacing = 4;
        vlg.childControlHeight = true;
        scrollRect.content = cRT;
        scrollRect.viewport = scrollGO.GetComponent<RectTransform>();

        var detailGO = new GameObject("Detail", typeof(RectTransform), typeof(Image));
        detailGO.transform.SetParent(panel.transform, false);
        var dRT = detailGO.GetComponent<RectTransform>();
        dRT.anchorMin = new Vector2(0, 0); dRT.anchorMax = new Vector2(1, 0);
        dRT.pivot = new Vector2(0.5f, 0); dRT.anchoredPosition = new Vector2(0, 12); dRT.sizeDelta = new Vector2(0, 100);
        detailGO.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.2f, 0.6f);

        var detailNameGO = new GameObject("DetailName", typeof(RectTransform), typeof(TextMeshProUGUI));
        detailNameGO.transform.SetParent(detailGO.transform, false);
        var dnRT = detailNameGO.GetComponent<RectTransform>();
        dnRT.anchorMin = new Vector2(0, 1); dnRT.anchorMax = new Vector2(1, 1);
        dnRT.pivot = new Vector2(0.5f, 1); dnRT.anchoredPosition = new Vector2(0, -6); dnRT.sizeDelta = new Vector2(0, 24);
        var detailNameTMP = detailNameGO.GetComponent<TextMeshProUGUI>();
        detailNameTMP.fontSize = 20; detailNameTMP.fontStyle = FontStyles.Bold; detailNameTMP.color = Color.white;

        var detailCatGO = new GameObject("DetailCat", typeof(RectTransform), typeof(TextMeshProUGUI));
        detailCatGO.transform.SetParent(detailGO.transform, false);
        var dcRT = detailCatGO.GetComponent<RectTransform>();
        dcRT.anchorMin = new Vector2(0, 1); dcRT.anchorMax = new Vector2(1, 1);
        dcRT.pivot = new Vector2(0.5f, 1); dcRT.anchoredPosition = new Vector2(0, -30); dcRT.sizeDelta = new Vector2(0, 18);
        var detailCatTMP = detailCatGO.GetComponent<TextMeshProUGUI>();
        detailCatTMP.fontSize = 14; detailCatTMP.color = new Color(0.7f, 0.7f, 0.7f);

        var detailDescGO = new GameObject("DetailDesc", typeof(RectTransform), typeof(TextMeshProUGUI));
        detailDescGO.transform.SetParent(detailGO.transform, false);
        var ddRT = detailDescGO.GetComponent<RectTransform>();
        ddRT.anchorMin = new Vector2(0, 0); ddRT.anchorMax = new Vector2(1, 1);
        ddRT.offsetMin = new Vector2(8, 30); ddRT.offsetMax = new Vector2(-8, -52);
        var detailDescTMP = detailDescGO.GetComponent<TextMeshProUGUI>();
        detailDescTMP.fontSize = 15; detailDescTMP.color = new Color(0.85f, 0.85f, 0.85f); detailDescTMP.enableWordWrapping = true;

        var detailSourceGO = new GameObject("DetailSource", typeof(RectTransform), typeof(TextMeshProUGUI));
        detailSourceGO.transform.SetParent(detailGO.transform, false);
        var dsRT = detailSourceGO.GetComponent<RectTransform>();
        dsRT.anchorMin = new Vector2(0, 0); dsRT.anchorMax = new Vector2(1, 0);
        dsRT.pivot = new Vector2(0.5f, 0); dsRT.anchoredPosition = new Vector2(0, 6); dsRT.sizeDelta = new Vector2(0, 18);
        var detailSourceTMP = detailSourceGO.GetComponent<TextMeshProUGUI>();
        detailSourceTMP.fontSize = 13; detailSourceTMP.color = new Color(0.6f, 0.6f, 0.6f);

        var cluePanel = root.AddComponent<CluePanelUI>();
        cluePanel.panelRoot = root;
        cluePanel.contentArea = cRT;
        cluePanel.detailNameText = detailNameTMP;
        cluePanel.detailCategoryText = detailCatTMP;
        cluePanel.detailDescText = detailDescTMP;
        cluePanel.detailSourceText = detailSourceTMP;
    }

    static void SetupInferencePanel(Transform canvasT)
    {
        var existing = canvasT.Find("InferencePanelUI");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var root = new GameObject("InferencePanelUI", typeof(RectTransform));
        root.transform.SetParent(canvasT, false);
        var rootRT = root.GetComponent<RectTransform>();
        rootRT.anchorMin = new Vector2(0, 0); rootRT.anchorMax = new Vector2(1, 1);
        rootRT.offsetMin = Vector2.zero; rootRT.offsetMax = Vector2.zero;
        root.SetActive(false);

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root.transform, false);
        var pRT = panel.GetComponent<RectTransform>();
        pRT.anchorMin = new Vector2(0.5f, 0.5f); pRT.anchorMax = new Vector2(0.5f, 0.5f);
        pRT.pivot = new Vector2(0.5f, 0.5f);
        pRT.anchoredPosition = Vector2.zero; pRT.sizeDelta = new Vector2(700, 500);
        panel.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.15f, 0.97f);

        var titleGO = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
        titleGO.transform.SetParent(panel.transform, false);
        var tRT = titleGO.GetComponent<RectTransform>();
        tRT.anchorMin = new Vector2(0, 1); tRT.anchorMax = new Vector2(1, 1);
        tRT.pivot = new Vector2(0.5f, 1); tRT.anchoredPosition = new Vector2(0, -24); tRT.sizeDelta = new Vector2(0, 36);
        var titleTMP = titleGO.GetComponent<TextMeshProUGUI>();
        titleTMP.fontSize = 28; titleTMP.fontStyle = FontStyles.Bold; titleTMP.color = new Color(0.6f, 0.8f, 1f); titleTMP.alignment = TextAlignmentOptions.Center;

        var qGO = new GameObject("Question", typeof(RectTransform), typeof(TextMeshProUGUI));
        qGO.transform.SetParent(panel.transform, false);
        var qRT = qGO.GetComponent<RectTransform>();
        qRT.anchorMin = new Vector2(0, 1); qRT.anchorMax = new Vector2(1, 1);
        qRT.pivot = new Vector2(0.5f, 1); qRT.anchoredPosition = new Vector2(0, -80); qRT.sizeDelta = new Vector2(-40, 100);
        var qTMP = qGO.GetComponent<TextMeshProUGUI>();
        qTMP.fontSize = 20; qTMP.color = Color.white; qTMP.enableWordWrapping = true; qTMP.alignment = TextAlignmentOptions.Center;

        var prereqGO = new GameObject("Prereq", typeof(RectTransform), typeof(TextMeshProUGUI));
        prereqGO.transform.SetParent(panel.transform, false);
        var pqRT = prereqGO.GetComponent<RectTransform>();
        pqRT.anchorMin = new Vector2(0, 1); pqRT.anchorMax = new Vector2(1, 1);
        pqRT.pivot = new Vector2(0.5f, 1); pqRT.anchoredPosition = new Vector2(0, -180); pqRT.sizeDelta = new Vector2(-40, 24);
        var prereqTMP = prereqGO.GetComponent<TextMeshProUGUI>();
        prereqTMP.fontSize = 14; prereqTMP.color = new Color(1f, 0.6f, 0.3f); prereqTMP.alignment = TextAlignmentOptions.Center;

        var choicesGO = new GameObject("Choices", typeof(RectTransform));
        choicesGO.transform.SetParent(panel.transform, false);
        var cRT = choicesGO.GetComponent<RectTransform>();
        cRT.anchorMin = new Vector2(0, 0); cRT.anchorMax = new Vector2(1, 0);
        cRT.pivot = new Vector2(0.5f, 0); cRT.anchoredPosition = new Vector2(0, 20); cRT.sizeDelta = new Vector2(-60, 200);
        var vlg = choicesGO.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(4, 4, 4, 4);
        vlg.spacing = 10;
        vlg.childControlHeight = true;

        var fbPanel = new GameObject("Feedback", typeof(RectTransform), typeof(Image));
        fbPanel.transform.SetParent(panel.transform, false);
        var fbRT = fbPanel.GetComponent<RectTransform>();
        fbRT.anchorMin = new Vector2(0, 0); fbRT.anchorMax = new Vector2(1, 0);
        fbRT.pivot = new Vector2(0.5f, 0); fbRT.anchoredPosition = new Vector2(0, 0); fbRT.sizeDelta = new Vector2(-40, 60);
        fbPanel.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.25f, 0.9f);
        fbPanel.SetActive(false);

        var fbGO = new GameObject("FeedbackText", typeof(RectTransform), typeof(TextMeshProUGUI));
        fbGO.transform.SetParent(fbPanel.transform, false);
        var fRT = fbGO.GetComponent<RectTransform>();
        fRT.anchorMin = Vector2.zero; fRT.anchorMax = Vector2.one;
        fRT.offsetMin = new Vector2(8, 4); fRT.offsetMax = new Vector2(-8, -4);
        var fbTMP = fbGO.GetComponent<TextMeshProUGUI>();
        fbTMP.fontSize = 16; fbTMP.color = Color.white; fbTMP.enableWordWrapping = true; fbTMP.alignment = TextAlignmentOptions.Midline;

        var inferencePanel = root.AddComponent<InferencePanelUI>();
        inferencePanel.panelRoot = root;
        inferencePanel.titleText = titleTMP;
        inferencePanel.questionText = qTMP;
        inferencePanel.choicesContainer = cRT;
        inferencePanel.feedbackPanel = fbPanel;
        inferencePanel.feedbackText = fbTMP;
        inferencePanel.prereqText = prereqTMP;
    }

    [MenuItem("Game/Clue System/Run Test Script (F5 in Play)")]
    public static void RunTest()
    {
        EditorApplication.isPlaying = true;
    }
}
