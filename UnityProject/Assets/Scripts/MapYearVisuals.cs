using UnityEngine;
using UnityEngine.SceneManagement;

// Built-in camera effect: world rendering only; Overlay canvases render afterwards.
[RequireComponent(typeof(Camera)), DisallowMultipleComponent]
public sealed class MapYearVisuals : MonoBehaviour
{
    public enum SunlightBlend
    {
        [InspectorName("覆盖（金色阳光，参考图方向）")] Overlay,
        [InspectorName("线性加深（原规则，会压暗阳光）")] LinearBurn
    }

    [Header("2016客厅：第一层压暗 → 第二层金光 → 第三层覆盖")]
    [SerializeField] private Texture2D livingRoomEffect1;
    [SerializeField] private Texture2D livingRoomEffect2;
    [SerializeField] private Texture2D livingRoomEffect3;
    [SerializeField] private SunlightBlend sunlightBlend = SunlightBlend.Overlay;
    [Header("2015：低像素、彩色噪点与梦境色调")]
    [SerializeField, Range(0f, 0.3f)] private float whiteAmount = 0.055f;
    [Tooltip("原图像素合成一块的尺寸。1保持原像素，2为2×2像素块，不扭曲坐标。")]
    [SerializeField, Range(1f, 4f)] private float pixelBlockSize = 2f;
    [SerializeField, Range(0f, 1f)] private float pixelationAmount = 0.6f;
    [Tooltip("每个颜色通道的色阶数。数值越小越有低色深的感觉。")]
    [SerializeField, Range(8f, 64f)] private float colorLevels = 32f;
    [SerializeField, Range(0f, 0.2f)] private float colorNoiseDensity = 0.045f;
    [SerializeField, Range(0f, 0.5f)] private float colorNoiseAmount = 0.18f;
    [SerializeField, Range(0f, 0.2f)] private float dreamTintAmount = 0.04f;
    [Header("2014：暖黄胶片，保留黑位与对比")]
    [SerializeField, Range(0f, 1f)] private float warmAmount = 0.65f;
    [SerializeField, Range(0f, 1.5f)] private float saturation2014 = 1.02f;
    [SerializeField, Range(0.8f, 1.4f)] private float contrast2014 = 1.08f;
    [SerializeField, Range(0f, 0.1f)] private float filmGrain2014 = 0.012f;
    [SerializeField, Range(0f, 0.3f)] private float vignette2014 = 0.06f;

    private Camera worldCamera;
    private Material effectMaterial;
    private SpriteRenderer mapBackground;

    private void Awake()
    {
        worldCamera = GetComponent<Camera>();
        worldCamera.clearFlags = CameraClearFlags.SolidColor;
        worldCamera.backgroundColor = Color.black;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        FindMapBackground();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindMapBackground();

    private void FindMapBackground()
    {
        mapBackground = null;
        float largestArea = 0f;
        int bestPriority = -1;
        foreach (SpriteRenderer renderer in FindObjectsOfType<SpriteRenderer>())
        {
            if (renderer.sprite == null || !renderer.enabled ||
                !renderer.gameObject.scene.name.StartsWith("SCN_L") ||
                !renderer.name.StartsWith("BG_")) continue;
            string sceneName = renderer.gameObject.scene.name;
            string roomName = sceneName.Substring(sceneName.LastIndexOf('_') + 1);
            string backgroundName = "BG_" + roomName;
            string objectName = renderer.name.Trim();
            int priority = string.Equals(objectName, backgroundName + "_update", System.StringComparison.OrdinalIgnoreCase) ? 2 :
                string.Equals(objectName, backgroundName, System.StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            float area = renderer.bounds.size.x * renderer.bounds.size.y;
            if (priority < bestPriority || (priority == bestPriority && area <= largestArea)) continue;
            bestPriority = priority;
            largestArea = area;
            mapBackground = renderer;
        }
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        GameFlowController flow = GameFlowController.Instance;
        bool homeMap = mapBackground != null &&
            mapBackground.gameObject.scene.name.StartsWith("SCN_L01_");
        bool past2015 = homeMap && flow != null && flow.CurrentStage == StoryStage.HomePast2015;
        bool past2014 = homeMap && flow != null && flow.CurrentStage == StoryStage.HomePast2014;
        bool presentLivingRoom = homeMap && flow != null && flow.CurrentYear == 2016 &&
            flow.CurrentStage != StoryStage.Ending &&
            mapBackground.gameObject.scene.name == "SCN_L01_LivingRoom";
        if (!past2015 && !past2014 && !presentLivingRoom)
        {
            Graphics.Blit(source, destination);
            return;
        }
        if (effectMaterial == null)
        {
            Shader shader = Resources.Load<Shader>("MapYearComposite");
            if (shader == null || !shader.isSupported)
            {
                Graphics.Blit(source, destination);
                return;
            }
            effectMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        // Use the full source canvas, not tight-mesh bounds around opaque pixels.
        // Split balcony sprites and the effect textures share these canvas coordinates.
        Sprite sprite = mapBackground.sprite;
        Vector2 localMin = -sprite.pivot / sprite.pixelsPerUnit;
        Vector2 localMax = (sprite.rect.size - sprite.pivot) / sprite.pixelsPerUnit;
        Vector3 min = worldCamera.WorldToViewportPoint(mapBackground.transform.TransformPoint(localMin));
        Vector3 max = worldCamera.WorldToViewportPoint(mapBackground.transform.TransformPoint(localMax));
        effectMaterial.SetVector("_MapRect", new Vector4(min.x, min.y, max.x - min.x, max.y - min.y));
        effectMaterial.SetVector("_MapPixels", new Vector4(sprite.rect.width, sprite.rect.height, 0f, 0f));
        effectMaterial.SetFloat("_YearMode", past2015 ? 1f : past2014 ? 2f : 0f);
        effectMaterial.SetFloat("_SunlightBlend", (float)sunlightBlend);
        effectMaterial.SetVector("_Past2015", new Vector4(whiteAmount, pixelBlockSize, pixelationAmount, colorLevels));
        effectMaterial.SetVector("_Noise2015", new Vector4(colorNoiseDensity, colorNoiseAmount, dreamTintAmount, 0f));
        effectMaterial.SetVector("_Past2014", new Vector4(warmAmount, saturation2014, vignette2014, contrast2014));
        effectMaterial.SetFloat("_FilmGrain", filmGrain2014);
        effectMaterial.SetTexture("_Effect1", livingRoomEffect1 != null ? livingRoomEffect1 : Texture2D.whiteTexture);
        effectMaterial.SetTexture("_Effect2", livingRoomEffect2 != null ? livingRoomEffect2 : Texture2D.whiteTexture);
        effectMaterial.SetTexture("_Effect3", livingRoomEffect3 != null ? livingRoomEffect3 : Texture2D.grayTexture);
        effectMaterial.SetVector("_LayerEnabled", new Vector4(
            presentLivingRoom && livingRoomEffect1 != null ? 1f : 0f,
            presentLivingRoom && livingRoomEffect2 != null ? 1f : 0f,
            presentLivingRoom && livingRoomEffect3 != null ? 1f : 0f, 0f));
        Graphics.Blit(source, destination, effectMaterial);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (effectMaterial != null) Destroy(effectMaterial);
        effectMaterial = null;
    }
}
