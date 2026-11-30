using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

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

    private void Start()
    {
        Refresh();
    }
    public void StartNewGame()
    {
        _onStartGame?.Invoke();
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
        switch (_selectedIndex)
        {
            case 0:
                StartNewGame();
                break;


            case 1:
                if (_canContinue)
                {
                    _onContinueGame?.Invoke();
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
