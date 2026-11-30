# Story Importer P0 验收报告

基准：`f54a4c6364d936bb30873ca4ce8bbce7e8e26646`

## 结论

P0 的数据模型与当前 `Interactable2D`、`DialogueLine`、
`DialogueChoice`、`ItemData`、`StoryPickup2D` 字段一致，可以进入 Unity
人工编译和小范围导入验收。本轮修正了示例模板引用不存在 Sprite 的问题，
未修改运行时系统。

## 检查项

1. **Unity 2022.3 API**：使用的 `EditorWindow`、`SerializedObject`、
   `SerializedProperty`、`Undo`、`AssetDatabase`、`EditorSceneManager`、
   `SceneManager` API 均属于 Unity 2022.3 可用范围。尚未实际启动 Unity 编译。
2. **SerializedProperty 字段**：
   - Interactable2D：`displayName`、`dialogueEntries`、`dialogueChoices`。
   - DialogueLine：`speakerName`、`text`、`portrait`。
   - DialogueChoice：`text`、`followUpLines`。
   - WorldInteractable2D：`objectId`。
   - StoryPickup2D：`pickupMode`、`item`、`inspectionDialogue`、提示、阶段、
     Flag 字段。
   字段名称均与 `f54a4c6` 实际代码一致。
3. **未提供字段**：顶层可选字符串、数组和引用不写入；明确 `""` 清空
   字符串，明确 `[]` 清空数组。提供 `dialogueEntries` 后整组替换，其中
   省略的姓名/正文变为空字符串、空 portrait 表示该句无头像。
4. **重复导入**：ItemData 按 `itemId` 更新现有资产，不移动资产、不改变
   GUID；对话和选项数组整体替换而非追加；不创建场景对象或组件。
5. **失败与部分修改**：所有可预见错误先全量验证。执行阶段仍是先写
   ItemData、再逐个保存场景；若磁盘、序列化或保存期间发生意外异常，已更新
   资产或较早保存的场景可能保留部分修改，必须通过 Undo/Git 恢复。当前不是真正
   的跨资产事务。
6. **Sprite 子资源**：只接受明确 Asset Path。单 Sprite 可省略
   `spriteName`；多 Sprite 必须精确指定子资源名；零匹配或多匹配均阻断。
7. **分页选项兼容**：导入器只写现有 `DialogueChoice[]` 与
   `followUpLines`，不改变 `DialogueUI`，与当前分页式选项实现兼容。
8. **Inspection Dialogue**：有效模式为 `AfterInspectionDialogue` 时，校验
   同一 GameObject 必须存在 `Interactable2D`，执行时强制绑定该组件，不会按
   名称引用其他对象。
9. **导出回导**：对话、分支、StoryPickup 和拾取引用的 ItemData 均可导出。
   已有 GUID 能保留。限制：ItemData 当前 icon 为 null 时，JSON 的 null 与缺失
   无法由 `JsonUtility` 区分，回导会保留目标现有 icon，不能用于显式清空 icon。
10. **编译风险**：代码完全位于 `Assets/Editor` 且有 `#if UNITY_EDITOR`。
    静态括号、条件编译、JSON 和 `git diff --check` 已检查；实际 Unity 编译待验收。

## 本轮最小修复

- 仅选择 Items 范围时不再校验无关 Scene/交互对象，避免场景错误阻断纯
  ItemData 导入。
- `StoryImporterCore.CreateTemplateJson()` 不再生成不存在的
  `Assets/Art/UI/Items.png` 引用。
- `StoryImportExample.json` 移除不存在的 Item icon 与 Player portrait 路径。
  示例现在只使用已确认的场景、对象、ItemData 和无头像对话。

## 人工验收建议

1. 打开 Unity，确认 Editor 编译零错误。
2. `Tools > Story Importer` 载入 `Planning/Templates/old_photo_acceptance.json`。
3. 首先仅 Preview，确认目标唯一匹配
   `Assets/SCN_L01_LivingRoom.unity :: INT_LivingRoom_Photo`。
4. 在干净 Git 状态下执行 Dialogues + Pickups 导入。
5. 确认旧照片文本、Item 引用、模式和 Flag 不变，且
   `inspectionDialogue` 指向同物体 `Interactable2D`。
6. 重复导入一次，确认 diff 不继续增长。
7. 导出客厅 JSON，再 Preview 导出文件，确认可重新定位对象和资源。
