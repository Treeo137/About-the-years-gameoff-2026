using GameOff.Cutscenes2015;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Father2015Cutscene))]
public sealed class Father2015ChineseInspector : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(true)) Draw("m_Script", "脚本");
        Draw("sequence", "演出类型");
        Heading("角色与输入锁");
        Draw("father", "演出父亲");
        Draw("player", "主角（可自动查找）");
        Draw("dialogueUI", "对话界面（可自动查找）");
        Draw("allowWithout2015Stage", "测试模式：忽略2015阶段");
        Draw("additionalBlockedInputs", "额外锁定的输入脚本");
        if (serializedObject.FindProperty("sequence").enumValueIndex == 0)
        {
            Heading("动画一：主角房间来回");
            EditorGUILayout.HelpBox("门口出现 → 向下到停留点 → 停留 → 原路向上返回门口 → 消失。全程没有父亲对话。", MessageType.Info);
            Draw("playerDeskPoint", "主角书桌站位点");
            Draw("playerFacing", "主角朝向（上为0,1）");
            Draw("fatherEntrancePoint", "父亲门口出现／消失点");
            Draw("fatherInsidePoint", "父亲房间内停留点");
            Draw("beforeAppearance", "出现前等待（秒）");
            Draw("afterAppearance", "出现后等待（秒）");
            Draw("insideHold", "到位后停留（秒）");
            Draw("beforeDisappearance", "返回门口后等待（秒）");
            Draw("afterDisappearance", "消失到对话间隔（秒）");
            Heading("可选背景音乐");
            Draw("musicSource", "听歌音源");
            Draw("listeningMusic", "听歌曲目（暂留空）");
        }
        else
        {
            Heading("动画二：父母房间离开");
            EditorGUILayout.HelpBox("从固定父亲位置开始，按路径点顺序向下 → 向左 → 向下到出口。路径点按角色根对象位置摆放。", MessageType.Info);
            Draw("stationaryFather", "固定站位的可交互父亲");
            DrawRoute();
            Draw("beforeDeparture", "对话关闭后等待（秒）");
            Draw("beforeBagSound", "消失到音效间隔（秒）");
            Draw("bagSource", "塑料袋音效音源");
            Draw("plasticBagSound", "塑料袋音效");
            Draw("plasticBagDuration", "塑料袋音效播放时长（秒；0为整段）");
            Draw("missingSoundDuration", "无音效时占位等待（秒）");
            Draw("beforeNarration", "音效到旁白间隔（秒）");
            Draw("useStoryNarration", "使用原剧情中的旁白");
            Draw("afterExitLines", "自定义多页旁白（可留空）");
            Draw("narration", "默认旁白");
        }
        Heading("剧情接线通知");
        Draw("onCompleted", "整段正常完成时");
        Draw("onAborted", "演出中止时");
        serializedObject.ApplyModifiedProperties();
    }

    private void Draw(string name, string label)
    {
        SerializedProperty property = serializedObject.FindProperty(name);
        EditorGUILayout.PropertyField(property, new GUIContent(label, property.tooltip), true);
    }

    private void DrawRoute()
    {
        SerializedProperty route = serializedObject.FindProperty("exitWaypoints");
        int count = Mathf.Max(0, EditorGUILayout.IntField("离开路径点数量", route.arraySize));
        if (count != route.arraySize) route.arraySize = count;
        for (int i = 0; i < route.arraySize; i++)
        {
            string hint = i == route.arraySize - 1 ? "（出口消失点）" : i == 0 ? "（向下转弯点）" : i == 1 ? "（向左转弯点）" : "";
            EditorGUILayout.PropertyField(route.GetArrayElementAtIndex(i), new GUIContent($"路径点 {i + 1}{hint}"));
        }
    }

    private static void Heading(string text)
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }
}

[CustomEditor(typeof(FatherCutsceneActor2D))]
public sealed class Father2015ActorChineseInspector : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"), new GUIContent("脚本"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("animator"), new GUIContent("父亲动画组件"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("spriteRenderer"), new GUIContent("父亲图片组件"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("sortingPoint"), new GUIContent("脚底排序参考点"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("walkSpeed"), new GUIContent("行走速度（单位／秒）", "路径距离除以此速度就是行走时长，数值越大走得越快。"));
        serializedObject.ApplyModifiedProperties();
    }
}
