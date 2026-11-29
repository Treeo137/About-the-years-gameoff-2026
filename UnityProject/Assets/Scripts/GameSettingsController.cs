using System;
using UnityEngine;

[Serializable]
public sealed class DisplayModeOption
{
    public string label = "1280 x 720";
    public int width = 1280;
    public int height = 720;
    public bool borderlessFullscreen;
}

public sealed class GameSettingsController : MonoBehaviour
{
    [SerializeField]
    private DisplayModeOption[] displayModes =
    {
        new DisplayModeOption
        {
            label = "1280 x 720",
            width = 1280,
            height = 720
        },
        new DisplayModeOption
        {
            label = "1600 x 900",
            width = 1600,
            height = 900
        },
        new DisplayModeOption
        {
            label = "无边框全屏",
            borderlessFullscreen = true
        }
    };

    [SerializeField, Range(0f, 1f)]
    private float masterVolume = 1f;

    private int selectedDisplay;

    public string DisplayLabel
    {
        get
        {
            DisplayModeOption option = GetSelectedDisplayMode();
            return option != null ? option.label : "未配置";
        }
    }

    public float MasterVolume => masterVolume;

    private void Awake()
    {
        masterVolume = Mathf.Clamp01(masterVolume);
        AudioListener.volume = masterVolume;
    }

    public void ChangeDisplay(int direction)
    {
        if (displayModes == null || displayModes.Length == 0 || direction == 0)
        {
            return;
        }

        selectedDisplay =
            (selectedDisplay + Math.Sign(direction) + displayModes.Length)
            % displayModes.Length;

        ApplyDisplayMode(GetSelectedDisplayMode());
    }

    public void ChangeVolume(int direction)
    {
        if (direction == 0)
        {
            return;
        }

        masterVolume = Mathf.Clamp01(
            masterVolume + Math.Sign(direction) * 0.1f);

        AudioListener.volume = masterVolume;
    }

    private DisplayModeOption GetSelectedDisplayMode()
    {
        if (displayModes == null || displayModes.Length == 0)
        {
            return null;
        }

        selectedDisplay = Mathf.Clamp(
            selectedDisplay,
            0,
            displayModes.Length - 1);

        return displayModes[selectedDisplay];
    }

    private static void ApplyDisplayMode(DisplayModeOption option)
    {
        if (option == null)
        {
            return;
        }

        if (option.borderlessFullscreen)
        {
            Resolution resolution = Screen.currentResolution;
            Screen.SetResolution(
                resolution.width,
                resolution.height,
                FullScreenMode.FullScreenWindow);
            return;
        }

        Screen.SetResolution(
            Mathf.Max(1, option.width),
            Mathf.Max(1, option.height),
            FullScreenMode.Windowed);
    }
}
