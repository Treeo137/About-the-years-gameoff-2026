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
        foreach (TMPro.TMP_Text text in GetComponentsInChildren<TMPro.TMP_Text>(true))
            PixelTextRendering.Configure(text, true);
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
        // Keep the outgoing frame covered while save IO and scene activation run.
        CanvasGroup cover = GetComponent<SceneTransitionController>()?.FadeGroup;
        if (cover != null) { cover.alpha = 1f; cover.blocksRaycasts = true; }
        PlayerMovement2D[] players = GetComponentsInChildren<PlayerMovement2D>(true);
        InventoryUI[] inventories = GetComponentsInChildren<InventoryUI>(true);
        bool[] playerStates = new bool[players.Length];
        bool[] inventoryStates = new bool[inventories.Length];
        for (int i = 0; i < players.Length; i++) { playerStates[i] = players[i].enabled; players[i].enabled = false; }
        for (int i = 0; i < inventories.Length; i++) { inventoryStates[i] = inventories[i].enabled; inventories[i].enabled = false; }
        yield return null;
        AutoSaveController autoSave = GetComponent<AutoSaveController>();
        if (autoSave != null)
        {
            while (autoSave.IsWritingCheckpoint) yield return null;
            autoSave.FlushPendingCheckpointInBackground();
            while (autoSave.IsWritingCheckpoint) yield return null;
            // Observe errors on the main thread before the root is destroyed.
            autoSave.FlushPendingCheckpointInBackground();
        }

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
            if (cover != null) { cover.alpha = 0f; cover.blocksRaycasts = false; }
            for (int i = 0; i < players.Length; i++) if (players[i] != null) players[i].enabled = playerStates[i];
            for (int i = 0; i < inventories.Length; i++) if (inventories[i] != null) inventories[i].enabled = inventoryStates[i];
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

        // The title's first layout/render happens before the gameplay cover leaves.
        yield return null;
        Destroy(gameObject);
    }
}
