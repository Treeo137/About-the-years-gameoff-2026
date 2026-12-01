#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StoryResourceFinalizer
{
    private const string ScenePath = "Assets/StoryWorkspace/Scenes/WORK_StoryProduction.unity";
    private const string ObjectPlanPath = "Assets/StoryWorkspace/Data/STORY_RESOURCE_FINALIZATION_OBJECTS.json";
    private const string StoryDataPath = "Assets/StoryWorkspace/Data/STORY_RESOURCE_FINALIZATION_DIALOGUE.json";
    private const string RoomPrefabFolder = "Assets/Prefabs/StoryRooms";

    [Serializable] private sealed class Plan { public Entry[] entries; }
    [Serializable] private sealed class Entry
    {
        public string room;
        public string stage;
        public string name;
        public string objectId;
        public string kind;
        public bool disableCollider;
    }

    private static readonly string[] RoomNames =
    {
        "Story_PlayerRoom", "Story_ParentsRoom", "Story_LivingRoom", "Story_Bathroom",
        "Story_Corridor", "Story_StorageRoom", "Story_Study", "Story_Dorm"
    };

    [MenuItem("Tools/Story Production/Validate Resource Finalization")]
    public static void ValidateMenu() => Run(false, false);

    [MenuItem("Tools/Story Production/Apply Resource Finalization")]
    public static void ApplyMenu() => Run(true, true);

    public static void ApplyBatchMode()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid()) throw new InvalidOperationException("无法打开剧情工作场景。");
        Run(true, true);
    }

    private static void Run(bool apply, bool packageRooms)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("剧情资源收尾工具禁止在 Play Mode 中执行。");

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            throw new InvalidOperationException("目标场景必须是：" + ScenePath);

        Plan plan = JsonUtility.FromJson<Plan>(File.ReadAllText(ObjectPlanPath));
        StoryImportDocument document = StoryImporterCore.Parse(File.ReadAllText(StoryDataPath));
        if (plan?.entries == null || document == null)
            throw new InvalidOperationException("剧情资源收尾数据无法解析。");
        NormalizeOptionalReferences(document);

        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        CollectExisting(scene, names, ids);

        int createCount = 0;
        int skipCount = 0;
        foreach (Entry entry in plan.entries)
        {
            if (names.Contains(entry.name) || ids.Contains(entry.objectId))
            {
                Debug.Log("[Finalization] 保留已有对象，跳过：" + entry.name);
                skipCount++;
                continue;
            }

            Transform parent = FindPath(entry.room + "/" + entry.stage);
            string prefabPath = PrefabPath(entry.kind);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (parent == null || prefab == null)
                throw new InvalidOperationException("缺少层级或 Prefab：" + entry.room + "/" + entry.stage + " | " + prefabPath);

            Debug.Log("[Finalization] 将创建：" + entry.room + "/" + entry.stage + "/" + entry.name);
            createCount++;
            if (!apply) continue;

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            Undo.RegisterCreatedObjectUndo(instance, "Create Story Finalization Object");
            instance.name = entry.name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = Vector3.zero;

            WorldInteractable2D world = instance.GetComponent<WorldInteractable2D>();
            SerializedObject serialized = new SerializedObject(world);
            serialized.FindProperty("objectId").stringValue = entry.objectId;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            BoxCollider2D collider = instance.GetComponent<BoxCollider2D>();
            if (collider != null)
            {
                collider.isTrigger = true;
                collider.enabled = !entry.disableCollider;
            }
            SpriteRenderer renderer = instance.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.sprite = null;

            names.Add(entry.name);
            ids.Add(entry.objectId);
        }

        if (!apply)
        {
            StoryImportReport previewOnly = StoryImporterCore.Preview(document, StoryImportScope.Items);
            if (previewOnly.HasErrors)
                throw new InvalidOperationException("剧情资源收尾校验失败：\n" + previewOnly);
            Debug.Log("[Finalization Preview] 新增 " + createCount + "，保留 " + skipCount + "。\n" + previewOnly);
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        StoryImportReport preview = StoryImporterCore.Preview(document, StoryImportScope.AllP0);
        if (preview.HasErrors)
            throw new InvalidOperationException("剧情资源收尾校验失败：\n" + preview);
        StoryImportReport import = StoryImporterCore.Import(document, StoryImportScope.AllP0);
        if (import.HasErrors)
            throw new InvalidOperationException("剧情资源收尾导入失败：\n" + import);

        DisablePlaceholderColliders(plan);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        if (packageRooms) PackageRooms();

        CollectExisting(scene, new HashSet<string>(), ids = new HashSet<string>(StringComparer.Ordinal));
        Debug.Log("[Finalization Apply] 新增 " + createCount + "，保留 " + skipCount +
                  "，当前 Object ID " + ids.Count + "。\n" + import);
    }

    private static void PackageRooms()
    {
        EnsureFolder("Assets/Prefabs", "StoryRooms");
        foreach (string roomName in RoomNames)
        {
            GameObject room = GameObject.Find(roomName);
            if (room == null) throw new InvalidOperationException("缺少房间根对象：" + roomName);
            string prefabName = "PF_" + roomName + ".prefab";
            string path = RoomPrefabFolder + "/" + prefabName;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                if (PrefabUtility.GetOutermostPrefabInstanceRoot(room) != room)
                    throw new InvalidOperationException(
                        "已有房间资源不是对应 Prefab 实例，拒绝覆盖：" + path);
                PrefabUtility.ApplyPrefabInstance(room, InteractionMode.UserAction);
                continue;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAssetAndConnect(
                room, path, InteractionMode.UserAction, out bool success);
            if (!success || prefab == null)
                throw new InvalidOperationException("房间 Prefab 创建失败：" + path);
        }
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    private static void DisablePlaceholderColliders(Plan plan)
    {
        foreach (Entry entry in plan.entries)
        {
            if (!entry.disableCollider) continue;
            Transform node = FindPath(entry.room + "/" + entry.stage + "/" + entry.name);
            BoxCollider2D collider = node != null ? node.GetComponent<BoxCollider2D>() : null;
            if (collider != null) collider.enabled = false;
        }
    }

    private static void CollectExisting(Scene scene, HashSet<string> names, HashSet<string> ids)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
        {
            names.Add(node.name);
            WorldInteractable2D world = node.GetComponent<WorldInteractable2D>();
            if (world == null) continue;
            SerializedProperty id = new SerializedObject(world).FindProperty("objectId");
            if (id != null && !string.IsNullOrWhiteSpace(id.stringValue) && !ids.Add(id.stringValue))
                throw new InvalidOperationException("发现重复 Object ID：" + id.stringValue);
        }
    }

    private static Transform FindPath(string path)
    {
        string[] parts = path.Split('/');
        GameObject root = GameObject.Find(parts[0]);
        if (root == null) return null;
        Transform current = root.transform;
        for (int i = 1; i < parts.Length && current != null; i++) current = current.Find(parts[i]);
        return current;
    }

    private static string PrefabPath(string kind)
    {
        if (kind == "inspectionPickup") return "Assets/Prefabs/StoryInteractions/PF_InspectionPickup.prefab";
        if (kind == "directPickup") return "Assets/Prefabs/StoryInteractions/PF_DirectPickup.prefab";
        return "Assets/Prefabs/StoryInteractions/PF_Investigation.prefab";
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }

    private static void NormalizeOptionalReferences(StoryImportDocument document)
    {
        if (document.items != null)
        {
            foreach (StoryItemImport item in document.items)
                if (item?.icon != null && string.IsNullOrWhiteSpace(item.icon.assetPath)) item.icon = null;
        }

        if (document.scenes == null) return;
        foreach (StorySceneImport scene in document.scenes)
        foreach (StoryInteractionImport interaction in scene?.interactions ?? Array.Empty<StoryInteractionImport>())
        {
            if (interaction.pickup != null && string.IsNullOrWhiteSpace(interaction.pickup.itemId))
                interaction.pickup = null;
            NormalizeLines(interaction.dialogueEntries);
            if (interaction.dialogueChoices == null) continue;
            foreach (StoryDialogueChoiceImport choice in interaction.dialogueChoices)
                NormalizeLines(choice?.followUpLines);
        }
    }

    private static void NormalizeLines(StoryDialogueLineImport[] lines)
    {
        if (lines == null) return;
        foreach (StoryDialogueLineImport line in lines)
            if (line?.portrait != null && string.IsNullOrWhiteSpace(line.portrait.assetPath)) line.portrait = null;
    }
}
#endif
