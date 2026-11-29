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
            "选择性创建 SettingsRoot、四个 SettingTexts 和八个 slotIcons，" +
            "并绑定现有 InventoryUI。不会替换场景、DialogueUI、" +
            "StoryPickup2D、InventoryModel 或 TravelValidation 组件。",
            MessageType.Info);

        assignBackpackArtwork = EditorGUILayout.ToggleLeft(
            "将 A 版 Backpack 1.PNG 赋给 InventoryPanel 背景",
            assignBackpackArtwork);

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
        try
        {
            InventoryUI inventoryUI = GetSingleInventoryUI();
            SerializedObject serialized = new SerializedObject(inventoryUI);

            ValidateProtectedIntegrations(serialized);

            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Inventory UI Selective Port");

            GameObject panel = GetRequiredObject(serialized, "inventoryPanel");
            GameObject slotsRoot = GetRequiredObject(serialized, "slotsRoot");
            TMP_Text[] slotTexts = GetTextArray(serialized, "slotTexts", 8);

            GameSettingsController settingsController =
                EnsureSettingsController(inventoryUI);
            GameObject settingsRoot = EnsureSettingsRoot(panel.transform);
            TMP_Text[] settingTexts = EnsureSettingTexts(
                settingsRoot.transform, slotTexts[0]);
            Image[] slotIcons = EnsureSlotIcons(slotTexts);

            serialized.Update();
            serialized.FindProperty("settingsController").objectReferenceValue =
                settingsController;
            serialized.FindProperty("settingsRoot").objectReferenceValue =
                settingsRoot;
            SetObjectArray(serialized.FindProperty("settingTexts"), settingTexts);
            SetObjectArray(serialized.FindProperty("slotIcons"), slotIcons);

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
        background.preserveAspect = true;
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
