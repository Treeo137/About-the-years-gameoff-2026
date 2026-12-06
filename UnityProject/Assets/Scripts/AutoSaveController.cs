using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Installed once by the persistent GameRoot. Does not require map-scene edits.
public sealed class AutoSaveController : MonoBehaviour
{
    private bool pendingCheckpoint;
    private int requestedFrame;
    private GameFlowController flow;
    private InventoryModel inventory;
    private SceneTransitionController transition;
    private TravelValidationCoordinator travel;
    private string storagePath;
    private Task checkpointWrite;
    private string writingSceneName;
    public bool IsWritingCheckpoint => checkpointWrite != null && !checkpointWrite.IsCompleted;

    private void Awake() => SceneManager.sceneLoaded += HandleSceneLoaded;
    private void OnDestroy() => SceneManager.sceneLoaded -= HandleSceneLoaded;

    private void Start() => ResolveDependencies();

    private void ResolveDependencies()
    {
        flow = GetComponent<GameFlowController>();
        inventory = GetComponentInChildren<InventoryModel>(true);
        transition = GetComponent<SceneTransitionController>();
        travel = GetComponent<TravelValidationCoordinator>();
    }

    public void RequestCheckpoint()
    {
        if (GameSaveStore.IsRestoring) return;
        pendingCheckpoint = true;
        requestedFrame = Time.frameCount;
    }

    private void LateUpdate()
    {
        CompleteCheckpointWrite();
        if (pendingCheckpoint && Time.frameCount > requestedFrame)
            FlushPendingCheckpointInBackground();
    }

    public bool FlushPendingCheckpoint() => SavePendingCheckpoint(false);
    public bool FlushPendingCheckpointInBackground() => SavePendingCheckpoint(true);

    private void CompleteCheckpointWrite()
    {
        if (checkpointWrite == null || !checkpointWrite.IsCompleted) return;
        if (checkpointWrite.IsFaulted)
            Debug.LogError("自动存档失败，保留上一次存档：" + checkpointWrite.Exception.GetBaseException().Message, this);
        else
            Debug.Log("自动存档完成：" + writingSceneName, this);
        checkpointWrite = null;
    }

    private bool SavePendingCheckpoint(bool writeInBackground)
    {
        CompleteCheckpointWrite();
        if (IsWritingCheckpoint) return false;
        if (!pendingCheckpoint || GameSaveStore.IsRestoring) return false;
        ResolveDependencies();
        if (flow == null || inventory == null || transition == null ||
            transition.IsTransitioning || transition.PlayerTransform == null) return false;
        DialogueUI dialogue = DialogueUI.ResolveActive();
        if ((dialogue != null && dialogue.IsOpen) ||
            (StoryEventPlaybackBridge.Instance != null && StoryEventPlaybackBridge.Instance.IsPlaying))
            return false;
        InventoryUI inventoryUI = GetComponentInChildren<InventoryUI>(true);
        if (inventoryUI != null && inventoryUI.IsOpen) return false;
        Camera camera = GetComponentInChildren<Camera>(true);
        if (camera == null) return false;
        var snapshot = new GameSnapshot
        {
            savedAtUtc = DateTime.UtcNow.ToString("o"),
            sceneName = SceneManager.GetActiveScene().name,
            stage = flow.CurrentStage,
            year = flow.CurrentYear,
            playerPosition = transition.PlayerTransform.position,
            cameraPosition = camera.transform.position,
            flags = flow.ExportFlags(),
            itemIds = inventory.GetAllItems().Select(item => item != null ? item.itemId : null).ToArray(),
            travelFailures = travel != null ? travel.ExportFailures() : Array.Empty<TravelFailureState>(),
            backgroundMusicPlaying = GameAudioController.Instance != null &&
                GameAudioController.Instance.IsBackgroundMusicPlaying
        };
        if (!GameSaveStore.IsValid(snapshot, GameSaveCatalog.Load(), Application.CanStreamedLevelBeLoaded))
        {
            pendingCheckpoint = false;
            Debug.LogError("自动存档状态或物品目录无效，保留上一次存档。", this);
            return false;
        }
        try
        {
            string path = string.IsNullOrWhiteSpace(storagePath)
                ? GameSaveStore.AutoSavePath : storagePath;
            if (writeInBackground)
            {
                string json = JsonUtility.ToJson(snapshot, true);
                writingSceneName = snapshot.sceneName;
                checkpointWrite = Task.Run(() => GameSaveStore.WriteAtomicJson(path, json));
            }
            else
                GameSaveStore.WriteAtomic(path, snapshot);
            pendingCheckpoint = false;
            if (!writeInBackground) Debug.Log("自动存档完成：" + snapshot.sceneName, this);
            return true;
        }
        catch (Exception exception)
        {
            pendingCheckpoint = false;
            Debug.LogError("自动存档失败，保留上一次存档：" + exception.Message, this);
            return false;
        }
    }

    private void OnApplicationQuit()
    {
        if (checkpointWrite != null)
        {
            try { checkpointWrite.GetAwaiter().GetResult(); }
            catch (Exception) { /* CompleteCheckpointWrite reports the failure. */ }
            CompleteCheckpointWrite();
        }
        FlushPendingCheckpoint();
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        GameSnapshot snapshot = GameSaveStore.PendingRestore;
        if (snapshot != null && scene.name == snapshot.sceneName)
            StartCoroutine(FinishRestore(snapshot));
    }

    private IEnumerator FinishRestore(GameSnapshot snapshot)
    {
        ResolveDependencies();
        // Initialize lazy validator before the pending snapshot is released.
        if (travel != null) { bool ready = travel.IsReady; }
        if (transition == null || transition.PlayerTransform == null)
        {
            Debug.LogError("读档缺少玩家或切图控制器。", this);
            yield break;
        }
        Transform player = transition.PlayerTransform;
        player.position = snapshot.playerPosition;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null) { body.velocity = Vector2.zero; body.position = snapshot.playerPosition; }
        Camera camera = GetComponentInChildren<Camera>(true);
        if (camera != null) camera.transform.position = snapshot.cameraPosition;
        transition.RefreshCharacterAppearance();
        Physics2D.SyncTransforms();
        // Scene Start() runs with restored flags while auto dialogue remains blocked.
        yield return null;
        GameSaveStore.CompleteRestore();
        if (snapshot.backgroundMusicPlaying) GameAudioController.PlayBackgroundMusic();
        else GameAudioController.StopBackgroundMusic();
        flow.RestoreState(snapshot.stage, snapshot.year, snapshot.flags);
    }
}
