#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StoryImporterCore
{
    public const string DefaultItemFolder = "Assets/Items";

    public static StoryImportDocument Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        return JsonUtility.FromJson<StoryImportDocument>(json);
    }

    public static StoryImportReport Preview(
        StoryImportDocument document,
        StoryImportScope scope)
    {
        var report = new StoryImportReport();

        if (!ValidateDocument(document, scope, report))
        {
            return report;
        }

        report.Add(
            StoryImportSeverity.Info,
            "Dry run only: no assets or scenes were modified."
        );
        return report;
    }

    public static StoryImportReport Import(
        StoryImportDocument document,
        StoryImportScope scope)
    {
        var report = new StoryImportReport();

        if (!ValidateDocument(document, scope, report))
        {
            report.Add(
                StoryImportSeverity.Error,
                "Import blocked because validation failed."
            );
            return report;
        }

        try
        {
            Dictionary<string, ItemData> items = LoadItemMap(report);

            if ((scope & StoryImportScope.Items) != 0)
            {
                ApplyItems(document.items, items, report);
            }

            if ((scope & (StoryImportScope.Dialogues |
                          StoryImportScope.Pickups)) != 0)
            {
                ApplyScenes(document.scenes, scope, items, report);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            report.Add(StoryImportSeverity.Info, "Import completed.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            report.Add(
                StoryImportSeverity.Error,
                "Import failed: " + exception.Message +
                ". Use Undo for loaded objects and Git for saved assets/scenes."
            );
        }

        return report;
    }

    public static string ExportScene(string scenePath)
    {
        if (!IsSceneAsset(scenePath))
        {
            throw new InvalidOperationException(
                "Scene path is not a valid Scene asset: " + scenePath
            );
        }

        StorySceneImport sceneImport = null;

        WithScene(scenePath, scene =>
        {
            var interactions = new List<StoryInteractionImport>();

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform transform in
                         root.GetComponentsInChildren<Transform>(true))
                {
                    Interactable2D dialogue =
                        transform.GetComponent<Interactable2D>();
                    StoryPickup2D pickup =
                        transform.GetComponent<StoryPickup2D>();
                    DialogueWorldInteractable2D worldDialogue =
                        transform.GetComponent<DialogueWorldInteractable2D>();

                    if (dialogue == null && pickup == null)
                    {
                        continue;
                    }

                    interactions.Add(ExportInteraction(
                        transform.gameObject,
                        dialogue,
                        pickup,
                        worldDialogue
                    ));
                }
            }

            sceneImport = new StorySceneImport
            {
                scenePath = scenePath,
                interactions = interactions.ToArray()
            };
        });

        var referencedIds = new HashSet<string>();

        if (sceneImport != null && sceneImport.interactions != null)
        {
            foreach (StoryInteractionImport interaction
                     in sceneImport.interactions)
            {
                if (interaction.pickup != null &&
                    !string.IsNullOrWhiteSpace(interaction.pickup.itemId))
                {
                    referencedIds.Add(interaction.pickup.itemId);
                }
            }
        }

        Dictionary<string, ItemData> itemMap =
            LoadItemMap(new StoryImportReport());
        var items = new List<StoryItemImport>();

        foreach (string itemId in referencedIds)
        {
            if (itemMap.TryGetValue(itemId, out ItemData item))
            {
                items.Add(ExportItem(item));
            }
        }

        var document = new StoryImportDocument
        {
            version = 1,
            items = items.ToArray(),
            scenes = new[] { sceneImport }
        };

        return JsonUtility.ToJson(document, true);
    }

    public static string CreateTemplateJson()
    {
        var document = new StoryImportDocument
        {
            version = 1,
            items = new[]
            {
                new StoryItemImport
                {
                    itemId = "old_photo",
                    assetPath = "Assets/Items/CFG_Item_OldPhoto.asset",
                    displayName = "旧照片",
                    description = "一张有些泛黄的照片。",
                    category = "Relic",
                    icon = null,
                    setIsCalendarRelic = true,
                    isCalendarRelic = true,
                    setTargetYear = true,
                    targetYear = 2001,
                    setTargetMonth = true,
                    targetMonth = 3,
                    setTargetDay = true,
                    targetDay = 5
                }
            },
            scenes = new[]
            {
                new StorySceneImport
                {
                    scenePath = "Assets/SCN_L01_LivingRoom.unity",
                    interactions = new[]
                    {
                        new StoryInteractionImport
                        {
                            objectId = "livingroom_old_photo",
                            hierarchyPath = "INT_LivingRoom_Photo",
                            componentType = "StoryPickup2D",
                            displayName = "旧照片",
                            dialogueEntries = new[]
                            {
                                new StoryDialogueLineImport
                                {
                                    speakerName = "旧照片",
                                    text = "一张有些泛黄的照片。",
                                    portrait = null
                                },
                                new StoryDialogueLineImport
                                {
                                    speakerName = "",
                                    text = "先把它带在身上吧。",
                                    portrait = null
                                }
                            },
                            dialogueChoices = new[]
                            {
                                new StoryDialogueChoiceImport
                                {
                                    text = "带走",
                                    followUpLines = new[]
                                    {
                                        new StoryDialogueLineImport
                                        {
                                            speakerName = "",
                                            text = "你收起了旧照片。"
                                        }
                                    }
                                }
                            },
                            pickup = new StoryPickupImport
                            {
                                itemId = "old_photo",
                                mode = "AfterInspectionDialogue",
                                directPrompt = "Enter 获取",
                                inspectionPrompt = "Enter 调查",
                                visibleStages = new[]
                                {
                                    "HomePresentInitial"
                                },
                                visibilityRequiredFlag = "",
                                pickupStages = new[]
                                {
                                    "HomePresentInitial"
                                },
                                pickupRequiredFlag = "",
                                completedFlag = "old_photo_collected"
                            }
                        }
                    }
                }
            }
        };

        return JsonUtility.ToJson(document, true);
    }

    private static bool ValidateDocument(
        StoryImportDocument document,
        StoryImportScope scope,
        StoryImportReport report)
    {
        if (document == null)
        {
            report.Add(StoryImportSeverity.Error, "JSON is empty or invalid.");
            return false;
        }

        if (document.version != 1)
        {
            report.Add(
                StoryImportSeverity.Error,
                "Unsupported document version: " + document.version
            );
        }

        if (scope == StoryImportScope.None)
        {
            report.Add(StoryImportSeverity.Error, "Import scope is empty.");
        }

        Dictionary<string, ItemData> existingItems = LoadItemMap(report);
        var plannedItems = new HashSet<string>(existingItems.Keys);
        var inputIds = new HashSet<string>();

        if ((scope & StoryImportScope.Items) != 0 &&
            document.items != null)
        {
            foreach (StoryItemImport item in document.items)
            {
                ValidateItem(item, inputIds, plannedItems, existingItems, report);
            }
        }

        if ((scope & (StoryImportScope.Dialogues |
                      StoryImportScope.Pickups)) != 0 &&
            document.scenes != null)
        {
            var scenePaths = new HashSet<string>();

            foreach (StorySceneImport scene in document.scenes)
            {
                ValidateScene(
                    scene,
                    scope,
                    plannedItems,
                    scenePaths,
                    report
                );
            }
        }

        return !report.HasErrors;
    }

    private static void ValidateItem(
        StoryItemImport item,
        HashSet<string> inputIds,
        HashSet<string> plannedItems,
        Dictionary<string, ItemData> existingItems,
        StoryImportReport report)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.itemId))
        {
            report.Add(StoryImportSeverity.Error, "Item ID is required.");
            return;
        }

        if (!inputIds.Add(item.itemId))
        {
            report.Add(
                StoryImportSeverity.Error,
                "Duplicate item ID in JSON: " + item.itemId
            );
            return;
        }

        plannedItems.Add(item.itemId);

        if (!string.IsNullOrWhiteSpace(item.assetPath) &&
            (!item.assetPath.StartsWith("Assets/") ||
             !item.assetPath.EndsWith(".asset")))
        {
            report.Add(
                StoryImportSeverity.Error,
                "Invalid ItemData assetPath for " + item.itemId
            );
        }

        if (!string.IsNullOrWhiteSpace(item.category) &&
            !Enum.TryParse(item.category, true, out ItemCategory _))
        {
            report.Add(
                StoryImportSeverity.Error,
                "Invalid ItemCategory for " + item.itemId +
                ": " + item.category
            );
        }

        if (item.setTargetMonth &&
            (item.targetMonth < 1 || item.targetMonth > 12))
        {
            report.Add(
                StoryImportSeverity.Error,
                "targetMonth must be 1-12 for " + item.itemId
            );
        }

        if (item.setTargetDay &&
            (item.targetDay < 1 || item.targetDay > 31))
        {
            report.Add(
                StoryImportSeverity.Error,
                "targetDay must be 1-31 for " + item.itemId
            );
        }

        ValidateSprite(item.icon, "item " + item.itemId + " icon", report);

        if (existingItems.TryGetValue(item.itemId, out ItemData existingItem))
        {
            string existingPath = AssetDatabase.GetAssetPath(existingItem);

            if (!string.IsNullOrWhiteSpace(item.assetPath) &&
                item.assetPath != existingPath)
            {
                report.Add(
                    StoryImportSeverity.Warning,
                    "Item " + item.itemId + " already exists at " +
                    existingPath + "; supplied assetPath is ignored to preserve GUID."
                );
            }

            report.AssetUpdateCount++;
            report.Add(
                StoryImportSeverity.Info,
                "Will update ItemData: " + item.itemId
            );
        }
        else
        {
            string createPath = string.IsNullOrWhiteSpace(item.assetPath)
                ? DefaultItemFolder + "/CFG_Item_" +
                  SanitizeFileName(item.itemId) + ".asset"
                : item.assetPath;

            if (AssetDatabase.LoadMainAssetAtPath(createPath) != null)
            {
                report.Add(
                    StoryImportSeverity.Error,
                    "Cannot create ItemData " + item.itemId +
                    ": asset path is already occupied: " + createPath
                );
            }

            report.AssetCreateCount++;
            report.Add(
                StoryImportSeverity.Info,
                "Will create ItemData: " + item.itemId
            );
        }
    }

    private static void ValidateScene(
        StorySceneImport sceneImport,
        StoryImportScope scope,
        HashSet<string> plannedItems,
        HashSet<string> scenePaths,
        StoryImportReport report)
    {
        if (sceneImport == null || !IsSceneAsset(sceneImport.scenePath))
        {
            report.Add(
                StoryImportSeverity.Error,
                "Invalid scenePath: " + (sceneImport?.scenePath ?? "<null>")
            );
            return;
        }

        if (!scenePaths.Add(sceneImport.scenePath))
        {
            report.Add(
                StoryImportSeverity.Error,
                "Scene appears more than once in JSON: " + sceneImport.scenePath
            );
            return;
        }

        report.SceneCount++;

        if (IsLoadedSceneDirty(sceneImport.scenePath))
        {
            report.Add(
                StoryImportSeverity.Error,
                "Scene has unsaved changes and cannot be imported safely: " +
                sceneImport.scenePath
            );
            return;
        }

        WithScene(sceneImport.scenePath, scene =>
        {
            var recordIds = new HashSet<string>();

            if (sceneImport.interactions == null)
            {
                return;
            }

            foreach (StoryInteractionImport interaction
                     in sceneImport.interactions)
            {
                ValidateInteraction(
                    scene,
                    sceneImport.scenePath,
                    interaction,
                    scope,
                    plannedItems,
                    recordIds,
                    report
                );
            }
        });
    }

    private static void ValidateInteraction(
        Scene scene,
        string scenePath,
        StoryInteractionImport interaction,
        StoryImportScope scope,
        HashSet<string> plannedItems,
        HashSet<string> recordIds,
        StoryImportReport report)
    {
        if (interaction == null)
        {
            report.Add(StoryImportSeverity.Error, scenePath + ": null interaction.");
            return;
        }

        if (string.IsNullOrWhiteSpace(interaction.objectId) &&
            string.IsNullOrWhiteSpace(interaction.hierarchyPath))
        {
            report.Add(
                StoryImportSeverity.Error,
                scenePath + ": objectId or hierarchyPath is required."
            );
            return;
        }

        if (!string.IsNullOrWhiteSpace(interaction.objectId) &&
            !recordIds.Add(interaction.objectId))
        {
            report.Add(
                StoryImportSeverity.Error,
                scenePath + ": duplicate Object ID in JSON: " +
                interaction.objectId
            );
        }

        GameObject target = FindTarget(scene, interaction, report);

        if (target == null)
        {
            return;
        }

        report.ObjectCount++;
        report.Add(
            StoryImportSeverity.Info,
            "Will update " + scenePath + " :: " + GetHierarchyPath(target)
        );

        if ((scope & StoryImportScope.Dialogues) != 0 &&
            (interaction.dialogueEntries != null ||
             interaction.dialogueChoices != null ||
             interaction.displayName != null ||
             interaction.availableStages != null ||
             interaction.requiredFlag != null ||
             interaction.forbiddenFlag != null ||
             interaction.completedFlag != null ||
             interaction.autoTriggerMode != null ||
             interaction.autoCompletionGuardFlag != null ||
             interaction.autoPresentationEventId != null))
        {
            Interactable2D dialogue = target.GetComponent<Interactable2D>();

            if (dialogue == null)
            {
                report.Add(
                    StoryImportSeverity.Error,
                    "Missing Interactable2D on " + GetHierarchyPath(target)
                );
            }

            ValidateDialogue(interaction, scenePath, report);

            bool hasWorldSettings =
                interaction.availableStages != null ||
                interaction.requiredFlag != null ||
                interaction.forbiddenFlag != null ||
                interaction.completedFlag != null;

            if (hasWorldSettings &&
                target.GetComponent<DialogueWorldInteractable2D>() == null)
            {
                report.Add(
                    StoryImportSeverity.Error,
                    "Stage/Flag dialogue settings require " +
                    "DialogueWorldInteractable2D on " +
                    GetHierarchyPath(target)
                );
            }

            ValidateStages(
                interaction.availableStages,
                scenePath + " availableStages",
                report
            );
            WarnFlag(interaction.requiredFlag, scenePath, report);
            WarnFlag(interaction.forbiddenFlag, scenePath, report);
            WarnFlag(interaction.completedFlag, scenePath, report);

            if (!string.IsNullOrWhiteSpace(interaction.autoTriggerMode) &&
                !Enum.TryParse(interaction.autoTriggerMode, true,
                    out StoryAutoTriggerMode _))
            {
                report.Add(StoryImportSeverity.Error,
                    scenePath + ": invalid autoTriggerMode " +
                    interaction.autoTriggerMode);
            }
            WarnFlag(interaction.autoCompletionGuardFlag, scenePath, report);

        }

        if ((scope & StoryImportScope.Pickups) != 0 &&
            interaction.pickup != null)
        {
            StoryPickup2D pickup = target.GetComponent<StoryPickup2D>();

            if (pickup == null)
            {
                report.Add(
                    StoryImportSeverity.Error,
                    "Missing StoryPickup2D on " + GetHierarchyPath(target)
                );
                return;
            }

            ValidatePickup(
                target,
                interaction.pickup,
                plannedItems,
                scenePath,
                report
            );
        }
    }

    private static void ValidateDialogue(
        StoryInteractionImport interaction,
        string context,
        StoryImportReport report)
    {
        if (interaction.dialogueEntries != null)
        {
            for (int index = 0; index < interaction.dialogueEntries.Length;
                 index++)
            {
                StoryDialogueLineImport line =
                    interaction.dialogueEntries[index];

                if (line == null)
                {
                    report.Add(
                        StoryImportSeverity.Error,
                        context + ": null dialogue line at index " + index
                    );
                    continue;
                }

                ValidateSprite(
                    line.portrait,
                    context + " dialogue line " + index,
                    report
                );
            }
        }

        if (interaction.dialogueChoices == null)
        {
            return;
        }

        for (int choiceIndex = 0;
             choiceIndex < interaction.dialogueChoices.Length;
             choiceIndex++)
        {
            StoryDialogueChoiceImport choice =
                interaction.dialogueChoices[choiceIndex];

            if (choice == null)
            {
                report.Add(
                    StoryImportSeverity.Error,
                    context + ": null dialogue choice at index " + choiceIndex
                );
                continue;
            }

            if (!string.IsNullOrWhiteSpace(choice.completion) &&
                !Enum.TryParse(choice.completion, true,
                    out DialogueChoiceCompletion _))
            {
                report.Add(StoryImportSeverity.Error,
                    context + ": invalid choice completion at index " +
                    choiceIndex + ": " + choice.completion);
            }
            WarnFlag(choice.resultFlag, context, report);
            WarnFlag(choice.resultRequiredFlag, context, report);

            if (choice.followUpLines == null)
            {
                continue;
            }

            for (int lineIndex = 0;
                 lineIndex < choice.followUpLines.Length;
                 lineIndex++)
            {
                StoryDialogueLineImport line = choice.followUpLines[lineIndex];

                if (line == null)
                {
                    report.Add(
                        StoryImportSeverity.Error,
                        context + ": null branch line at " +
                        choiceIndex + "/" + lineIndex
                    );
                    continue;
                }

                ValidateSprite(
                    line.portrait,
                    context + " branch line " + choiceIndex + "/" + lineIndex,
                    report
                );
            }
        }
    }

    private static void ValidatePickup(
        GameObject target,
        StoryPickupImport pickup,
        HashSet<string> plannedItems,
        string context,
        StoryImportReport report)
    {
        if (pickup.itemId != null &&
            !plannedItems.Contains(pickup.itemId))
        {
            report.Add(
                StoryImportSeverity.Error,
                context + ": unknown pickup itemId " + pickup.itemId
            );
        }

        bool hasMode = !string.IsNullOrWhiteSpace(pickup.mode);
        StoryPickup2D pickupComponent = target.GetComponent<StoryPickup2D>();
        var pickupSerialized = new SerializedObject(pickupComponent);
        StoryPickupMode mode = (StoryPickupMode)pickupSerialized
            .FindProperty("pickupMode").enumValueIndex;
        bool validMode = !hasMode ||
            Enum.TryParse(pickup.mode, true, out mode);

        if (!validMode)
        {
            report.Add(
                StoryImportSeverity.Error,
                context + ": invalid pickup mode " + pickup.mode
            );
        }
        else if (mode == StoryPickupMode.AfterInspectionDialogue &&
                 target.GetComponent<Interactable2D>() == null)
        {
            report.Add(
                StoryImportSeverity.Error,
                context + ": AfterInspectionDialogue requires Interactable2D " +
                "on the same GameObject."
            );
        }

        ValidateStages(pickup.visibleStages, context + " visibleStages", report);
        ValidateStages(pickup.pickupStages, context + " pickupStages", report);

        WarnFlag(pickup.visibilityRequiredFlag, context, report);
        WarnFlag(pickup.visibilityForbiddenFlag, context, report);
        WarnFlag(pickup.pickupRequiredFlag, context, report);
        WarnFlag(pickup.pickupForbiddenFlag, context, report);
        WarnFlag(pickup.completedFlag, context, report);
    }

    private static void ValidateStages(
        string[] stages,
        string context,
        StoryImportReport report)
    {
        if (stages == null)
        {
            return;
        }

        foreach (string stage in stages)
        {
            if (!Enum.TryParse(stage, true, out StoryStage _))
            {
                report.Add(
                    StoryImportSeverity.Error,
                    context + ": invalid StoryStage " + stage
                );
            }
        }
    }

    private static void WarnFlag(
        string flag,
        string context,
        StoryImportReport report)
    {
        if (!string.IsNullOrWhiteSpace(flag) && flag.Contains(" "))
        {
            report.Add(
                StoryImportSeverity.Warning,
                context + ": Flag contains spaces: " + flag
            );
        }
    }

    private static void ValidateSprite(
        StorySpriteReference reference,
        string context,
        StoryImportReport report)
    {
        if (reference == null)
        {
            return;
        }

        if (ResolveSprite(reference, out string error) == null)
        {
            report.Add(
                StoryImportSeverity.Error,
                context + ": " + error
            );
        }
    }

    private static void ApplyItems(
        StoryItemImport[] imports,
        Dictionary<string, ItemData> itemMap,
        StoryImportReport report)
    {
        if (imports == null)
        {
            return;
        }

        EnsureAssetFolder(DefaultItemFolder);

        foreach (StoryItemImport import in imports)
        {
            bool created = !itemMap.TryGetValue(import.itemId, out ItemData item);

            if (created)
            {
                item = ScriptableObject.CreateInstance<ItemData>();
                item.itemId = import.itemId;

                string path = string.IsNullOrWhiteSpace(import.assetPath)
                    ? DefaultItemFolder + "/CFG_Item_" +
                      SanitizeFileName(import.itemId) + ".asset"
                    : import.assetPath;

                EnsureAssetFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));
                AssetDatabase.CreateAsset(item, path);
                Undo.RegisterCreatedObjectUndo(item, "Create Story Item");
                itemMap.Add(import.itemId, item);
            }
            else
            {
                Undo.RecordObject(item, "Update Story Item");
            }

            ApplyItemFields(import, item);
            EditorUtility.SetDirty(item);

            report.Add(
                StoryImportSeverity.Info,
                (created ? "Created " : "Updated ") +
                AssetDatabase.GetAssetPath(item)
            );
        }
    }

    private static void ApplyItemFields(StoryItemImport import, ItemData item)
    {
        item.itemId = import.itemId;

        if (import.displayName != null)
        {
            item.displayName = import.displayName;
        }

        if (import.description != null)
        {
            item.description = import.description;
        }

        if (!string.IsNullOrWhiteSpace(import.category) &&
            Enum.TryParse(import.category, true, out ItemCategory category))
        {
            item.category = category;
        }

        if (import.icon != null)
        {
            item.icon = ResolveSprite(import.icon, out _);
        }

        if (import.setIsCalendarRelic)
        {
            item.isCalendarRelic = import.isCalendarRelic;
        }

        if (import.setTargetYear)
        {
            item.targetYear = import.targetYear;
        }

        if (import.setTargetMonth)
        {
            item.targetMonth = import.targetMonth;
        }

        if (import.setTargetDay)
        {
            item.targetDay = import.targetDay;
        }
    }

    private static void ApplyScenes(
        StorySceneImport[] scenes,
        StoryImportScope scope,
        Dictionary<string, ItemData> items,
        StoryImportReport report)
    {
        if (scenes == null)
        {
            return;
        }

        foreach (StorySceneImport sceneImport in scenes)
        {
            WithScene(sceneImport.scenePath, scene =>
            {
                if (sceneImport.interactions != null)
                {
                    foreach (StoryInteractionImport interaction
                             in sceneImport.interactions)
                    {
                        GameObject target = FindTarget(
                            scene,
                            interaction,
                            report
                        );

                        if (target == null)
                        {
                            throw new InvalidOperationException(
                                "Validated target disappeared: " +
                                interaction.objectId
                            );
                        }

                        if ((scope & StoryImportScope.Dialogues) != 0)
                        {
                            ApplyDialogue(target, interaction);
                            ApplyAutoTrigger(target, interaction);
                        }

                        if ((scope & StoryImportScope.Pickups) != 0 &&
                            interaction.pickup != null)
                        {
                            ApplyPickup(target, interaction, items);
                        }
                    }
                }

                EditorSceneManager.MarkSceneDirty(scene);

                if (!EditorSceneManager.SaveScene(scene))
                {
                    throw new IOException(
                        "Could not save scene " + sceneImport.scenePath
                    );
                }

                report.Add(
                    StoryImportSeverity.Info,
                    "Saved scene " + sceneImport.scenePath
                );
            });
        }
    }

    private static void ApplyDialogue(
        GameObject target,
        StoryInteractionImport import)
    {
        Interactable2D dialogue = target.GetComponent<Interactable2D>();

        if (dialogue == null)
        {
            return;
        }

        Undo.RecordObject(dialogue, "Import Story Dialogue");
        var serialized = new SerializedObject(dialogue);

        SetStringIfProvided(
            serialized.FindProperty("displayName"),
            import.displayName
        );

        if (import.dialogueEntries != null)
        {
            WriteLines(
                serialized.FindProperty("dialogueEntries"),
                import.dialogueEntries
            );
        }

        if (import.dialogueChoices != null)
        {
            SerializedProperty choices =
                serialized.FindProperty("dialogueChoices");
            choices.arraySize = import.dialogueChoices.Length;

            for (int index = 0;
                 index < import.dialogueChoices.Length;
                 index++)
            {
                StoryDialogueChoiceImport source =
                    import.dialogueChoices[index];
                SerializedProperty destination =
                    choices.GetArrayElementAtIndex(index);

                destination.FindPropertyRelative("text").stringValue =
                    source.text ?? string.Empty;

                if (source.followUpLines != null)
                {
                    WriteLines(
                        destination.FindPropertyRelative("followUpLines"),
                        source.followUpLines
                    );
                }

                if (!string.IsNullOrWhiteSpace(source.completion) &&
                    Enum.TryParse(source.completion, true,
                        out DialogueChoiceCompletion completion))
                {
                    destination.FindPropertyRelative("completion")
                        .enumValueIndex = (int)completion;
                }
                SetStringIfProvided(
                    destination.FindPropertyRelative("resultFlag"),
                    source.resultFlag
                );
                SetStringIfProvided(
                    destination.FindPropertyRelative("resultRequiredFlag"),
                    source.resultRequiredFlag
                );
            }
        }

        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(dialogue);

        DialogueWorldInteractable2D worldDialogue =
            target.GetComponent<DialogueWorldInteractable2D>();

        if (worldDialogue == null)
        {
            return;
        }

        Undo.RecordObject(worldDialogue, "Import Story Dialogue Conditions");
        var worldSerialized = new SerializedObject(worldDialogue);
        SetStringIfProvided(
            worldSerialized.FindProperty("objectId"),
            import.objectId
        );
        WriteEnumArrayIfProvided(
            worldSerialized.FindProperty("_availableStages"),
            import.availableStages
        );
        SetStringIfProvided(
            worldSerialized.FindProperty("_requiredFlag"),
            import.requiredFlag
        );
        SetStringIfProvided(
            worldSerialized.FindProperty("_forbiddenFlag"),
            import.forbiddenFlag
        );
        SetStringIfProvided(
            worldSerialized.FindProperty("_completedFlag"),
            import.completedFlag
        );
        worldSerialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(worldDialogue);

    }

    private static void ApplyAutoTrigger(
        GameObject target,
        StoryInteractionImport import)
    {
        if (string.IsNullOrWhiteSpace(import.autoTriggerMode) &&
            import.autoCompletionGuardFlag == null &&
            import.autoPresentationEventId == null)
        {
            return;
        }

        StoryAutoDialogueTrigger trigger =
            target.GetComponent<StoryAutoDialogueTrigger>();
        if (trigger == null)
        {
            trigger = Undo.AddComponent<StoryAutoDialogueTrigger>(target);
        }

        Undo.RecordObject(trigger, "Import Story Auto Trigger");
        var serialized = new SerializedObject(trigger);
        if (!string.IsNullOrWhiteSpace(import.autoTriggerMode) &&
            Enum.TryParse(import.autoTriggerMode, true,
                out StoryAutoTriggerMode mode))
        {
            serialized.FindProperty("triggerMode").enumValueIndex = (int)mode;
        }
        SetStringIfProvided(
            serialized.FindProperty("completionGuardFlag"),
            import.autoCompletionGuardFlag
        );
        SetStringIfProvided(
            serialized.FindProperty("presentationEventId"),
            import.autoPresentationEventId
        );
        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(trigger);
    }

    private static void ApplyPickup(
        GameObject target,
        StoryInteractionImport interaction,
        Dictionary<string, ItemData> items)
    {
        StoryPickup2D pickup = target.GetComponent<StoryPickup2D>();
        StoryPickupImport import = interaction.pickup;

        Undo.RecordObject(pickup, "Import Story Pickup");
        var serialized = new SerializedObject(pickup);

        SetStringIfProvided(
            serialized.FindProperty("objectId"),
            interaction.objectId
        );

        if (import.itemId != null &&
            items.TryGetValue(import.itemId, out ItemData item))
        {
            serialized.FindProperty("item").objectReferenceValue = item;
        }

        StoryPickupMode effectiveMode = (StoryPickupMode)serialized
            .FindProperty("pickupMode").enumValueIndex;

        if (!string.IsNullOrWhiteSpace(import.mode) &&
            Enum.TryParse(import.mode, true, out StoryPickupMode mode))
        {
            serialized.FindProperty("pickupMode").enumValueIndex = (int)mode;
            effectiveMode = mode;
        }

        if (effectiveMode == StoryPickupMode.AfterInspectionDialogue)
        {
            serialized.FindProperty("inspectionDialogue")
                .objectReferenceValue = target.GetComponent<Interactable2D>();
        }

        SetStringIfProvided(
            serialized.FindProperty("directPrompt"),
            import.directPrompt
        );
        SetStringIfProvided(
            serialized.FindProperty("inspectionPrompt"),
            import.inspectionPrompt
        );
        SetStringIfProvided(
            serialized.FindProperty("visibilityRequiredFlag"),
            import.visibilityRequiredFlag
        );
        SetStringIfProvided(
            serialized.FindProperty("visibilityForbiddenFlag"),
            import.visibilityForbiddenFlag
        );
        SetStringIfProvided(
            serialized.FindProperty("pickupRequiredFlag"),
            import.pickupRequiredFlag
        );
        SetStringIfProvided(
            serialized.FindProperty("pickupForbiddenFlag"),
            import.pickupForbiddenFlag
        );
        SetStringIfProvided(
            serialized.FindProperty("completedFlag"),
            import.completedFlag
        );

        WriteEnumArrayIfProvided(
            serialized.FindProperty("visibleStages"),
            import.visibleStages
        );
        WriteEnumArrayIfProvided(
            serialized.FindProperty("pickupStages"),
            import.pickupStages
        );

        serialized.ApplyModifiedProperties();
        EditorUtility.SetDirty(pickup);
    }

    private static void WriteLines(
        SerializedProperty destination,
        StoryDialogueLineImport[] lines)
    {
        destination.arraySize = lines.Length;

        for (int index = 0; index < lines.Length; index++)
        {
            StoryDialogueLineImport source = lines[index];
            SerializedProperty line = destination.GetArrayElementAtIndex(index);

            line.FindPropertyRelative("speakerName").stringValue =
                source.speakerName ?? string.Empty;
            line.FindPropertyRelative("text").stringValue =
                source.text ?? string.Empty;
            line.FindPropertyRelative("portrait").objectReferenceValue =
                source.portrait == null
                    ? null
                    : ResolveSprite(source.portrait, out _);
            line.FindPropertyRelative("presentationEventIdAfter").stringValue =
                source.presentationEventIdAfter ?? string.Empty;
        }
    }

    private static void WriteEnumArrayIfProvided(
        SerializedProperty destination,
        string[] values)
    {
        if (values == null)
        {
            return;
        }

        destination.arraySize = values.Length;

        for (int index = 0; index < values.Length; index++)
        {
            Enum.TryParse(values[index], true, out StoryStage stage);
            destination.GetArrayElementAtIndex(index).enumValueIndex =
                (int)stage;
        }
    }

    private static void SetStringIfProvided(
        SerializedProperty property,
        string value)
    {
        if (property != null && value != null)
        {
            property.stringValue = value;
        }
    }

    private static Sprite ResolveSprite(
        StorySpriteReference reference,
        out string error)
    {
        error = null;

        if (reference == null)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(reference.assetPath))
        {
            error = "Sprite assetPath is required when a sprite field is supplied.";
            return null;
        }

        UnityEngine.Object[] assets =
            AssetDatabase.LoadAllAssetsAtPath(reference.assetPath);
        Sprite[] sprites = assets.OfType<Sprite>().ToArray();

        if (!string.IsNullOrWhiteSpace(reference.spriteName))
        {
            Sprite[] matches = sprites
                .Where(sprite => sprite.name == reference.spriteName)
                .ToArray();

            if (matches.Length == 1)
            {
                return matches[0];
            }

            error = matches.Length == 0
                ? "Sprite sub-asset not found: " + reference.spriteName
                : "Sprite sub-asset is ambiguous: " + reference.spriteName;
            return null;
        }

        if (sprites.Length == 1)
        {
            return sprites[0];
        }

        error = sprites.Length == 0
            ? "No Sprite found at " + reference.assetPath
            : "Multiple Sprites found; spriteName is required at " +
              reference.assetPath;
        return null;
    }

    private static Dictionary<string, ItemData> LoadItemMap(
        StoryImportReport report)
    {
        var result = new Dictionary<string, ItemData>();
        string[] guids = AssetDatabase.FindAssets("t:ItemData");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(path);

            if (item == null || string.IsNullOrWhiteSpace(item.itemId))
            {
                continue;
            }

            if (result.ContainsKey(item.itemId))
            {
                report.Add(
                    StoryImportSeverity.Error,
                    "Duplicate existing ItemData ID: " + item.itemId
                );
                continue;
            }

            result.Add(item.itemId, item);
        }

        return result;
    }

    private static GameObject FindTarget(
        Scene scene,
        StoryInteractionImport import,
        StoryImportReport report)
    {
        List<GameObject> all = GetAllGameObjects(scene);
        List<GameObject> idMatches = string.IsNullOrWhiteSpace(import.objectId)
            ? new List<GameObject>()
            : all.Where(gameObject => HasObjectId(gameObject, import.objectId))
                .ToList();

        List<GameObject> pathMatches =
            string.IsNullOrWhiteSpace(import.hierarchyPath)
                ? new List<GameObject>()
                : all.Where(gameObject =>
                    GetHierarchyPath(gameObject) == import.hierarchyPath)
                    .ToList();

        if (pathMatches.Count > 1)
        {
            report.Add(
                StoryImportSeverity.Error,
                scene.path + ": hierarchyPath is ambiguous: " +
                import.hierarchyPath
            );
            return null;
        }

        GameObject pathMatch = pathMatches.Count == 1
            ? pathMatches[0]
            : null;

        if (idMatches.Count > 1)
        {
            report.Add(
                StoryImportSeverity.Error,
                scene.path + ": Object ID is ambiguous: " + import.objectId
            );
            return null;
        }

        GameObject target = idMatches.Count == 1 ? idMatches[0] : pathMatch;

        if (idMatches.Count == 1 && pathMatch != null &&
            idMatches[0] != pathMatch)
        {
            report.Add(
                StoryImportSeverity.Error,
                scene.path + ": objectId and hierarchyPath identify different objects."
            );
            return null;
        }

        if (target == null)
        {
            report.Add(
                StoryImportSeverity.Error,
                scene.path + ": target not found for objectId=" +
                import.objectId + ", hierarchyPath=" + import.hierarchyPath
            );
            return null;
        }

        if (!HasRequiredComponent(target, import.componentType))
        {
            report.Add(
                StoryImportSeverity.Error,
                scene.path + ": componentType mismatch on " +
                GetHierarchyPath(target) + ": " + import.componentType
            );
            return null;
        }

        return target;
    }

    private static bool HasRequiredComponent(
        GameObject target,
        string componentType)
    {
        if (string.IsNullOrWhiteSpace(componentType))
        {
            return target.GetComponent<Interactable2D>() != null ||
                   target.GetComponent<StoryPickup2D>() != null;
        }

        switch (componentType)
        {
            case "Interactable2D":
                return target.GetComponent<Interactable2D>() != null;
            case "StoryPickup2D":
                return target.GetComponent<StoryPickup2D>() != null;
            case "DialogueWorldInteractable2D":
                return target.GetComponent<DialogueWorldInteractable2D>() != null;
            default:
                return false;
        }
    }

    private static bool HasObjectId(GameObject target, string objectId)
    {
        foreach (WorldInteractable2D interactable
                 in target.GetComponents<WorldInteractable2D>())
        {
            if (interactable.ObjectId == objectId)
            {
                return true;
            }
        }

        return false;
    }

    private static List<GameObject> GetAllGameObjects(Scene scene)
    {
        var result = new List<GameObject>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform transform
                     in root.GetComponentsInChildren<Transform>(true))
            {
                result.Add(transform.gameObject);
            }
        }

        return result;
    }

    private static string GetHierarchyPath(GameObject gameObject)
    {
        var names = new Stack<string>();
        Transform current = gameObject.transform;

        while (current != null)
        {
            names.Push(current.name);
            current = current.parent;
        }

        return string.Join("/", names.ToArray());
    }

    private static bool IsSceneAsset(string path)
    {
        return !string.IsNullOrWhiteSpace(path) &&
               path.StartsWith("Assets/") &&
               AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null;
    }

    private static bool IsLoadedSceneDirty(string path)
    {
        for (int index = 0; index < SceneManager.sceneCount; index++)
        {
            Scene scene = SceneManager.GetSceneAt(index);

            if (scene.path == path)
            {
                return scene.isDirty;
            }
        }

        return false;
    }

    private static void WithScene(
        string path,
        Action<Scene> action)
    {
        Scene scene = SceneManager.GetSceneByPath(path);
        bool openedHere = !scene.IsValid() || !scene.isLoaded;

        if (openedHere)
        {
            scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        }

        try
        {
            action(scene);
        }
        finally
        {
            if (openedHere && scene.IsValid() && scene.isLoaded)
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }

    private static void EnsureAssetFolder(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) ||
            AssetDatabase.IsValidFolder(folder))
        {
            return;
        }

        string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
        string name = Path.GetFileName(folder);
        EnsureAssetFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    private static string SanitizeFileName(string value)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(invalid, '_');
        }

        return value;
    }

    private static StoryInteractionImport ExportInteraction(
        GameObject target,
        Interactable2D dialogue,
        StoryPickup2D pickup,
        DialogueWorldInteractable2D worldDialogue)
    {
        var result = new StoryInteractionImport
        {
            hierarchyPath = GetHierarchyPath(target),
            componentType = pickup != null
                ? "StoryPickup2D"
                : worldDialogue != null
                    ? "DialogueWorldInteractable2D"
                    : "Interactable2D"
        };

        if (dialogue != null)
        {
            var serialized = new SerializedObject(dialogue);
            result.displayName =
                serialized.FindProperty("displayName").stringValue;
            result.dialogueEntries = ExportLines(
                serialized.FindProperty("dialogueEntries")
            );
            result.dialogueChoices = ExportChoices(
                serialized.FindProperty("dialogueChoices")
            );
        }

        if (worldDialogue != null)
        {
            var serialized = new SerializedObject(worldDialogue);
            result.objectId =
                serialized.FindProperty("objectId").stringValue;
            result.availableStages = ExportEnumArray(
                serialized.FindProperty("_availableStages")
            );
            result.requiredFlag = serialized
                .FindProperty("_requiredFlag").stringValue;
            result.forbiddenFlag = serialized
                .FindProperty("_forbiddenFlag").stringValue;
            result.completedFlag = serialized
                .FindProperty("_completedFlag").stringValue;

            StoryAutoDialogueTrigger trigger =
                target.GetComponent<StoryAutoDialogueTrigger>();
            if (trigger != null)
            {
                var triggerSerialized = new SerializedObject(trigger);
                result.autoTriggerMode = ((StoryAutoTriggerMode)
                    triggerSerialized.FindProperty("triggerMode")
                        .enumValueIndex).ToString();
                result.autoCompletionGuardFlag = triggerSerialized
                    .FindProperty("completionGuardFlag").stringValue;
                result.autoPresentationEventId = triggerSerialized
                    .FindProperty("presentationEventId").stringValue;
            }
        }

        if (pickup != null)
        {
            var serialized = new SerializedObject(pickup);
            result.objectId =
                serialized.FindProperty("objectId").stringValue;
            ItemData item = serialized.FindProperty("item")
                .objectReferenceValue as ItemData;
            result.pickup = new StoryPickupImport
            {
                itemId = item != null ? item.itemId : null,
                mode = ((StoryPickupMode)serialized
                    .FindProperty("pickupMode").enumValueIndex).ToString(),
                directPrompt = serialized.FindProperty("directPrompt").stringValue,
                inspectionPrompt = serialized.FindProperty("inspectionPrompt").stringValue,
                visibleStages = ExportEnumArray(
                    serialized.FindProperty("visibleStages")
                ),
                visibilityRequiredFlag = serialized
                    .FindProperty("visibilityRequiredFlag").stringValue,
                visibilityForbiddenFlag = serialized
                    .FindProperty("visibilityForbiddenFlag").stringValue,
                pickupStages = ExportEnumArray(
                    serialized.FindProperty("pickupStages")
                ),
                pickupRequiredFlag = serialized
                    .FindProperty("pickupRequiredFlag").stringValue,
                pickupForbiddenFlag = serialized
                    .FindProperty("pickupForbiddenFlag").stringValue,
                completedFlag = serialized
                    .FindProperty("completedFlag").stringValue
            };
        }

        return result;
    }

    private static StoryDialogueLineImport[] ExportLines(
        SerializedProperty lines)
    {
        var result = new StoryDialogueLineImport[lines.arraySize];

        for (int index = 0; index < lines.arraySize; index++)
        {
            SerializedProperty line = lines.GetArrayElementAtIndex(index);
            Sprite portrait = line.FindPropertyRelative("portrait")
                .objectReferenceValue as Sprite;
            result[index] = new StoryDialogueLineImport
            {
                speakerName = line.FindPropertyRelative("speakerName").stringValue,
                text = line.FindPropertyRelative("text").stringValue,
                presentationEventIdAfter = line
                    .FindPropertyRelative("presentationEventIdAfter").stringValue,
                portrait = ExportSprite(portrait)
            };
        }

        return result;
    }

    private static StoryDialogueChoiceImport[] ExportChoices(
        SerializedProperty choices)
    {
        var result = new StoryDialogueChoiceImport[choices.arraySize];

        for (int index = 0; index < choices.arraySize; index++)
        {
            SerializedProperty choice = choices.GetArrayElementAtIndex(index);
            result[index] = new StoryDialogueChoiceImport
            {
                text = choice.FindPropertyRelative("text").stringValue,
                completion = ((DialogueChoiceCompletion)choice
                    .FindPropertyRelative("completion").enumValueIndex)
                    .ToString(),
                resultFlag = choice.FindPropertyRelative("resultFlag")
                    .stringValue,
                resultRequiredFlag = choice.FindPropertyRelative("resultRequiredFlag")
                    .stringValue,
                followUpLines = ExportLines(
                    choice.FindPropertyRelative("followUpLines")
                )
            };
        }

        return result;
    }

    private static string[] ExportEnumArray(SerializedProperty values)
    {
        var result = new string[values.arraySize];

        for (int index = 0; index < values.arraySize; index++)
        {
            result[index] = ((StoryStage)values
                .GetArrayElementAtIndex(index).enumValueIndex).ToString();
        }

        return result;
    }

    private static StorySpriteReference ExportSprite(Sprite sprite)
    {
        if (sprite == null)
        {
            return null;
        }

        return new StorySpriteReference
        {
            assetPath = AssetDatabase.GetAssetPath(sprite),
            spriteName = sprite.name
        };
    }

    private static StoryItemImport ExportItem(ItemData item)
    {
        return new StoryItemImport
        {
            itemId = item.itemId,
            assetPath = AssetDatabase.GetAssetPath(item),
            displayName = item.displayName,
            description = item.description,
            category = item.category.ToString(),
            icon = ExportSprite(item.icon),
            setIsCalendarRelic = true,
            isCalendarRelic = item.isCalendarRelic,
            setTargetYear = true,
            targetYear = item.targetYear,
            setTargetMonth = true,
            targetMonth = item.targetMonth,
            setTargetDay = true,
            targetDay = item.targetDay
        };
    }
}
#endif
