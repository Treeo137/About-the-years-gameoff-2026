# GameOff UI 调整与任务栏联调

## 1. 本次修改概述

本次提交整理正式客厅的任务栏布局、任务显示接线和“查看草稿纸”测试配置，并纳入同一工作区内已完成的通用任务触发与旧物阅读确认代码。旧物阅读进度尚未接入任务栏，也没有加入存档。

## 2. 文件修改清单

| 操作 | 路径 | 修改内容及原因 | 影响范围 |
| --- | --- | --- | --- |
| 修改 | `UnityProject/Assets/SCN_L01_LivingRoom.unity` | 增加 TaskSystem、TaskManager、TaskUI、TaskPanel 和两个文本对象，配置布局及引用，绑定草稿纸任务，对墙上照片实例覆写 `WallPhoto_read`。 | 正式客厅的 UI 和任务测试触发。照片对白及其他剧情规则沿用原配置。 |
| 修改 | `UnityProject/Assets/Scripts/TaskUI.cs` | 显式绑定任务标题与正文，统一任务显示和隐藏入口，检查缺失引用。 | 任务面板。仍使用旧字段的场景未在本次迁移。 |
| 修改 | `UnityProject/Assets/Scripts/TaskManager.cs` | 改用 TaskData 资产并统一实时触发、上下文恢复和替换条件，避免同一局中已被替换的任务重新出现。 | 通用任务选择。订阅现有剧情事件。 |
| 修改 | `UnityProject/Assets/Scripts/InventoryUI.cs` | 在物品格中增加 Enter 阅读确认，检查回顾阶段和旁白完成 Flag。 | 背包物品栏输入。原有预览、年历和设置入口保留。 |
| 新增 | `UnityProject/Assets/Scripts/ItemReviewProgress.cs` | 按八个旧物 Item ID 去重，提供已读查询、计数、导出和首次确认事件。 | 本局内存中的旧物阅读状态。 |
| 新增 | `UnityProject/Assets/Scripts/ItemReviewProgress.cs.meta` | 保留 Unity 为新增脚本生成的 GUID。 | 脚本导入。 |
| 新增 | `UnityProject/Assets/Scripts/TaskData.cs` | 新增可序列化的任务资产类型，保存 ID、标题、正文、阶段及触发和完成 Flag。 | 任务配置。 |
| 新增 | `UnityProject/Assets/Scripts/TaskData.cs.meta` | 保留任务资产引用的脚本 GUID。 | TaskData 资产解析。 |
| 新增 | `UnityProject/Assets/Tasks.meta` | 保留新任务目录的 Unity 元数据。 | 资源目录导入。 |
| 新增 | `UnityProject/Assets/Tasks/CFG_Task_FindDraft.asset` | 配置初始阶段的“任务／查看草稿纸”。`WallPhoto_read` 触发，`draft_read` 完成。 | 正式客厅任务联调。 |
| 新增 | `UnityProject/Assets/Tasks/CFG_Task_FindDraft.asset.meta` | 保留正式客厅任务数组所引用的资产 GUID。 | 场景绑定。 |
| 新增 | `PR_REPORT.md` | 记录范围、测试证据与未完成事项。 | 仓库文档。 |

无删除。写作业任务草稿及其元数据、共享 CutePixel 字体图集变更均留在本地工作区。Unity 缓存和本地配置未纳入。

## 3. 功能状态

- **已实现** 任务阶段和 Flag 筛选、实时触发、替换、隐藏及上下文恢复。旧物可在已配置的回顾条件下按 Enter 独立确认，同一 ID 只计一次。
- **已配置** 正式客厅任务面板、标题、正文与草稿纸测试任务。墙上照片使用场景级完成 Flag 覆写。
- **已验证** 场景和资产的序列化绑定及 GUID 已静态核对。第二轮 A 开发时，实际 TaskManager.cs 在替身组件环境中完成编译和 18 项行为检查。用户已在 Unity 编辑器中打开正式客厅并直接点 Play，确认墙上照片完整对话已执行，并将本次显示问题定位到 UI 层。
- **尚未验证** 当前提交内容在 Unity 中的逐项回归，包括任务栏最终显示效果、旧物确认的八件完整流程和跨房间表现。本次提交过程未启动 Unity。
- **尚未完成** 旧物阅读事件接入 TaskManager、阅读进度存档、继续游戏路径下的任务栏生命周期修复，以及更多正式任务的配置与验收。

## 4. 测试情况

用户的 Unity 测试方式是在编辑器打开 `SCN_L01_LivingRoom`，从顶部直接点 Play，在 `HomePresentInitial` 阶段完成墙上照片对话。该测试不经过标题菜单或继续游戏。用户最终将任务栏显示异常定位到 UI 界面，当前提交记录已有布局调整与绑定。此次没有独立重跑 Unity，也未取得最终布局通过验收的结果。

提交前对照实际 Git Diff 核查了场景新增的任务对象、照片完成 Flag、任务资产、脚本及 GUID。共享字体与未接线的写作业任务按确认留在工作区。

## 5. 风险与遗留事项

- 任务栏布局与可见性需在 Unity 中继续验收，尤其是不同窗口尺寸下的显示。
- 继续游戏会先创建基础 GameRoot。TaskSystem 和任务栏目前是客厅实例的新增对象，可能随该场景中的重复 GameRoot 被停用并销毁。本次未调整该接线。
- 旧物阅读使用现有的 Ending 阶段与旁白完成门槛，正常主线回到客厅使用的阶段仍需对齐。阅读事件未订阅到 TaskManager，也未保存到磁盘。
- 写作业任务尚未绑定，本地保留。其他正式任务配置仍待接入和验收。

## 6. Git 提交信息

- 分支：`ui界面更改`
- 提交说明：`UI: Adjust task panel layout and task display`
- 修改文件总数：12（4 个修改，8 个新增，0 个删除，包含本报告）
- Commit Hash：由包含本报告的 Git 提交确定。在本地执行 `git log -1 --format=%H -- PR_REPORT.md` 可查询该值。提交正文无法内嵌自身哈希。
- 推送目标：`origin/ui界面更改`。推送结果在此提交生成后核验，以交付消息中的远端验证结果为准。
