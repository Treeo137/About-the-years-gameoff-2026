#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

// Capture object names absent from TMP's exception stack, without mutating
// shared font assets, package code or the user's current scene.
[InitializeOnLoad]
public static class TmpMaterialDiagnostics
{
    private static bool scheduled;
    private static double lastReport = -10;

    static TmpMaterialDiagnostics() => Application.logMessageReceived += HandleLog;

    private static void HandleLog(string message, string stack, LogType type)
    {
        if (scheduled || type != LogType.Exception ||
            !message.Contains("Material") || !message.Contains("destroyed") ||
            !stack.Contains("TMPro") || EditorApplication.timeSinceStartup - lastReport < 5) return;
        scheduled = true;
        EditorApplication.delayCall += Report;
    }

    [MenuItem("Tools/Diagnostics/Report TMP Materials")]
    public static void Report()
    {
        scheduled = false;
        lastReport = EditorApplication.timeSinceStartup;
        var report = new StringBuilder();
        report.AppendLine("TMP material diagnostics " + DateTime.Now.ToString("o"));
        report.AppendLine("Play mode: " + Application.isPlaying);
        foreach (TextMeshProUGUI text in Resources.FindObjectsOfTypeAll<TextMeshProUGUI>())
        {
            if (text == null || EditorUtility.IsPersistent(text)) continue;
            report.AppendLine("\n" + HierarchyPath(text.transform) +
                " | scene=" + text.gameObject.scene.name + " | active=" + text.isActiveAndEnabled);
            report.AppendLine("text=" + text.text);
            report.AppendLine("font=" + (text.font != null ? text.font.name : "NULL"));
            report.AppendLine("base=" + Describe(text.fontSharedMaterial));
            TMP_TextInfo info = text.textInfo;
            if (info == null || info.meshInfo == null) continue;
            for (int i = 0; i < Math.Min(info.materialCount, info.meshInfo.Length); i++)
                report.AppendLine("mesh[" + i + "]=" + Describe(info.meshInfo[i].material));
            foreach (TMP_SubMeshUI mesh in text.GetComponentsInChildren<TMP_SubMeshUI>(true))
                report.AppendLine("submesh=" + mesh.name + " | shared=" + Describe(mesh.sharedMaterial) +
                    " | fallback=" + Describe(mesh.fallbackMaterial));
        }
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../.utmp"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "tmp-material-diagnostics.txt");
        File.WriteAllText(path, report.ToString());
        Debug.Log("TMP 材质诊断已保存：" + path);
    }

    private static string Describe(Material material)
    {
        if (ReferenceEquals(material, null)) return "NULL";
        if (material == null) return "DESTROYED";
        return material.name + " | persistent=" + EditorUtility.IsPersistent(material) +
            " | flags=" + material.hideFlags;
    }

    private static string HierarchyPath(Transform transform)
    {
        string path = transform.name;
        while (transform.parent != null) { transform = transform.parent; path = transform.name + "/" + path; }
        return path;
    }
}
#endif
