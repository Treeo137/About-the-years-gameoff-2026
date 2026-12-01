#if UNITY_INCLUDE_TESTS
using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TMPro;
using Object = UnityEngine.Object;

public sealed class AudioTravelProductionTests
{
    [Test]
    public void FormalAssets_AllAudioAndCatalogReferencesResolve()
    {
        var settings = Resources.Load<GameAudioSettings>("GameAudioSettings");
        Assert.IsNotNull(settings);
        foreach (var field in typeof(GameAudioSettings).GetFields().Where(f => f.FieldType == typeof(AudioClip)))
            Assert.IsNotNull(field.GetValue(settings), field.Name);
        Assert.IsTrue(GameSaveCatalog.Load().TryResolve(Array.Empty<string>(), out _), "Deleted items must not invalidate every checkpoint.");
        var root = GameSaveCatalog.Load().gameRootPrefab;
        Assert.IsNotNull(root.GetComponent<AutoSaveController>());
        Assert.IsNotNull(root.GetComponent<GameAudioController>());
        Assert.IsNotNull(root.GetComponent<EndingSequenceController>());
        Assert.AreEqual(1, root.GetComponent<GameFlowController>().CalendarTravelRules[0].day);
        Assert.IsEmpty(root.GetComponentInChildren<InventoryModel>(true).GetAllItems());
        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject), transform.name);
    }

    [UnityTest]
    public IEnumerator FormalScene_AllCalendarStagesValidate_InitialFatherHidden_MusicFollowsStage()
    {
        EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        yield return new EnterPlayMode();
        yield return null;
        Object.FindObjectOfType<AutoSaveController>().enabled = false;
        var flow = GameFlowController.Instance;
        var coordinator = Object.FindObjectOfType<TravelValidationCoordinator>();
        Assert.IsNotNull(coordinator);
        Assert.IsEmpty(Object.FindObjectOfType<InventoryModel>().GetAllItems(), "Formal new games must start with an empty inventory.");
        var choiceUI = Object.FindObjectOfType<DialogueChoiceUI>();
        var dialogueUI = Object.FindObjectOfType<DialogueUI>();
        Assert.IsTrue(dialogueUI.OpenChoices(new[] { "是", "否" }, _ => { }));
        Canvas.ForceUpdateCanvases();
        var panel = (GameObject)new SerializedObject(choiceUI).FindProperty("choicePanel").objectReferenceValue;
        var labels = panel.GetComponentsInChildren<TMP_Text>(true).Where(t => t.text == "是" || t.text == "否").ToArray();
        Assert.AreEqual(2, labels.Length);
        var body = (TMP_Text)new SerializedObject(Object.FindObjectOfType<DialogueUI>()).FindProperty("contentText").objectReferenceValue;
        foreach (var label in labels) Assert.AreEqual(body.fontSize, label.fontSize);
        Assert.Less(labels[0].transform.position.x, labels[1].transform.position.x);
        Assert.AreEqual(labels[0].transform.position.y, labels[1].transform.position.y, 0.01f);
        choiceUI.Hide();
        dialogueUI.Close();
        foreach (var father in Resources.FindObjectsOfTypeAll<FatherNpcVisibility>().Where(f => f.gameObject.scene.IsValid()))
            Assert.IsFalse(father.gameObject.activeSelf);
        foreach (CalendarTravelRule rule in flow.CalendarTravelRules)
        {
            flow.RestoreState(rule.fromStage, 2016, Array.Empty<string>());
            var result = coordinator.SubmitAnswer(Guid.NewGuid().ToString(), rule.fromStage,
                rule.requiredRelic, rule.year, rule.month, rule.day);
            Assert.AreEqual(TravelValidationResultType.ExplorationIncomplete, result.Type,
                rule.fromStage + ": " + coordinator.LastError);
            Assert.IsFalse(coordinator.HasConfigurationError);
            Assert.AreEqual(TravelValidationResultType.IncorrectAnswer,
                coordinator.Evaluate(rule.fromStage, rule.requiredRelic, 2000, 1, 1).Type);
        }
        flow.RestoreState(StoryStage.HomePast2014, 2014, Array.Empty<string>());
        Assert.IsTrue(GameAudioController.Instance.IsBackgroundMusicPlaying);
        Assert.AreEqual(Resources.Load<GameAudioSettings>("GameAudioSettings").past2014,
            GameAudioController.Instance.GetComponents<AudioSource>().First(s => s.loop).clip);
        GameRoot.DestroyCurrent();
        yield return null;
        yield return new ExitPlayMode();
    }
}
#endif
