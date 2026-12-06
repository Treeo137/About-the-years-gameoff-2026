using UnityEngine;
using UnityEngine.UI;

public class FixedAspectViewport : MonoBehaviour
{
    [SerializeField] private Camera _mainCamera;

    [Tooltip("普通Overlay Canvas，不是FadeCanvas")]
    [SerializeField] private Canvas _uiCanvas;

    [SerializeField] private RectTransform _uiContentRoot;

    [Tooltip("使用整数倍放大320×180的UI，避免位图字体在非整数分辨率下出现笔画粗细错乱。")]
    [SerializeField] private bool _integerScaleUI = true;

    private readonly RectTransform[] _bars =
        new RectTransform[4];

    private int _lastWidth;
    private int _lastHeight;

    private void Start()
    {
        if (_mainCamera == null ||
            _uiCanvas == null ||
            _uiContentRoot == null)
        {
            Debug.LogError("固定画面适配组件没有绑定完整。", this);
            enabled = false;
            return;
        }

        for (int i = 0; i < _bars.Length; i++)
        {
            GameObject bar = new GameObject(
                "ScreenBlackBar_" + i,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

            bar.transform.SetParent(_uiCanvas.transform, false);

            Image image = bar.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;

            RectTransform rect = bar.GetComponent<RectTransform>();
            rect.pivot = new Vector2(0.5f, 0.5f);

            _bars[i] = rect;
        }

        UpdateLayout();
    }

    private void Update()
    {
        if (Screen.width != _lastWidth ||
            Screen.height != _lastHeight)
        {
            UpdateLayout();
        }
    }

    private void UpdateLayout()
    {
        _lastWidth = Screen.width;
        _lastHeight = Screen.height;

        if (_lastWidth <= 0 || _lastHeight <= 0)
        {
            return;
        }

        const float targetAspect = 16f / 9f;

        float screenAspect =
            (float)_lastWidth / _lastHeight;

        Rect viewport;

        if (screenAspect > targetAspect)
        {
            float width = targetAspect / screenAspect;

            viewport = new Rect(
                (1f - width) * 0.5f,
                0f,
                width,
                1f
            );
        }
        else
        {
            float height = screenAspect / targetAspect;

            viewport = new Rect(
                0f,
                (1f - height) * 0.5f,
                1f,
                height
            );
        }

        _mainCamera.rect = viewport;

        float contentScale = Mathf.Min(
            _lastWidth / 320f,
            _lastHeight / 180f
        );
        if (_integerScaleUI && contentScale >= 1f)
            contentScale = Mathf.Floor(contentScale);

        // sizeDelta is the logical size only for fixed centre anchors. Stretch
        // anchors add the canvas size and push the bottom dialogue offscreen.
        _uiContentRoot.anchorMin = new Vector2(0.5f, 0.5f);
        _uiContentRoot.anchorMax = new Vector2(0.5f, 0.5f);
        _uiContentRoot.pivot = new Vector2(0.5f, 0.5f);
        _uiContentRoot.sizeDelta = new Vector2(320f, 180f);
        _uiContentRoot.anchoredPosition = _integerScaleUI
            ? new Vector2(Mathf.Round(_lastWidth * 0.5f) - _lastWidth * 0.5f,
                Mathf.Round(_lastHeight * 0.5f) - _lastHeight * 0.5f)
            : Vector2.zero;
        _uiContentRoot.localScale =
            new Vector3(contentScale, contentScale, 1f);

        // 左、右、下、上四条黑边。
        SetBar(0,
            new Vector2(0f, 0f),
            new Vector2(viewport.xMin, 1f));

        SetBar(1,
            new Vector2(viewport.xMax, 0f),
            new Vector2(1f, 1f));

        SetBar(2,
            new Vector2(viewport.xMin, 0f),
            new Vector2(viewport.xMax, viewport.yMin));

        SetBar(3,
            new Vector2(viewport.xMin, viewport.yMax),
            new Vector2(viewport.xMax, 1f));
    }

    private void SetBar(int index, Vector2 min, Vector2 max)
    {
        RectTransform bar = _bars[index];

        bar.anchorMin = min;
        bar.anchorMax = max;
        bar.offsetMin = Vector2.zero;
        bar.offsetMax = Vector2.zero;

        bar.gameObject.SetActive(
            max.x > min.x && max.y > min.y
        );
    }
}
