#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class PresentExplorationTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [UnityTest]
    public IEnumerator FirstPresent_RevisitWardrobeAndDrawer_UnlocksTheirNextInteractions()
    {
        EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        yield return new EnterPlayMode();
        yield return Prepare(StoryStage.HomePresentInitial);
        yield return Load("ParentRoom");
        Assert.IsTrue(Target("parentsroom_wardrobe_before_draft").CanInteract);
        yield return Read("parentsroom_wardrobe_before_draft");
        Assert.IsFalse(GameFlowController.Instance.HasFlag("draft_read"), "Looking at clothes must not count as reading the draft.");
        Assert.IsFalse(Target("parentsroom_wardrobe_after_draft").CanInteract);
        Assert.IsFalse(Target("parentsroom_key").CanInteract);
        yield return Load("PlayerRoom");
        yield return Read("playerroom_bookshelf_draft");
        Assert.IsTrue(GameFlowController.Instance.HasFlag("draft_read"));
        yield return Load("ParentRoom");
        Assert.IsFalse(Target("parentsroom_wardrobe_before_draft").CanInteract);
        Assert.IsTrue(Target("parentsroom_wardrobe_after_draft").CanInteract);
        yield return Read("parentsroom_wardrobe_after_draft", 1);
        Assert.IsFalse(GameFlowController.Instance.HasFlag("wardrobe_searched"));
        Assert.IsFalse(Target("parentsroom_key").CanInteract);
        Target("parentsroom_wardrobe_after_draft").Interact();
        DialogueUI.ResolveActive().Close();
        yield return null;
        Assert.IsFalse(GameFlowController.Instance.HasFlag("wardrobe_searched"));
        yield return Read("parentsroom_wardrobe_after_draft");
        Assert.IsTrue(GameFlowController.Instance.HasFlag("wardrobe_searched"));
        Assert.IsFalse(Target("parentsroom_wardrobe_after_draft").CanInteract);
        Assert.IsTrue(GameFlowController.Instance.HasFlag("key_collected"));
        Assert.IsFalse(Target("parentsroom_key").CanInteract, "Choosing yes must grant the key immediately and hide the duplicate pickup.");
        Assert.IsFalse(Target("parentsroom_drawer_locked").CanInteract);
        AssertNearest("parentsroom_drawer_unlocked");
        yield return Read("parentsroom_drawer_unlocked", 1);
        Assert.IsFalse(GameFlowController.Instance.HasFlag("drawer_opened"));
        yield return Read("parentsroom_drawer_unlocked");
        Assert.IsTrue(GameFlowController.Instance.HasFlag("drawer_opened"));
        Assert.IsTrue(Target("parentsroom_mother_photo").CanInteract);
        yield return Read("parentsroom_mother_photo");
        Assert.IsTrue(GameFlowController.Instance.HasFlag("old_photo_collected"));
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SecondPresent_RevisitShelfThenStorageBox_ShowsBookmarkAndDate()
    {
        EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        yield return new EnterPlayMode();
        yield return Prepare(StoryStage.HomePresentAfter2015);
        yield return Load("Study");
        Assert.IsFalse(Target("bookshelf_default").CanInteract);
        AssertNearest("study_bookshelf_after_2015");
        yield return Read("study_bookshelf_after_2015");
        Assert.IsFalse(Target("study_bookshelf_after_2015").CanInteract);
        AssertNearest("study_manga_book_after_2015");
        yield return Read("study_manga_book_after_2015");
        AssertNearest("study_bookmark_after_2015");
        yield return Read("study_bookmark_after_2015");
        Assert.AreEqual(TravelValidationResultType.ExplorationIncomplete,
            Object.FindObjectOfType<TravelValidationCoordinator>().Evaluate(
                StoryStage.HomePresentAfter2015,
                AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/CFG_Item_Bookmark.asset"), 2016, 12, 31).Type,
            "Collecting the bookmark must not mark the date clue as explored.");
        yield return Load("StorageRoom");
        Assert.IsFalse(Target("storage_box_default").CanInteract);
        AssertNearest("playerroom_gift_box_after_2015");
        var flow = GameFlowController.Instance;
        var saved = flow.ExportFlags();
        flow.RestoreState(StoryStage.HomePresentAfter2015, 2016, Array.Empty<string>());
        Assert.IsTrue(Target("storage_box_default").CanInteract);
        Assert.IsFalse(Target("playerroom_gift_box_after_2015").CanInteract);
        flow.RestoreState(StoryStage.HomePresentAfter2015, 2016, saved);
        Assert.IsTrue(Target("playerroom_gift_box_after_2015").CanInteract, "Restoring flags must refresh already loaded objects.");
        yield return Read("playerroom_gift_box_after_2015");
        Assert.IsTrue(flow.HasFlag("gift_box_after_2015_inspected"));
        Assert.AreEqual(TravelValidationResultType.Success,
            Object.FindObjectOfType<TravelValidationCoordinator>().Evaluate(
                StoryStage.HomePresentAfter2015,
                AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/CFG_Item_Bookmark.asset"), 2016, 12, 31).Type);
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator ThirdPresent_BearThenPaper_UpdatesAlreadyInspectedBooks()
    {
        EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        yield return new EnterPlayMode();
        yield return Prepare(StoryStage.HomePresentAfterDorm);
        yield return Load("ParentRoom");
        Assert.IsFalse(Target("parentsroom_old_newspaper_after_dorm").CanInteract);
        yield return Load("Study");
        Assert.IsFalse(Target("bookshelf_default").CanInteract);
        yield return Read("study_traditional_books_before_newspaper_after_dorm");
        Assert.IsFalse(Target("study_traditional_books_after_newspaper_after_dorm").CanInteract);
        yield return Load("PlayerRoom");
        Target("playerroom_bear_after_dorm").Interact();
        DialogueUI.ResolveActive().Close();
        yield return null;
        Assert.IsFalse(GameFlowController.Instance.HasFlag("pink_bear_collected"));
        AssertNearest("playerroom_bear_after_dorm");
        yield return Read("playerroom_bear_after_dorm");
        Assert.IsTrue(GameFlowController.Instance.HasFlag("pink_bear_collected"));
        Assert.IsTrue(Object.FindObjectOfType<InventoryModel>().Contains(AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/CFG_Item_PinkBear.asset")));
        yield return Load("ParentRoom");
        yield return Read("parentsroom_old_newspaper_after_dorm");
        // Satisfy the existing independent folder requirement, then verify that
        // the newly revealed book clue still gates completion.
        Assert.IsTrue(Object.FindObjectOfType<InventoryModel>().TryAdd(
            AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/CFG_Item_Folder.asset")));
        GameFlowController.Instance.SetFlag("folder_collected", true);
        Assert.AreEqual(TravelValidationResultType.ExplorationIncomplete,
            Object.FindObjectOfType<TravelValidationCoordinator>().Evaluate(
                StoryStage.HomePresentAfterDorm,
                AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/CFG_Item_PinkBear.asset"), 2014, 4, 5).Type);
        yield return Load("Study");
        Assert.IsFalse(Target("study_traditional_books_before_newspaper_after_dorm").CanInteract);
        AssertNearest("study_traditional_books_after_newspaper_after_dorm");
        yield return Read("study_traditional_books_after_newspaper_after_dorm");
        Assert.IsTrue(GameFlowController.Instance.HasFlag("traditional_books_after_newspaper_after_dorm_inspected"));
        Assert.AreEqual(TravelValidationResultType.Success,
            Object.FindObjectOfType<TravelValidationCoordinator>().Evaluate(
                StoryStage.HomePresentAfterDorm,
                AssetDatabase.LoadAssetAtPath<ItemData>("Assets/Items/CFG_Item_PinkBear.asset"), 2014, 4, 5).Type);
        yield return new ExitPlayMode();
    }

    [Test]
    public void FlagNames_AreNormalizedForWritesAndRestoredSaves()
    {
        var go = new GameObject("Flag normalization");
        try
        {
            var flow = go.AddComponent<GameFlowController>();
            flow.RestoreState(StoryStage.HomePresentInitial, 2016, new[] { " draft_read  " });
            Assert.IsTrue(flow.HasFlag("draft_read"));
            flow.SetFlag(" draft_read ", false);
            Assert.IsFalse(flow.HasFlag("draft_read"));
            flow.SetFlag(" draft_read ", true);
            CollectionAssert.AreEqual(new[] { "draft_read" }, flow.ExportFlags());
        }
        finally { Object.DestroyImmediate(go); }
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        if (Application.isPlaying) { GameRoot.DestroyCurrent(); yield return new ExitPlayMode(); }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        yield return null;
    }

    private static IEnumerator Prepare(StoryStage stage)
    {
        yield return null;
        // These tests never write the player's production checkpoint.
        foreach (var save in Object.FindObjectsOfType<AutoSaveController>()) save.enabled = false;
        GameSaveStore.CompleteRestore();
        GameFlowController.Instance.RestoreState(stage, 2016, Array.Empty<string>());
        Assert.IsTrue(Object.FindObjectOfType<InventoryModel>().TryReplaceItems(Array.Empty<ItemData>()));
        yield return null;
    }
    private static IEnumerator Load(string room)
    {
        var load = SceneManager.LoadSceneAsync("SCN_L01_" + room);
        while (!load.isDone) yield return null;
        yield return null;
        yield return null;
    }
    private static WorldInteractable2D Target(string id) =>
        Object.FindObjectsOfType<WorldInteractable2D>(true).Single(w => w.ObjectId == id);

    private static IEnumerator Read(string id, int choice = 0)
    {
        var target = Target(id);
        Assert.IsTrue(target.CanInteract, "Unavailable: " + id);
        DialogueUI.ResolveActive().Close();
        target.Interact();
        var ui = DialogueUI.ResolveActive();
        if (!ui.IsOpen && target is StoryPickup2D)
        {
            Assert.IsFalse(target.CanInteract, "Direct pickup must no longer be available.");
            yield return null;
            yield break;
        }
        Assert.IsTrue(ui.IsOpen, "Did not open: " + id);
        yield return null;
        for (int i = 0; ui.IsOpen && i < 80; i++)
        {
            var choices = (DialogueChoiceUI)typeof(DialogueUI).GetField("choiceUI", Private).GetValue(ui);
            if (choices.IsOpen)
            {
                choices.Hide();
                typeof(DialogueUI).GetMethod("SelectConfiguredChoice", Private).Invoke(ui, new object[] { choice });
            }
            else typeof(DialogueUI).GetMethod("AdvanceLine", Private).Invoke(ui, null);
            // EditMode's enumerator can tick while the Game view is paused;
            // drive the same deferred completion used by the runtime explicitly.
            typeof(DialogueUI).GetMethod("LateUpdate", Private).Invoke(ui, null);
            yield return null;
        }
        Assert.IsFalse(ui.IsOpen, "Dialogue did not finish: " + id);
        Debug.Log("Exploration read " + id + ": " + string.Join(",", GameFlowController.Instance.ExportFlags()));
        yield return null;
    }
    private static void AssertNearest(string id)
    {
        var player = Object.FindObjectOfType<PlayerInteractor2D>();
        player.transform.position = Target(id).GetComponent<Collider2D>().bounds.center;
        Physics2D.SyncTransforms();
        typeof(PlayerInteractor2D).GetMethod("FindNearestTarget", Private).Invoke(player, null);
        var actual = (WorldInteractable2D)typeof(PlayerInteractor2D).GetField("currentTarget", Private).GetValue(player);
        Assert.NotNull(actual, "No detected interaction for " + id);
        Assert.AreEqual(id, actual.ObjectId, "A stale interaction is blocking the next clue.");
    }
}
#endif
