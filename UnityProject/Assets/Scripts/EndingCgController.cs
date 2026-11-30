using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed class EndingCgController : MonoBehaviour
{
    private enum EndingAction
    {
        ReturnToTitle,
        Quit
    }

    [Header("CG Images")]
    [SerializeField] private Image firstCg;
    [SerializeField] private Image secondCg;

    [Header("Fade")]
    [SerializeField] private CanvasGroup fadeOverlay;
    [SerializeField, Min(0f)] private float fadeDuration = 0.5f;
    [SerializeField, Min(0f)] private float inputGuardDuration = 0.25f;

    [Header("Completion")]
    [SerializeField] private EndingAction endingAction = EndingAction.ReturnToTitle;
    [SerializeField] private string titleSceneName = "SCN_Title";

    private PlayerMovement2D playerMovement;
    private PlayerInteractor2D playerInteractor;
    private int page;
    private bool inputReady;
    private bool busy;

    private void Awake()
    {
        playerMovement = FindObjectOfType<PlayerMovement2D>(true);
        playerInteractor = FindObjectOfType<PlayerInteractor2D>(true);

        if (playerMovement != null)
        {
            playerMovement.enabled = false;
        }

        if (playerInteractor != null)
        {
            playerInteractor.enabled = false;
        }

        if (firstCg != null)
        {
            firstCg.gameObject.SetActive(true);
        }

        if (secondCg != null)
        {
            secondCg.gameObject.SetActive(false);
        }

        if (fadeOverlay != null)
        {
            fadeOverlay.alpha = 1f;
            fadeOverlay.blocksRaycasts = true;
        }
    }

    private void Start()
    {
        StartCoroutine(BeginEnding());
    }

    private IEnumerator BeginEnding()
    {
        busy = true;
        yield return FadeTo(0f);

        float elapsed = 0f;
        while (elapsed < inputGuardDuration ||
               Input.GetKey(KeyCode.Return) ||
               Input.GetKey(KeyCode.KeypadEnter))
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        inputReady = true;
        busy = false;
    }

    private void Update()
    {
        if (!inputReady || busy ||
            (!Input.GetKeyDown(KeyCode.Return) &&
             !Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            return;
        }

        if (page == 0)
        {
            StartCoroutine(ShowSecondCg());
        }
        else
        {
            StartCoroutine(CompleteEnding());
        }
    }

    private IEnumerator ShowSecondCg()
    {
        busy = true;
        yield return FadeTo(1f);

        if (firstCg != null)
        {
            firstCg.gameObject.SetActive(false);
        }

        if (secondCg != null)
        {
            secondCg.gameObject.SetActive(true);
        }

        page = 1;
        yield return FadeTo(0f);
        busy = false;
    }

    private IEnumerator CompleteEnding()
    {
        busy = true;
        yield return FadeTo(1f);

        string message = string.Empty;
        if (endingAction == EndingAction.ReturnToTitle &&
            GameRoot.TryReturnToTitle(titleSceneName, out message))
        {
            yield break;
        }

        if (endingAction == EndingAction.ReturnToTitle)
        {
            Debug.LogWarning(
                "无法返回标题，将结束游戏。" + message, this);
        }

#if UNITY_EDITOR
        Debug.Log("结尾完成；退出仅在 Player 构建中生效。", this);
        busy = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator FadeTo(float targetAlpha)
    {
        if (fadeOverlay == null)
        {
            yield break;
        }

        float startAlpha = fadeOverlay.alpha;
        if (fadeDuration <= 0f)
        {
            fadeOverlay.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            fadeOverlay.alpha = Mathf.Lerp(
                startAlpha,
                targetAlpha,
                Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        fadeOverlay.alpha = targetAlpha;
    }
}
