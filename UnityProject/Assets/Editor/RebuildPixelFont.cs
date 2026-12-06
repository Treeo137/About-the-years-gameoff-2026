#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class RebuildPixelFont
{
    [MenuItem("Tools/Fonts/Rebuild CutePixel Static Atlas")]
    public static void Rebuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("请先退出 Play Mode 再重建字体。");

        const string path = "Assets/UI/CutePixel_2.asset";
        TMP_FontAsset original = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        Font source = AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/CutePixel.ttf");
        if (original == null || source == null)
            throw new InvalidOperationException("CutePixel 字体或字体资源丢失。");

        // Include the project's text and common GB2312 characters. Keep the font,
        // material and texture objects so scene GUIDs and local IDs do not change.
        var requested = new HashSet<uint>();
        foreach (TMP_Character character in original.characterTable) requested.Add(character.unicode);
        for (uint unicode = 32; unicode < 127; unicode++) requested.Add(unicode);
        Encoding chinese = Encoding.GetEncoding(936);
        for (int high = 0xB0; high <= 0xF7; high++)
            for (int low = 0xA1; low <= 0xFE; low++)
                foreach (char c in chinese.GetChars(new[] { (byte)high, (byte)low })) requested.Add(c);
        foreach (string file in Directory.EnumerateFiles(Application.dataPath, "*", SearchOption.AllDirectories))
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            if (extension != ".cs" && extension != ".asset" && extension != ".unity" &&
                extension != ".prefab" && extension != ".json" && extension != ".txt") continue;
            string content = File.ReadAllText(file);
            content = Regex.Replace(content, @"\\u([0-9a-fA-F]{4})", match =>
                ((char)Convert.ToUInt32(match.Groups[1].Value, 16)).ToString());
            foreach (char c in content)
                if (!char.IsControl(c) && !char.IsSurrogate(c)) requested.Add(c);
        }
        TMP_FontAsset rebuilt = TMP_FontAsset.CreateFontAsset(source, 12, 4,
            GlyphRenderMode.RASTER_HINTED, 2048, 2048, AtlasPopulationMode.Dynamic, false);
        Texture2D generatedAtlas = rebuilt.atlasTextures[0];
        Material generatedMaterial = rebuilt.material;
        try
        {
            if (FontEngine.LoadFontFace(source, 12) != FontEngineError.Success)
                throw new InvalidOperationException("无法加载 CutePixel.ttf。");
            var supported = new List<uint>();
            foreach (uint unicode in requested.OrderBy(value => value))
                if (FontEngine.TryGetGlyphWithUnicodeValue(unicode, GlyphLoadFlags.LOAD_NO_BITMAP, out _))
                    supported.Add(unicode);
            Debug.Log("正在生成 CutePixel 静态图集，字符数：" + supported.Count);
            if (!rebuilt.TryAddCharacters(supported.ToArray(), out uint[] missing))
                throw new InvalidOperationException("字体图集容量不足，未加入字符数：" + missing.Length);

            Texture2D atlas = original.atlasTextures[0];
            Material material = original.material;
            Undo.RegisterCompleteObjectUndo(new UnityEngine.Object[] { original, atlas, material }, "Rebuild pixel font");
            atlas.Reinitialize(2048, 2048, TextureFormat.Alpha8, false);
            atlas.LoadRawTextureData(generatedAtlas.GetRawTextureData());
            atlas.Apply(false, false);
            atlas.filterMode = FilterMode.Point;
            atlas.wrapMode = TextureWrapMode.Clamp;
            material.CopyPropertiesFromMaterial(generatedMaterial);
            material.shader = generatedMaterial.shader;
            material.mainTexture = atlas;

            rebuilt.name = original.name;
            rebuilt.material = material;
            rebuilt.atlasTextures = new[] { atlas };
            rebuilt.atlasPopulationMode = AtlasPopulationMode.Static;
            rebuilt.fallbackFontAssetTable = original.fallbackFontAssetTable;
            EditorUtility.CopySerialized(rebuilt, original);
            var serialized = new SerializedObject(original);
            serialized.FindProperty("m_SourceFontFileGUID").stringValue = AssetDatabase.AssetPathToGUID("Assets/UI/CutePixel.ttf");
            serialized.FindProperty("m_SourceFontFile_EditorRef").objectReferenceValue = source;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            original.ReadFontAssetDefinition();
            EditorUtility.SetDirty(original);
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(atlas);
            AssetDatabase.SaveAssets();
            Debug.Log("CutePixel 静态字体重建完成，字符数：" + supported.Count + "；保留原有资源引用。");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(rebuilt);
            UnityEngine.Object.DestroyImmediate(generatedMaterial);
            UnityEngine.Object.DestroyImmediate(generatedAtlas);
        }
    }
}
#endif
