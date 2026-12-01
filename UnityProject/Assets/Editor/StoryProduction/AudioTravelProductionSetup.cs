#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

public static class AudioTravelProductionSetup
{
    private const string RootPath = "Assets/_Game/Prefabs/System/PF_System_GameRoot.prefab";
    [MenuItem("GameOff/音乐与穿越/更新正式音频绑定和存档目录")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("请先停止 Play。");
        var previousScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (previousScene.isDirty) throw new InvalidOperationException("当前场景有未保存修改，请先保存场景。");
        string previousPath = previousScene.path;
        UpdateRootFromFormalScene();
        var settings = AssetDatabase.LoadAssetAtPath<GameAudioSettings>("Assets/Resources/GameAudioSettings.asset");
        bool create = settings == null;
        if (create)
        {
            settings = ScriptableObject.CreateInstance<GameAudioSettings>();
            AssetDatabase.CreateAsset(settings, "Assets/Resources/GameAudioSettings.asset");
            settings.daily = Clip("安详"); settings.past2015 = Clip("彷徨");
            settings.past2014 = Clip("尘封"); settings.present2016 = Clip("晨曦"); settings.ending = Clip("遥远");
            settings.pickup = Clip("游戏拾取"); settings.menu = Clip("菜单按钮"); settings.travel = Clip("转场");
            settings.typing = Clip("键盘随机"); settings.washHands = Clip("洗手"); settings.book = Clip("翻书");
            settings.ringtone = Clip("传统铃声"); settings.vibration = Clip("手机振动"); settings.plasticBag = Clip("塑料袋翻动声音.wav");
            EditorUtility.SetDirty(settings);
        }
        GameObject root = PrefabUtility.LoadPrefabContents(RootPath);
        try
        {
            if (root.GetComponent<AutoSaveController>() == null) root.AddComponent<AutoSaveController>();
            var audio = root.GetComponent<GameAudioController>() ?? root.AddComponent<GameAudioController>();
            var audioSO = new SerializedObject(audio);
            audioSO.FindProperty("settings").objectReferenceValue = settings;
            audioSO.ApplyModifiedPropertiesWithoutUndo();
            var flow = new SerializedObject(root.GetComponent<GameFlowController>());
            flow.FindProperty("_calendarRules").GetArrayElementAtIndex(0).FindPropertyRelative("day").intValue = 1;
            flow.ApplyModifiedPropertiesWithoutUndo();
            var travel = new SerializedObject(root.GetComponent<TravelValidationCoordinator>());
            string[] hints = { "母亲的照片与死亡证明上的日期，也许可以让年历产生变化。", "书签是天天的字迹。收纳箱里的纸条提到了下一次跨年。", "粉色小熊和旧报纸里的线索，指向了2014年清明节。" };
            var configurations = travel.FindProperty("stageConfigurations");
            for (int i = 0; i < configurations.arraySize && i < hints.Length; i++)
                configurations.GetArrayElementAtIndex(i).FindPropertyRelative("hintText").stringValue = hints[i];
            travel.ApplyModifiedPropertiesWithoutUndo();
            var inventory = new SerializedObject(root.GetComponentInChildren<InventoryModel>(true));
            inventory.FindProperty("items").arraySize = 0;
            inventory.FindProperty("relics").arraySize = 0;
            inventory.ApplyModifiedPropertiesWithoutUndo();
            ConfigureChoices(root);
            PrefabUtility.SaveAsPrefabAsset(root, RootPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        var catalog = GameSaveCatalog.Load();
        catalog.items = AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Items" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid)))
            .OrderBy(item => item.itemId, StringComparer.Ordinal).ToArray();
        EditorUtility.SetDirty(catalog);

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/StoryRooms" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject room = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            try
            {
                foreach (var world in room.GetComponentsInChildren<WorldInteractable2D>(true))
                {
                    string id = world.ObjectId ?? "";
                    var interaction = world.GetComponent<Interactable2D>();
                    if (interaction == null) continue;
                    var so = new SerializedObject(interaction);
                    var lines = so.FindProperty("dialogueEntries");
                    if (id == "dorm_future_phone_call" && lines.arraySize > 0)
                    { SetCue(lines.GetArrayElementAtIndex(0), StoryAudioCue.Phone); changed = true; }
                    // Only interactions that read a book/diary, rather than merely inspect a shelf.
                    if ((id.Contains("traditional_books") || id.Contains("diary") || id.Contains("manga_book")) && lines.arraySize > 0)
                    { SetCue(lines.GetArrayElementAtIndex(0), StoryAudioCue.Book); changed = true; }
                    if (id == "bathroom_sink_2015" || id == "bathroom_sink_after_2015")
                    {
                        var choices = so.FindProperty("dialogueChoices");
                        if (choices.arraySize > 0)
                        {
                            var follow = choices.GetArrayElementAtIndex(0).FindPropertyRelative("followUpLines");
                            if (follow.arraySize > 0) { SetCue(follow.GetArrayElementAtIndex(0), StoryAudioCue.WashHands); changed = true; }
                        }
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(room, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(room); }
        }
        string departurePath = "Assets/Cutscenes2015/Prefabs/PF_2015_ParentsRoomDeparture.prefab";
        var departure = PrefabUtility.LoadPrefabContents(departurePath);
        try
        {
            var so = new SerializedObject(departure.GetComponentInChildren<GameOff.Cutscenes2015.Father2015Cutscene>(true));
            so.FindProperty("plasticBagSound").objectReferenceValue = settings.plasticBag;
            so.FindProperty("plasticBagDuration").floatValue = settings.plasticBagSeconds;
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(departure, departurePath);
        }
        finally { PrefabUtility.UnloadPrefabContents(departure); }
        AssetDatabase.SaveAssets();
        ClearSceneInventoryOverrides();
        if (!string.IsNullOrEmpty(previousPath)) EditorSceneManager.OpenScene(previousPath);
        Debug.Log("音频绑定、2015-09-01穿越日期和存档物品目录已更新。");
    }

    private static void UpdateRootFromFormalScene()
    {
        var scene = EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        var instance = scene.GetRootGameObjects().First(o => o.GetComponent<GameRoot>() != null);
        // These additions belong to the persistent root, including the ending
        // canvas and its controller. Apply the child first so references resolve.
        foreach (var added in PrefabUtility.GetAddedGameObjects(instance))
            PrefabUtility.ApplyAddedGameObject(added.instanceGameObject, RootPath, InteractionMode.AutomatedAction);
        foreach (var added in PrefabUtility.GetAddedComponents(instance))
            PrefabUtility.ApplyAddedComponent(added.instanceComponent, RootPath, InteractionMode.AutomatedAction);

        var dialogue = new SerializedObject(instance.GetComponentInChildren<DialogueUI>(true));
        var content = dialogue.FindProperty("contentText").objectReferenceValue as TMP_Text;
        var speaker = dialogue.FindProperty("speakerText").objectReferenceValue as TMP_Text;
        var choices = new SerializedObject(instance.GetComponentInChildren<DialogueChoiceUI>(true));
        var panel = choices.FindProperty("choicePanel").objectReferenceValue as GameObject;
        var container = choices.FindProperty("choiceContainer").objectReferenceValue as Transform;
        foreach (var modification in PrefabUtility.GetPropertyModifications(instance) ?? Array.Empty<PropertyModification>())
        {
            if (modification.target == null) continue;
            // Promote current visual tuning and dialogue geometry. World entry
            // positions and old SaveSystem scene references remain scene-owned.
            bool visual = modification.target is MapYearVisuals;
            Object[] candidates = { content, speaker, content?.rectTransform, speaker?.rectTransform,
                panel != null ? panel.transform : null, container };
            Object component = visual
                ? instance.GetComponentInChildren<MapYearVisuals>(true)
                : candidates.FirstOrDefault(c => c != null &&
                    PrefabUtility.GetCorrespondingObjectFromSource(c) == modification.target);
            if (component == null) continue;
            var property = new SerializedObject(component).FindProperty(modification.propertyPath);
            if (property != null && property.prefabOverride)
                PrefabUtility.ApplyPropertyOverride(property, RootPath, InteractionMode.AutomatedAction);
        }
        EditorSceneManager.SaveScene(scene);
    }

    private static void ConfigureChoices(GameObject root)
    {
        var dialogue = new SerializedObject(root.GetComponentInChildren<DialogueUI>(true));
        var content = dialogue.FindProperty("contentText").objectReferenceValue as TMP_Text;
        var choices = new SerializedObject(root.GetComponentInChildren<DialogueChoiceUI>(true));
        choices.FindProperty("dialogueContentText").objectReferenceValue = content;
        var container = choices.FindProperty("choiceContainer").objectReferenceValue as Transform;
        choices.ApplyModifiedPropertiesWithoutUndo();
        var vertical = container.GetComponent<VerticalLayoutGroup>();
        if (vertical != null) Object.DestroyImmediate(vertical);
        var horizontal = container.GetComponent<HorizontalLayoutGroup>() ?? container.gameObject.AddComponent<HorizontalLayoutGroup>();
        horizontal.childAlignment = TextAnchor.MiddleCenter;
        horizontal.spacing = 16f;
        horizontal.childControlWidth = horizontal.childControlHeight = true;
        horizontal.childForceExpandWidth = true;
        horizontal.childForceExpandHeight = false;

        const string buttonPath = "Assets/Prefabs/UI/ChoiceButton.prefab";
        var button = PrefabUtility.LoadPrefabContents(buttonPath);
        try
        {
            var text = button.GetComponentInChildren<TMP_Text>(true);
            text.enableAutoSizing = false;
            text.font = content.font;
            text.fontSize = content.fontSize;
            text.alignment = TextAlignmentOptions.Center;
            var layout = button.GetComponent<LayoutElement>() ?? button.AddComponent<LayoutElement>();
            layout.minHeight = layout.preferredHeight = 18f;
            layout.flexibleWidth = 1f;
            PrefabUtility.SaveAsPrefabAsset(button, buttonPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(button); }
    }

    private static void ClearSceneInventoryOverrides()
    {
        foreach (var setting in EditorBuildSettings.scenes.Where(s => s.enabled && s.path != "Assets/SCN_Title.unity"))
        {
            var scene = EditorSceneManager.OpenScene(setting.path);
            bool changed = false;
            foreach (var root in scene.GetRootGameObjects().Where(o => o.GetComponent<GameRoot>() != null))
            {
                var inventory = new SerializedObject(root.GetComponentInChildren<InventoryModel>(true));
                foreach (string name in new[] { "items", "relics" })
                {
                    var property = inventory.FindProperty(name);
                    if (property.prefabOverride)
                    {
                        PrefabUtility.RevertPropertyOverride(property, InteractionMode.AutomatedAction);
                        changed = true;
                    }
                }
                var flow = new SerializedObject(root.GetComponent<GameFlowController>());
                var day = flow.FindProperty("_calendarRules").GetArrayElementAtIndex(0).FindPropertyRelative("day");
                if (day.prefabOverride) { PrefabUtility.RevertPropertyOverride(day, InteractionMode.AutomatedAction); changed = true; }
            }
            if (changed) EditorSceneManager.SaveScene(scene);
        }
    }
    private static void SetCue(SerializedProperty line, StoryAudioCue cue) => line.FindPropertyRelative("audioCue").enumValueIndex = (int)cue;
    private static AudioClip Clip(string prefix)
    {
        var paths = AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Music" }).Select(AssetDatabase.GUIDToAssetPath);
        string path = paths.FirstOrDefault(p => System.IO.Path.GetFileName(p).StartsWith(prefix, StringComparison.Ordinal));
        if (path == null) throw new InvalidOperationException("缺少可用音频：" + prefix);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
}
#endif
