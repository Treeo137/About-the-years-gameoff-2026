using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class InventoryUISelectivePortWindow : EditorWindow
{
    private const string BackpackSpritePath =
        "Assets/Art/UI/Backpack 1.PNG";

    private const string InfoPanelSpritePath =
        "Assets/Art/UI/dialogue_panel.PNG";

    private const string AFontGuid =
        "f9213f53356cbe24f8bece047be9f616";

    private const string MenuPath =
        "Tools/About the Years/Inventory UI Selective Port";

    private bool assignBackpackArtwork = true;
    private Vector2 scroll;
    private string report =
        "先点击“检查当前场景”。工具只处理当前打开场景中的 InventoryUI。";

    [MenuItem(MenuPath)]
    private static void Open()
    {
        GetWindow<InventoryUISelectivePortWindow>(
            "Inventory UI Port");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "按 A 提交 e9072f3 的实际场景数值配置 InventoryPanel 视觉，" +
            "并保留现有八格图标、InventoryUI 业务逻辑和联调引用。" +
            "不会替换场景、Prefab 或引入 FixedAspectViewport。",
            MessageType.Info);

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox(
                "Play Mode 中禁止检查和应用场景配置。",
                MessageType.Warning);
        }

        assignBackpackArtwork = EditorGUILayout.ToggleLeft(
            "将 A 版 Backpack 1.PNG 赋给 InventoryPanel 背景",
            assignBackpackArtwork);

        using (new EditorGUI.DisabledScope(
                   EditorApplication.isPlayingOrWillChangePlaymode))
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("检查当前场景"))
            {
                report = BuildReport();
            }

            if (GUILayout.Button("应用安全移植"))
            {
                ApplyPort();
            }
        }

        EditorGUILayout.Space();
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.TextArea(report, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    private static List<T> FindSceneObjects<T>() where T : Component
    {
        return Resources.FindObjectsOfTypeAll<T>()
            .Where(component =>
                component != null &&
                !EditorUtility.IsPersistent(component) &&
                component.gameObject.scene.IsValid() &&
                component.gameObject.scene.isLoaded)
            .ToList();
    }

    private string BuildReport()
    {
        List<InventoryUI> inventoryUIs = FindSceneObjects<InventoryUI>();

        if (inventoryUIs.Count != 1)
        {
            return "阻止应用：当前已加载场景中必须恰好有一个 InventoryUI，" +
                   $"实际找到 {inventoryUIs.Count} 个。";
        }

        InventoryUI inventoryUI = inventoryUIs[0];
        SerializedObject serialized = new SerializedObject(inventoryUI);
        List<string> lines = new List<string>
        {
            $"场景：{inventoryUI.gameObject.scene.path}",
            $"InventoryUI：{GetHierarchyPath(inventoryUI.transform)}",
            DescribeReference(serialized, "inventory", "InventoryModel"),
            DescribeReference(serialized, "dialogueUI", "DialogueUI"),
            DescribeReference(serialized, "travelCoordinator", "TravelValidationCoordinator"),
            DescribeReference(serialized, "inventoryPanel", "InventoryPanel"),
            DescribeReference(serialized, "slotsRoot", "SlotsRoot"),
            DescribeArray(serialized, "slotTexts", "slotTexts", 8),
            DescribeArray(serialized, "slotIcons", "slotIcons", 8),
            DescribeReference(serialized, "settingsRoot", "SettingsRoot"),
            DescribeArray(serialized, "settingTexts", "settingTexts", 4),
            DescribeReference(serialized, "settingsController", "GameSettingsController"),
            AssetDatabase.LoadAssetAtPath<Sprite>(BackpackSpritePath) != null
                ? "[OK] A 版背包美术可用。"
                : "[警告] 未找到 A 版背包 Sprite；可取消美术赋值后继续。"
        };

        return string.Join("\n", lines);
    }

    private void ApplyPort()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            report = "未应用：Play Mode 中禁止修改场景配置。";
            return;
        }

        int undoGroup = -1;
        try
        {
            InventoryUI inventoryUI = GetSingleInventoryUI();
            SerializedObject serialized = new SerializedObject(inventoryUI);

            ValidateProtectedIntegrations(serialized);

            Undo.IncrementCurrentGroup();
            undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Inventory UI Selective Port");

            GameObject panel = GetRequiredObject(serialized, "inventoryPanel");
            GameObject slotsRoot = GetRequiredObject(serialized, "slotsRoot");
            TMP_Text[] slotTexts = GetTextArray(serialized, "slotTexts", 8);
            TMP_Text[] tabTexts = GetTextArray(serialized, "tabTexts", 3);
            TMP_Text[] digitTexts = GetTextArray(serialized, "digitTexts", 6);
            Image[] digitBoxes = GetImageArray(serialized, "digitBoxes", 6);
            GameObject calendarRoot = GetRequiredObject(serialized, "calendarRoot");
            TMP_Text infoText = GetRequiredText(serialized, "infoText");
            Image relicBox = GetRequiredImage(serialized, "relicBox");
            Image relicIcon = GetRequiredImage(serialized, "relicIcon");

            GameSettingsController settingsController =
                EnsureSettingsController(inventoryUI);
            GameObject settingsRoot = EnsureSettingsRoot(panel.transform);
            TMP_Text[] settingTexts = EnsureSettingTexts(
                settingsRoot.transform, slotTexts[0]);
            Image[] slotIcons = EnsureSlotIcons(slotTexts);

            ApplyAVisualConfiguration(
                inventoryUI,
                panel,
                tabTexts,
                slotsRoot,
                slotTexts,
                slotIcons,
                calendarRoot,
                relicBox,
                relicIcon,
                digitTexts,
                digitBoxes,
                settingsRoot,
                settingTexts,
                infoText);

            serialized.Update();
            serialized.FindProperty("settingsController").objectReferenceValue =
                settingsController;
            serialized.FindProperty("settingsRoot").objectReferenceValue =
                settingsRoot;
            SetObjectArray(serialized.FindProperty("settingTexts"), settingTexts);
            SetObjectArray(serialized.FindProperty("slotIcons"), slotIcons);
            serialized.FindProperty("normalTextColor").colorValue = Color.white;
            serialized.FindProperty("contentTextColor").colorValue =
                new Color(0.16352195f, 0.16352195f, 0.16352195f, 1f);
            serialized.FindProperty("selectedTextColor").colorValue =
                new Color(1f, 0.85f, 0.25f, 1f);
            serialized.FindProperty("normalBoxColor").colorValue = Color.white;
            serialized.FindProperty("selectedBoxColor").colorValue =
                new Color(1f, 0.9098039f, 0.6431373f, 1f);

            if (assignBackpackArtwork)
            {
                AssignBackpackArtwork(panel);
            }

            serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(inventoryUI);
            EditorSceneManager.MarkSceneDirty(inventoryUI.gameObject.scene);
            Undo.CollapseUndoOperations(undoGroup);

            report = BuildReport() +
                     "\n\n应用完成。请先检查 Hierarchy 和 Inspector，再手动保存场景。";
        }
        catch (Exception exception)
        {
            if (undoGroup >= 0)
            {
                Undo.RevertAllDownToGroup(undoGroup);
            }

            report = "未应用：" + exception.Message;
            Debug.LogException(exception);
        }
    }

    private static InventoryUI GetSingleInventoryUI()
    {
        List<InventoryUI> inventoryUIs = FindSceneObjects<InventoryUI>();
        if (inventoryUIs.Count != 1)
        {
            throw new InvalidOperationException(
                "当前已加载场景中必须恰好有一个 InventoryUI。" +
                $"实际找到 {inventoryUIs.Count} 个。");
        }

        return inventoryUIs[0];
    }

    private static void ValidateProtectedIntegrations(SerializedObject serialized)
    {
        string[] protectedReferences =
        {
            "inventory",
            "dialogueUI",
            "travelCoordinator",
            "inventoryPanel",
            "slotsRoot"
        };

        foreach (string propertyName in protectedReferences)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null)
            {
                throw new InvalidOperationException(
                    $"受保护引用 {propertyName} 未绑定。工具不会猜测或覆盖它，请先人工修复。");
            }
        }

        GetTextArray(serialized, "slotTexts", 8);
    }

    private static GameSettingsController EnsureSettingsController(
        InventoryUI inventoryUI)
    {
        List<GameSettingsController> existing =
            FindSceneObjects<GameSettingsController>();

        if (existing.Count > 1)
        {
            throw new InvalidOperationException(
                "场景中存在多个 GameSettingsController，请先人工清理重复组件。");
        }

        if (existing.Count == 1)
        {
            return existing[0];
        }

        GameFlowController flow = FindSceneObjects<GameFlowController>()
            .SingleOrDefault();

        GameObject host = flow != null
            ? flow.gameObject
            : inventoryUI.transform.root.gameObject;

        return Undo.AddComponent<GameSettingsController>(host);
    }

    private static GameObject EnsureSettingsRoot(Transform panel)
    {
        Transform existing = panel.Find("SettingsRoot");
        if (existing != null)
        {
            return existing.gameObject;
        }

        GameObject root = new GameObject(
            "SettingsRoot", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(root, "Create SettingsRoot");
        root.layer = panel.gameObject.layer;
        root.transform.SetParent(panel, false);

        RectTransform rect = (RectTransform)root.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(58.4f, -56.8f);
        rect.sizeDelta = new Vector2(232f, 96f);
        root.SetActive(false);
        return root;
    }

    private static TMP_Text[] EnsureSettingTexts(
        Transform root,
        TMP_Text template)
    {
        string[] names =
        {
            "DisplaySettingText",
            "VolumeSettingText",
            "LanguageSettingText",
            "ReturnTitleSettingText"
        };

        TMP_Text[] result = new TMP_Text[names.Length];

        for (int i = 0; i < names.Length; i++)
        {
            Transform child = root.Find(names[i]);
            TextMeshProUGUI text;

            if (child != null)
            {
                text = child.GetComponent<TextMeshProUGUI>();
                if (text == null)
                {
                    throw new InvalidOperationException(
                        $"{names[i]} 已存在但没有 TextMeshProUGUI 组件。");
                }
            }
            else
            {
                GameObject textObject = new GameObject(
                    names[i],
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(TextMeshProUGUI));
                Undo.RegisterCreatedObjectUndo(
                    textObject, $"Create {names[i]}");
                textObject.layer = root.gameObject.layer;
                textObject.transform.SetParent(root, false);
                text = textObject.GetComponent<TextMeshProUGUI>();

                if (template != null)
                {
                    EditorUtility.CopySerialized(template, text);
                }
            }

            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, -23f * i);
            rect.sizeDelta = new Vector2(232f, 21f);
            text.raycastTarget = false;
            text.text = string.Empty;
            result[i] = text;
        }

        return result;
    }

    private static Image[] EnsureSlotIcons(TMP_Text[] slotTexts)
    {
        Image[] result = new Image[slotTexts.Length];

        for (int i = 0; i < slotTexts.Length; i++)
        {
            TMP_Text slotText = slotTexts[i];
            Transform existing = slotText.transform.Find("SlotIcon");
            Image image;

            if (existing != null)
            {
                image = existing.GetComponent<Image>();
                if (image == null)
                {
                    throw new InvalidOperationException(
                        $"slotTexts[{i}] 下的 SlotIcon 没有 Image 组件。");
                }
            }
            else
            {
                GameObject iconObject = new GameObject(
                    "SlotIcon",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                Undo.RegisterCreatedObjectUndo(
                    iconObject, $"Create slot icon {i + 1}");
                iconObject.layer = slotText.gameObject.layer;
                iconObject.transform.SetParent(slotText.transform, false);
                image = iconObject.GetComponent<Image>();
            }

            RectTransform rect = image.rectTransform;
            Undo.RecordObjects(
                new UnityEngine.Object[] { rect, image, slotText },
                "Configure slot icon");
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(9f, 0f);
            rect.sizeDelta = new Vector2(16f, 16f);
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.sprite = null;
            image.enabled = false;

            Vector4 margin = slotText.margin;
            margin.x = Mathf.Max(margin.x, 20f);
            slotText.margin = margin;
            result[i] = image;
        }

        return result;
    }

    private static void ApplyAVisualConfiguration(
        InventoryUI inventoryUI,
        GameObject panel,
        TMP_Text[] tabTexts,
        GameObject slotsRoot,
        TMP_Text[] slotTexts,
        Image[] slotIcons,
        GameObject calendarRoot,
        Image relicBox,
        Image relicIcon,
        TMP_Text[] digitTexts,
        Image[] digitBoxes,
        GameObject settingsRoot,
        TMP_Text[] settingTexts,
        TMP_Text infoText)
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            AssetDatabase.GUIDToAssetPath(AFontGuid));
        if (font == null)
        {
            throw new InvalidOperationException(
                "A 版 TMP 字体资产不存在，已阻止应用。");
        }

        ConfigureRect(
            panel.GetComponent<RectTransform>(),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, 14.2f),
            new Vector2(304f, 168f));

        string[] tabLabels = { "物品", "年历", "设置" };
        float[] tabY = { -57f, -84f, -114.9f };
        for (int i = 0; i < tabTexts.Length; i++)
        {
            ConfigureRect(
                tabTexts[i].rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(38f, tabY[i]),
                new Vector2(48f, 20f));
            ConfigureText(tabTexts[i], font, 12f, Color.white);
            tabTexts[i].text = tabLabels[i];
        }

        ConfigureRect(
            slotsRoot.GetComponent<RectTransform>(),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(-0.09664178f, 0.8872512f),
            new Vector2(78.1f, -54.6f),
            new Vector2(32f, 96f));

        float[] slotWidths =
        {
            82.5694f, 114f, 82.569f, 114f,
            79.0772f, 114f, 79.077f, 114f
        };
        for (int i = 0; i < slotTexts.Length; i++)
        {
            ConfigureRect(
                slotTexts[i].rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(i % 2 == 0 ? 0f : 85f, -(i / 2) * 23f),
                new Vector2(slotWidths[i], 21f));
            ConfigureText(
                slotTexts[i],
                font,
                12f,
                new Color(0.16352195f, 0.16352195f, 0.16352195f, 1f));

            Undo.RecordObject(slotIcons[i], "Configure slot icon aspect");
            slotIcons[i].preserveAspect = true;
        }

        ConfigureCalendar(
            calendarRoot,
            relicBox,
            relicIcon,
            digitTexts,
            digitBoxes,
            font);
        ConfigureSettings(settingsRoot, settingTexts, font);
        ConfigureInfoPanel(panel, infoText, font);

        Undo.RecordObject(inventoryUI, "Configure InventoryUI colors");
    }

    private static void ConfigureCalendar(
        GameObject calendarRoot,
        Image relicBox,
        Image relicIcon,
        TMP_Text[] digitTexts,
        Image[] digitBoxes,
        TMP_FontAsset font)
    {
        ConfigureRect(
            calendarRoot.GetComponent<RectTransform>(),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(72f, -48.6f),
            new Vector2(232f, 96f));
        ConfigureRect(
            relicBox.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(3.5f, -21.458f),
            new Vector2(40f, 40f));
        ConfigureRect(
            relicIcon.rectTransform,
            Vector2.zero,
            Vector2.one,
            new Vector2(0f, 1f),
            new Vector2(3f, -3f),
            new Vector2(-6f, -6f));
        Undo.RecordObject(relicIcon, "Configure calendar icon");
        relicIcon.preserveAspect = true;

        Vector2[] boxPositions =
        {
            new Vector2(62.7f, -32f),
            new Vector2(78.3f, -32f),
            new Vector2(105.9f, -32f),
            new Vector2(121.5f, -32f),
            new Vector2(148.2f, -31.054f),
            new Vector2(164.2f, -31.054f)
        };
        float[] boxWidths =
            { 12.1945f, 12.386f, 12f, 12.9369f, 12.2431f, 11.7065f };
        Vector2[] textPositions =
        {
            new Vector2(3.8f, -3.9f),
            new Vector2(3.8f, -4.1f),
            new Vector2(3.2f, -3.7f),
            new Vector2(4.4f, -3.4f),
            new Vector2(3.5f, -3.6f),
            new Vector2(3.2f, -3.9f)
        };

        for (int i = 0; i < digitBoxes.Length; i++)
        {
            ConfigureRect(
                digitBoxes[i].rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                boxPositions[i],
                new Vector2(boxWidths[i], 18.915f));
            ConfigureRect(
                digitTexts[i].rectTransform,
                Vector2.zero,
                Vector2.one,
                new Vector2(0f, 1f),
                textPositions[i],
                Vector2.zero);
            ConfigureText(digitTexts[i], font, 11f, Color.white);
        }

        ConfigureNamedCalendarText(
            calendarRoot.transform, "YearPrefixText", font,
            new Vector2(48f, -36f), new Vector2(18f, 20f));
        ConfigureNamedCalendarText(
            calendarRoot.transform, "YearUnitText", font,
            new Vector2(92.6f, -36f), new Vector2(18f, 20f));
        ConfigureNamedCalendarText(
            calendarRoot.transform, "MonthUnitText", font,
            new Vector2(136.1f, -36f), new Vector2(14f, 20f));
        ConfigureNamedCalendarText(
            calendarRoot.transform, "DayUnitText", font,
            new Vector2(178.4f, -36f), new Vector2(14f, 20f));
    }

    private static void ConfigureNamedCalendarText(
        Transform root,
        string name,
        TMP_FontAsset font,
        Vector2 position,
        Vector2 size)
    {
        Transform child = root.Find(name);
        TMP_Text text = child != null ? child.GetComponent<TMP_Text>() : null;
        if (text == null)
        {
            throw new InvalidOperationException(
                $"年历界面缺少 {name}，已阻止不完整的视觉移植。");
        }

        ConfigureRect(
            text.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            position,
            size);
        ConfigureText(text, font, 11f, Color.black);
    }

    private static void ConfigureSettings(
        GameObject settingsRoot,
        TMP_Text[] settingTexts,
        TMP_FontAsset font)
    {
        ConfigureRect(
            settingsRoot.GetComponent<RectTransform>(),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(-0.09664178f, 0.8872512f),
            new Vector2(78.7f, -56.824f),
            new Vector2(232f, 96f));

        for (int i = 0; i < settingTexts.Length; i++)
        {
            ConfigureRect(
                settingTexts[i].rectTransform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(-20.3f, -10f - 20f * i),
                new Vector2(232f, 50f));
            ConfigureText(settingTexts[i], font, 11f, Color.black);
        }
    }

    private static void ConfigureInfoPanel(
        GameObject panel,
        TMP_Text infoText,
        TMP_FontAsset font)
    {
        Transform existing = panel.transform.Find("InfoPanel");
        GameObject infoPanel;
        if (existing != null)
        {
            infoPanel = existing.gameObject;
        }
        else
        {
            infoPanel = new GameObject(
                "InfoPanel",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            Undo.RegisterCreatedObjectUndo(infoPanel, "Create InfoPanel");
            infoPanel.layer = panel.layer;
            infoPanel.transform.SetParent(panel.transform, false);
        }

        Image background = infoPanel.GetComponent<Image>();
        if (background == null)
        {
            background = Undo.AddComponent<Image>(infoPanel);
        }

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(InfoPanelSpritePath);
        if (sprite == null)
        {
            throw new InvalidOperationException(
                $"找不到说明框美术：{InfoPanelSpritePath}");
        }

        ConfigureRect(
            infoPanel.GetComponent<RectTransform>(),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(-1.9841003f, -134.9f),
            new Vector2(307.9682f, 53.7831f));
        Undo.RecordObject(background, "Configure InfoPanel background");
        background.sprite = sprite;
        background.type = Image.Type.Simple;
        background.preserveAspect = false;

        if (infoText.transform.parent != infoPanel.transform)
        {
            Undo.SetTransformParent(
                infoText.transform,
                infoPanel.transform,
                "Move InfoText into InfoPanel");
        }

        ConfigureRect(
            infoText.rectTransform,
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(0f, 1f),
            new Vector2(14.575f, -8.5f),
            new Vector2(278.8188f, 43.111f));
        ConfigureText(
            infoText,
            font,
            11f,
            new Color(0.16352195f, 0.16352195f, 0.16352195f, 1f));
    }

    private static void ConfigureRect(
        RectTransform rect,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 anchoredPosition,
        Vector2 sizeDelta)
    {
        if (rect == null)
        {
            throw new InvalidOperationException(
                "A 版视觉移植需要 RectTransform。");
        }

        Undo.RecordObject(rect, "Configure A UI layout");
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }

    private static void ConfigureText(
        TMP_Text text,
        TMP_FontAsset font,
        float fontSize,
        Color color)
    {
        Undo.RecordObject(text, "Configure A UI text");
        text.font = font;
        text.fontSize = fontSize;
        text.enableAutoSizing = false;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.color = color;
        text.raycastTarget = false;
        text.enableWordWrapping = true;
    }

    private static void AssignBackpackArtwork(GameObject panel)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(
            BackpackSpritePath);
        if (sprite == null)
        {
            throw new InvalidOperationException(
                $"找不到可用 Sprite：{BackpackSpritePath}");
        }

        Image background = panel.GetComponent<Image>();
        if (background == null)
        {
            throw new InvalidOperationException(
                "InventoryPanel 没有 Image 组件，工具不会自动改变其渲染结构。");
        }

        Undo.RecordObject(background, "Assign backpack artwork");
        background.sprite = sprite;
        background.type = Image.Type.Simple;
        background.preserveAspect = false;
        EditorUtility.SetDirty(background);
    }

    private static GameObject GetRequiredObject(
        SerializedObject serialized,
        string propertyName)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        GameObject value = property != null
            ? property.objectReferenceValue as GameObject
            : null;
        if (value == null)
        {
            throw new InvalidOperationException(
                $"InventoryUI.{propertyName} 未绑定。");
        }

        return value;
    }

    private static TMP_Text[] GetTextArray(
        SerializedObject serialized,
        string propertyName,
        int expectedSize)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null || !property.isArray ||
            property.arraySize != expectedSize)
        {
            throw new InvalidOperationException(
                $"InventoryUI.{propertyName} 必须恰好有 {expectedSize} 项。");
        }

        TMP_Text[] result = new TMP_Text[expectedSize];
        for (int i = 0; i < expectedSize; i++)
        {
            result[i] = property.GetArrayElementAtIndex(i)
                .objectReferenceValue as TMP_Text;
            if (result[i] == null)
            {
                throw new InvalidOperationException(
                    $"InventoryUI.{propertyName}[{i}] 未绑定。");
            }
        }

        return result;
    }

    private static Image[] GetImageArray(
        SerializedObject serialized,
        string propertyName,
        int expectedSize)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null || !property.isArray ||
            property.arraySize != expectedSize)
        {
            throw new InvalidOperationException(
                $"InventoryUI.{propertyName} 必须恰好有 {expectedSize} 项。");
        }

        Image[] result = new Image[expectedSize];
        for (int i = 0; i < expectedSize; i++)
        {
            result[i] = property.GetArrayElementAtIndex(i)
                .objectReferenceValue as Image;
            if (result[i] == null)
            {
                throw new InvalidOperationException(
                    $"InventoryUI.{propertyName}[{i}] 未绑定。");
            }
        }

        return result;
    }

    private static TMP_Text GetRequiredText(
        SerializedObject serialized,
        string propertyName)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        TMP_Text value = property != null
            ? property.objectReferenceValue as TMP_Text
            : null;
        if (value == null)
        {
            throw new InvalidOperationException(
                $"InventoryUI.{propertyName} 未绑定。");
        }

        return value;
    }

    private static Image GetRequiredImage(
        SerializedObject serialized,
        string propertyName)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        Image value = property != null
            ? property.objectReferenceValue as Image
            : null;
        if (value == null)
        {
            throw new InvalidOperationException(
                $"InventoryUI.{propertyName} 未绑定。");
        }

        return value;
    }

    private static void SetObjectArray<T>(
        SerializedProperty property,
        T[] values) where T : UnityEngine.Object
    {
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++)
        {
            property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }

    private static string DescribeReference(
        SerializedObject serialized,
        string propertyName,
        string label)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        UnityEngine.Object value = property != null
            ? property.objectReferenceValue
            : null;
        return value != null
            ? $"[OK] {label}: {value.name}"
            : $"[待配置] {label}";
    }

    private static string DescribeArray(
        SerializedObject serialized,
        string propertyName,
        string label,
        int expectedSize)
    {
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property == null || !property.isArray)
        {
            return $"[错误] 找不到 {label} 数组。";
        }

        int assigned = 0;
        for (int i = 0; i < property.arraySize; i++)
        {
            if (property.GetArrayElementAtIndex(i).objectReferenceValue != null)
            {
                assigned++;
            }
        }

        return property.arraySize == expectedSize && assigned == expectedSize
            ? $"[OK] {label}: {assigned}/{expectedSize}"
            : $"[待配置] {label}: {assigned}/{property.arraySize}，期望 {expectedSize}";
    }

    private static string GetHierarchyPath(Transform transform)
    {
        string path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }

        return path;
    }
}
