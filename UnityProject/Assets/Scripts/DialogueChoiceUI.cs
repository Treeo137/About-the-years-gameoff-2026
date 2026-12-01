using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DialogueChoiceUI : MonoBehaviour
{
    private sealed class SpawnedChoice
    {
        public Button button;
        public TMP_Text label;
        public UnityAction handler;
    }

    [SerializeField] private GameObject choicePanel;
    [SerializeField] private Transform choiceContainer;
    [SerializeField] private Button choiceButtonPrefab;
    [SerializeField] private TMP_Text dialogueContentText;

    [Header("Selection Visual")]
    [SerializeField] private Color normalTextColor = Color.white;
    [SerializeField] private Color selectedTextColor =
        new Color(1f, 0.85f, 0.25f);

    private readonly List<SpawnedChoice> spawnedChoices =
        new List<SpawnedChoice>();

    private Action<int> onChoiceSelected;
    private Action onChoiceCancelled;
    private int selectedIndex;
    private int choicesShownFrame = -1;

    public bool IsOpen { get; private set; }

    public bool IsConfigured =>
        choicePanel != null &&
        choiceContainer != null &&
        choiceButtonPrefab != null;

    private void Awake()
    {
        Hide();
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow) ||
            Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.UpArrow))
        {
            SetSelectedIndex(selectedIndex - 1);
        }
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow) ||
                 Input.GetKeyDown(KeyCode.S) ||
                 Input.GetKeyDown(KeyCode.DownArrow))
        {
            SetSelectedIndex(selectedIndex + 1);
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cancel();
        }
        else if (Input.GetKeyDown(KeyCode.Return) ||
                 Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            Select(selectedIndex);
        }
    }

    public bool Show(
        IReadOnlyList<string> choices,
        Action<int> onSelected)
    {
        return Show(choices, onSelected, null);
    }

    public bool Show(
        IReadOnlyList<string> choices,
        Action<int> onSelected,
        Action onCancelled)
    {
        if (IsOpen || choices == null || choices.Count == 0 ||
            !IsConfigured)
        {
            return false;
        }

        ClearSpawnedChoices();

        onChoiceSelected = onSelected;
        onChoiceCancelled = onCancelled;
        selectedIndex = 0;
        choicesShownFrame = Time.frameCount;

        for (int index = 0; index < choices.Count; index++)
        {
            int capturedIndex = index;
            Button button = Instantiate(
                choiceButtonPrefab,
                choiceContainer
            );

            TMP_Text label = button.GetComponentInChildren<TMP_Text>();

            if (label != null)
            {
                if (dialogueContentText != null)
                {
                    label.enableAutoSizing = false;
                    label.font = dialogueContentText.font;
                    label.fontSize = dialogueContentText.fontSize;
                }
                label.text = choices[index];
                PixelTextRendering.Configure(label);
            }

            Navigation navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            UnityAction handler = () => Select(capturedIndex);
            button.onClick.AddListener(handler);

            spawnedChoices.Add(new SpawnedChoice
            {
                button = button,
                label = label,
                handler = handler
            });
        }

        IsOpen = true;
        choicePanel.SetActive(true);
        RefreshSelectionVisual();
        return true;
    }

    public void Cancel()
    {
        if (!IsOpen)
        {
            return;
        }

        Action callback = onChoiceCancelled;
        Hide();
        callback?.Invoke();
    }

    public void Hide()
    {
        IsOpen = false;
        onChoiceSelected = null;
        onChoiceCancelled = null;
        selectedIndex = 0;
        choicesShownFrame = -1;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        ClearSpawnedChoices();

        if (choicePanel != null)
        {
            choicePanel.SetActive(false);
        }
    }

    private void SetSelectedIndex(int index)
    {
        if (!IsOpen || spawnedChoices.Count == 0)
        {
            return;
        }

        selectedIndex =
            (index + spawnedChoices.Count) % spawnedChoices.Count;

        GameAudioController.PlayChoiceMove();
        RefreshSelectionVisual();
    }

    private void RefreshSelectionVisual()
    {
        for (int index = 0; index < spawnedChoices.Count; index++)
        {
            TMP_Text label = spawnedChoices[index].label;

            if (label != null)
            {
                label.color = index == selectedIndex
                    ? selectedTextColor
                    : normalTextColor;
            }
        }

        if (EventSystem.current != null && spawnedChoices.Count > 0)
        {
            EventSystem.current.SetSelectedGameObject(
                spawnedChoices[selectedIndex].button.gameObject
            );
        }
    }

    private void Select(int index)
    {
        // 显示选项的同一帧忽略 Submit，避免推进对话的 Enter 误选。
        if (!IsOpen || Time.frameCount <= choicesShownFrame ||
            index < 0 || index >= spawnedChoices.Count)
        {
            return;
        }

        Action<int> callback = onChoiceSelected;
        GameAudioController.PlayChoiceConfirm();
        Hide();
        callback?.Invoke(index);
    }

    private void ClearSpawnedChoices()
    {
        foreach (SpawnedChoice choice in spawnedChoices)
        {
            if (choice.button == null)
            {
                continue;
            }

            choice.button.onClick.RemoveListener(choice.handler);
            // Destroy is deferred until the end of the frame. Stop TMP/Canvas
            // rebuilds on choices that are already being torn down.
            choice.button.gameObject.SetActive(false);
            Destroy(choice.button.gameObject);
        }

        spawnedChoices.Clear();
    }
}
