#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StoryProductionBatchImporter
{
    private const string ScenePath = "Assets/StoryWorkspace/Scenes/WORK_StoryProduction.unity";
    private const string ObjectPlanPath = "Assets/StoryWorkspace/Data/STORY_PRODUCTION_OBJECTS.json";
    private const string StoryDataPath = "Assets/StoryWorkspace/Data/STORY_PRODUCTION_DIALOGUE.json";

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

    [MenuItem("Tools/Story Production/Validate Batch")]
    public static void ValidateBatch()
    {
        Run(false);
    }

    [MenuItem("Tools/Story Production/Apply Batch")]
    public static void ApplyBatch()
    {
        Run(true);
    }

    public static void ApplyBatchMode()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
            throw new InvalidOperationException("无法打开剧情工作场景。");
        Run(true);
    }

    private static void Run(bool apply)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Story Production 批量工具禁止在 Play Mode 中执行。");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            Debug.LogError("请先打开剧情工作场景：" + ScenePath);
            return;
        }

        Plan plan = LoadPlan();
        if (plan == null || plan.entries == null)
        {
            return;
        }

        var existingNames = new HashSet<string>(StringComparer.Ordinal);
        var existingIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform node in root.GetComponentsInChildren<Transform>(true))
            {
                existingNames.Add(node.name);
                WorldInteractable2D world = node.GetComponent<WorldInteractable2D>();
                if (world == null) continue;
                SerializedProperty id = new SerializedObject(world).FindProperty("objectId");
                if (id != null && !string.IsNullOrWhiteSpace(id.stringValue))
                    existingIds.Add(id.stringValue);
            }
        }

        int createCount = 0;
        int skipCount = 0;
        foreach (Entry entry in plan.entries)
        {
            if (!ValidateEntry(entry, existingNames, existingIds))
            {
                skipCount++;
                continue;
            }

            Transform parent = FindPath(entry.room + "/" + entry.stage);
            if (parent == null)
            {
                Debug.LogError("缺少剧情层级：" + entry.room + "/" + entry.stage);
                continue;
            }

            if (!apply)
            {
                GameObject previewPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(entry.kind));
                if (previewPrefab == null)
                {
                    Debug.LogError("缺少交互 Prefab：" + PrefabPath(entry.kind));
                    continue;
                }
                Debug.Log("[Preview] 将创建：" + entry.room + "/" + entry.stage + "/" + entry.name);
                createCount++;
                continue;
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(entry.kind));
            if (prefab == null)
            {
                Debug.LogError("缺少交互 Prefab：" + PrefabPath(entry.kind));
                continue;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            Undo.RegisterCreatedObjectUndo(instance, "Create Story Production Object");
            instance.name = entry.name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = Vector3.zero;

            WorldInteractable2D world = instance.GetComponent<WorldInteractable2D>();
            if (world != null)
            {
                var serialized = new SerializedObject(world);
                SerializedProperty id = serialized.FindProperty("objectId");
                if (id != null) id.stringValue = entry.objectId;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            BoxCollider2D collider = instance.GetComponent<BoxCollider2D>();
            if (collider != null)
            {
                collider.isTrigger = true;
                collider.enabled = !entry.disableCollider;
            }

            SpriteRenderer renderer = instance.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.sprite = null;

            existingNames.Add(entry.name);
            existingIds.Add(entry.objectId);
            createCount++;
        }

        if (!apply)
        {
            StoryImportDocument document = ParseStoryDocument(File.ReadAllText(StoryDataPath));
            if (document == null)
            {
                Debug.LogError("剧情 JSON 无法解析。");
                return;
            }
            if (createCount == 0)
            {
                StoryImportReport report = StoryImporterCore.Preview(document, StoryImportScope.AllP0);
                Debug.Log("Story Production Preview：待创建对象已存在，执行完整数据校验。\n" + report);
            }
            else
            {
                Debug.Log("Story Production Preview：将新增 " + createCount + "，保留已有 " + skipCount +
                          "。预览不会修改场景；对象骨架创建后执行完整数据校验。");
            }
            return;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
        {
            Debug.LogError("剧情对象骨架保存失败，已停止数据导入。");
            return;
        }
        string storyJson = File.ReadAllText(StoryDataPath);
        StoryImportDocument storyDocument = ParseStoryDocument(storyJson);
        StoryImportReport previewReport = StoryImporterCore.Preview(
            storyDocument, StoryImportScope.AllP0);
        if (previewReport.HasErrors)
        {
            Debug.LogError("Story Production 数据校验失败，未写入对话和 ItemData。\n" + previewReport);
            return;
        }
        StoryImportReport importReport = StoryImporterCore.Import(
            storyDocument, StoryImportScope.AllP0);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Story Production Apply：新增 " + createCount + "，跳过 " + skipCount + "\n" + importReport);
    }

    private static Plan LoadPlan()
    {
        if (!File.Exists(ObjectPlanPath) || !File.Exists(StoryDataPath))
        {
            Debug.LogError("缺少 Story Production 批次 JSON。");
            return null;
        }
        return JsonUtility.FromJson<Plan>(File.ReadAllText(ObjectPlanPath));
    }

    private static StoryImportDocument ParseStoryDocument(string json)
    {
        StoryImportDocument document = StoryImporterCore.Parse(json);
        if (document == null) return null;

        if (document.items != null)
        {
            foreach (StoryItemImport item in document.items)
            {
                if (item != null && item.icon != null &&
                    string.IsNullOrWhiteSpace(item.icon.assetPath))
                    item.icon = null;
            }
        }

        if (document.scenes == null) return document;
        foreach (StorySceneImport scene in document.scenes)
        {
            if (scene?.interactions == null) continue;
            foreach (StoryInteractionImport interaction in scene.interactions)
            {
                if (interaction == null) continue;
                if (interaction.pickup != null &&
                    string.IsNullOrWhiteSpace(interaction.pickup.itemId))
                    interaction.pickup = null;
                NormalizeLines(interaction.dialogueEntries);
                if (interaction.dialogueChoices == null) continue;
                foreach (StoryDialogueChoiceImport choice in interaction.dialogueChoices)
                    NormalizeLines(choice?.followUpLines);
            }
        }
        return document;
    }

    private static void NormalizeLines(StoryDialogueLineImport[] lines)
    {
        if (lines == null) return;
        foreach (StoryDialogueLineImport line in lines)
        {
            if (line != null && line.portrait != null &&
                string.IsNullOrWhiteSpace(line.portrait.assetPath))
                line.portrait = null;
        }
    }

    private static bool ValidateEntry(Entry entry, HashSet<string> names, HashSet<string> ids)
    {
        if (entry == null || string.IsNullOrWhiteSpace(entry.name) ||
            string.IsNullOrWhiteSpace(entry.objectId))
        {
            Debug.LogError("批次条目缺少 name 或 objectId。");
            return false;
        }
        if (names.Contains(entry.name))
        {
            Debug.Log("保留已有剧情对象，跳过：" + entry.name);
            return false;
        }
        if (ids.Contains(entry.objectId))
        {
            Debug.LogError("Object ID 重复，跳过：" + entry.objectId);
            return false;
        }
        return true;
    }

    private static Transform FindPath(string path)
    {
        string[] parts = path.Split('/');
        GameObject root = GameObject.Find(parts[0]);
        if (root == null) return null;
        Transform current = root.transform;
        for (int i = 1; i < parts.Length; i++)
        {
            current = current.Find(parts[i]);
            if (current == null) return null;
        }
        return current;
    }

    private static string PrefabPath(string kind)
    {
        switch (kind)
        {
            case "directPickup": return "Assets/Prefabs/StoryInteractions/PF_DirectPickup.prefab";
            case "inspectionPickup": return "Assets/Prefabs/StoryInteractions/PF_InspectionPickup.prefab";
            default: return "Assets/Prefabs/StoryInteractions/PF_Investigation.prefab";
        }
    }
}
#endif
