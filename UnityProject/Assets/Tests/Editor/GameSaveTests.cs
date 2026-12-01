#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

public sealed class GameSaveTests
{
    private string folder;
    private ItemData item;
    private GameSaveCatalog catalog;
    private GameObject modelObject;

    [SetUp]
    public void SetUp()
    {
        folder = Path.Combine(Path.GetTempPath(), "GameOff-save-test-" + Guid.NewGuid().ToString("N"));
        item = ScriptableObject.CreateInstance<ItemData>();
        item.itemId = "old_photo";
        catalog = ScriptableObject.CreateInstance<GameSaveCatalog>();
        catalog.items = new[] { item };
    }

    [TearDown]
    public void TearDown()
    {
        GameSaveStore.CompleteRestore();
        if (modelObject != null) Object.DestroyImmediate(modelObject);
        Object.DestroyImmediate(catalog);
        Object.DestroyImmediate(item);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    private GameSnapshot Snapshot() => new GameSnapshot
    {
        sceneName = "TestRoom", savedAtUtc = DateTime.UtcNow.ToString("o"),
        stage = StoryStage.HomePast2015, year = 2015,
        playerPosition = new Vector3(1, 2, 0), cameraPosition = new Vector3(3, 4, -10),
        flags = new[] { "father_2015_left_room", "old_photo_collected" },
        itemIds = new[] { "old_photo" },
        travelFailures = new[] { new TravelFailureState { puzzleId = "travel_2014", count = 2 } },
        backgroundMusicPlaying = true
    };

    [Test]
    public void AtomicSave_RoundTripsStoryInventoryPositionFailuresAndMusic()
    {
        string path = Path.Combine(folder, "autosave.json");
        GameSaveStore.WriteAtomic(path, Snapshot());
        Assert.IsTrue(GameSaveStore.TryRead(path, catalog, scene => scene == "TestRoom", out var loaded));
        Assert.AreEqual(StoryStage.HomePast2015, loaded.stage);
        Assert.AreEqual(2015, loaded.year);
        CollectionAssert.AreEqual(Snapshot().flags, loaded.flags);
        CollectionAssert.AreEqual(new[] { "old_photo" }, loaded.itemIds);
        Assert.AreEqual(new Vector3(1, 2, 0), loaded.playerPosition);
        Assert.AreEqual(new Vector3(3, 4, -10), loaded.cameraPosition);
        Assert.AreEqual(2, loaded.travelFailures[0].count);
        Assert.IsTrue(loaded.backgroundMusicPlaying);
        Assert.IsFalse(File.Exists(path + ".tmp"));
    }

    [Test]
    public void CorruptPrimary_RecoversPreviousAtomicBackup()
    {
        string path = Path.Combine(folder, "autosave.json");
        GameSaveStore.WriteAtomic(path, Snapshot());
        GameSnapshot next = Snapshot(); next.year = 2016;
        GameSaveStore.WriteAtomic(path, next);
        File.WriteAllText(path, "broken JSON");
        Assert.IsTrue(GameSaveStore.TryRead(path, catalog, _ => true, out var loaded));
        Assert.AreEqual(2015, loaded.year);
    }

    [Test]
    public void UnknownItemOrUnavailableScene_RejectsWithoutPartialRestore()
    {
        GameSnapshot snapshot = Snapshot();
        snapshot.itemIds = new[] { "missing_item" };
        Assert.IsFalse(GameSaveStore.IsValid(snapshot, catalog, _ => true));
        snapshot = Snapshot();
        Assert.IsFalse(GameSaveStore.IsValid(snapshot, catalog, _ => false));
        Assert.IsFalse(GameSaveStore.IsRestoring);
    }

    [Test]
    public void OldPositionSaveInvalidStageAndNonFinitePosition_AreRejected()
    {
        GameSnapshot snapshot = Snapshot(); snapshot.version = 1;
        Assert.IsFalse(GameSaveStore.IsValid(snapshot, catalog, _ => true));
        snapshot = Snapshot(); snapshot.stage = (StoryStage)999;
        Assert.IsFalse(GameSaveStore.IsValid(snapshot, catalog, _ => true));
        snapshot = Snapshot(); snapshot.playerPosition = new Vector3(float.NaN, 0, 0);
        Assert.IsFalse(GameSaveStore.IsValid(snapshot, catalog, _ => true));
    }

    [Test]
    public void DuplicateInventoryOrNegativeFailureCount_AreRejected()
    {
        GameSnapshot snapshot = Snapshot(); snapshot.itemIds = new[] { "old_photo", "old_photo" };
        Assert.IsFalse(GameSaveStore.IsValid(snapshot, catalog, _ => true));
        snapshot = Snapshot(); snapshot.travelFailures[0].count = -1;
        Assert.IsFalse(GameSaveStore.IsValid(snapshot, catalog, _ => true));
    }

    [Test]
    public void InventoryReplacement_RejectsInvalidBatchWithoutLosingExistingItem()
    {
        modelObject = new GameObject("inventory-test");
        InventoryModel inventory = modelObject.AddComponent<InventoryModel>();
        Assert.IsTrue(inventory.TryReplaceItems(new[] { item }));
        int notifications = 0; inventory.Changed += () => notifications++;
        Assert.IsFalse(inventory.TryReplaceItems(new ItemData[] { null }));
        Assert.IsTrue(inventory.Contains(item));
        Assert.AreEqual(0, notifications);
        Assert.IsTrue(inventory.TryReplaceItems(Array.Empty<ItemData>()));
        Assert.AreEqual(1, notifications);
        Assert.IsFalse(inventory.Contains(item));
    }

    [Test]
    public void FlowRestore_ReplacesFlagsAndNotifiesOnce()
    {
        modelObject = new GameObject("flow-test");
        GameFlowController flow = modelObject.AddComponent<GameFlowController>();
        flow.SetFlag("old_flag", true);
        int notifications = 0; flow.OnWorldContextChanged += () => notifications++;
        flow.RestoreState(StoryStage.HomePast2014, 2014, new[] { "new_flag" });
        Assert.AreEqual(1, notifications);
        Assert.AreEqual(StoryStage.HomePast2014, flow.CurrentStage);
        Assert.IsFalse(flow.HasFlag("old_flag"));
        Assert.IsTrue(flow.HasFlag("new_flag"));
    }

    [Test]
    public void FailureRestore_PreservesHintThresholdAndClearsSubmissionDeduplication()
    {
        var rules = new[] { new CalendarTravelRule { fromStage = StoryStage.HomePresentInitial,
            requiredRelic = item, year = 2015, month = 9, day = 7 } };
        var exploration = new[] { new ExplorationStageRule { stage = StoryStage.HomePresentInitial,
            puzzleId = "calendar", requiredFlags = Array.Empty<string>() } };
        var validator = new TravelValidator(rules, exploration, new Flags(), new Inventory());
        validator.SubmitAnswer("first", StoryStage.HomePresentInitial, item, 2015, 9, 8);
        var state = validator.ExportFailures();
        validator.RestoreFailures(state);
        validator.SubmitAnswer("first", StoryStage.HomePresentInitial, item, 2015, 9, 8);
        var result = validator.SubmitAnswer("second", StoryStage.HomePresentInitial, item, 2015, 9, 8);
        Assert.AreEqual(3, result.FailureCount);
        Assert.AreEqual(TravelValidationResultType.ShowHint, result.Type);
    }

    [Test]
    public void ProductionCatalog_HasBootstrapAndEveryCurrentUniqueItemId()
    {
        GameSaveCatalog production = GameSaveCatalog.Load();
        Assert.IsNotNull(production);
        Assert.IsNotNull(production.gameRootPrefab.GetComponent<GameRoot>());
        var current = UnityEditor.AssetDatabase.FindAssets("t:ItemData", new[] { "Assets/Items" });
        Assert.AreEqual(current.Length, production.items.Length);
        foreach (ItemData entry in production.items)
            Assert.IsTrue(production.TryResolve(new[] { entry.itemId }, out _));
    }

    private sealed class Flags : ITravelFlagReader { public bool HasFlag(string flag) => true; }
    private sealed class Inventory : ITravelInventoryReader { public bool Contains(ItemData target) => true; }
}
#endif
