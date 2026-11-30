using UnityEngine;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-10000)]
public class GameRoot : MonoBehaviour
{
    private static GameRoot _instance;
    private bool returningToTitle;

    public static bool HasInstance => _instance != null;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
        }
    }

    public static void DestroyCurrent()
    {
        if (_instance != null)
        {
            Destroy(_instance.gameObject);
        }
    }

    public static bool TryReturnToTitle(
        string titleSceneName,
        out string message)
    {
        if (_instance == null)
        {
            message = "没有找到运行中的 GameRoot。";
            return false;
        }

        if (_instance.returningToTitle)
        {
            message = "正在返回标题。";
            return false;
        }

        if (string.IsNullOrWhiteSpace(titleSceneName) ||
            !Application.CanStreamedLevelBeLoaded(titleSceneName))
        {
            message = "标题场景未配置或未加入 Build Settings。";
            return false;
        }

        _instance.StartCoroutine(
            _instance.ReturnToTitleRoutine(titleSceneName));
        message = string.Empty;
        return true;
    }

    private IEnumerator ReturnToTitleRoutine(string titleSceneName)
    {
        returningToTitle = true;

        // The persistent root owns the gameplay EventSystem. Disable it
        // before the title scene creates its own EventSystem, otherwise both
        // can coexist for one frame and Unity reports a duplicate warning.
        EventSystem[] eventSystems =
            GetComponentsInChildren<EventSystem>(true);
        foreach (EventSystem eventSystem in eventSystems)
        {
            eventSystem.gameObject.SetActive(false);
        }

        AsyncOperation operation = SceneManager.LoadSceneAsync(
            titleSceneName,
            LoadSceneMode.Single);

        if (operation == null)
        {
            foreach (EventSystem eventSystem in eventSystems)
            {
                if (eventSystem != null)
                {
                    eventSystem.gameObject.SetActive(true);
                }
            }

            returningToTitle = false;
            yield break;
        }

        while (!operation.isDone)
        {
            yield return null;
        }

        Destroy(gameObject);
    }
}
