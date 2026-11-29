using System.Collections.Generic;
using UnityEngine;

public class GameSettingsController : MonoBehaviour
{
    private const string VOLUME_KEY =
        "settings.audio.masterVolume";

    private const string DISPLAY_KEY =
        "settings.display.mode";

    private readonly List<Vector2Int> _windowSizes =
        new List<Vector2Int>();

    private int _displayIndex;

    public float MasterVolume { get; private set; }

    public string DisplayLabel
    {
        get
        {
            if (_displayIndex >= _windowSizes.Count)
            {
                return "无边框全屏";
            }

            Vector2Int size = _windowSizes[_displayIndex];
            return $"{size.x}×{size.y}";
        }
    }

    private void Awake()
    {
        BuildWindowOptions();

        MasterVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(VOLUME_KEY, 0.8f)
        );

        AudioListener.volume = MasterVolume;

        _displayIndex = Mathf.Clamp(
            PlayerPrefs.GetInt(DISPLAY_KEY, 0),
            0,
            _windowSizes.Count
        );

        ApplyDisplay();
    }

    private void BuildWindowOptions()
    {
        Vector2Int[] candidates =
        {
            new Vector2Int(960, 540),
            new Vector2Int(1280, 720),
            new Vector2Int(1600, 900),
            new Vector2Int(1920, 1080)
        };

        Resolution desktop = Screen.currentResolution;

        foreach (Vector2Int size in candidates)
        {
            // 为窗口边框留一点空间。
            if (size.x <= desktop.width - 40 &&
                size.y <= desktop.height - 80)
            {
                _windowSizes.Add(size);
            }
        }

        if (_windowSizes.Count == 0)
        {
            _windowSizes.Add(new Vector2Int(640, 360));
        }
    }

    public void ChangeDisplay(int direction)
    {
        // 最后一个选项是无边框全屏。
        int optionCount = _windowSizes.Count + 1;

        _displayIndex =
            (_displayIndex + direction + optionCount)
            % optionCount;

        ApplyDisplay();

        PlayerPrefs.SetInt(DISPLAY_KEY, _displayIndex);
        PlayerPrefs.Save();
    }

    private void ApplyDisplay()
    {
        // 编辑器不切换实际桌面窗口，打包后才应用。
        if (Application.isEditor)
        {
            return;
        }

        if (_displayIndex == _windowSizes.Count)
        {
            Resolution desktop = Screen.currentResolution;

            Screen.SetResolution(
                desktop.width,
                desktop.height,
                FullScreenMode.FullScreenWindow
            );
        }
        else
        {
            Vector2Int size = _windowSizes[_displayIndex];

            Screen.SetResolution(
                size.x,
                size.y,
                FullScreenMode.Windowed
            );
        }
    }

    public void ChangeVolume(int direction)
    {
        MasterVolume = Mathf.Clamp01(
            Mathf.Round((MasterVolume + direction * 0.1f) * 10f)
            / 10f
        );

        AudioListener.volume = MasterVolume;

        PlayerPrefs.SetFloat(VOLUME_KEY, MasterVolume);
        PlayerPrefs.Save();
    }
}
