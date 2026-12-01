using System;
using System.Collections.Generic;
using UnityEngine;

public interface IStoryEventPlayer
{
    void PlayEvent(string eventId);
    event Action<string> OnEventCompleted;
}

/// <summary>
/// Runtime boundary between story conditions and A's presentation scripts.
/// The story side requests an event; the presentation side reports completion.
/// </summary>
public sealed class StoryEventPlaybackBridge : MonoBehaviour, IStoryEventPlayer
{
    public static StoryEventPlaybackBridge Instance { get; private set; }

    private readonly Dictionary<string, Action<string>> handlers =
        new Dictionary<string, Action<string>>(StringComparer.Ordinal);
    public event Action<string> OnEventRequested;
    public event Action<string> OnEventCompleted;
    public event Action<string> OnEventCancelled;
    public bool IsPlaying { get; private set; }
    public string CurrentEventId { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void OnDisable() { CancelEvent(CurrentEventId); }

    public bool CanPlayEvent(string eventId)
    {
        return !string.IsNullOrWhiteSpace(eventId) &&
               handlers.TryGetValue(eventId, out Action<string> handler) &&
               handler != null;
    }

    public void RegisterHandler(string eventId, Action<string> handler)
    {
        if (string.IsNullOrWhiteSpace(eventId) || handler == null)
            return;
        handlers.TryGetValue(eventId, out Action<string> existing);
        handlers[eventId] = existing + handler;
    }

    public void UnregisterHandler(string eventId, Action<string> handler)
    {
        if (string.IsNullOrWhiteSpace(eventId) || handler == null ||
            !handlers.TryGetValue(eventId, out Action<string> existing))
            return;
        existing -= handler;
        if (existing == null) handlers.Remove(eventId);
        else handlers[eventId] = existing;
    }

    public void PlayEvent(string eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId))
        {
            Debug.LogWarning("演出 eventId 为空。", this);
            return;
        }

        if (IsPlaying)
        {
            Debug.LogWarning("已有演出正在播放：" + CurrentEventId, this);
            return;
        }

        if (!handlers.TryGetValue(eventId, out Action<string> handler) ||
            handler == null)
        {
            Debug.LogWarning("没有已注册的演出处理器：" + eventId, this);
            return;
        }

        IsPlaying = true;
        CurrentEventId = eventId;
        try
        {
            OnEventRequested?.Invoke(eventId);
            handler.Invoke(eventId);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
            CancelEvent(eventId);
        }
    }

    public void ReportEventCompleted(string eventId)
    {
        if (string.IsNullOrWhiteSpace(eventId) || !IsPlaying ||
            eventId != CurrentEventId)
        {
            return;
        }

        CompleteCurrentEvent();
    }

    public void CancelEvent(string eventId)
    {
        if (!IsPlaying || string.IsNullOrWhiteSpace(eventId) || eventId != CurrentEventId)
            return;
        IsPlaying = false;
        CurrentEventId = null;
        OnEventCancelled?.Invoke(eventId);
    }

    private void CompleteCurrentEvent()
    {
        if (!IsPlaying) return;
        string eventId = CurrentEventId;
        IsPlaying = false;
        CurrentEventId = null;
        OnEventCompleted?.Invoke(eventId);
    }
}
