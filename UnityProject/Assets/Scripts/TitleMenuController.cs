using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class TitleMenuController : MonoBehaviour
{
    [Header("顺序：开始、继续、退出")]
    [SerializeField] private Image[] _optionImages = new Image[3];

    [Header("普通图片")]
    [SerializeField] private Sprite[] _normalSprites = new Sprite[3];

    [Header("可选：美术提供的酒红色选中图片")]
    [SerializeField] private Sprite[] _selectedSprites = new Sprite[3];

    [Header("染色方案：原图最好是白色文字")]
    [SerializeField] private Color _normalColor = Color.white;

    [SerializeField]
    private Color _selectedColor =
        new Color(0.45f, 0.08f, 0.16f, 1f);

    [Header("先禁用继续游戏，读档接好后由程序更新")]
    [SerializeField] private bool _canContinue;

    [Header("启动接口")]
    [SerializeField] private UnityEvent _onStartGame;
    [SerializeField] private UnityEvent _onContinueGame;

    private int _selectedIndex;
    private bool launching;
    [SerializeField] private string initialSceneName = "SCN_L01_LivingRoom";

    private void Start()
    {
        _canContinue = GameSaveStore.TryRead(GameSaveStore.AutoSavePath,
            GameSaveCatalog.Load(), Application.CanStreamedLevelBeLoaded, out _);
        Refresh();
    }
    public void StartNewGame()
    {
        if (_onStartGame != null && _onStartGame.GetPersistentEventCount() > 0)
        {
            GameSaveStore.CompleteRestore();
            _onStartGame.Invoke();
            return;
        }
        Launch(null, initialSceneName);
    }

    public void ContinueGame()
    {
        if (!GameSaveStore.TryRead(GameSaveStore.AutoSavePath, GameSaveCatalog.Load(),
            Application.CanStreamedLevelBeLoaded, out GameSnapshot snapshot))
        {
            SetCanContinue(false);
            Debug.LogWarning("没有可读取的完整自动存档。");
            return;
        }
        Launch(snapshot, snapshot.sceneName);
    }

    private void Launch(GameSnapshot snapshot, string sceneName)
    {
        if (launching) return;
        GameSaveCatalog catalog = GameSaveCatalog.Load();
        if (catalog == null || catalog.gameRootPrefab == null || GameRoot.HasInstance ||
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("启动失败：检查存档目录配置、GameRoot 和 Build Settings。", this);
            return;
        }
        launching = true;
        GameSaveStore.PrepareRestore(snapshot);
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem != null) eventSystem.gameObject.SetActive(false);
        // New games use the formal living-room instance and its map overrides.
        // Continue needs a persistent root before loading any saved room.
        GameObject root = snapshot != null ? Instantiate(catalog.gameRootPrefab) : null;
        try
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation == null) throw new System.InvalidOperationException("无法加载场景。");
        }
        catch (System.Exception exception)
        {
            if (root != null) Destroy(root);
            GameSaveStore.CompleteRestore();
            launching = false;
            if (eventSystem != null) eventSystem.gameObject.SetActive(true);
            Debug.LogException(exception, this);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.UpArrow))
        {
            MoveSelection(-1);
        }
        else if (Input.GetKeyDown(KeyCode.S) ||
                 Input.GetKeyDown(KeyCode.DownArrow))
        {
            MoveSelection(1);
        }
        else if (Input.GetKeyDown(KeyCode.Return) ||
                 Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            ConfirmSelection();
        }
    }

    private void MoveSelection(int direction)
    {
        GameAudioController.PlayChoiceMove();
        _selectedIndex = (_selectedIndex + direction + 3) % 3;

        // 没有可用存档时，跳过“继续游戏”。
        if (_selectedIndex == 1 && !_canContinue)
        {
            _selectedIndex = (_selectedIndex + direction + 3) % 3;
        }

        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < _optionImages.Length; i++)
        {
            Image image = _optionImages[i];

            if (image == null)
            {
                continue;
            }

            bool selected = i == _selectedIndex;
            bool unavailable = i == 1 && !_canContinue;

            bool hasSelectedSprite =
                _selectedSprites != null &&
                i < _selectedSprites.Length &&
                _selectedSprites[i] != null;

            if (selected && hasSelectedSprite)
            {
                image.sprite = _selectedSprites[i];
                image.color = Color.white;
            }
            else
            {
                if (_normalSprites != null &&
                    i < _normalSprites.Length &&
                    _normalSprites[i] != null)
                {
                    image.sprite = _normalSprites[i];
                }

                image.color = selected
                    ? _selectedColor
                    : _normalColor;
            }

            if (unavailable)
            {
                Color color = image.color;
                color.a = 0.35f;
                image.color = color;
            }
        }
    }

    public void SetCanContinue(bool canContinue)
    {
        _canContinue = canContinue;

        if (!_canContinue && _selectedIndex == 1)
        {
            _selectedIndex = 0;
        }

        Refresh();
    }

    private void ConfirmSelection()
    {
        GameAudioController.PlayChoiceConfirm();
        switch (_selectedIndex)
        {
            case 0:
                StartNewGame();
                break;


            case 1:
                if (_canContinue)
                {
                    ContinueGame();
                }
                break;

            case 2:
                QuitGame();
                break;
        }
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
