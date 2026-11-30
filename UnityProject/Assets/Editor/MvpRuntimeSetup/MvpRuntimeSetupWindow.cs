using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MvpRuntimeSetupWindow : EditorWindow
{
    private const string TitleScenePath = "Assets/SCN_Title.unity";

    [MenuItem("Tools/About the Years/MVP Runtime Setup")]
    private static void Open()
    {
        GetWindow<MvpRuntimeSetupWindow>("MVP Runtime Setup");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "这些操作只修改当前 Unity 工程，并支持 Undo。" +
            "不会覆盖已有标题场景或 CG 资源。执行前请保存当前工作。",
            MessageType.Info);

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox(
                "Play Mode 或即将进入 Play Mode 时禁止执行配置操作。",
                MessageType.Warning);
        }

        using (new EditorGUI.DisabledScope(
                   EditorApplication.isPlayingOrWillChangePlaymode))
        {
            if (GUILayout.Button("创建最小标题场景并加入 Build Settings"))
            {
                CreateTitleScene();
            }

            if (GUILayout.Button("为当前 SCN_Ending 配置 CG 层级"))
            {
                ConfigureEndingScene();
            }

            if (GUILayout.Button("为当前场景 GameRoot 挂载音频控制器"))
            {
                ConfigureAudioController();
            }

            if (GUILayout.Button("配置最低可用年历检验（无额外探索要求）"))
            {
                ConfigureMinimumTravelValidation();
            }

            if (GUILayout.Button("禁用当前场景的不完整存档界面"))
            {
                DisableUnsafeLoadControls();
            }
        }
    }

    private static void CreateTitleScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TitleScenePath) != null)
        {
            EditorUtility.DisplayDialog(
                "未执行",
                "SCN_Title 已存在。工具不会覆盖已有标题场景。",
                "确定");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Scene scene = EditorSceneManager.NewScene(
            NewSceneSetup.EmptyScene,
            NewSceneMode.Single);

        GameObject controllerObject = new GameObject("TitleController");
        TitleMenuController controller =
            controllerObject.AddComponent<TitleMenuController>();

        Canvas canvas = CreateCanvas("TitleCanvas", 0);
        Image background = CreateImage(
            "Background", canvas.transform, Color.black);
        Stretch(background.rectTransform);

        TextMeshProUGUI title = CreateText(
            "Title",
            canvas.transform,
            "历历在目 / Between the Dates",
            48f);
        SetCenteredRect(title.rectTransform, new Vector2(0f, 130f),
            new Vector2(1000f, 100f));

        Button start = CreateButton(
            canvas.transform,
            "StartButton",
            "开始新游戏",
            new Vector2(0f, 0f));
        Button quit = CreateButton(
            canvas.transform,
            "QuitButton",
            "退出游戏",
            new Vector2(0f, -90f));

        UnityEventTools.AddPersistentListener(
            start.onClick, controller.StartNewGame);
        UnityEventTools.AddPersistentListener(
            quit.onClick, controller.QuitGame);

        GameObject eventSystem = new GameObject(
            "EventSystem",
            typeof(EventSystem),
            typeof(StandaloneInputModule));
        eventSystem.transform.SetParent(null);

        EditorSceneManager.SaveScene(scene, TitleScenePath);
        RegisterTitleSceneFirst();
        AssetDatabase.SaveAssets();

        EditorUtility.DisplayDialog(
            "标题场景已创建",
            "请检查字体、按钮视觉和初始场景名称。",
            "确定");
    }

    private static void ConfigureEndingScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.name != "SCN_Ending")
        {
            EditorUtility.DisplayDialog(
                "未执行", "请先打开 SCN_Ending。", "确定");
            return;
        }

        if (FindSceneComponent<EndingCgController>() != null)
        {
            EditorUtility.DisplayDialog(
                "未执行",
                "当前场景已经存在 EndingCgController。",
                "确定");
            return;
        }

        int undo = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Configure Ending CG");

        GameObject controllerObject = new GameObject("EndingController");
        Undo.RegisterCreatedObjectUndo(controllerObject, "Ending controller");
        EndingCgController controller =
            Undo.AddComponent<EndingCgController>(controllerObject);

        Canvas canvas = CreateCanvas("EndingCanvas", 2000);
        Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Ending canvas");

        Image first = CreateImage("FirstCG", canvas.transform, Color.white);
        Image second = CreateImage("SecondCG", canvas.transform, Color.white);
        Image fade = CreateImage("FadeOverlay", canvas.transform, Color.black);
        Stretch(first.rectTransform);
        Stretch(second.rectTransform);
        Stretch(fade.rectTransform);
        first.preserveAspect = true;
        second.preserveAspect = true;
        second.gameObject.SetActive(false);

        CanvasGroup fadeGroup = fade.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 1f;
        fadeGroup.blocksRaycasts = true;

        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("firstCg").objectReferenceValue = first;
        serialized.FindProperty("secondCg").objectReferenceValue = second;
        serialized.FindProperty("fadeOverlay").objectReferenceValue = fadeGroup;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undo);
        Selection.activeObject = controller;

        EditorUtility.DisplayDialog(
            "结尾层级已创建",
            "请在 EndingCgController Inspector 中为 FirstCG 和 SecondCG 绑定团队提供的两张图片，然后人工保存场景。",
            "确定");
    }

    private static void ConfigureAudioController()
    {
        GameRoot root = FindSceneComponent<GameRoot>();
        if (root == null)
        {
            EditorUtility.DisplayDialog(
                "未执行", "当前场景没有 GameRoot。", "确定");
            return;
        }

        GameAudioController audio =
            root.GetComponent<GameAudioController>();
        if (audio == null)
        {
            audio = Undo.AddComponent<GameAudioController>(root.gameObject);
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        }

        Selection.activeObject = audio;
        EditorUtility.DisplayDialog(
            "音频控制器已就绪",
            "请在 Inspector 中绑定 BGM 和各事件 AudioClip。空引用会安全跳过。",
            "确定");
    }

    private static void ConfigureMinimumTravelValidation()
    {
        TravelValidationCoordinator coordinator =
            FindSceneComponent<TravelValidationCoordinator>();
        GameFlowController flow = FindSceneComponent<GameFlowController>();
        InventoryModel inventory = FindSceneComponent<InventoryModel>();

        if (coordinator == null || flow == null || inventory == null)
        {
            EditorUtility.DisplayDialog(
                "未执行",
                "当前场景必须同时存在 TravelValidationCoordinator、GameFlowController 和 InventoryModel。",
                "确定");
            return;
        }

        SerializedObject serialized = new SerializedObject(coordinator);
        SerializedProperty configurations =
            serialized.FindProperty("stageConfigurations");

        if (configurations.arraySize > 0 &&
            !IsExistingMinimumTravelConfiguration(configurations))
        {
            EditorUtility.DisplayDialog(
                "已保护正式配置",
                "TravelValidationCoordinator 已包含非本工具生成的配置。为避免覆盖正式探索条件、剧情 Flag 或物品要求，本次没有修改任何内容。",
                "确定");
            return;
        }

        if (!EditorUtility.DisplayDialog(
                "确认最低配置",
                "这会为三个穿越阶段建立空探索要求。正确物品和日期仍必须匹配 CalendarTravelRule，但不会额外要求调查 Flag。后续正式剧情 Flag 配置应替换这些空数组。",
                "应用",
                "取消"))
        {
            return;
        }

        Undo.RecordObject(coordinator, "Configure minimum travel validation");
        serialized.FindProperty("flow").objectReferenceValue = flow;
        serialized.FindProperty("inventory").objectReferenceValue = inventory;

        configurations.arraySize = 3;
        StoryStage[] stages =
        {
            StoryStage.HomePresentInitial,
            StoryStage.HomePresentAfter2015,
            StoryStage.HomePresentAfterDorm
        };

        for (int index = 0; index < stages.Length; index++)
        {
            SerializedProperty configuration =
                configurations.GetArrayElementAtIndex(index);
            configuration.FindPropertyRelative("stage").enumValueIndex =
                (int)stages[index];
            configuration.FindPropertyRelative("puzzleId").stringValue =
                "calendar_stage_" + (int)stages[index];
            configuration.FindPropertyRelative("requiredFlags").arraySize = 0;
            configuration.FindPropertyRelative("checkItemCollection").boolValue = false;
            configuration.FindPropertyRelative("requiredItems").arraySize = 0;
            configuration.FindPropertyRelative("hintText").stringValue =
                "也许应该再仔细确认物品和日期。";
        }

        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(coordinator);
        EditorSceneManager.MarkSceneDirty(coordinator.gameObject.scene);

        EditorUtility.DisplayDialog(
            "最低年历检验已配置",
            "请确认三个阶段各只有一条规则，并在正式探索 Flag 确定后替换空 requiredFlags。",
            "确定");
    }

    private static bool IsExistingMinimumTravelConfiguration(
        SerializedProperty configurations)
    {
        if (configurations.arraySize != 3)
        {
            return false;
        }

        int[] expectedStages = { 0, 2, 4 };
        for (int index = 0; index < expectedStages.Length; index++)
        {
            SerializedProperty configuration =
                configurations.GetArrayElementAtIndex(index);
            if (configuration.FindPropertyRelative("stage").enumValueIndex !=
                    expectedStages[index] ||
                configuration.FindPropertyRelative("puzzleId").stringValue !=
                    "calendar_stage_" + expectedStages[index] ||
                configuration.FindPropertyRelative("requiredFlags").arraySize != 0 ||
                configuration.FindPropertyRelative("checkItemCollection").boolValue ||
                configuration.FindPropertyRelative("requiredItems").arraySize != 0 ||
                configuration.FindPropertyRelative("hintText").stringValue !=
                    "也许应该再仔细确认物品和日期。")
            {
                return false;
            }
        }

        return true;
    }

    private static void DisableUnsafeLoadControls()
    {
        SaveSystem saveSystem = FindSceneComponent<SaveSystem>();
        if (saveSystem == null)
        {
            EditorUtility.DisplayDialog(
                "未执行", "当前场景没有 SaveSystem。", "确定");
            return;
        }

        GameObject[] controls = Resources.FindObjectsOfTypeAll<GameObject>()
            .Where(gameObject =>
                gameObject != null &&
                !EditorUtility.IsPersistent(gameObject) &&
                gameObject.scene == SceneManager.GetActiveScene() &&
                gameObject.name.StartsWith(
                    "Load", StringComparison.OrdinalIgnoreCase) &&
                gameObject.name.EndsWith(
                    "Button", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Undo.RecordObject(saveSystem, "Disable unsafe load controls");
        SerializedObject serialized = new SerializedObject(saveSystem);
        serialized.FindProperty("enableSaveMenu").boolValue = false;
        serialized.FindProperty("enableLoading").boolValue = false;
        SerializedProperty array = serialized.FindProperty("loadControls");
        array.arraySize = controls.Length;

        for (int index = 0; index < controls.Length; index++)
        {
            array.GetArrayElementAtIndex(index).objectReferenceValue =
                controls[index];
            Undo.RecordObject(controls[index], "Hide load control");
            controls[index].SetActive(false);
        }

        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(saveSystem);
        EditorSceneManager.MarkSceneDirty(saveSystem.gameObject.scene);

        EditorUtility.DisplayDialog(
            "存档界面已禁用",
            $"最低交付版本不会响应 F5，也不会打开不完整存档界面；同时已隐藏 {controls.Length} 个 Load*Button。",
            "确定");
    }

    private static T FindSceneComponent<T>() where T : Component
    {
        return Resources.FindObjectsOfTypeAll<T>()
            .FirstOrDefault(component =>
                component != null &&
                !EditorUtility.IsPersistent(component) &&
                component.gameObject.scene == SceneManager.GetActiveScene());
    }

    private static Canvas CreateCanvas(string name, int sortingOrder)
    {
        GameObject gameObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));
        Canvas canvas = gameObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static Image CreateImage(
        string name,
        Transform parent,
        Color color)
    {
        GameObject gameObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        gameObject.transform.SetParent(parent, false);
        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        string content,
        float fontSize)
    {
        GameObject gameObject = new GameObject(
            name,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        gameObject.transform.SetParent(parent, false);
        TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
        text.text = content;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        return text;
    }

    private static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 position)
    {
        Image image = CreateImage(
            name,
            parent,
            new Color(0.18f, 0.18f, 0.18f, 0.95f));
        Button button = image.gameObject.AddComponent<Button>();
        SetCenteredRect(image.rectTransform, position, new Vector2(360f, 64f));

        TextMeshProUGUI text = CreateText(
            "Label", image.transform, label, 28f);
        Stretch(text.rectTransform);
        return button;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SetCenteredRect(
        RectTransform rect,
        Vector2 position,
        Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void RegisterTitleSceneFirst()
    {
        EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
        EditorBuildSettingsScene title = new EditorBuildSettingsScene(
            TitleScenePath, true);

        EditorBuildSettings.scenes = new[] { title }
            .Concat(existing.Where(scene => scene.path != TitleScenePath))
            .ToArray();
    }
}
