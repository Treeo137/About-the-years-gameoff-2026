#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class StoryRuntimePrefabConfigurator
{
    private const string Folder = "Assets/Prefabs/StoryRooms";
    private const string GameRootPath =
        "Assets/_Game/Prefabs/System/PF_System_GameRoot.prefab";

    private sealed class ConditionRule
    {
        public string id;
        public string required;
        public string forbidden;
        public string completed;
    }

    private sealed class AutoRule
    {
        public string id;
        public StoryAutoTriggerMode mode;
        public string completionFlag;
        public string presentationEventId;
    }

    private static readonly ConditionRule[] Conditions =
    {
        new ConditionRule { id = "parentsroom_wardrobe_before_draft", forbidden = "draft_read", completed = "" },
        new ConditionRule { id = "parentsroom_wardrobe_after_draft", required = "draft_read", forbidden = "wardrobe_searched", completed = "wardrobe_searched" },
        new ConditionRule { id = "parentsroom_drawer_locked", forbidden = "key_collected" },
        new ConditionRule { id = "parentsroom_drawer_unlocked", required = "key_collected", forbidden = "drawer_opened", completed = "drawer_opened" },
        new ConditionRule { id = "study_bookshelf_after_2015", forbidden = "study_bookshelf_after_2015_inspected" },
        new ConditionRule { id = "playerroom_desk_2015", forbidden = "homework_2015_unlocked" },
        new ConditionRule { id = "playerroom_homework_2015", required = "homework_2015_unlocked", forbidden = "mother_clothes_2015_inspected" },
        new ConditionRule { id = "playerroom_pack_homework_2015", required = "mother_clothes_2015_inspected", forbidden = "homework_2015_packed" },
        new ConditionRule { id = "study_traditional_books_before_newspaper_after_dorm", forbidden = "old_newspaper_collected" },
        new ConditionRule { id = "study_traditional_books_after_newspaper_after_dorm", required = "old_newspaper_collected" }
    };

    // 明确列出，不依据 EVT_ 名称自动添加。
    private static readonly AutoRule[] AutoTriggers =
    {
        new AutoRule { id = "playerroom_music_started_2015", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "playerroom_father_at_door_2015", mode = StoryAutoTriggerMode.WhenConditionsMet, completionFlag = "father_2015_left_room", presentationEventId = "father_visit_playerroom_2015" },
        new AutoRule { id = "playerroom_resume_homework_2015", mode = StoryAutoTriggerMode.WhenConditionsMet, completionFlag = "homework_2015_resumed" },
        new AutoRule { id = "playerroom_replay_music_2015", mode = StoryAutoTriggerMode.WhenConditionsMet, completionFlag = "music_2015_replay_completed" },
        new AutoRule { id = "playerroom_father_calling_2015", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "father_clothes_2015_01", mode = StoryAutoTriggerMode.OnPlayerEntered },
        new AutoRule { id = "father_clothes_2015_02", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "father_clothes_2015_03", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "livingroom_enter_balcony_after_2015", mode = StoryAutoTriggerMode.OnPlayerEntered },
        new AutoRule { id = "livingroom_family_talk_2014_part1", mode = StoryAutoTriggerMode.OnSceneEntered },
        new AutoRule { id = "livingroom_family_talk_2014_part2", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "livingroom_ending_narration", mode = StoryAutoTriggerMode.OnPlayerEntered }
    };

    // 通过稳定 Object ID 与选项索引配置，不依赖“是/否”等显示文字。
    private static readonly string[] SecondChoiceSkipsCompletion =
    {
        "parentsroom_wardrobe_before_draft",
        "parentsroom_wardrobe_after_draft",
        "parentsroom_drawer_unlocked",
        "parentsroom_key",
        "parentsroom_mother_photo",
        "playerroom_diary",
        "bathroom_sink_2015",
        "playerroom_mother_letter_2015",
        "playerroom_resume_homework_2015"
    };

    [MenuItem("Tools/Story Production/Apply Runtime Prefab Configuration")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("禁止在 Play Mode 中配置剧情 Prefab。");

        var found = new HashSet<string>(StringComparer.Ordinal);
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            try
            {
                changed |= RemoveDeprecatedImportantItemsReview(root);
                foreach (WorldInteractable2D world in
                    root.GetComponentsInChildren<WorldInteractable2D>(true))
                {
                    if (string.IsNullOrWhiteSpace(world.ObjectId)) continue;
                    found.Add(world.ObjectId);
                    changed |= ApplyCondition(world);
                    changed |= ApplyChoiceResult(world);
                    changed |= ApplyAutoTrigger(world);
                    changed |= ApplyInlinePresentation(world);
                }

                changed |= EnsureEndingWeddingPhoto(root);

                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        foreach (ConditionRule rule in Conditions) WarnIfMissing(found, rule.id);
        foreach (AutoRule rule in AutoTriggers) WarnIfMissing(found, rule.id);
        foreach (string id in SecondChoiceSkipsCompletion) WarnIfMissing(found, id);
        ConfigureGameRoot();
        AssetDatabase.SaveAssets();
        Debug.Log("Story Runtime Prefab 配置完成。未修改正式地图 Scene。");
    }

    private static bool ApplyCondition(WorldInteractable2D world)
    {
        DialogueWorldInteractable2D dialogue = world as DialogueWorldInteractable2D;
        if (dialogue == null) return false;
        foreach (ConditionRule rule in Conditions)
        {
            if (rule.id != world.ObjectId) continue;
            var serialized = new SerializedObject(dialogue);
            bool changed = SetString(serialized.FindProperty("_requiredFlag"), rule.required) |
                           SetString(serialized.FindProperty("_forbiddenFlag"), rule.forbidden);
            if (rule.completed != null)
                changed |= SetString(serialized.FindProperty("_completedFlag"), rule.completed);
            if (changed) serialized.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }
        return false;
    }

    private static bool ApplyChoiceResult(WorldInteractable2D world)
    {
        if (Array.IndexOf(SecondChoiceSkipsCompletion, world.ObjectId) < 0)
            return false;
        Interactable2D interaction = world.GetComponent<Interactable2D>();
        if (interaction == null) return false;
        var serialized = new SerializedObject(interaction);
        SerializedProperty choices = serialized.FindProperty("dialogueChoices");
        if (choices == null || choices.arraySize < 2)
        {
            Debug.LogWarning("对象尚无两个选项，未配置取消结果：" + world.ObjectId);
            return false;
        }
        SerializedProperty completion = choices.GetArrayElementAtIndex(1)
            .FindPropertyRelative("completion");
        if (completion.enumValueIndex ==
            (int)DialogueChoiceCompletion.CloseWithoutCompletion) return false;
        completion.enumValueIndex =
            (int)DialogueChoiceCompletion.CloseWithoutCompletion;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static bool ApplyAutoTrigger(WorldInteractable2D world)
    {
        DialogueWorldInteractable2D dialogue = world as DialogueWorldInteractable2D;
        if (dialogue == null) return false;
        foreach (AutoRule rule in AutoTriggers)
        {
            if (rule.id != world.ObjectId) continue;
            string guardFlag = string.IsNullOrWhiteSpace(rule.completionFlag)
                ? dialogue.CompletedFlag
                : rule.completionFlag;
            if (!string.IsNullOrWhiteSpace(rule.completionFlag))
            {
                var dialogueSerialized = new SerializedObject(dialogue);
                SetString(dialogueSerialized.FindProperty("_completedFlag"),
                    rule.completionFlag);
                dialogueSerialized.ApplyModifiedPropertiesWithoutUndo();
            }
            StoryAutoDialogueTrigger trigger =
                world.GetComponent<StoryAutoDialogueTrigger>();
            bool added = trigger == null;
            if (added) trigger = world.gameObject.AddComponent<StoryAutoDialogueTrigger>();
            var serialized = new SerializedObject(trigger);
            SerializedProperty mode = serialized.FindProperty("triggerMode");
            SerializedProperty guard = serialized.FindProperty("completionGuardFlag");
            SerializedProperty presentation =
                serialized.FindProperty("presentationEventId");
            bool changed = added || mode.enumValueIndex != (int)rule.mode ||
                           guard.stringValue != guardFlag ||
                           presentation.stringValue !=
                           (rule.presentationEventId ?? string.Empty);
            mode.enumValueIndex = (int)rule.mode;
            guard.stringValue = guardFlag;
            presentation.stringValue = rule.presentationEventId ?? string.Empty;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }
        return false;
    }

    private static bool ApplyInlinePresentation(WorldInteractable2D world)
    {
        Interactable2D interaction = world.GetComponent<Interactable2D>();
        if (interaction == null) return false;
        var serialized = new SerializedObject(interaction);
        SerializedProperty destination = null;
        string eventId = null;

        if (world.ObjectId == "playerroom_father_at_door_2015")
        {
            SerializedProperty choices = serialized.FindProperty("dialogueChoices");
            bool changed = false;
            for (int i = 0; i < choices.arraySize; i++)
            {
                SerializedProperty lines = choices.GetArrayElementAtIndex(i)
                    .FindPropertyRelative("followUpLines");
                for (int j = 0; j < lines.arraySize; j++)
                    changed |= SetString(lines.GetArrayElementAtIndex(j)
                        .FindPropertyRelative("presentationEventIdAfter"), string.Empty);
            }
            if (changed) serialized.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }
        else if (world.ObjectId == "father_clothes_2015_03")
        {
            SerializedProperty lines = serialized.FindProperty("dialogueEntries");
            if (lines.arraySize > 0)
                destination = lines.GetArrayElementAtIndex(0)
                    .FindPropertyRelative("presentationEventIdAfter");
            eventId = "father_leave_clothes_2015";
        }

        if (destination == null || destination.stringValue == eventId)
            return false;
        destination.stringValue = eventId;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static bool RemoveDeprecatedImportantItemsReview(GameObject root)
    {
        foreach (WorldInteractable2D world in
            root.GetComponentsInChildren<WorldInteractable2D>(true))
        {
            if (world.ObjectId != "livingroom_important_items_review") continue;
            UnityEngine.Object.DestroyImmediate(world.gameObject);
            return true;
        }

        return false;
    }

    private static bool EnsureEndingWeddingPhoto(GameObject root)
    {
        DialogueWorldInteractable2D source = null;
        foreach (DialogueWorldInteractable2D candidate in
            root.GetComponentsInChildren<DialogueWorldInteractable2D>(true))
        {
            if (candidate.ObjectId == "parentsroom_wedding_photo_ending") return false;
            if (candidate.ObjectId == "parentsroom_wedding_photo_after_dorm")
                source = candidate;
        }
        if (source == null) return false;

        GameObject clone = UnityEngine.Object.Instantiate(source.gameObject,
            source.transform.parent);
        clone.name = "INT_WeddingPhoto_Ending";
        clone.transform.localPosition = source.transform.localPosition;
        DialogueWorldInteractable2D world =
            clone.GetComponent<DialogueWorldInteractable2D>();
        var worldSerialized = new SerializedObject(world);
        worldSerialized.FindProperty("objectId").stringValue =
            "parentsroom_wedding_photo_ending";
        SerializedProperty stages = worldSerialized.FindProperty("_availableStages");
        stages.arraySize = 1;
        stages.GetArrayElementAtIndex(0).enumValueIndex = (int)StoryStage.Ending;
        worldSerialized.FindProperty("_requiredFlag").stringValue = string.Empty;
        worldSerialized.FindProperty("_forbiddenFlag").stringValue = string.Empty;
        worldSerialized.FindProperty("_completedFlag").stringValue =
            "wedding_photo_ending_inspected";
        worldSerialized.ApplyModifiedPropertiesWithoutUndo();

        Interactable2D interaction = clone.GetComponent<Interactable2D>();
        var interactionSerialized = new SerializedObject(interaction);
        SerializedProperty lines = interactionSerialized.FindProperty("dialogueEntries");
        const string text = "你的心中有一种别样的感觉，父亲的形象在你心中变得清晰了，却又总是那么遥远。";
        lines.arraySize = 1;
        SerializedProperty line = lines.GetArrayElementAtIndex(0);
        line.FindPropertyRelative("speakerName").stringValue = string.Empty;
        line.FindPropertyRelative("text").stringValue = text;
        interactionSerialized.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static bool SetString(SerializedProperty property, string value)
    {
        value = value ?? string.Empty;
        if (property.stringValue == value) return false;
        property.stringValue = value;
        return true;
    }

    private static void WarnIfMissing(HashSet<string> found, string id)
    {
        if (!found.Contains(id)) Debug.LogWarning("未找到剧情 Object ID：" + id);
    }

    private static void ConfigureGameRoot()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(GameRootPath);
        try
        {
            PlayerInteractor2D interactor =
                root.GetComponentInChildren<PlayerInteractor2D>(true);
            if (interactor != null)
            {
                var serialized = new SerializedObject(interactor);
                serialized.FindProperty("interactionLayers").intValue =
                    1 << LayerMask.NameToLayer("Default");
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            if (root.GetComponent<StoryMusicInputController>() == null)
                root.AddComponent<StoryMusicInputController>();
            if (root.GetComponent<StoryEventPlaybackBridge>() == null)
                root.AddComponent<StoryEventPlaybackBridge>();

            ConfigureInventoryDetailImage(root);

            ConfigureTravelRules(root);
            PrefabUtility.SaveAsPrefabAsset(root, GameRootPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void ConfigureInventoryDetailImage(GameObject root)
    {
        InventoryUI inventory = root.GetComponentInChildren<InventoryUI>(true);
        if (inventory == null) return;

        var serialized = new SerializedObject(inventory);
        SerializedProperty slotsRootProperty = serialized.FindProperty("slotsRoot");
        GameObject slotsRoot = slotsRootProperty.objectReferenceValue as GameObject;
        if (slotsRoot == null) return;

        Transform existing = slotsRoot.transform.Find("ItemDetailImage");
        GameObject detailObject;
        if (existing == null)
        {
            detailObject = new GameObject("ItemDetailImage", typeof(RectTransform),
                typeof(UnityEngine.UI.Image));
            detailObject.transform.SetParent(slotsRoot.transform, false);
            RectTransform rect = detailObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-24f, 30f);
            rect.sizeDelta = new Vector2(180f, 180f);
        }
        else
        {
            detailObject = existing.gameObject;
        }

        UnityEngine.UI.Image image = detailObject.GetComponent<UnityEngine.UI.Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = false;
        serialized.FindProperty("detailImage").objectReferenceValue = image;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void ConfigureTravelRules(GameObject root)
    {
        ItemData photo = AssetDatabase.LoadAssetAtPath<ItemData>(
            "Assets/Items/CFG_Item_OldPhoto.asset");
        ItemData key = AssetDatabase.LoadAssetAtPath<ItemData>(
            "Assets/Items/CFG_Item_Key.asset");
        ItemData diary = AssetDatabase.LoadAssetAtPath<ItemData>(
            "Assets/Items/CFG_Item_Diary.asset");
        ItemData manga = AssetDatabase.LoadAssetAtPath<ItemData>(
            "Assets/Items/CFG_Item_MangaBook.asset");
        ItemData bookmark = AssetDatabase.LoadAssetAtPath<ItemData>(
            "Assets/Items/CFG_Item_Bookmark.asset");
        ItemData folder = AssetDatabase.LoadAssetAtPath<ItemData>(
            "Assets/Items/CFG_Item_Folder.asset");
        ItemData newspaper = AssetDatabase.LoadAssetAtPath<ItemData>(
            "Assets/Items/CFG_Item_OldNewspaper.asset");
        ItemData bear = AssetDatabase.LoadAssetAtPath<ItemData>(
            "Assets/Items/CFG_Item_PinkBear.asset");

        ItemData[] required =
            { photo, key, diary, manga, bookmark, folder, newspaper, bear };
        foreach (ItemData item in required)
        {
            if (item == null)
                throw new InvalidOperationException("正式穿越物品资源缺失。");
        }

        GameFlowController flow = root.GetComponent<GameFlowController>();
        var flowSerialized = new SerializedObject(flow);
        SerializedProperty rules = flowSerialized.FindProperty("_calendarRules");
        rules.arraySize = 3;
        SetTravelRule(rules.GetArrayElementAtIndex(0),
            StoryStage.HomePresentInitial, photo, 2015, 9, 1,
            StoryStage.HomePast2015, "SCN_L01_LivingRoom");
        SetTravelRule(rules.GetArrayElementAtIndex(1),
            StoryStage.HomePresentAfter2015, bookmark, 2016, 12, 31,
            StoryStage.DormFuture, "SCN_L02_Dorm");
        SetTravelRule(rules.GetArrayElementAtIndex(2),
            StoryStage.HomePresentAfterDorm, bear, 2014, 4, 5,
            StoryStage.HomePast2014, "SCN_L01_LivingRoom");
        flowSerialized.ApplyModifiedPropertiesWithoutUndo();

        TravelValidationCoordinator coordinator =
            root.GetComponent<TravelValidationCoordinator>();
        var coordinatorSerialized = new SerializedObject(coordinator);
        SerializedProperty configurations = coordinatorSerialized
            .FindProperty("stageConfigurations");
        configurations.arraySize = 3;
        SetStageConfiguration(configurations.GetArrayElementAtIndex(0),
            StoryStage.HomePresentInitial, "travel_2015",
            new[] { "draft_read", "wardrobe_searched", "key_collected", "drawer_opened", "diary_collected", "old_photo_collected" },
            new[] { key, diary, photo });
        SetStageConfiguration(configurations.GetArrayElementAtIndex(1),
            StoryStage.HomePresentAfter2015, "travel_dorm",
            new[] { "manga_book_collected", "bookmark_collected", "gift_box_after_2015_inspected" },
            new[] { manga, bookmark });
        SetStageConfiguration(configurations.GetArrayElementAtIndex(2),
            StoryStage.HomePresentAfterDorm, "travel_2014",
            new[] { "folder_collected", "bear_after_dorm_inspected", "old_newspaper_collected", "pink_bear_collected", "traditional_books_after_newspaper_after_dorm_inspected" },
            new[] { folder, newspaper, bear });
        coordinatorSerialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetTravelRule(SerializedProperty rule,
        StoryStage from, ItemData relic, int year, int month, int day,
        StoryStage to, string scene)
    {
        rule.FindPropertyRelative("fromStage").enumValueIndex = (int)from;
        rule.FindPropertyRelative("requiredRelic").objectReferenceValue = relic;
        rule.FindPropertyRelative("requiredFlag").stringValue = string.Empty;
        rule.FindPropertyRelative("year").intValue = year;
        rule.FindPropertyRelative("month").intValue = month;
        rule.FindPropertyRelative("day").intValue = day;
        rule.FindPropertyRelative("toStage").enumValueIndex = (int)to;
        rule.FindPropertyRelative("targetSceneName").stringValue = scene;
        rule.FindPropertyRelative("targetEntryId").stringValue = "FromTimeTravel";
    }

    private static void SetStageConfiguration(SerializedProperty configuration,
        StoryStage stage, string puzzleId, string[] flags, ItemData[] items)
    {
        configuration.FindPropertyRelative("stage").enumValueIndex = (int)stage;
        configuration.FindPropertyRelative("puzzleId").stringValue = puzzleId;
        SetStringArray(configuration.FindPropertyRelative("requiredFlags"), flags);
        configuration.FindPropertyRelative("checkItemCollection").boolValue = false;
        SerializedProperty requiredItems =
            configuration.FindPropertyRelative("requiredItems");
        requiredItems.arraySize = items.Length;
        for (int index = 0; index < items.Length; index++)
            requiredItems.GetArrayElementAtIndex(index).objectReferenceValue = items[index];
    }

    private static void SetStringArray(SerializedProperty property, string[] values)
    {
        property.arraySize = values.Length;
        for (int index = 0; index < values.Length; index++)
            property.GetArrayElementAtIndex(index).stringValue = values[index];
    }
}
#endif
