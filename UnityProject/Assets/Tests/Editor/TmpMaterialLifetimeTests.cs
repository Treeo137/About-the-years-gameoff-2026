#if UNITY_INCLUDE_TESTS
using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public sealed class TmpMaterialLifetimeTests
{
    [UnityTest]
    public IEnumerator RepeatedFallbackTextCreationAndTeardown_DoesNotReuseDestroyedMaterial()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        var canvas = new GameObject("TMP lifetime test", typeof(Canvas));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/CutePixel_2.asset");
        Assert.IsNotNull(font);
        for (int i = 0; i < 12; i++)
        {
            var labelObject = new GameObject("Fallback label " + i, typeof(RectTransform));
            labelObject.transform.SetParent(canvas.transform, false);
            TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = "音乐选项 Ω … ABC";
            label.ForceMeshUpdate();
            yield return null;
            labelObject.SetActive(false);
            Object.Destroy(labelObject);
            yield return null;
            TMP_MaterialManager.CleanupFallbackMaterials();
        }
        Object.Destroy(canvas);
        yield return null;
        yield return new ExitPlayMode();
    }
}
#endif
