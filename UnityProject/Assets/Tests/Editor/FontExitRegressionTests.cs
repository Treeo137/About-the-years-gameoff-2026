#if UNITY_INCLUDE_TESTS
using System;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class FontExitRegressionTests
{
    [Test]
    public void DestroyedFallbackIsRegeneratedAndOldCleanupCannotRemoveReplacement()
    {
        Shader shader = Shader.Find("UI/Default");
        Assert.IsNotNull(shader);
        var texture = new Texture2D(16, 16);
        var source = new Material(shader);
        var target = new Material(shader) { mainTexture = texture };
        Material replacement = null;
        try
        {
            Material old = TMP_MaterialManager.GetFallbackMaterial(source, target);
            TMP_MaterialManager.AddFallbackMaterialReference(old);
            TMP_MaterialManager.ReleaseFallbackMaterial(old);
            TMP_MaterialManager.ReleaseFallbackMaterial(old);
            Object.DestroyImmediate(old);
            replacement = TMP_MaterialManager.GetFallbackMaterial(source, target);
            Assert.IsTrue(replacement != null, "Destroyed cached material was returned.");
            TMP_MaterialManager.AddFallbackMaterialReference(replacement);
            TMP_MaterialManager.CleanupFallbackMaterials();
            Assert.IsTrue(replacement != null);
            Assert.AreSame(replacement, TMP_MaterialManager.GetFallbackMaterial(source, target));
            Assert.AreSame(texture, replacement.mainTexture);
        }
        finally
        {
            if (replacement != null) TMP_MaterialManager.ReleaseFallbackMaterial(replacement);
            TMP_MaterialManager.CleanupFallbackMaterials();
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(texture);
        }
    }

    [Test]
    public void StaticFontUsesCorrectAtlasWithoutChangingSharedAsset()
    {
        TMP_FontAsset original = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/CutePixel_2.asset");
        Assert.IsNotNull(original);
        var canvas = new GameObject("Font regression canvas", typeof(Canvas));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var go = new GameObject("Font regression text", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        TextMeshProUGUI label = go.AddComponent<TextMeshProUGUI>();
        try
        {
            label.font = original;
            PixelTextRendering.Configure(label);
            label.text = "柜子打开是不是不太好，要不要打开它？好像还有没注意到的地方，再看看吧。";
            label.rectTransform.sizeDelta = new Vector2(300, 80);
            label.ForceMeshUpdate();
            Assert.AreSame(original, label.font);
            Assert.AreEqual(AtlasPopulationMode.Static, original.atlasPopulationMode);
            Assert.Greater(original.characterTable.Count, 6000);
            Assert.AreEqual(1, label.font.atlasTextures.Length);
            Assert.IsFalse(label.font.isMultiAtlasTexturesEnabled);
            foreach (TMP_CharacterInfo character in label.textInfo.characterInfo)
            {
                if (!character.isVisible) continue;
                Assert.IsTrue(character.material != null);
                Assert.AreSame(character.fontAsset.atlasTextures[character.textElement.glyph.atlasIndex],
                    character.material.mainTexture);
            }
            int characterCount = original.characterTable.Count;
            bool wasDirty = EditorUtility.IsDirty(original);
            label.extraPadding = true;
            PixelTextRendering.Configure(label);
            Assert.IsFalse(label.extraPadding);
            label.text = "还不需要离开。任务：查看草稿纸。龘，鬱，麒麟，鹦鹉。";
            label.ForceMeshUpdate();
            Assert.AreEqual(characterCount, original.characterTable.Count);
            Assert.AreEqual(wasDirty, EditorUtility.IsDirty(original));
            Assert.AreSame(original.material, label.fontSharedMaterial);
        }
        finally { Object.DestroyImmediate(canvas); }
    }

    [TestCase(StoryStage.HomePresentInitial, false)]
    [TestCase(StoryStage.HomePresentAfter2015, false)]
    [TestCase(StoryStage.HomePresentAfterDorm, false)]
    [TestCase(StoryStage.HomePresentInitial, true)]
    [TestCase(StoryStage.HomePresentAfter2015, true)]
    [TestCase(StoryStage.HomePresentAfterDorm, true)]
    public void FrontDoorShowsExplorationDependentMessageWithoutSubmittingAnswer(StoryStage stage, bool automatic)
    {
        var root = new GameObject("Exit regression systems");
        var panel = new GameObject("Dialogue panel");
        var door = new GameObject("Front door");
        var player = new GameObject("Door test player", typeof(PlayerMovement2D), typeof(BoxCollider2D));
        ItemData relic = ScriptableObject.CreateInstance<ItemData>();
        GameFlowController flow = root.AddComponent<GameFlowController>();
        typeof(GameFlowController).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, flow);
        Set(flow, "_currentStage", stage);
        Set(flow, "_calendarRules", new[] { new CalendarTravelRule { fromStage = stage, requiredRelic = relic, year = 2015, month = 9, day = 1 } });
        root.AddComponent<InventoryModel>();
        TravelValidationCoordinator travel = root.AddComponent<TravelValidationCoordinator>();
        Set(travel, "stageConfigurations", new[] { new TravelValidationStageConfiguration { stage = stage, puzzleId = "door-regression", requiredFlags = new[] { "examined" } } });
        var speakerGo = new GameObject("Speaker", typeof(RectTransform));
        var bodyGo = new GameObject("Body", typeof(RectTransform));
        speakerGo.transform.SetParent(panel.transform); bodyGo.transform.SetParent(panel.transform);
        TMP_Text speaker = speakerGo.AddComponent<TextMeshProUGUI>();
        TMP_Text body = bodyGo.AddComponent<TextMeshProUGUI>();
        DialogueUI dialogue = root.AddComponent<DialogueUI>();
        Set(dialogue, "dialoguePanel", panel); Set(dialogue, "speakerText", speaker); Set(dialogue, "contentText", body);
        StoryExitInteraction exit = door.AddComponent<StoryExitInteraction>();
        Set(exit, "_exitId", "HomeOutside");
        Set(exit, "_automatic", automatic);
        Action visit = () =>
        {
            if (automatic)
                typeof(StoryExitInteraction).GetMethod("OnTriggerEnter2D", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(exit, new object[] { player.GetComponent<BoxCollider2D>() });
            else exit.Interact();
        };
        try
        {
            visit();
            Assert.AreEqual("好像还有没注意到的地方，再看看吧。", body.text);
            dialogue.Close();
            flow.SetFlag("examined", true);
            visit();
            Assert.AreEqual("还不需要离开。", body.text);
            Assert.IsEmpty(travel.ExportFailures());
        }
        finally
        {
            dialogue.Close(); Object.DestroyImmediate(door); Object.DestroyImmediate(panel);
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(root); Object.DestroyImmediate(relic);
            typeof(GameFlowController).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
        }
    }

    [Test]
    public void BakedGlyphsHaveTransparentSamplingBorder()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/CutePixel_2.asset");
        Color32[] pixels = font.atlasTextures[0].GetPixels32();
        foreach (var glyph in font.glyphTable)
        {
            var rect = glyph.glyphRect;
            if (rect.width == 0 || rect.height == 0) continue;
            for (int y = rect.y - 1; y <= rect.y + rect.height; y++)
                for (int x = rect.x - 1; x <= rect.x + rect.width; x++)
                {
                    if (x >= rect.x && x < rect.x + rect.width && y >= rect.y && y < rect.y + rect.height) continue;
                    Assert.That(x, Is.InRange(0, font.atlasWidth - 1));
                    Assert.That(y, Is.InRange(0, font.atlasHeight - 1));
                    Assert.AreEqual(0, pixels[y * font.atlasWidth + x].a, "Neighbouring strokes leak into glyph " + glyph.index);
                }
        }
    }

    [Test]
    public void MergedTaskAppearsAndCompletesUsingStoryFlags()
    {
        var root = new GameObject("Task integration systems");
        var panel = new GameObject("Task integration panel");
        var titleGo = new GameObject("Title", typeof(RectTransform));
        var contentGo = new GameObject("Content", typeof(RectTransform));
        titleGo.transform.SetParent(panel.transform); contentGo.transform.SetParent(panel.transform);
        GameFlowController flow = root.AddComponent<GameFlowController>();
        typeof(GameFlowController).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, flow);
        Set(flow, "_currentStage", StoryStage.HomePresentInitial);
        TaskUI ui = root.AddComponent<TaskUI>();
        TMP_Text title = titleGo.AddComponent<TextMeshProUGUI>();
        TMP_Text content = contentGo.AddComponent<TextMeshProUGUI>();
        Set(ui, "taskPanel", panel); Set(ui, "taskNameText", title); Set(ui, "taskContentText", content);
        TaskData task = AssetDatabase.LoadAssetAtPath<TaskData>("Assets/Tasks/CFG_Task_FindDraft.asset");
        Assert.IsNotNull(task);
        TaskManager manager = root.AddComponent<TaskManager>();
        Set(manager, "taskUI", ui); Set(manager, "tasks", new[] { task });
        try
        {
            typeof(TaskManager).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, null);
            Assert.IsFalse(ui.IsVisible);
            flow.SetFlag(task.TriggerFlag, true);
            Assert.IsTrue(ui.IsVisible);
            Assert.AreEqual(task.TaskContent, content.text);
            manager.enabled = false;
            manager.enabled = true;
            Assert.IsTrue(ui.IsVisible);
            flow.SetFlag(task.CompletedFlag, true);
            Assert.IsFalse(ui.IsVisible);
        }
        finally
        {
            Object.DestroyImmediate(root); Object.DestroyImmediate(panel);
            typeof(GameFlowController).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, null);
        }
    }

    private static void Set(object target, string field, object value)
    {
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    }
}
#endif
