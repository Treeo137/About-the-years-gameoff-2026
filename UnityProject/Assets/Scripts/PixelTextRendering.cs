using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// The Chinese font is a 12px bitmap, not an SDF font. Fractional glyph scaling
// drops strokes under point sampling; keep exploration text at its native size.
public static class PixelTextRendering
{
    private static TMP_FontAsset runtimeFont;

    private static TMP_FontAsset GetCleanRuntimeFont(TMP_FontAsset original)
    {
        // A freshly baked static atlas is safe to share and never writes glyphs
        // back into the project during Play Mode or editor previews.
        if (original.atlasPopulationMode == AtlasPopulationMode.Static) return original;
        if (runtimeFont != null) return runtimeFont;
        if (original.sourceFontFile == null) return original;

        // Rebuild from the original TTF instead of reusing a serialized dynamic
        // atlas that may have survived a merge, Editor reload or texture reset.
        runtimeFont = TMP_FontAsset.CreateFontAsset(original.sourceFontFile, 12, 2,
            GlyphRenderMode.RASTER_HINTED, 2048, 2048, AtlasPopulationMode.Dynamic, false);
        if (runtimeFont == null) return original;
        runtimeFont.name = "CutePixel_2_Runtime";
        runtimeFont.hideFlags = HideFlags.HideAndDontSave;
        runtimeFont.material.hideFlags = HideFlags.HideAndDontSave;
        uint[] characters = new uint[original.characterTable.Count];
        for (int i = 0; i < characters.Length; i++) characters[i] = original.characterTable[i].unicode;
        runtimeFont.TryAddCharacters(characters, out _);
        runtimeFont.material.mainTexture = runtimeFont.atlasTextures[0];
        foreach (Texture2D atlas in runtimeFont.atlasTextures)
        {
            if (atlas == null) continue;
            atlas.filterMode = FilterMode.Point;
            atlas.hideFlags = HideFlags.HideAndDontSave;
        }
        Application.quitting -= ReleaseRuntimeFont;
        Application.quitting += ReleaseRuntimeFont;
        return runtimeFont;
    }

    private static void ReleaseRuntimeFont()
    {
        if (runtimeFont == null) return;
        Object.Destroy(runtimeFont.material);
        foreach (Texture2D atlas in runtimeFont.atlasTextures)
            if (atlas != null) Object.Destroy(atlas);
        Object.Destroy(runtimeFont);
        runtimeFont = null;
    }

    public static void Configure(TMP_Text text, bool preserveFontSize = false)
    {
        if (text == null || text.font == null ||
            (text.font.name != "CutePixel_2" && text.font.name != "CutePixel_2_Runtime")) return;
        text.font = GetCleanRuntimeFont(text.font);
        text.enableAutoSizing = false;
        // Extra padding expands bitmap UVs into neighbouring glyph rectangles.
        text.extraPadding = false;
        if (!preserveFontSize) text.fontSize = text.font.faceInfo.pointSize;
        text.fontStyle = FontStyles.Normal;
        text.rectTransform.localScale = Vector3.one;
        text.fontSharedMaterial = text.font.material;
        if (text.font == runtimeFont)
        {
            text.font.isMultiAtlasTexturesEnabled = false;
            foreach (Texture2D atlas in text.font.atlasTextures)
                if (atlas != null) atlas.filterMode = FilterMode.Point;
        }
        Canvas canvas = text.GetComponentInParent<Canvas>(true);
        if (canvas != null) canvas.rootCanvas.pixelPerfect = true;
    }
}
