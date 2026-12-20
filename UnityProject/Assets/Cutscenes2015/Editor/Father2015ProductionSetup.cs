using System;
using System.Linq;
using GameOff.Cutscenes2015;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Father2015ProductionSetup
{
    private const string CutsceneFolder = "Assets/Cutscenes2015/Prefabs/";
    private const string StoryFolder = "Assets/Prefabs/StoryRooms/";
    public const string PlayerRoomScene = "Assets/SCN_L01_PlayerRoom.unity";
    public const string ParentsRoomScene = "Assets/SCN_L01_ParentRoom.unity";

    [MenuItem("GameOff/2015演出/接入正式地图")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请先停止 Play Mode。");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        ConfigureStory();
        ConfigureRoom(PlayerRoomScene, false);
        ConfigureRoom(ParentsRoomScene, true);
        AssetDatabase.SaveAssets();
        Debug.Log("2015正式演出已接入两张地图；第二段使用原剧情旁白。");
    }

    private static void ConfigureStory()
    {
        string path = StoryFolder + "PF_Story_PlayerRoom.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var world = root.GetComponentsInChildren<DialogueWorldInteractable2D>(true)
                .Single(w => w.ObjectId == "playerroom_father_at_door_2015");
            var serialized = new SerializedObject(world.GetComponent<Interactable2D>());
            var lines = serialized.FindProperty("dialogueEntries");
            lines.arraySize = 1;
            SetLine(lines.GetArrayElementAtIndex(0), "要不要关掉音乐？");
            var choices = serialized.FindProperty("dialogueChoices");
            if (choices.arraySize != 2) throw new InvalidOperationException("父亲门口剧情需要两条原有分支。");
            const string prefix = "不知道他为什么在那里叹气……";
            for (int i = 0; i < choices.arraySize; i++)
            {
                var choice = choices.GetArrayElementAtIndex(i);
                choice.FindPropertyRelative("completion").enumValueIndex = (int)DialogueChoiceCompletion.CompleteInteraction;
                choice.FindPropertyRelative("stopBackgroundMusic").boolValue = i == 0;
                var followUp = choice.FindPropertyRelative("followUpLines");
                if (i == 0)
                {
                    followUp.arraySize = 3;
                    SetLine(followUp.GetArrayElementAtIndex(0), "父亲离开了你的房间。");
                    SetLine(followUp.GetArrayElementAtIndex(1), "你呆在原地，不知道发生了什么。");
                    SetLine(followUp.GetArrayElementAtIndex(2), prefix);
                }
                else if (followUp.arraySize == 0 || followUp.GetArrayElementAtIndex(0).FindPropertyRelative("text").stringValue != prefix)
                {
                    followUp.InsertArrayElementAtIndex(0);
                    SetLine(followUp.GetArrayElementAtIndex(0), prefix);
                }
                for (int j = 0; j < followUp.arraySize; j++)
                    followUp.GetArrayElementAtIndex(j).FindPropertyRelative("presentationEventIdAfter").stringValue = string.Empty;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var trigger = new SerializedObject(world.GetComponent<StoryAutoDialogueTrigger>());
            trigger.FindProperty("presentationEventId").stringValue = Father2015Cutscene.VisitEventId;
            trigger.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        path = StoryFolder + "PF_Story_ParentsRoom.prefab";
        root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var world = root.GetComponentsInChildren<DialogueWorldInteractable2D>(true)
                .Single(w => w.ObjectId == "father_clothes_2015_03");
            var serialized = new SerializedObject(world.GetComponent<Interactable2D>());
            serialized.FindProperty("dialogueEntries").GetArrayElementAtIndex(1)
                .FindPropertyRelative("text").stringValue = "外面响起了收拾塑料袋的声音。";
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void SetLine(SerializedProperty line, string text)
    {
        line.FindPropertyRelative("speakerName").stringValue = string.Empty;
        line.FindPropertyRelative("text").stringValue = text;
        line.FindPropertyRelative("portrait").objectReferenceValue = null;
        line.FindPropertyRelative("presentationEventIdAfter").stringValue = string.Empty;
    }

    private static void ConfigureRoom(string path, bool departure)
    {
        Scene scene = EditorSceneManager.OpenScene(path);
        string name = departure ? "PF_2015_ParentsRoomDeparture" : "PF_2015_PlayerRoomVisit";
        GameObject root = scene.GetRootGameObjects().SingleOrDefault(g => g.name == name);
        if (root == null)
            root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CutsceneFolder + name + ".prefab"), scene);
        var cutscene = root.GetComponent<Father2015Cutscene>();
        var binding = root.GetComponent<Father2015StoryBinding>();
        if (binding == null) binding = root.AddComponent<Father2015StoryBinding>();
        var serialized = new SerializedObject(cutscene);
        serialized.FindProperty("allowWithout2015Stage").boolValue = false;
        serialized.FindProperty("useStoryNarration").boolValue = departure;
        var bindingSerialized = new SerializedObject(binding);
        bindingSerialized.FindProperty("cutscene").objectReferenceValue = cutscene;
        if (!departure)
        {
            Position(serialized, "playerDeskPoint", new Vector3(-1.7f, -3.05f, 0));
            serialized.FindProperty("playerFacing").vector2Value = Vector2.left;
            Position(serialized, "fatherEntrancePoint", new Vector3(-0.1f, 2.35f, 0));
            Position(serialized, "fatherInsidePoint", new Vector3(-0.1f, -0.3f, 0));
        }
        else
        {
            var route = serialized.FindProperty("exitWaypoints");
            if (route.arraySize != 3) throw new InvalidOperationException("正式离开路线需要三个路径点。");
            ((Transform)route.GetArrayElementAtIndex(0).objectReferenceValue).position = new Vector3(-2.3f, -2.6f, 0);
            ((Transform)route.GetArrayElementAtIndex(1).objectReferenceValue).position = new Vector3(-5.86f, -2.6f, 0);
            ((Transform)route.GetArrayElementAtIndex(2).objectReferenceValue).position = new Vector3(-5.86f, -4.8f, 0);
            var stationary = scene.GetRootGameObjects().SingleOrDefault(g => g.name == "NPC_2015_父亲固定站位");
            if (stationary == null)
            {
                var actor = (FatherCutsceneActor2D)serialized.FindProperty("father").objectReferenceValue;
                stationary = UnityEngine.Object.Instantiate(actor.gameObject);
                stationary.name = "NPC_2015_父亲固定站位";
                stationary.transform.SetParent(null);
                SceneManager.MoveGameObjectToScene(stationary, scene);
                stationary.GetComponent<FatherCutsceneActor2D>().SetVisible(true);
            }
            stationary.transform.position = new Vector3(-2.3f, 1.4f, 0);
            serialized.FindProperty("stationaryFather").objectReferenceValue = stationary;
            bindingSerialized.FindProperty("stationaryFather").objectReferenceValue = stationary;
            bindingSerialized.FindProperty("requiredVisibilityFlag").stringValue = "music_2015_replay_completed";
            stationary.SetActive(false);
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
        bindingSerialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void Position(SerializedObject cutscene, string name, Vector3 position)
    {
        ((Transform)cutscene.FindProperty(name).objectReferenceValue).position = position;
    }
}
