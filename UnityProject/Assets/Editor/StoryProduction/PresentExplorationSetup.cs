#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Repairs only the three present-day clue chains, preserving scene art and placement.
public static class PresentExplorationSetup
{
    private const string Rooms = "Assets/Prefabs/StoryRooms/PF_Story_";
    private const string RootPath = "Assets/_Game/Prefabs/System/PF_System_GameRoot.prefab";

    [MenuItem("GameOff/剧情/修复当下探索链")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请先停止 Play Mode。");
        var current = SceneManager.GetActiveScene();
        if (current.isDirty) throw new InvalidOperationException("请先保存当前场景。");
        string returnPath = current.path;

        EditRoom("ParentsRoom", root =>
        {
            Configure(root);
            var wardrobe = Find(root, "parentsroom_wardrobe_after_draft");
            var reward = new SerializedObject(wardrobe);
            reward.FindProperty("_rewardItem").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/CFG_Item_Key.asset");
            Set(reward, "_rewardFlag", "key_collected");
            reward.ApplyModifiedPropertiesWithoutUndo();
            var wardrobeLines = new SerializedObject(wardrobe.GetComponent<Interactable2D>());
            var acquired = wardrobeLines.FindProperty("dialogueChoices").GetArrayElementAtIndex(0)
                .FindPropertyRelative("followUpLines");
            acquired.arraySize = 1;
            SetLine(acquired.GetArrayElementAtIndex(0), "你获得了钥匙。");
            wardrobeLines.ApplyModifiedPropertiesWithoutUndo();
            var drawer = Find(root, "parentsroom_drawer_unlocked");
            var lines = new SerializedObject(drawer.GetComponent<Interactable2D>());
            var follow = lines.FindProperty("dialogueChoices").GetArrayElementAtIndex(0)
                .FindPropertyRelative("followUpLines");
            follow.arraySize = 3;
            SetLine(follow.GetArrayElementAtIndex(0), "里面放着一本日历，同样起着毛边，里面似乎夹着什么东西。");
            SetLine(follow.GetArrayElementAtIndex(1), "这是一张母亲的死亡证明：时月，于2015.9.1逝世。");
            SetLine(follow.GetArrayElementAtIndex(2), "家属签字：时日。");
            lines.ApplyModifiedPropertiesWithoutUndo();
            var paper = new SerializedObject(Find(root, "parentsroom_old_newspaper_after_dorm"));
            Set(paper, "visibilityRequiredFlag", "bear_after_dorm_inspected");
            Set(paper, "pickupRequiredFlag", "bear_after_dorm_inspected");
            paper.ApplyModifiedPropertiesWithoutUndo();
        });
        EditRoom("Study", Configure);

        GameObject playerRoot = PrefabUtility.LoadPrefabContents(Rooms + "PlayerRoom.prefab");
        GameObject storageRoot = PrefabUtility.LoadPrefabContents(Rooms + "StorageRoom.prefab");
        try
        {
            var gift = Find(playerRoot, "playerroom_gift_box_after_2015");
            if (gift != null)
            {
                if (Find(storageRoot, gift.ObjectId) == null)
                {
                    var copy = UnityEngine.Object.Instantiate(gift.gameObject,
                        storageRoot.transform.Find("Present_After2015"), false);
                    copy.name = gift.name;
                }
                UnityEngine.Object.DestroyImmediate(gift.gameObject);
            }
            var bear = new SerializedObject(Find(playerRoot, "playerroom_bear_after_dorm"));
            bear.FindProperty("_rewardItem").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/CFG_Item_PinkBear.asset");
            Set(bear, "_rewardFlag", "pink_bear_collected");
            bear.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(playerRoot, Rooms + "PlayerRoom.prefab");
            PrefabUtility.SaveAsPrefabAsset(storageRoot, Rooms + "StorageRoom.prefab");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(playerRoot);
            PrefabUtility.UnloadPrefabContents(storageRoot);
        }

        foreach (string room in new[] { "ParentRoom", "PlayerRoom", "Study", "StorageRoom" })
        {
            var scene = EditorSceneManager.OpenScene("Assets/SCN_L01_" + room + ".unity");
            foreach (GameObject root in scene.GetRootGameObjects()) Configure(root);
            var worlds = UnityEngine.Object.FindObjectsOfType<WorldInteractable2D>(true);
            if (room == "Study")
                RestrictStages(worlds.First(w => w.ObjectId == "bookshelf_default"),
                    new[] { 0, 1, 3, 5, 6, 7 });
            if (room == "ParentRoom")
            {
                // These scene overrides used to write draft_read (with trailing spaces)
                // merely for looking at clothes, and shadowed the repaired prefab.
                var before = new SerializedObject(worlds.First(w => w.ObjectId == "parentsroom_wardrobe_before_draft"));
                Set(before, "_completedFlag", "");
                Set(before, "_forbiddenFlag", "draft_read");
                before.ApplyModifiedPropertiesWithoutUndo();
            }
            if (room == "PlayerRoom")
                RestrictStages(worlds.First(w => w.ObjectId == "bunk_bed_default"),
                    new[] { 0, 1, 2, 3, 5, 6, 7 });
            if (room == "StorageRoom")
            {
                var fallback = worlds.First(w => w.ObjectId == "storage_box_default");
                var data = new SerializedObject(fallback);
                Set(data, "_forbiddenFlag", "bookmark_collected");
                data.ApplyModifiedPropertiesWithoutUndo();
                var gift = worlds.First(w => w.ObjectId == "playerroom_gift_box_after_2015");
                gift.transform.position = fallback.transform.position;
                var from = fallback.GetComponent<BoxCollider2D>();
                var to = gift.GetComponent<BoxCollider2D>();
                to.size = from.size;
                to.offset = from.offset;
                to.enabled = true;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        GameObject gameRoot = PrefabUtility.LoadPrefabContents(RootPath);
        try
        {
            var data = new SerializedObject(gameRoot.GetComponent<TravelValidationCoordinator>());
            var configs = data.FindProperty("stageConfigurations");
            string[][] flags = {
                new[] { "draft_read", "wardrobe_searched", "key_collected", "drawer_opened", "diary_collected", "old_photo_collected" },
                new[] { "manga_book_collected", "bookmark_collected", "gift_box_after_2015_inspected" },
                new[] { "folder_collected", "bear_after_dorm_inspected", "old_newspaper_collected", "pink_bear_collected", "traditional_books_after_newspaper_after_dorm_inspected" }
            };
            for (int i = 0; i < configs.arraySize; i++)
            {
                var config = configs.GetArrayElementAtIndex(i);
                int stage = config.FindPropertyRelative("stage").intValue;
                int index = stage == 0 ? 0 : stage == 2 ? 1 : stage == 4 ? 2 : -1;
                if (index < 0) continue;
                // The clue flags already include successful item pickups. Do not
                // let the legacy item-only alternative skip reading the date clue.
                config.FindPropertyRelative("checkItemCollection").boolValue = false;
                var array = config.FindPropertyRelative("requiredFlags");
                array.arraySize = flags[index].Length;
                for (int j = 0; j < array.arraySize; j++)
                    array.GetArrayElementAtIndex(j).stringValue = flags[index][j];
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(gameRoot, RootPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(gameRoot); }
        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(returnPath)) EditorSceneManager.OpenScene(returnPath);
        Debug.Log("当下探索链已修复。");
    }

    public static void ApplyBatch() { Apply(); EditorApplication.Exit(0); }

    private static void EditRoom(string name, Action<GameObject> edit)
    {
        string path = Rooms + name + ".prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try { edit(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static WorldInteractable2D Find(GameObject root, string id) =>
        root.GetComponentsInChildren<WorldInteractable2D>(true).FirstOrDefault(w => w.ObjectId == id);

    private static void Configure(GameObject root)
    {
        foreach (var w in root.GetComponentsInChildren<DialogueWorldInteractable2D>(true))
        {
            var data = new SerializedObject(w);
            switch (w.ObjectId)
            {
                case "parentsroom_wardrobe_before_draft":
                    Set(data, "_requiredFlag", ""); Set(data, "_forbiddenFlag", "draft_read"); Set(data, "_completedFlag", ""); break;
                case "parentsroom_wardrobe_after_draft":
                    Set(data, "_requiredFlag", "draft_read"); Set(data, "_forbiddenFlag", "wardrobe_searched"); Set(data, "_completedFlag", "wardrobe_searched"); break;
                case "parentsroom_drawer_locked": Set(data, "_forbiddenFlag", "key_collected"); break;
                case "parentsroom_drawer_unlocked": Set(data, "_completedFlag", "drawer_opened"); break;
                case "study_bookshelf_after_2015": Set(data, "_forbiddenFlag", "study_bookshelf_after_2015_inspected"); break;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            if (w.ObjectId == "parentsroom_wardrobe_after_draft")
            {
                var lines = new SerializedObject(w.GetComponent<Interactable2D>());
                lines.FindProperty("dialogueChoices").GetArrayElementAtIndex(1)
                    .FindPropertyRelative("completion").intValue = (int)DialogueChoiceCompletion.CloseWithoutCompletion;
                lines.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }

    private static void RestrictStages(WorldInteractable2D w, int[] stages)
    {
        var data = new SerializedObject(w);
        var array = data.FindProperty("_availableStages");
        array.arraySize = stages.Length;
        for (int i = 0; i < stages.Length; i++) array.GetArrayElementAtIndex(i).intValue = stages[i];
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Set(SerializedObject data, string field, string value) =>
        data.FindProperty(field).stringValue = value;
    private static void SetLine(SerializedProperty line, string text)
    {
        line.FindPropertyRelative("speakerName").stringValue = "";
        line.FindPropertyRelative("text").stringValue = text;
        line.FindPropertyRelative("portrait").objectReferenceValue = null;
        line.FindPropertyRelative("presentationEventIdAfter").stringValue = "";
    }
}
#endif
