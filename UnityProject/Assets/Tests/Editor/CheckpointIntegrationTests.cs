#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class CheckpointIntegrationTests
{
    [UnityTest]
    public IEnumerator SuccessfulMapChangeSaves_FailedMapKeepsCheckpoint_ResumeRestoresState()
    {
        // EditMode's scene backup can recreate persistent components. Exercise
        // the real checkpoint path in a separately named validation project.
        // Never write the player's default checkpoint when run in the game project.
        if (!Application.isBatchMode || Application.productName != "GameOffValidation20261202")
            Assert.Ignore("此集成测试需在 GameOffValidation20261202 独立副本运行，避免覆盖玩家存档。");
        string path = GameSaveStore.AutoSavePath;
        foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
            if (File.Exists(candidate)) File.Delete(candidate);
        EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        yield return new EnterPlayMode();
        yield return null;
        Assert.AreEqual("GameOffValidation20261202", Application.productName, "Play mode must retain the isolated product name.");
        path = GameSaveStore.AutoSavePath;
        AutoSaveController saves = Object.FindObjectOfType<AutoSaveController>();
        Assert.IsNotNull(saves);
        GameFlowController flow = GameFlowController.Instance;
        InventoryModel inventory = Object.FindObjectOfType<InventoryModel>();
        GameSaveCatalog catalog = GameSaveCatalog.Load();
        flow.RestoreState(StoryStage.HomePast2015, 2015, new[] { "father_2015_left_room" });
        Assert.IsTrue(catalog.TryResolve(new[] { "old_photo" }, out var items));
        Assert.IsTrue(inventory.TryReplaceItems(items));
        Assert.IsTrue(SceneTransitionController.Instance.TryTransition("SCN_L01_PlayerRoom", "FromCorridor"));
        float deadline = Time.realtimeSinceStartup + 15;
        while (!File.Exists(path) && Time.realtimeSinceStartup < deadline)
        {
            saves = Object.FindObjectOfType<AutoSaveController>();
            // Entering this room starts narration. A checkpoint must wait until
            // the player finishes it, rather than save halfway through dialogue.
            var dialogue = DialogueUI.ResolveActive();
            if (dialogue != null && dialogue.IsOpen)
            {
                const BindingFlags privateMethod = BindingFlags.NonPublic | BindingFlags.Instance;
                var choices = (DialogueChoiceUI)typeof(DialogueUI).GetField("choiceUI", privateMethod).GetValue(dialogue);
                if (choices.IsOpen)
                {
                    choices.Hide();
                    typeof(DialogueUI).GetMethod("SelectConfiguredChoice", privateMethod).Invoke(dialogue, new object[] { 0 });
                }
                else typeof(DialogueUI).GetMethod("AdvanceLine", privateMethod).Invoke(dialogue, null);
                typeof(DialogueUI).GetMethod("LateUpdate", privateMethod).Invoke(dialogue, null);
            }
            yield return null;
        }
        Assert.IsTrue(File.Exists(path), "Successful map entry must produce a complete checkpoint. " +
            "expectedPath=" + path + " actualPath=" + GameSaveStore.AutoSavePath +
            "transition=" + SceneTransitionController.Instance.IsTransitioning +
            " dialogue=" + (DialogueUI.ResolveActive() != null && DialogueUI.ResolveActive().IsOpen) +
            " inventory=" + Object.FindObjectOfType<InventoryUI>().IsOpen +
            " bridge=" + StoryEventPlaybackBridge.Instance.IsPlaying +
            " pending=" + typeof(AutoSaveController).GetField("pendingCheckpoint", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(saves) +
            " camera=" + (saves.GetComponentInChildren<Camera>(true) != null));
        Assert.IsTrue(GameSaveStore.TryRead(path, catalog, Application.CanStreamedLevelBeLoaded, out var snapshot));
        Assert.AreEqual("SCN_L01_PlayerRoom", snapshot.sceneName);
        Assert.AreEqual(StoryStage.HomePast2015, snapshot.stage);
        CollectionAssert.AreEqual(new[] { "old_photo" }, snapshot.itemIds);
        string beforeFailure = File.ReadAllText(path);

        LogAssert.Expect(LogType.Error, new Regex("目标地图缺少出生点"));
        Assert.IsTrue(SceneTransitionController.Instance.TryTransition("SCN_L01_LivingRoom", "MissingTestEntry"));
        deadline = Time.realtimeSinceStartup + 15;
        while (SceneTransitionController.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline)
            yield return null;
        Assert.IsFalse(SceneTransitionController.Instance.IsTransitioning);
        Assert.AreEqual("SCN_L01_PlayerRoom", SceneManager.GetActiveScene().name);
        Assert.AreEqual(beforeFailure, File.ReadAllText(path), "Failed transitions must not overwrite the checkpoint.");

        // Bootstrap a fresh persistent root, as title ContinueGame does.
        GameRoot.DestroyCurrent();
        yield return null;
        GameSaveStore.PrepareRestore(snapshot);
        Object.Instantiate(catalog.gameRootPrefab);
        saves = Object.FindObjectOfType<AutoSaveController>();
        yield return SceneManager.LoadSceneAsync(snapshot.sceneName);
        yield return null;
        yield return null;
        Assert.IsFalse(GameSaveStore.IsRestoring);
        Assert.AreEqual(2015, GameFlowController.Instance.CurrentYear);
        Assert.IsTrue(GameFlowController.Instance.HasFlag("father_2015_left_room"));
        Assert.IsTrue(Object.FindObjectOfType<InventoryModel>().Contains(items[0]));
        Assert.Less(Vector3.Distance(snapshot.playerPosition,
            SceneTransitionController.Instance.PlayerTransform.position), 0.01f);
        Assert.AreEqual(beforeFailure, File.ReadAllText(path), "Continuing must not create a fresh-game overwrite.");
        GameRoot.DestroyCurrent();
        yield return null;
        yield return new ExitPlayMode();
        foreach (string candidate in new[] { path, path + ".bak", path + ".tmp" })
            if (File.Exists(candidate)) File.Delete(candidate);
    }
}
#endif
