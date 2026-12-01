#if UNITY_INCLUDE_TESTS
using System.Collections;
using System.Linq;
using GameOff.Cutscenes2015;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class Father2015CutsceneTests
{
    [UnityTest]
    public IEnumerator IndependentSequences_LockUntilNarration_AndRestoreOnAbort()
    {
        Father2015AssetBuilder.Build();
        EditorSceneManager.OpenScene("Assets/Cutscenes2015/Scenes/SCN_2015_CutscenePreview.unity");
        yield return new EnterPlayMode();
        yield return VerifySequences();
        yield return new ExitPlayMode();
    }

    // Create callback closures after the domain reload, not across EnterPlayMode.
    private static IEnumerator VerifySequences()
    {
        yield return null;
        Father2015Cutscene visit = Object.FindObjectsOfType<Father2015Cutscene>().Single(c => c.EventId == Father2015Cutscene.VisitEventId);
        Father2015Cutscene departure = Object.FindObjectsOfType<Father2015Cutscene>().Single(c => c.EventId == Father2015Cutscene.ClothesEventId);
        PlayerMovement2D player = Object.FindObjectOfType<PlayerMovement2D>();
        DialogueUI dialogue = Object.FindObjectOfType<DialogueUI>();
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        FatherCutsceneActor2D actor = visit.GetComponentInChildren<FatherCutsceneActor2D>();
        int visitsCompleted = 0;
        Assert.IsTrue(visit.TryPlay(() => visitsCompleted++));
        Assert.IsFalse(visit.TryPlay());
        Assert.IsFalse(departure.TryPlay());
        Assert.IsFalse(player.enabled);
        Assert.IsFalse(body.simulated);
        Assert.IsFalse(actor.IsVisible);
        Assert.IsFalse(dialogue.IsOpen);
        yield return WaitForTime(3.2f);
        Assert.IsTrue(actor.IsVisible, "Father must appear after the pre-appearance wait.");
        float deadline = Time.realtimeSinceStartup + 12;
        while (visit.IsPlaying && Time.realtimeSinceStartup < deadline)
        {
            Assert.IsFalse(player.enabled);
            Assert.IsFalse(dialogue.IsOpen, "The visit must never open dialogue.");
            yield return null;
        }
        Assert.IsFalse(visit.IsPlaying);
        Assert.AreEqual(1, visitsCompleted);
        Assert.IsFalse(actor.IsVisible);
        Assert.IsTrue(player.enabled);
        Assert.IsTrue(body.simulated);
        Assert.AreEqual(Vector2.zero, body.velocity);
        Assert.IsFalse(departure.IsPlaying, "The second sequence must not start automatically.");

        int departuresCompleted = 0;
        dialogue.Open("父亲", new[] { "那我就扔了" }, () => departure.TryPlay(() => departuresCompleted++));
        Assert.IsFalse(departure.IsPlaying);
        yield return null;
        dialogue.NextLine();
        yield return null;
        yield return null;
        Assert.IsTrue(departure.IsPlaying);
        Assert.IsFalse(player.enabled);
        Assert.IsFalse(dialogue.IsOpen, "Father dialogue closes before walking.");
        FatherCutsceneActor2D leavingActor = departure.GetComponentInChildren<FatherCutsceneActor2D>();
        deadline = Time.realtimeSinceStartup + 12;
        Vector3 previousPosition = leavingActor.transform.position;
        bool walkedDownFirst = false;
        bool turnedLeft = false;
        bool walkedDownToExit = false;
        while (leavingActor.IsVisible && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
            Vector3 step = leavingActor.transform.position - previousPosition;
            Assert.LessOrEqual(step.x, 0.0001f, "Departure must not walk right.");
            Assert.LessOrEqual(step.y, 0.0001f, "Departure must not walk up.");
            if (step.x < -0.0001f) turnedLeft = true;
            if (step.y < -0.0001f)
            {
                if (turnedLeft) walkedDownToExit = true;
                else walkedDownFirst = true;
            }
            previousPosition = leavingActor.transform.position;
        }
        Assert.IsTrue(walkedDownFirst && turnedLeft && walkedDownToExit,
            "Father must follow down -> left -> down before disappearing.");
        Assert.IsFalse(leavingActor.IsVisible);
        Assert.IsFalse(dialogue.IsOpen, "Narration waits for the sound placeholder after disappearance.");
        yield return WaitForTime(0.4f);
        Assert.IsFalse(dialogue.IsOpen);
        deadline = Time.realtimeSinceStartup + 5;
        while (!dialogue.IsOpen && Time.realtimeSinceStartup < deadline) yield return null;
        Assert.IsTrue(dialogue.IsOpen);
        Assert.IsTrue(departure.IsPlaying);
        Assert.IsFalse(player.enabled);
        Assert.AreEqual(0, departuresCompleted);
        yield return null;
        dialogue.NextLine();
        yield return null;
        yield return null;
        Assert.IsFalse(departure.IsPlaying);
        Assert.AreEqual(1, departuresCompleted);
        Assert.IsTrue(player.enabled);
        Assert.IsTrue(body.simulated);
        Assert.IsFalse(GameObject.Find("Preview interactive father stand-in") != null);

        // Interruption must not send successful completion or leave input locked.
        int aborted = 0;
        visit.Aborted += id => aborted++;
        Assert.IsTrue(visit.TryPlay(() => visitsCompleted++));
        visit.gameObject.SetActive(false);
        Assert.AreEqual(1, aborted);
        Assert.AreEqual(1, visitsCompleted);
        Assert.IsTrue(player.enabled);
        Assert.IsTrue(body.simulated);
        visit.gameObject.SetActive(true);
        player.enabled = false;
        Assert.IsTrue(visit.TryPlay());
        visit.Abort();
        Assert.IsFalse(player.enabled, "A previously disabled movement component must remain disabled.");
        player.enabled = true;
        SerializedObject guarded = new SerializedObject(visit);
        guarded.FindProperty("allowWithout2015Stage").boolValue = false;
        guarded.ApplyModifiedPropertiesWithoutUndo();
        Assert.IsFalse(visit.TryPlay(), "Production instances require the 2015 stage.");
    }

    private static IEnumerator WaitForTime(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }
}
#endif
