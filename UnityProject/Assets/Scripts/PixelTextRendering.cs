using TMPro;
using UnityEngine;

// The Chinese font is a 12px bitmap, not an SDF font. Fractional glyph scaling
// drops strokes under point sampling; keep exploration text at its native size.
public static class PixelTextRendering
{
    public static void Configure(TMP_Text text)
    {
        if (text == null || text.font == null || text.font.name != "CutePixel_2") return;
        text.enableAutoSizing = false;
        text.fontSize = text.font.faceInfo.pointSize;
        text.fontStyle = FontStyles.Normal;
        text.rectTransform.localScale = Vector3.one;
        text.fontSharedMaterial = text.font.material;
        text.font.isMultiAtlasTexturesEnabled = true;
        foreach (Texture2D atlas in text.font.atlasTextures)
            if (atlas != null) atlas.filterMode = FilterMode.Point;
        Canvas canvas = text.GetComponentInParent<Canvas>(true);
        if (canvas != null) canvas.rootCanvas.pixelPerfect = true;
    }
}
