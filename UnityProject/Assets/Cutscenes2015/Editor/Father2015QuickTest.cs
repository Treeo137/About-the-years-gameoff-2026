using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Debug entry points use the real GameRoot, room, triggers and story dialogue.
// SessionState survives the editor's play-mode domain reload.
[InitializeOnLoad]
public static class Father2015QuickTest
{
    private const string PendingKey = "GameOff.Father2015QuickTest";
    static Father2015QuickTest()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("GameOff/2015演出/测试正式第一段（主角房间）")]
    private static void Visit() { Start("visit"); }

    [MenuItem("GameOff/2015演出/测试正式第二段（父母房间）")]
    private static void Departure() { Start("departure"); }

    private static void Start(string sequence)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("请先停止 Play，再选择正式演出测试。");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        GameSaveStore.CompleteRestore();
        EditorSceneManager.OpenScene("Assets/SCN_L01_LivingRoom.unity");
        SessionState.SetString(PendingKey, sequence);
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.EraseString(PendingKey);
            return;
        }
        if (state != PlayModeStateChange.EnteredPlayMode) return;
        string sequence = SessionState.GetString(PendingKey, string.Empty);
        SessionState.EraseString(PendingKey);
        if (string.IsNullOrEmpty(sequence)) return;
        // Run after Awake/Start and avoid writing a debug checkpoint over a save.
        EditorApplication.delayCall += () => Launch(sequence);
    }

    private static void Launch(string sequence)
    {
        if (!EditorApplication.isPlaying) return;
        GameFlowController flow = GameFlowController.Instance;
        SceneTransitionController transition = SceneTransitionController.Instance;
        if (flow == null || transition == null)
        {
            Debug.LogError("正式演出测试缺少 GameRoot 或切图控制器。");
            return;
        }
        var saves = flow.GetComponent<AutoSaveController>();
        if (saves != null)
        {
            saves.enabled = false;
            // Returning to title can explicitly flush a disabled controller.
            // Route any such flush to a temporary debug file as well.
            typeof(AutoSaveController).GetField("storagePath", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(saves, Path.Combine(Application.temporaryCachePath, "father2015-test-" + Guid.NewGuid().ToString("N") + ".json"));
        }
        bool departure = sequence == "departure";
        flow.RestoreState(StoryStage.HomePast2015, 2015, departure
            ? new[] { "music_2015_replay_completed", "father_2015_called",
                "father_clothes_2015_round1", "father_clothes_2015_round2" }
            : new[] { "homework_2015_unlocked", "homework_2015_attempted", "music_2015_started", "music_2015_intro_completed" });
        if (!departure) GameAudioController.PlayBackgroundMusic();
        if (!transition.TryTransition(departure ? "SCN_L01_ParentRoom" : "SCN_L01_PlayerRoom", "FromCorridor"))
            Debug.LogError("正式演出测试切图失败，请查看控制台与场景引用。");
        else Debug.Log("正式2015演出测试已启动。本次 Play 中关闭自动存档；停止 Play 后恢复普通运行。");
    }
}
