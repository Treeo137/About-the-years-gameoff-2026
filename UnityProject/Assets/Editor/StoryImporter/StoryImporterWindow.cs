#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public sealed class StoryImporterWindow : EditorWindow
{
    private string jsonFilePath;
    private string jsonPreview = string.Empty;
    private string exportScenePath = "Assets/SCN_L01_LivingRoom.unity";
    private string resultLog = "Select a UTF-8 JSON file, then Preview.";
    private StoryImportScope scope = StoryImportScope.AllP0;
    private Vector2 previewScroll;
    private Vector2 logScroll;

    [MenuItem("Tools/Story Importer")]
    public static void OpenWindow()
    {
        GetWindow<StoryImporterWindow>("Story Importer");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Story Importer", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Preview validates without modifying assets. Import is blocked " +
            "when validation contains errors.",
            MessageType.Info
        );

        DrawJsonSelection();
        scope = (StoryImportScope)EditorGUILayout.EnumFlagsField(
            "Import Scope",
            scope
        );

        EditorGUILayout.Space();
        DrawActionButtons();
        EditorGUILayout.Space();
        DrawExportTools();
        EditorGUILayout.Space();
        DrawTextAreas();
    }

    private void DrawJsonSelection()
    {
        EditorGUILayout.LabelField("JSON File", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.SelectableLabel(
                string.IsNullOrEmpty(jsonFilePath)
                    ? "<none>"
                    : jsonFilePath,
                EditorStyles.textField,
                GUILayout.Height(EditorGUIUtility.singleLineHeight)
            );

            if (GUILayout.Button("Browse", GUILayout.Width(80f)))
            {
                string selected = EditorUtility.OpenFilePanel(
                    "Select Story JSON",
                    Application.dataPath,
                    "json"
                );

                if (!string.IsNullOrEmpty(selected))
                {
                    jsonFilePath = selected;
                    LoadPreviewText();
                }
            }
        }
    }

    private void DrawActionButtons()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Preview / Validate"))
            {
                RunPreview();
            }

            using (new EditorGUI.DisabledScope(
                       string.IsNullOrWhiteSpace(jsonPreview)))
            {
                if (GUILayout.Button("Execute Import"))
                {
                    RunImport();
                }
            }
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Reload JSON"))
            {
                LoadPreviewText();
            }

            if (GUILayout.Button("Generate Example / Template"))
            {
                SaveTemplate();
            }
        }
    }

    private void DrawExportTools()
    {
        EditorGUILayout.LabelField("Export Current Configuration",
            EditorStyles.boldLabel);
        exportScenePath = EditorGUILayout.TextField(
            "Scene Asset Path",
            exportScenePath
        );

        if (GUILayout.Button("Export Scene JSON"))
        {
            ExportScene();
        }
    }

    private void DrawTextAreas()
    {
        EditorGUILayout.LabelField("JSON Data Preview", EditorStyles.boldLabel);
        previewScroll = EditorGUILayout.BeginScrollView(
            previewScroll,
            GUILayout.MinHeight(140f)
        );
        EditorGUILayout.TextArea(jsonPreview, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();

        EditorGUILayout.LabelField("Result / Errors", EditorStyles.boldLabel);
        logScroll = EditorGUILayout.BeginScrollView(
            logScroll,
            GUILayout.MinHeight(140f)
        );
        EditorGUILayout.TextArea(resultLog, GUILayout.ExpandHeight(true));
        EditorGUILayout.EndScrollView();
    }

    private void LoadPreviewText()
    {
        try
        {
            jsonPreview = string.IsNullOrWhiteSpace(jsonFilePath)
                ? string.Empty
                : File.ReadAllText(jsonFilePath, Encoding.UTF8);
            resultLog = "Loaded JSON: " + jsonFilePath;
        }
        catch (Exception exception)
        {
            jsonPreview = string.Empty;
            resultLog = "[Error] " + exception.Message;
        }
    }

    private void RunPreview()
    {
        RunSafely(() =>
        {
            StoryImportDocument document =
                StoryImporterCore.Parse(jsonPreview);
            StoryImportReport report =
                StoryImporterCore.Preview(document, scope);
            resultLog = report.ToString();
        });
    }

    private void RunImport()
    {
        if (!EditorUtility.DisplayDialog(
                "Execute Story Import",
                "Validated fields may update ItemData assets and save the " +
                "listed scenes. Continue?",
                "Import",
                "Cancel"))
        {
            return;
        }

        RunSafely(() =>
        {
            StoryImportDocument document =
                StoryImporterCore.Parse(jsonPreview);
            StoryImportReport report =
                StoryImporterCore.Import(document, scope);
            resultLog = report.ToString();
        });
    }

    private void SaveTemplate()
    {
        string path = EditorUtility.SaveFilePanel(
            "Save Story Import Template",
            Application.dataPath,
            "StoryImportTemplate.json",
            "json"
        );

        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        File.WriteAllText(
            path,
            StoryImporterCore.CreateTemplateJson(),
            new UTF8Encoding(false)
        );
        resultLog = "Template written: " + path;
    }

    private void ExportScene()
    {
        RunSafely(() =>
        {
            string path = EditorUtility.SaveFilePanel(
                "Export Story Configuration",
                Application.dataPath,
                "StoryExport.json",
                "json"
            );

            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            string json = StoryImporterCore.ExportScene(exportScenePath);
            File.WriteAllText(path, json, new UTF8Encoding(false));
            resultLog = "Exported: " + path;
        });
    }

    private void RunSafely(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            resultLog = "[Error] " + exception.Message;
        }
    }
}
#endif
