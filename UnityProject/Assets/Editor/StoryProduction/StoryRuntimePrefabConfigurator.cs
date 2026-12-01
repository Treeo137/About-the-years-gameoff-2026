#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class StoryRuntimePrefabConfigurator
{
    private const string Folder = "Assets/Prefabs/StoryRooms";

    private sealed class ConditionRule
    {
        public string id;
        public string required;
        public string forbidden;
    }

    private sealed class AutoRule
    {
        public string id;
        public StoryAutoTriggerMode mode;
    }

    private static readonly ConditionRule[] Conditions =
    {
        new ConditionRule { id = "parentsroom_wardrobe_before_draft", forbidden = "wardrobe_searched" },
        new ConditionRule { id = "parentsroom_wardrobe_after_draft", required = "wardrobe_searched" },
        new ConditionRule { id = "parentsroom_drawer_locked", forbidden = "drawer_opened" },
        new ConditionRule { id = "parentsroom_drawer_unlocked", required = "key_collected", forbidden = "drawer_opened" },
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
        new AutoRule { id = "playerroom_father_at_door_2015", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "playerroom_resume_homework_2015", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "playerroom_replay_music_2015", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "playerroom_father_calling_2015", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "father_clothes_2015_01", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "father_clothes_2015_02", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "father_clothes_2015_03", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "dorm_future_phone_call", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "livingroom_family_talk_2014_part1", mode = StoryAutoTriggerMode.OnSceneEntered },
        new AutoRule { id = "livingroom_family_talk_2014_part2", mode = StoryAutoTriggerMode.WhenConditionsMet },
        new AutoRule { id = "livingroom_ending_narration", mode = StoryAutoTriggerMode.OnSceneEntered },
        new AutoRule { id = "livingroom_important_items_review", mode = StoryAutoTriggerMode.WhenConditionsMet }
    };

    // 通过稳定 Object ID 与选项索引配置，不依赖“是/否”等显示文字。
    private static readonly string[] SecondChoiceSkipsCompletion =
    {
        "parentsroom_wardrobe_before_draft",
        "parentsroom_drawer_unlocked",
        "parentsroom_key",
        "parentsroom_mother_photo",
        "playerroom_diary",
        "bathroom_sink_2015",
        "playerroom_mother_letter_2015",
        "playerroom_music_started_2015"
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
                foreach (WorldInteractable2D world in
                    root.GetComponentsInChildren<WorldInteractable2D>(true))
                {
                    if (string.IsNullOrWhiteSpace(world.ObjectId)) continue;
                    found.Add(world.ObjectId);
                    changed |= ApplyCondition(world);
                    changed |= ApplyChoiceResult(world);
                    changed |= ApplyAutoTrigger(world);
                }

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
            StoryAutoDialogueTrigger trigger =
                world.GetComponent<StoryAutoDialogueTrigger>();
            bool added = trigger == null;
            if (added) trigger = world.gameObject.AddComponent<StoryAutoDialogueTrigger>();
            var serialized = new SerializedObject(trigger);
            SerializedProperty mode = serialized.FindProperty("triggerMode");
            SerializedProperty guard = serialized.FindProperty("completionGuardFlag");
            bool changed = added || mode.enumValueIndex != (int)rule.mode ||
                           guard.stringValue != dialogue.CompletedFlag;
            mode.enumValueIndex = (int)rule.mode;
            guard.stringValue = dialogue.CompletedFlag;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return changed;
        }
        return false;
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
}
#endif
