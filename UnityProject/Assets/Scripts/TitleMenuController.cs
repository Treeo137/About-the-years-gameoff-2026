using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class TitleMenuController : MonoBehaviour
{
    [SerializeField] private string initialSceneName = "SCN_L01_LivingRoom";
    [SerializeField] private KeyCode startKey = KeyCode.Return;
    [SerializeField] private KeyCode quitKey = KeyCode.Escape;

    private bool operationPending;
    private bool keyboardInputReady;

    private void Start()
    {
        StartCoroutine(EnableKeyboardInput());
    }

    private IEnumerator EnableKeyboardInput()
    {
        float elapsed = 0f;
        while (elapsed < 0.2f ||
               Input.GetKey(KeyCode.Return) ||
               Input.GetKey(KeyCode.KeypadEnter))
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        keyboardInputReady = true;
    }

    private void Update()
    {
        if (operationPending || !keyboardInputReady)
        {
            return;
        }

        if (Input.GetKeyDown(startKey))
        {
            StartNewGame();
        }
        else if (Input.GetKeyDown(quitKey))
        {
            QuitGame();
        }
    }

    public void StartNewGame()
    {
        if (operationPending)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(initialSceneName) ||
            !Application.CanStreamedLevelBeLoaded(initialSceneName))
        {
            Debug.LogError(
                "初始剧情场景未配置或未加入 Build Settings。", this);
            return;
        }

        StartCoroutine(StartNewGameRoutine());
    }

    private IEnumerator StartNewGameRoutine()
    {
        operationPending = true;

        // Returning from an ending may leave the persistent root alive until
        // the end of the frame. Remove it before loading the fresh root.
        if (GameRoot.HasInstance)
        {
            GameRoot.DestroyCurrent();
            yield return null;
        }

        AsyncOperation operation = SceneManager.LoadSceneAsync(
            initialSceneName,
            LoadSceneMode.Single);

        if (operation == null)
        {
            operationPending = false;
            yield break;
        }

        while (!operation.isDone)
        {
            yield return null;
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        Debug.Log("退出游戏仅在 Player 构建中生效。", this);
#else
        Application.Quit();
#endif
    }
}
