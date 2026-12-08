using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class EndingSequenceController : MonoBehaviour
{
    [Header("结局界面")]
    [SerializeField] private GameObject _background;
    [SerializeField] private Image _cgImage;
    [SerializeField] private Image _coverImage;
    [SerializeField] private CanvasGroup _coverGroup;

    [Header("三张结局图片")]
    [SerializeField] private Sprite[] _cgSprites = new Sprite[3];

    [Header("操作组件")]
    [SerializeField] private PlayerMovement2D _playerMovement;
    [SerializeField] private PlayerInteractor2D _playerInteractor;
    [SerializeField] private InventoryUI _inventoryUI;
    [SerializeField] private DialogueUI _dialogueUI;

    [Header("时长，单位：秒")]
    [SerializeField] private float _whiteOutDuration = 1.8f;
    [SerializeField] private float _whiteHoldDuration = 0.3f;
    [SerializeField] private float _firstRevealDuration = 1.2f;
    [SerializeField] private float _fadeDuration = 0.6f;

    [SerializeField]
    private float[] _holdDurations =
        new float[3] { 5f, 7f, 7f };

    [Header("返回标题")]
    [SerializeField] private string _titleSceneName = "SCN_Title";

    [Tooltip("返回标题后销毁整套游戏运行对象")]
    [SerializeField] private GameObject _gameRoot;

    private bool _isPlaying;

    public bool IsPlaying => _isPlaying;

    private void Awake()
    {
        if (_background != null)
        {
            _background.SetActive(false);
        }

        if (_cgImage != null)
        {
            _cgImage.gameObject.SetActive(false);
        }

        if (_coverGroup != null)
        {
            _coverGroup.alpha = 0f;
        }
    }

    public bool Begin()
    {
        if (_isPlaying)
        {
            return false;
        }

        if (!ValidateConfiguration())
        {
            return false;
        }

        SceneTransitionController transition =
            SceneTransitionController.Instance;

        if (transition != null && transition.IsTransitioning)
        {
            return false;
        }

        _isPlaying = true;
        GameAudioController.PlayEndingMusic();
        StartCoroutine(PlaySequence());

        return true;
    }

    private bool ValidateConfiguration()
    {
        if (_background == null ||
            _cgImage == null ||
            _coverImage == null ||
            _coverGroup == null ||
            _playerMovement == null ||
            _playerInteractor == null ||
            _inventoryUI == null ||
            _gameRoot == null)
        {
            Debug.LogError("结局演出引用没有绑定完整。", this);
            return false;
        }

        if (_cgSprites == null ||
            _cgSprites.Length != 3 ||
            _holdDurations == null ||
            _holdDurations.Length != 3)
        {
            Debug.LogError("结局需要3张CG和3个停留时长。", this);
            return false;
        }

        foreach (Sprite sprite in _cgSprites)
        {
            if (sprite == null)
            {
                Debug.LogError("有结局CG尚未绑定。", this);
                return false;
            }
        }

        if (!Application.CanStreamedLevelBeLoaded(_titleSceneName))
        {
            Debug.LogError(
                "标题场景未加入Build Settings：" + _titleSceneName,
                this
            );

            return false;
        }

        return true;
    }

    private IEnumerator PlaySequence()
    {
        // Close() 会恢复移动，所以先关闭背包，再锁定操作。
        _inventoryUI.Close();
        _inventoryUI.enabled = false;

        if (_dialogueUI != null)
        {
            _dialogueUI.Close();
        }

        _playerMovement.enabled = false;
        _playerInteractor.enabled = false;

        // 在游戏画面上渐白。
        _coverImage.color = Color.white;
        _coverGroup.alpha = 0f;

        yield return FadeCover(1f, _whiteOutDuration);

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, _whiteHoldDuration)
        );

        // 全白遮罩后面准备CG1，再逐渐揭开。
        _background.SetActive(true);
        _cgImage.gameObject.SetActive(true);
        _cgImage.sprite = _cgSprites[0];
        _cgImage.color = Color.white;

        yield return FadeCover(0f, _firstRevealDuration);

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, _holdDurations[0])
        );

        // 后续使用黑色渐变。
        _coverImage.color = Color.black;

        for (int i = 1; i < _cgSprites.Length; i++)
        {
            yield return FadeCover(1f, _fadeDuration);

            _cgImage.sprite = _cgSprites[i];

            yield return FadeCover(0f, _fadeDuration);

            yield return new WaitForSecondsRealtime(
                Mathf.Max(0f, _holdDurations[i])
            );
        }

        // 最后渐黑，加载标题。
        yield return FadeCover(1f, _fadeDuration);

        Time.timeScale = 1f;

        AsyncOperation operation = SceneManager.LoadSceneAsync(
            _titleSceneName,
            LoadSceneMode.Single
        );

        while (!operation.isDone)
        {
            yield return null;
        }

        // GameRoot跨场景保留，因此返回标题时要主动清理。
        Destroy(_gameRoot);
    }

    private IEnumerator FadeCover(float targetAlpha, float duration)
    {
        float startAlpha = _coverGroup.alpha;

        if (duration <= 0f)
        {
            _coverGroup.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            _coverGroup.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                Mathf.Clamp01(elapsed / duration)
            );

            yield return null;
        }

        _coverGroup.alpha = targetAlpha;
    }
}
