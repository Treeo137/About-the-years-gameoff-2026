#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class StoryInteractionQuickSetupWindow : EditorWindow
{
    private enum SetupMode
    {
        Investigation,
        DirectPickup,
        PickupAfterInvestigation
    }

    private SetupMode mode;
    // 当前 PlayerInteractor2D 的 LayerMask 为 Default（bit 0）。
    private string interactionLayer = "Default";
    private string objectIdPrefix = string.Empty;
    private string generatedJson = string.Empty;
    private Vector2 scroll;

    [MenuItem("Tools/Story Importer/Quick Setup Selected Objects")]
    public static void Open()
    {
        GetWindow<StoryInteractionQuickSetupWindow>(
            "Story Interaction Setup"
        );
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField(
            "Quick Setup Selected Scene Objects",
            EditorStyles.boldLabel
        );
        EditorGUILayout.HelpBox(
            "Only selected scene objects are changed. Uses Undo and does " +
            "not save scenes. Item, dialogue, stages and Flags remain for " +
            "manual configuration or Story Importer JSON.",
            MessageType.Info
        );

        mode = (SetupMode)EditorGUILayout.EnumPopup("Interaction Type", mode);
        interactionLayer = EditorGUILayout.TextField(
            "Interaction Layer",
            interactionLayer
        );
        objectIdPrefix = EditorGUILayout.TextField(
            "Object ID Prefix (Optional)",
            objectIdPrefix
        );

        EditorGUILayout.LabelField(
            "Selected Objects",
            Selection.gameObjects.Length.ToString()
        );

        using (new EditorGUI.DisabledScope(Selection.gameObjects.Length == 0))
        {
            if (GUILayout.Button("Configure Selected Objects"))
            {
                ConfigureSelected();
            }

            if (GUILayout.Button("Generate JSON Record Template"))
            {
                generatedJson = GenerateTemplate();
            }
        }

        using (new EditorGUI.DisabledScope(
                   string.IsNullOrWhiteSpace(generatedJson)))
        {
            if (GUILayout.Button("Copy JSON to Clipboard"))
            {
                EditorGUIUtility.systemCopyBuffer = generatedJson;
            }

            if (GUILayout.Button("Save JSON Template As..."))
            {
                SaveTemplate();
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Generated JSON", EditorStyles.boldLabel);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.TextArea(
            generatedJson,
            GUILayout.ExpandHeight(true),
            GUILayout.MinHeight(180f)
        );
        EditorGUILayout.EndScrollView();
    }

    private void ConfigureSelected()
    {
        int layer = LayerMask.NameToLayer(interactionLayer);

        if (layer < 0)
        {
            EditorUtility.DisplayDialog(
                "Invalid Interaction Layer",
                "Layer does not exist: " + interactionLayer,
                "OK"
            );
            return;
        }

        GameObject[] targets = Selection.gameObjects
            .Where(IsEditableSceneObject)
            .OrderBy(GetHierarchyPath)
            .ToArray();

        if (targets.Length == 0)
        {
            EditorUtility.DisplayDialog(
                "No Scene Objects",
                "Select one or more editable GameObjects in loaded scenes.",
                "OK"
            );
            return;
        }

        int undoGroup = Undo.GetCurrentGroup();
        Undo.SetCurrentGroupName("Quick Setup Story Interactions");
        var reservedIds = CollectExistingObjectIds(targets);

        foreach (GameObject target in targets)
        {
            Undo.RecordObject(target, "Set Interaction Layer");
            target.layer = layer;

            EnsureTrigger(target);
            WorldInteractable2D worldInteraction = ConfigureMode(target);
            AssignUniqueObjectId(target, worldInteraction, reservedIds);
            EditorUtility.SetDirty(target);
        }

        Undo.CollapseUndoOperations(undoGroup);
        generatedJson = GenerateTemplate();
    }

    private WorldInteractable2D ConfigureMode(GameObject target)
    {
        if (mode == SetupMode.Investigation)
        {
            EnsureComponent<Interactable2D>(target);
            return EnsureComponent<DialogueWorldInteractable2D>(target);
        }

        StoryPickup2D pickup = EnsureComponent<StoryPickup2D>(target);
        Undo.RecordObject(pickup, "Configure Story Pickup");
        var serialized = new SerializedObject(pickup);
        SerializedProperty pickupMode = serialized.FindProperty("pickupMode");
        SerializedProperty inspection =
            serialized.FindProperty("inspectionDialogue");

        if (mode == SetupMode.PickupAfterInvestigation)
        {
            Interactable2D dialogue = EnsureComponent<Interactable2D>(target);
            pickupMode.enumValueIndex =
                (int)StoryPickupMode.AfterInspectionDialogue;
            inspection.objectReferenceValue = dialogue;
        }
        else
        {
            pickupMode.enumValueIndex = (int)StoryPickupMode.Direct;
            inspection.objectReferenceValue = null;
        }

        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(pickup);
        return pickup;
    }

    private static T EnsureComponent<T>(GameObject target)
        where T : Component
    {
        T existing = target.GetComponent<T>();
        return existing != null ? existing : Undo.AddComponent<T>(target);
    }

    private static void EnsureTrigger(GameObject target)
    {
        if (target.GetComponents<Collider2D>().Any(collider => collider.isTrigger))
        {
            return;
        }

        BoxCollider2D trigger = Undo.AddComponent<BoxCollider2D>(target);
        trigger.isTrigger = true;
    }

    private void AssignUniqueObjectId(
        GameObject target,
        WorldInteractable2D interaction,
        HashSet<string> reservedIds)
    {
        var serialized = new SerializedObject(interaction);
        Undo.RecordObject(interaction, "Assign Story Object ID");
        SerializedProperty property = serialized.FindProperty("objectId");
        string existing = property.stringValue;

        if (!string.IsNullOrWhiteSpace(existing) &&
            !reservedIds.Contains(existing))
        {
            reservedIds.Add(existing);
            return;
        }

        string prefix = string.IsNullOrWhiteSpace(objectIdPrefix)
            ? target.scene.name
            : objectIdPrefix;
        string baseId = SanitizeId(prefix + "_" + GetHierarchyPath(target));
        string candidate = baseId;
        int suffix = 2;

        while (reservedIds.Contains(candidate))
        {
            candidate = baseId + "_" + suffix;
            suffix++;
        }

        property.stringValue = candidate;
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(interaction);
        reservedIds.Add(candidate);
    }

    private static HashSet<string> CollectExistingObjectIds(
        GameObject[] selectedTargets)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        var selected = new HashSet<GameObject>(selectedTargets);

        foreach (WorldInteractable2D interaction in
                 Resources.FindObjectsOfTypeAll<WorldInteractable2D>())
        {
            if (selected.Contains(interaction.gameObject) ||
                !interaction.gameObject.scene.IsValid() ||
                string.IsNullOrWhiteSpace(interaction.ObjectId))
            {
                continue;
            }

            result.Add(interaction.ObjectId);
        }

        return result;
    }

    private string GenerateTemplate()
    {
        GameObject[] targets = Selection.gameObjects
            .Where(IsEditableSceneObject)
            .OrderBy(target => target.scene.path)
            .ThenBy(GetHierarchyPath)
            .ToArray();

        StorySceneImport[] scenes = targets
            .GroupBy(target => target.scene.path)
            .Select(group => new StorySceneImport
            {
                scenePath = group.Key,
                interactions = group.Select(CreateInteractionRecord).ToArray()
            })
            .ToArray();

        return JsonUtility.ToJson(
            new StoryImportDocument
            {
                version = 1,
                items = null,
                scenes = scenes
            },
            true
        );
    }

    private static StoryInteractionImport CreateInteractionRecord(
        GameObject target)
    {
        StoryPickup2D pickup = target.GetComponent<StoryPickup2D>();
        DialogueWorldInteractable2D investigation =
            target.GetComponent<DialogueWorldInteractable2D>();
        WorldInteractable2D world = pickup != null
            ? pickup
            : (WorldInteractable2D)investigation;

        var result = new StoryInteractionImport
        {
            objectId = world != null ? world.ObjectId : null,
            hierarchyPath = GetHierarchyPath(target),
            componentType = pickup != null
                ? "StoryPickup2D"
                : "DialogueWorldInteractable2D"
        };

        if (investigation != null && pickup == null)
        {
            var serialized = new SerializedObject(investigation);
            result.availableStages = ExportStages(
                serialized.FindProperty("_availableStages")
            );
            result.requiredFlag = serialized
                .FindProperty("_requiredFlag").stringValue;
            result.completedFlag = serialized
                .FindProperty("_completedFlag").stringValue;
        }

        if (pickup != null)
        {
            var serialized = new SerializedObject(pickup);
            StoryPickupMode pickupMode = (StoryPickupMode)serialized
                .FindProperty("pickupMode").enumValueIndex;
            ItemData item = serialized.FindProperty("item")
                .objectReferenceValue as ItemData;
            result.pickup = new StoryPickupImport
            {
                itemId = item != null ? item.itemId : null,
                mode = pickupMode.ToString(),
                directPrompt = serialized
                    .FindProperty("directPrompt").stringValue,
                inspectionPrompt = serialized
                    .FindProperty("inspectionPrompt").stringValue,
                visibleStages = ExportStages(
                    serialized.FindProperty("visibleStages")
                ),
                visibilityRequiredFlag = serialized
                    .FindProperty("visibilityRequiredFlag").stringValue,
                pickupStages = ExportStages(
                    serialized.FindProperty("pickupStages")
                ),
                pickupRequiredFlag = serialized
                    .FindProperty("pickupRequiredFlag").stringValue,
                completedFlag = serialized
                    .FindProperty("completedFlag").stringValue
            };
        }

        return result;
    }

    private static string[] ExportStages(SerializedProperty stages)
    {
        var result = new string[stages.arraySize];

        for (int index = 0; index < stages.arraySize; index++)
        {
            result[index] = ((StoryStage)stages
                .GetArrayElementAtIndex(index).enumValueIndex).ToString();
        }

        return result;
    }

    private void SaveTemplate()
    {
        string path = EditorUtility.SaveFilePanel(
            "Save Story Interaction Template",
            Application.dataPath,
            "StoryInteractionTemplate.json",
            "json"
        );

        if (!string.IsNullOrWhiteSpace(path))
        {
            File.WriteAllText(
                path,
                generatedJson,
                new UTF8Encoding(false)
            );
        }
    }

    private static bool IsEditableSceneObject(GameObject target)
    {
        return target != null &&
               target.scene.IsValid() &&
               !EditorUtility.IsPersistent(target);
    }

    private static string GetHierarchyPath(GameObject target)
    {
        var names = new Stack<string>();
        Transform current = target.transform;

        while (current != null)
        {
            names.Push(current.name);
            current = current.parent;
        }

        return string.Join("/", names.ToArray());
    }

    private static string SanitizeId(string value)
    {
        var builder = new StringBuilder(value.Length);
        bool previousUnderscore = false;

        foreach (char character in value.ToLowerInvariant())
        {
            bool valid = char.IsLetterOrDigit(character);
            char output = valid ? character : '_';

            if (output == '_' && previousUnderscore)
            {
                continue;
            }

            builder.Append(output);
            previousUnderscore = output == '_';
        }

        return builder.ToString().Trim('_');
    }
}
#endif
