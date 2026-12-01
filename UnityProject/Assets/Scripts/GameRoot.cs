using UnityEngine;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-10000)]
[DisallowMultipleComponent]
public class GameRoot : MonoBehaviour
{
    private static GameRoot _instance;
    private bool returningToTitle;
    private bool initialized;

    public static bool HasInstance => _instance != null;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        // Script reload can clear static references while the persistent object
        // remains alive. Reconnect it without registering persistence again.
        if (Application.isPlaying && _instance == null) Initialize();
    }

    private void Initialize()
    {
        if (!Application.isPlaying) return;
        if (_instance == this && initialized) return;
        if (_instance != null && _instance != this)
        {
            if (_instance.gameObject == gameObject)
            {
                Destroy(this);
            }
            else
            {
                // Disable the duplicate before deferred destruction so its
                // UI, audio and save components cannot run for another frame.
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
            return;
        }

        _instance = this;
        // Unity 2022 can assert when an already persistent object is registered
        // again after an Editor reload or scene restoration.
        if (gameObject.scene.name != "DontDestroyOnLoad")
        {
            DontDestroyOnLoad(gameObject);
        }
        if (GetComponent<GameAudioController>() == null)
            gameObject.AddComponent<GameAudioController>();
        if (GetComponent<AutoSaveController>() == null)
            gameObject.AddComponent<AutoSaveController>();
        initialized = true;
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
        GetComponent<AutoSaveController>()?.FlushPendingCheckpoint();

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
