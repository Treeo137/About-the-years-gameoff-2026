using System.Collections;
using System;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneTransitionController : MonoBehaviour
{
    public static SceneTransitionController Instance
    {
        get;
        private set;
    }
    public Transform PlayerTransform =>
    _playerMovement != null ? _playerMovement.transform : null;

    [Header("跨场景保留的对象")]
    [SerializeField] private PlayerMovement2D _playerMovement;
    [SerializeField] private PlayerInteractor2D _playerInteractor;
    [SerializeField] private Camera _mainCamera;

    [Header("界面")]
    [SerializeField] private InventoryUI _inventoryUI;
    [SerializeField] private DialogueUI _dialogueUI;
    [SerializeField] private CanvasGroup _fadeGroup;

    [Header("渐变时间，单位：秒")]
    [SerializeField] private float _fadeOutDuration = 0.2f;
    [SerializeField] private float _fadeInDuration = 0.2f;

    [SerializeField]
    private PlayerCharacterAppearance _characterAppearance;


    private bool _isTransitioning;

    public bool IsTransitioning => _isTransitioning;
    public CanvasGroup FadeGroup => _fadeGroup;

    private void Awake()
    {
        // 返回客厅时，新加载的副本不能覆盖原控制器。
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;

        if (_fadeGroup != null)
        {
            _fadeGroup.alpha = 0f;
        }
    }


    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public bool TryTransition(
        string sceneName,
        string entryId,
        Animator doorAnimator = null,
        string openTrigger = "Open",
        float openingDuration = 0f)
    {
        return TryTransition(
            sceneName,
            entryId,
            doorAnimator,
            openTrigger,
            openingDuration,
            null);
    }

    public bool TryTransition(
        string sceneName,
        string entryId,
        Animator doorAnimator,
        string openTrigger,
        float openingDuration,
        Action<bool, string> onCompleted)
    {
        if (_isTransitioning ||
            (StoryEventPlaybackBridge.Instance != null && StoryEventPlaybackBridge.Instance.IsPlaying))
        {
            return false;
        }

        if ((_inventoryUI != null && _inventoryUI.IsOpen) ||
            (_dialogueUI != null && _dialogueUI.IsOpen))
        {
            return false;
        }

        if (_playerMovement == null ||
            _playerInteractor == null ||
            _mainCamera == null ||
            _fadeGroup == null)
        {
            Debug.LogError("地图切换控制器的引用没有绑定完整。", this);
            return false;
        }

        if (string.IsNullOrWhiteSpace(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "目标场景不存在或没有加入 Build Settings：" + sceneName,
                this
            );

            return false;
        }

        // 立即锁定，避免同一帧多个出口重复触发。
        _isTransitioning = true;

        StartCoroutine(TransitionRoutine(
            sceneName,
            entryId,
            doorAnimator,
            openTrigger,
            openingDuration,
            onCompleted
        ));

        return true;
    }

    private IEnumerator TransitionRoutine(
        string sceneName,
        string entryId,
        Animator doorAnimator,
        string openTrigger,
        float openingDuration,
        Action<bool, string> onCompleted)
    {
        string sourceSceneName = SceneManager.GetActiveScene().name;
        Vector3 sourcePlayerPosition = _playerMovement.transform.position;
        Vector3 sourceCameraPosition = _mainCamera.transform.position;

        bool movementWasEnabled = _playerMovement.enabled;
        bool interactorWasEnabled = _playerInteractor.enabled;
        bool inventoryWasEnabled =
            _inventoryUI != null && _inventoryUI.enabled;

        // 禁止移动、场景交互和打开背包。
        _playerMovement.enabled = false;
        _playerInteractor.enabled = false;

        if (_inventoryUI != null)
        {
            _inventoryUI.enabled = false;
        }

        // 有门动画时，先播放动画。
        if (doorAnimator != null &&
            !string.IsNullOrEmpty(openTrigger))
        {
            doorAnimator.SetTrigger(openTrigger);
        }

        if (openingDuration > 0f)
        {
            yield return new WaitForSecondsRealtime(openingDuration);
        }

        yield return FadeTo(1f, _fadeOutDuration);
        // Render a fully black frame before scene activation and resource work.
        yield return null;

        // 完全黑色后再卸载旧地图、加载新地图。
        AsyncOperation operation = SceneManager.LoadSceneAsync(
            sceneName,
            LoadSceneMode.Single
        );

        if (operation == null)
        {
            yield return FinishTransition(
                movementWasEnabled,
                interactorWasEnabled,
                inventoryWasEnabled,
                false,
                "无法开始加载目标场景。",
                onCompleted);
            yield break;
        }

        while (!operation.isDone)
        {
            yield return null;
        }
        SceneEntryPoint targetEntry = FindEntry(entryId);

        if (targetEntry != null)
        {
            Transform player = _playerMovement.transform;

            player.position = new Vector3(
                targetEntry.transform.position.x,
                targetEntry.transform.position.y,
                player.position.z
            );

            if (targetEntry.CameraAnchor != null)
            {
                _mainCamera.transform.position =
                    targetEntry.CameraAnchor.position;
            }

            Physics2D.SyncTransforms();

            if (_characterAppearance != null)
            {
                _characterAppearance.ApplyCurrentStage();
            }

            bool shouldFaceDown =
                entryId == "FromTimeTravel" ||
                entryId == "FromTimeTravel2014" ||
                entryId == "FromHomeOutside" ||
                entryId == "FromDorm" ||
                entryId == "FromPast2014";

            if (shouldFaceDown)
            {
                _playerMovement.ResetFacingDown();
            }
        }
        else
        {
            string error =
                "目标地图缺少出生点：" + entryId +
                "。已返回切换前的地图。";
            Debug.LogError(error, this);

            AsyncOperation recovery = SceneManager.LoadSceneAsync(
                sourceSceneName,
                LoadSceneMode.Single);

            if (recovery != null)
            {
                while (!recovery.isDone)
                {
                    yield return null;
                }

                _playerMovement.transform.position = sourcePlayerPosition;
                _mainCamera.transform.position = sourceCameraPosition;
                Physics2D.SyncTransforms();
            }

            yield return FinishTransition(
                movementWasEnabled,
                interactorWasEnabled,
                inventoryWasEnabled,
                false,
                error,
                onCompleted);
            yield break;
        }

        yield return FinishTransition(
            movementWasEnabled,
            interactorWasEnabled,
            inventoryWasEnabled,
            true,
            string.Empty,
            onCompleted);
    }

    private SceneEntryPoint FindEntry(string entryId)
    {
        SceneEntryPoint[] entries = FindObjectsOfType<SceneEntryPoint>();
        foreach (SceneEntryPoint entry in entries)
        {
            if (entry.EntryId == entryId)
            {
                return entry;
            }
        }

        return null;
    }

    private IEnumerator FinishTransition(
        bool movementWasEnabled,
        bool interactorWasEnabled,
        bool inventoryWasEnabled,
        bool succeeded,
        string message,
        Action<bool, string> onCompleted)
    {
        if (succeeded)
        {
            // Let the new scene's Start, layout and first render finish under black.
            yield return null;
            yield return null;
        }
        yield return FadeTo(0f, _fadeInDuration);

        _playerMovement.enabled = movementWasEnabled;
        _playerInteractor.enabled = interactorWasEnabled;

        if (_inventoryUI != null)
        {
            _inventoryUI.enabled = inventoryWasEnabled;
        }

        _isTransitioning = false;

        onCompleted?.Invoke(succeeded, message);
        if (succeeded)
            GetComponent<AutoSaveController>()?.RequestCheckpoint();
    }

    public void RefreshCharacterAppearance()
    {
        if (_characterAppearance != null)
        {
            _characterAppearance.ApplyCurrentStage();
        }
    }

    private IEnumerator FadeTo(float targetAlpha, float duration)
    {
        float startAlpha = _fadeGroup.alpha;

        if (duration <= 0f)
        {
            _fadeGroup.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            _fadeGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        _fadeGroup.alpha = targetAlpha;
    }
}
