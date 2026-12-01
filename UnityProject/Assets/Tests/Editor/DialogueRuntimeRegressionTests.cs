#if UNITY_INCLUDE_TESTS
using System.Collections;
using System.Reflection;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class DialogueRuntimeRegressionTests
{
    private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;

    [UnityTest]
    public IEnumerator SavedLivingRoom_CanOpenAnActualConfiguredInteraction()
    {
        EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        yield return new EnterPlayMode();
        yield return VerifyLivingRoom();
        yield return new ExitPlayMode();
    }

    private static IEnumerator VerifyLivingRoom()
    {
        yield return null;
        yield return null;
        DialogueUI dialogue = DialogueUI.ResolveActive();
        Assert.NotNull(dialogue);
        DialogueWorldInteractable2D target = Object.FindObjectsOfType<DialogueWorldInteractable2D>()
            .FirstOrDefault(world => world.CanInteract && HasDialogueLines(world));
        Assert.NotNull(target, "The saved living room should contain an available configured dialogue interaction.");
        Debug.Log("Living room interaction verified: " + target.name + " / " + target.ObjectId);
        target.Interact();
        Assert.IsTrue(dialogue.IsOpen);
        TMP_Text content = (TMP_Text)typeof(DialogueUI).GetField("contentText", PrivateInstance).GetValue(dialogue);
        Assert.IsTrue(content.gameObject.activeInHierarchy);
        Assert.IsFalse(string.IsNullOrWhiteSpace(content.text));
        dialogue.NextLine();
        yield return null;
        Assert.IsTrue(dialogue.IsOpen, "The scene's first dialogue page must remain open after its opening key.");
        Canvas.ForceUpdateCanvases();
        GameObject panel = (GameObject)typeof(DialogueUI).GetField("dialoguePanel", PrivateInstance).GetValue(dialogue);
        Vector3[] corners = new Vector3[4];
        ((RectTransform)panel.transform).GetWorldCorners(corners);
        Assert.GreaterOrEqual(corners[0].x, -0.1f);
        Assert.GreaterOrEqual(corners[0].y, -0.1f);
        Assert.LessOrEqual(corners[2].x, Screen.width + 0.1f);
        Assert.LessOrEqual(corners[2].y, Screen.height + 0.1f);
        dialogue.Close();
        GameRoot.DestroyCurrent();
        yield return null;
    }

    private static bool HasDialogueLines(DialogueWorldInteractable2D world)
    {
        Interactable2D interaction = world.GetComponent<Interactable2D>();
        if (interaction == null) return false;
        SerializedObject data = new SerializedObject(interaction);
        return data.FindProperty("dialogueEntries").arraySize > 0 ||
            data.FindProperty("dialogueLines").arraySize > 0;
    }

    [UnityTest]
    public IEnumerator ProductionUI_InteractionDetection_AndOpeningKeyDoesNotSkipDialogue()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/_Game/Prefabs/System/PF_System_GameRoot.prefab"));
        PlayerMovement2D player = root.GetComponentInChildren<PlayerMovement2D>();
        SerializedObject legacyPlayer = new SerializedObject(player.GetComponent<PlayerInteractor2D>());
        legacyPlayer.FindProperty("interactionLayers").intValue = 0;
        legacyPlayer.ApplyModifiedPropertiesWithoutUndo();
        GameObject target = new GameObject("Dialogue regression target");
        target.transform.position = player.transform.position + Vector3.right * 0.5f;
        target.AddComponent<CircleCollider2D>().isTrigger = true;
        Interactable2D lines = target.AddComponent<Interactable2D>();
        SerializedObject data = new SerializedObject(lines);
        data.FindProperty("dialogueLines").arraySize = 1;
        data.FindProperty("dialogueLines").GetArrayElementAtIndex(0).stringValue = "Regression dialogue";
        data.ApplyModifiedPropertiesWithoutUndo();
        target.AddComponent<DialogueWorldInteractable2D>();
        yield return new EnterPlayMode();
        yield return VerifyProductionUI();
        yield return new ExitPlayMode();
    }

    [UnityTearDown]
    public IEnumerator LeavePlayModeAfterFailure()
    {
        if (Application.isPlaying)
        {
            GameRoot.DestroyCurrent();
            yield return new ExitPlayMode();
        }
        // Do not keep a restored edit-mode GameRoot alive while another test
        // loads its scene and TMP rebuilds cached dynamic atlas materials.
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return null;
    }

    private static IEnumerator VerifyProductionUI()
    {
        yield return null;
        PlayerInteractor2D player = Object.FindObjectOfType<PlayerInteractor2D>();
        DialogueUI dialogue = Object.FindObjectOfType<DialogueUI>();
        Assert.NotNull(dialogue);
        Assert.IsTrue(dialogue.isActiveAndEnabled);
        Physics2D.SyncTransforms();
        typeof(PlayerInteractor2D).GetMethod("FindNearestTarget", PrivateInstance).Invoke(player, null);
        WorldInteractable2D target = (WorldInteractable2D)typeof(PlayerInteractor2D)
            .GetField("currentTarget", PrivateInstance).GetValue(player);
        Assert.NotNull(target, "The production player must detect the nearby dialogue object, even with a legacy Nothing mask.");
        target.Interact();
        Assert.IsTrue(dialogue.IsOpen);
        TMP_Text content = (TMP_Text)typeof(DialogueUI).GetField("contentText", PrivateInstance).GetValue(dialogue);
        GameObject panel = (GameObject)typeof(DialogueUI).GetField("dialoguePanel", PrivateInstance).GetValue(dialogue);
        Assert.AreEqual("Regression dialogue", content.text);
        Assert.IsTrue(panel.activeInHierarchy);
        Assert.IsTrue(content.gameObject.activeInHierarchy,
            "The bound text must belong to the visible panel, not a disabled origin/template panel.");
        Assert.IsTrue(content.transform.IsChildOf(panel.transform));

        // Simulate the movement script receiving the same Enter that opened UI.
        dialogue.NextLine();
        yield return null;
        yield return null;
        Assert.IsTrue(dialogue.IsOpen, "The opening key must not immediately finish a one-line dialogue.");
        Assert.IsTrue(panel.activeInHierarchy);
        Canvas.ForceUpdateCanvases();
        Vector3[] corners = new Vector3[4];
        ((RectTransform)panel.transform).GetWorldCorners(corners);
        Canvas canvas = panel.GetComponentInParent<Canvas>();
        Debug.Log($"Dialogue layout: screen={Screen.width}x{Screen.height}; canvas={canvas.pixelRect}; canvasRect={((RectTransform)canvas.transform).rect}; panel={corners[0]} to {corners[2]}; parent={((RectTransform)panel.transform.parent).rect}");
        Assert.Greater(corners[2].x, 0);
        Assert.Greater(corners[2].y, 0);
        Assert.Less(corners[0].x, Screen.width);
        Assert.Less(corners[0].y, Screen.height);
        dialogue.NextLine();
        yield return null;
        yield return null;
        Assert.IsFalse(dialogue.IsOpen);
        Assert.IsFalse(panel.activeSelf);

        int completed = 0;
        dialogue.Open("Test", new[] { "First", "Second" }, () => completed++);
        yield return null;
        dialogue.NextLine();
        Assert.AreEqual("Second", content.text);
        dialogue.Close();
        yield return null;
        Assert.AreEqual(0, completed, "Cancelling dialogue must not report normal completion.");
        dialogue.Open("Test", new[] { "Complete" }, () => completed++);
        yield return null;
        dialogue.NextLine();
        yield return null;
        yield return null;
        Assert.AreEqual(1, completed);

        // A stale/inactive inspector reference must not send dialogue to an
        // invisible scene copy instead of the persistent production UI.
        GameObject inactive = new GameObject("Inactive dialogue copy");
        DialogueUI inactiveUI = inactive.AddComponent<DialogueUI>();
        inactive.SetActive(false);
        DialogueWorldInteractable2D world = (DialogueWorldInteractable2D)target;
        SerializedObject reference = new SerializedObject(world);
        reference.FindProperty("_dialogueUI").objectReferenceValue = inactiveUI;
        reference.ApplyModifiedPropertiesWithoutUndo();
        world.Interact();
        Assert.IsTrue(dialogue.IsOpen);
        Assert.AreSame(dialogue, world.DialogueUI);
        Assert.IsFalse(inactiveUI.IsOpen);
        dialogue.Close();

        DialogueChoiceUI choices = (DialogueChoiceUI)typeof(DialogueUI)
            .GetField("choiceUI", PrivateInstance).GetValue(dialogue);
        Assert.IsTrue(choices.IsConfigured);
        dialogue.Open(new[] { new DialogueLine { speakerName = "Test", text = "Choose" } },
            new[] { new DialogueChoice { text = "Continue" } }, () => completed++);
        yield return null;
        dialogue.NextLine();
        Assert.IsTrue(choices.IsOpen);
        GameObject choicePanel = (GameObject)typeof(DialogueChoiceUI).GetField("choicePanel", PrivateInstance).GetValue(choices);
        Assert.IsTrue(choicePanel.activeInHierarchy, "The choice panel must be visible in the hierarchy.");
        yield return null;
        typeof(DialogueChoiceUI).GetMethod("Select", PrivateInstance).Invoke(choices, new object[] { 0 });
        yield return null;
        yield return null;
        Assert.IsFalse(dialogue.IsOpen);
        Assert.AreEqual(2, completed);
        GameRoot.DestroyCurrent();
        yield return null;
    }
}
#endif
