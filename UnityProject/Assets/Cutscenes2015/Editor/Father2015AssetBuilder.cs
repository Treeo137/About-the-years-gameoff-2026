using System;
using System.IO;
using GameOff.Cutscenes2015;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Father2015AssetBuilder
{
    private const string Root = "Assets/Cutscenes2015";

    [MenuItem("GameOff/2015演出/创建缺失的预制体和预览场景")]
    public static void Build()
    {
        Directory.CreateDirectory(Root + "/Prefabs");
        Directory.CreateDirectory(Root + "/Scenes");
        AssetDatabase.Refresh();
        BuildPrefab(Father2015Sequence.PlayerRoomVisit, "PF_2015_PlayerRoomVisit");
        BuildPrefab(Father2015Sequence.ParentsRoomDeparture, "PF_2015_ParentsRoomDeparture");
        BuildScene();
        AssetDatabase.SaveAssets();
        Debug.Log("2015 cutscene assets ready; existing assets were not overwritten.");
    }

    private static void Set(UnityEngine.Object target, string property, UnityEngine.Object value)
    {
        SerializedObject serialized = new SerializedObject(target);
        serialized.FindProperty(property).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform Point(GameObject parent, string name, Vector3 position)
    {
        GameObject point = new GameObject(name);
        point.transform.SetParent(parent.transform, false);
        point.transform.localPosition = position;
        return point.transform;
    }

    private static FatherCutsceneActor2D Actor(GameObject parent)
    {
        GameObject actor = new GameObject("演出父亲");
        actor.transform.SetParent(parent.transform, false);
        SpriteRenderer renderer = actor.AddComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Father/CHR_father_stand_front.png");
        renderer.sortingLayerName = "World";
        renderer.enabled = false;
        Animator animator = actor.AddComponent<Animator>();
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
            "Assets/Animations/Father/AC_father.controller");
        FatherCutsceneActor2D motor = actor.AddComponent<FatherCutsceneActor2D>();
        Set(motor, "animator", animator);
        Set(motor, "spriteRenderer", renderer);
        Set(motor, "sortingPoint", Point(actor, "脚底排序参考点", new Vector3(0, -0.85f, 0)));
        return motor;
    }

    private static void BuildPrefab(Father2015Sequence kind, string name)
    {
        string path = Root + "/Prefabs/" + name + ".prefab";
        if (File.Exists(path)) return;
        GameObject root = new GameObject(name);
        try
        {
            Father2015Cutscene controller = root.AddComponent<Father2015Cutscene>();
            Set(controller, "father", Actor(root));
            SerializedObject serialized = new SerializedObject(controller);
            serialized.FindProperty("sequence").enumValueIndex = (int)kind;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            if (kind == Father2015Sequence.PlayerRoomVisit)
            {
                Set(controller, "playerDeskPoint", Point(root, "主角书桌站位点", new Vector3(-2, 0, 0)));
                Set(controller, "fatherEntrancePoint", Point(root, "父亲门口出现与消失点", new Vector3(2, 2, 0)));
                Set(controller, "fatherInsidePoint", Point(root, "父亲房间内停留点", new Vector3(2, 1, 0)));
                AudioSource music = Point(root, "听歌音源_可选", Vector3.zero).gameObject.AddComponent<AudioSource>();
                music.playOnAwake = false;
                Set(controller, "musicSource", music);
            }
            else
            {
                controller.GetComponentInChildren<FatherCutsceneActor2D>().transform.localPosition = new Vector3(-1, -1, 0);
                Transform route1 = Point(root, "路径点01_向下转弯", new Vector3(-1, -2, 0));
                Transform route2 = Point(root, "路径点02_向左转弯", new Vector3(-4, -2, 0));
                Transform route3 = Point(root, "路径点03_向下到出口消失", new Vector3(-4, -3.3f, 0));
                serialized = new SerializedObject(controller);
                SerializedProperty route = serialized.FindProperty("exitWaypoints");
                route.arraySize = 3;
                route.GetArrayElementAtIndex(0).objectReferenceValue = route1;
                route.GetArrayElementAtIndex(1).objectReferenceValue = route2;
                route.GetArrayElementAtIndex(2).objectReferenceValue = route3;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AudioSource bag = Point(root, "塑料袋音效音源_可选", Vector3.zero).gameObject.AddComponent<AudioSource>();
                bag.playOnAwake = false;
                Set(controller, "bagSource", bag);
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static void BuildScene()
    {
        string path = Root + "/Scenes/SCN_2015_CutscenePreview.unity";
        if (File.Exists(path)) return;
        Scene previous = SceneManager.GetActiveScene();
        if (!Application.isBatchMode && previous.IsValid() && string.IsNullOrEmpty(previous.path))
            throw new InvalidOperationException("Save the current untitled scene before creating the preview scene.");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
            Application.isBatchMode ? NewSceneMode.Single : NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            Camera camera = new GameObject("Preview Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 4.5f;
            camera.transform.position = new Vector3(0, 0, -10);
            camera.backgroundColor = new Color(0.12f, 0.16f, 0.19f);
            camera.gameObject.AddComponent<AudioListener>();
            DialogueUI dialogue = CreateDialogue();
            GameObject playerObject = new GameObject("Preview Player");
            playerObject.AddComponent<Rigidbody2D>().gravityScale = 0;
            PlayerMovement2D player = playerObject.AddComponent<PlayerMovement2D>();
            Set(player, "dialogueUI", dialogue);
            SpriteRenderer playerRenderer = playerObject.AddComponent<SpriteRenderer>();
            playerRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Player/stand_front.png");
            // Keep preview visible even if the protagonist sprite is renamed.
            if (playerRenderer.sprite == null)
                playerRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Father/CHR_father_stand_front.png");
            playerRenderer.sortingOrder = 100;
            Father2015Cutscene visit = Instantiate("PF_2015_PlayerRoomVisit", scene, player, dialogue);
            Father2015Cutscene departure = Instantiate("PF_2015_ParentsRoomDeparture", scene, player, dialogue);
            departure.transform.position = new Vector3(4, 0, 0);
            GameObject npc = new GameObject("Preview interactive father stand-in");
            npc.transform.position = new Vector3(3, -1, 0);
            SpriteRenderer npcRenderer = npc.AddComponent<SpriteRenderer>();
            npcRenderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Father/CHR_father_stand_front.png");
            npcRenderer.sortingOrder = 100;
            Set(departure, "stationaryFather", npc);
            Father2015CutscenePreview preview = new GameObject("Preview Controls").AddComponent<Father2015CutscenePreview>();
            Set(preview, "visit", visit);
            Set(preview, "departure", departure);
            Set(preview, "dialogue", dialogue);
            Set(preview, "stationaryFather", npc);
            EditorSceneManager.SaveScene(scene, path);
        }
        finally
        {
            if (previous.IsValid()) SceneManager.SetActiveScene(previous);
            if (!Application.isBatchMode) EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static Father2015Cutscene Instantiate(string name, Scene scene, PlayerMovement2D player, DialogueUI dialogue)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + name + ".prefab");
        Father2015Cutscene controller = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, scene)).GetComponent<Father2015Cutscene>();
        Set(controller, "player", player);
        Set(controller, "dialogueUI", dialogue);
        SerializedObject serialized = new SerializedObject(controller);
        serialized.FindProperty("allowWithout2015Stage").boolValue = true;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        return controller;
    }

    private static DialogueUI CreateDialogue()
    {
        Canvas canvas = new GameObject("Preview Dialogue Canvas").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(320, 180);
        GameObject panel = new GameObject("Dialogue Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform panelRect = (RectTransform)panel.transform;
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0);
        panelRect.pivot = new Vector2(0.5f, 0);
        panelRect.sizeDelta = new Vector2(320, 65);
        panel.GetComponent<Image>().color = new Color(0.03f, 0.03f, 0.03f, 0.95f);
        DialogueUI dialogue = new GameObject("Preview DialogueUI").AddComponent<DialogueUI>();
        Set(dialogue, "dialoguePanel", panel);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        // The preview uses the project's Chinese font if one exists.
        foreach (string guid in AssetDatabase.FindAssets("t:TMP_FontAsset", new[] { "Assets" }))
        {
            TMP_FontAsset candidate = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (candidate != null && candidate.HasCharacter('外')) { font = candidate; break; }
        }
        TextMeshProUGUI speaker = Text(panel, "Speaker", new Vector2(9, 45), font);
        TextMeshProUGUI content = Text(panel, "Content", new Vector2(9, 8), font);
        Set(dialogue, "speakerText", speaker);
        Set(dialogue, "contentText", content);
        return dialogue;
    }

    private static TextMeshProUGUI Text(GameObject parent, string name, Vector2 offset, TMP_FontAsset font)
    {
        TextMeshProUGUI text = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent.transform, false);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0, 0);
        text.rectTransform.pivot = new Vector2(0, 0);
        text.rectTransform.anchoredPosition = offset;
        text.rectTransform.sizeDelta = new Vector2(294, name == "Speaker" ? 15 : 35);
        text.font = font;
        text.fontSize = 10;
        return text;
    }
}
