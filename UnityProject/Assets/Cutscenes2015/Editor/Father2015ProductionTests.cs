#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using GameOff.Cutscenes2015;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class Father2015ProductionTests
{
    [UnityTest]
    public IEnumerator FormalRooms_VisitBranches_DepartureOriginalNarration_NoTimeout()
    {
        EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        yield return new EnterPlayMode();
        yield return VerifyFormalRooms();
        yield return new ExitPlayMode();
    }

    private static IEnumerator VerifyFormalRooms()
    {
        yield return null;
        // These tests do not write a player's real checkpoint.
        Object.FindObjectOfType<AutoSaveController>().enabled = false;
        GameFlowController flow = GameFlowController.Instance;
        flow.RestoreState(StoryStage.HomePast2015, 2015,
            new[] { "music_2015_intro_completed", "homework_2015_attempted", "homework_2015_unlocked",
                "homework_2015_resumed", "music_2015_replay_completed", "father_2015_called" });
        yield return Load("SCN_L01_PlayerRoom");
        yield return null;
        var visit = Object.FindObjectOfType<Father2015Cutscene>();
        var bridge = StoryEventPlaybackBridge.Instance;
        var player = Object.FindObjectOfType<PlayerMovement2D>();
        var dialogue = DialogueUI.ResolveActive();
        Assert.IsTrue(bridge.IsPlaying && visit.IsPlaying, "Music introduction must automatically request the formal visit.");
        Assert.IsFalse(dialogue.IsOpen, "Father walks without the old door dialogue.");
        Assert.IsFalse(player.enabled);
        float deadline = Time.realtimeSinceStartup + 20;
        while (visit.IsPlaying && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsFalse(visit.IsPlaying);
        Assert.IsFalse(bridge.IsPlaying);
        Assert.AreEqual("要不要关掉音乐？", Text(dialogue));
        Assert.IsFalse(flow.HasFlag("father_2015_left_room"));
        yield return SelectBranch(dialogue, 1, new[] { "不知道他为什么在那里叹气……", "你只是感到有些疑惑" });
        Assert.IsTrue(flow.HasFlag("father_2015_left_room"), "No branch must also complete the event.");

        // Exercise the other branch using its real configured dialogue, without
        // repeating the movement or replacing its original text.
        foreach (var trigger in Object.FindObjectsOfType<StoryAutoDialogueTrigger>()) trigger.enabled = false;
        var door = Object.FindObjectsOfType<DialogueWorldInteractable2D>()
            .Single(w => w.ObjectId == "playerroom_father_at_door_2015");
        door.GetComponent<Interactable2D>().Interact(dialogue);
        yield return SelectBranch(dialogue, 0, new[] { "父亲离开了你的房间。", "你呆在原地，不知道发生了什么。", "不知道他为什么在那里叹气……" });

        flow.RestoreState(StoryStage.HomePast2015, 2015,
            new[] { "music_2015_replay_completed", "father_2015_called",
                "father_clothes_2015_round1", "father_clothes_2015_round2" });
        yield return Load("SCN_L01_ParentRoom");
        yield return null;
        yield return null;
        var departure = Object.FindObjectOfType<Father2015Cutscene>();
        var stationary = (GameObject)new SerializedObject(departure).FindProperty("stationaryFather").objectReferenceValue;
        Assert.IsTrue(stationary.activeSelf);
        Assert.AreEqual("那我就扔了。", Text(dialogue));
        dialogue.NextLine();
        yield return null;
        Assert.IsTrue(bridge.IsPlaying && departure.IsPlaying);
        Assert.IsFalse(stationary.activeSelf);
        Assert.IsFalse(Panel(dialogue).activeSelf, "Close the father text before walking.");
        Assert.IsFalse(player.enabled);
        Assert.IsFalse(player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsFalse(SceneTransitionController.Instance.TryTransition("SCN_L01_Corridor", "FromParentRoom"));
        deadline = Time.realtimeSinceStartup + 15;
        while (dialogue.IsWaitingForPresentation && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.AreEqual("外面响起了收拾塑料袋的声音。", Text(dialogue));
        Assert.IsTrue(Panel(dialogue).activeSelf);
        Assert.IsFalse(flow.HasFlag("father_clothes_2015_completed"));

        // Regression: the previous bridge silently reported success at 60s.
        deadline = Time.realtimeSinceStartup + 61;
        while (Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(bridge.IsPlaying && departure.IsPlaying, "Reading for over a minute must not complete the sequence.");
        Assert.IsFalse(player.enabled);
        Assert.IsFalse(flow.HasFlag("father_clothes_2015_completed"));
        dialogue.NextLine();
        yield return null;
        yield return null;
        Assert.IsFalse(dialogue.IsOpen, "Original narration must close once, with no duplicate page.");
        Assert.IsFalse(bridge.IsPlaying || departure.IsPlaying);
        Assert.IsTrue(flow.HasFlag("father_clothes_2015_completed"));
        Assert.IsTrue(player.enabled && player.GetComponent<Rigidbody2D>().simulated);
        yield return Load("SCN_L01_ParentRoom");
        yield return null;
        yield return null;
        departure = Object.FindObjectOfType<Father2015Cutscene>();
        stationary = (GameObject)new SerializedObject(departure).FindProperty("stationaryFather").objectReferenceValue;
        Assert.IsFalse(stationary.activeSelf, "Completed father stays absent after re-entering the room.");
        Assert.IsFalse(dialogue.IsOpen || bridge.IsPlaying);

        // Cancellation restores the NPC and input without setting success.
        flow.RestoreState(StoryStage.HomePast2015, 2015,
            new[] { "father_clothes_2015_round1", "father_clothes_2015_round2" });
        yield return null;
        yield return null;
        dialogue.NextLine();
        yield return null;
        Assert.IsTrue(departure.IsPlaying);
        bridge.CancelEvent(Father2015Cutscene.ClothesEventId);
        yield return null;
        Assert.IsFalse(departure.IsPlaying || bridge.IsPlaying || dialogue.IsOpen);
        Assert.IsTrue(stationary.activeSelf && player.enabled && player.GetComponent<Rigidbody2D>().simulated);
        Assert.IsFalse(flow.HasFlag("father_clothes_2015_completed"));
        GameRoot.DestroyCurrent();
        yield return null;
    }

    private static IEnumerator SelectBranch(DialogueUI dialogue, int index, string[] expected)
    {
        yield return null;
        dialogue.NextLine();
        yield return null;
        var choices = Object.FindObjectOfType<DialogueChoiceUI>();
        Assert.IsTrue(choices.IsOpen);
        yield return null;
        typeof(DialogueChoiceUI).GetMethod("Select", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(choices, new object[] { index });
        yield return null;
        foreach (string line in expected)
        {
            Assert.AreEqual(line, Text(dialogue));
            dialogue.NextLine();
            yield return null;
        }
        yield return null;
        Assert.IsFalse(dialogue.IsOpen);
    }

    private static IEnumerator Load(string scene)
    {
        AsyncOperation operation = SceneManager.LoadSceneAsync(scene);
        while (!operation.isDone) yield return null;
    }

    [UnityTest]
    public IEnumerator QuickTest_UsesFormalTransitionAndOriginalDialogue()
    {
        EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        yield return new EnterPlayMode();
        yield return VerifyQuickTest();
        yield return new ExitPlayMode();
    }

    private static IEnumerator VerifyQuickTest()
    {
        yield return null;
        typeof(Father2015QuickTest).GetMethod("Launch", BindingFlags.NonPublic | BindingFlags.Static)
            .Invoke(null, new object[] { "visit" });
        float visitDeadline = Time.realtimeSinceStartup + 15;
        while (SceneTransitionController.Instance.IsTransitioning && Time.realtimeSinceStartup < visitDeadline) yield return null;
        yield return null;
        yield return null;
        Assert.AreEqual("SCN_L01_PlayerRoom", SceneManager.GetActiveScene().name);
        Assert.IsTrue(Object.FindObjectOfType<Father2015Cutscene>().IsPlaying);
        Assert.IsFalse(DialogueUI.ResolveActive().IsOpen);
        StoryEventPlaybackBridge.Instance.CancelEvent(Father2015Cutscene.VisitEventId);
        Assert.IsFalse(GameFlowController.Instance.HasFlag("father_2015_left_room"));
        typeof(Father2015QuickTest).GetMethod("Launch", BindingFlags.NonPublic | BindingFlags.Static)
            .Invoke(null, new object[] { "departure" });
        float deadline = Time.realtimeSinceStartup + 15;
        while (SceneTransitionController.Instance.IsTransitioning && Time.realtimeSinceStartup < deadline) yield return null;
        yield return null;
        yield return null;
        Assert.AreEqual("SCN_L01_ParentRoom", SceneManager.GetActiveScene().name);
        Assert.AreEqual(StoryStage.HomePast2015, GameFlowController.Instance.CurrentStage);
        Assert.IsFalse(Object.FindObjectOfType<AutoSaveController>().enabled);
        string storagePath = (string)typeof(AutoSaveController).GetField("storagePath", BindingFlags.NonPublic | BindingFlags.Instance)
            .GetValue(Object.FindObjectOfType<AutoSaveController>());
        StringAssert.StartsWith(Application.temporaryCachePath, storagePath, "Explicit title flush must not overwrite the player's save.");
        var dialogue = DialogueUI.ResolveActive();
        Assert.AreEqual("那我就扔了。", Text(dialogue));
        dialogue.NextLine();
        yield return null;
        Assert.IsTrue(Object.FindObjectOfType<Father2015Cutscene>().IsPlaying);
        StoryEventPlaybackBridge.Instance.CancelEvent(Father2015Cutscene.ClothesEventId);
        Assert.IsFalse(GameFlowController.Instance.HasFlag("father_clothes_2015_completed"));
        GameRoot.DestroyCurrent();
        yield return null;
    }

    private static string Text(DialogueUI dialogue) =>
        ((TMP_Text)new SerializedObject(dialogue).FindProperty("contentText").objectReferenceValue).text;
    private static GameObject Panel(DialogueUI dialogue) =>
        (GameObject)new SerializedObject(dialogue).FindProperty("dialoguePanel").objectReferenceValue;

    [Test]
    public void HandlerException_CancelsWithoutCompleting()
    {
        var root = new GameObject("Bridge failure test");
        try
        {
            var bridge = root.AddComponent<StoryEventPlaybackBridge>();
            int successes = 0, cancellations = 0;
            bridge.OnEventCompleted += id => successes++;
            bridge.OnEventCancelled += id => cancellations++;
            bridge.RegisterHandler("broken", id => { throw new InvalidOperationException("expected presentation failure"); });
            LogAssert.Expect(LogType.Exception, new Regex("InvalidOperationException: expected presentation failure"));
            bridge.PlayEvent("broken");
            Assert.AreEqual(0, successes);
            Assert.AreEqual(1, cancellations);
            Assert.IsFalse(bridge.IsPlaying);
        }
        finally { Object.DestroyImmediate(root); }
    }
}
#endif
