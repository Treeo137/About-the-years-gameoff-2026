#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class StoryRoundIntegration
{
    [MenuItem("Tools/Story Production/Apply Current Round Integration")]
    public static void Apply()
    {
        Scene current = SceneManager.GetActiveScene();
        string returnPath = current.path;
        if (current.isDirty)
            throw new InvalidOperationException(
                "当前场景有未保存修改。请先处理当前场景，再执行剧情整合。");

        StoryProductionBatchImporter.ApplyBatchMode();
        StoryResourceFinalizer.ApplyBatchMode();
        StoryRuntimePrefabConfigurator.Apply();
        PresentExplorationSetup.Apply();
        AudioTravelProductionSetup.Apply();

        if (!string.IsNullOrWhiteSpace(returnPath))
            EditorSceneManager.OpenScene(returnPath, OpenSceneMode.Single);
    }
}
#endif
