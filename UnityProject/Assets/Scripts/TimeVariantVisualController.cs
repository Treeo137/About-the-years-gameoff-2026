using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class TimeVariantVisualController : MonoBehaviour
{
    public enum VisualMode { UseDefault, OverrideSprite, Hidden }

    [Serializable]
    private struct StageVisual
    {
        public StoryStage stage;
        public VisualMode mode;
        public Sprite sprite;
    }

    [SerializeField] private SpriteRenderer visualRenderer;
    [SerializeField] private StageVisual[] timeVariants;

    private GameFlowController flow;
    private Sprite defaultSprite;
    private bool defaultForceRenderingOff;

    private void OnEnable()
    {
        if (timeVariants == null || timeVariants.Length == 0) return;
        if (visualRenderer == null) visualRenderer = GetComponent<SpriteRenderer>();
        if (visualRenderer == null) return;

        defaultSprite = visualRenderer.sprite;
        defaultForceRenderingOff = visualRenderer.forceRenderingOff;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        BindAndRefresh();
    }

    private void Start()
    {
        if (visualRenderer != null && timeVariants != null && timeVariants.Length > 0)
            BindAndRefresh();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (flow != null) flow.OnWorldContextChanged -= BindAndRefresh;
        flow = null;
        if (visualRenderer == null || timeVariants == null || timeVariants.Length == 0) return;
        visualRenderer.sprite = defaultSprite;
        visualRenderer.forceRenderingOff = defaultForceRenderingOff;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => BindAndRefresh();

    private void BindAndRefresh()
    {
        GameFlowController current = GameFlowController.Instance;
        if (flow != current)
        {
            if (flow != null) flow.OnWorldContextChanged -= BindAndRefresh;
            flow = current;
            if (flow != null) flow.OnWorldContextChanged += BindAndRefresh;
        }

        if (visualRenderer == null) return;
        StageVisual selected = default;
        if (flow != null)
        {
            foreach (StageVisual variant in timeVariants)
            {
                if (variant.stage != flow.CurrentStage) continue;
                selected = variant;
                break;
            }
        }

        visualRenderer.sprite = selected.mode == VisualMode.OverrideSprite && selected.sprite != null
            ? selected.sprite : defaultSprite;
        // StoryPickup2D owns Renderer.enabled; the visual rule cannot make a collected pickup visible.
        visualRenderer.forceRenderingOff = defaultForceRenderingOff || selected.mode == VisualMode.Hidden;
    }
}
