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
    private const string VolumePreferenceKey =
        "settings.audio.masterVolume";

    private const string DisplayPreferenceKey =
        "settings.display.mode";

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
    private float masterVolume = 0.8f;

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
        masterVolume = Mathf.Clamp01(
            PlayerPrefs.GetFloat(VolumePreferenceKey, masterVolume));

        selectedDisplay = Mathf.Clamp(
            PlayerPrefs.GetInt(DisplayPreferenceKey, selectedDisplay),
            0,
            Mathf.Max(0, GetDisplayModeCount() - 1));

        AudioListener.volume = masterVolume;

        // Do not resize the Unity editor window. The saved mode is applied
        // only by a player build.
        if (!Application.isEditor)
        {
            ApplyDisplayMode(GetSelectedDisplayMode());
        }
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

        if (!Application.isEditor)
        {
            ApplyDisplayMode(GetSelectedDisplayMode());
        }

        PlayerPrefs.SetInt(DisplayPreferenceKey, selectedDisplay);
        PlayerPrefs.Save();
    }

    public void ChangeVolume(int direction)
    {
        if (direction == 0)
        {
            return;
        }

        masterVolume = Mathf.Clamp01(Mathf.Round(
            (masterVolume + Math.Sign(direction) * 0.1f) * 10f) / 10f);

        AudioListener.volume = masterVolume;

        PlayerPrefs.SetFloat(VolumePreferenceKey, masterVolume);
        PlayerPrefs.Save();
    }

    private int GetDisplayModeCount()
    {
        return displayModes == null ? 0 : displayModes.Length;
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
