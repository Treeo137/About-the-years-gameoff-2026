# 穿越、自动存档与 TMP 材质检查

> 以下为 2026-12-01 的历史检查记录。2026-12-02 已完成音频、穿越日期、空背包、存档目录和 GameRoot 同步，当前接入与调整方式请看 [GameOffSystemsSetup.md](GameOffSystemsSetup.md)。

2026-12-01，按本次实际工作区代码和 Prefab 检查。旧交接文件的测试状态不能代替本次结果。

## 当前穿越实现

入口在 `InventoryUI` 的年历页：选择背包物品、输入有效日期并确认。UI 调用 `TravelValidationCoordinator.SubmitAnswer`，校验器按阶段、信物、年月日查找 GameRoot 中的答案规则。

| 来源阶段 | 信物 | 当前答案 | 目标 | 探索 Flag / 物品集合 |
| --- | --- | --- | --- | --- |
| HomePresentInitial，2016 初始家中 | old_photo，旧照片 | 2015-09-07 | HomePast2015，客厅 FromTimeTravel | key_collected、diary_collected、old_photo_collected / key、diary、old_photo |
| HomePresentAfter2015，第一次回到现在 | bookmark，书签 | 2016-12-31 | DormFuture，宿舍 FromTimeTravel | manga_book_collected、bookmark_collected / manga_book、bookmark |
| HomePresentAfterDorm，宿舍后回到现在 | pink_bear，粉色小熊 | 2014-04-05 | HomePast2014，客厅 FromTimeTravel | folder_collected、old_newspaper_collected、pink_bear_collected / folder、old_newspaper、pink_bear |

以上是当前 Prefab 配置值，不代表正式剧情答案已经最终确认。

探索检查采用“所有探索 Flag 满足 **或** 所列物品全部收集”的逻辑。答案正确但探索未完成时，出现“再看看 / 继续穿越”，允许玩家确认继续。答错会增加当前 puzzle 的失败计数；探索完成且失败达到 3 次时显示提示。三条自定义提示目前留空，使用通用提示。确认记录只可消费一次，期间阶段、信物、日期或硬前置改变时重新提交；失败计数在穿越切图成功后重置。

剧情出口由 `StoryExitInteraction` / `SceneExitTrigger` 调用 `GameFlowController.TryUseExit`：

| 阶段 / 出口 | 后续阶段 | 目标入口 |
| --- | --- | --- |
| HomePast2015 / HomeOutside | HomePresentAfter2015，2016 | 客厅 FromHomeOutside |
| DormFuture / DormOutside | HomePresentAfterDorm，2016 | 客厅 FromDorm |
| HomePast2014 / HomeOutside | HomePresentAfter2014，2016 | 客厅 FromPast2014 |
| HomePresentAfter2014 / HomeOutside | Ending，2016 | SCN_Ending / Ending |

主要脚本：

- `InventoryUI.cs`：日期合法性、提交、提示和二次确认 UI。
- `TravelValidationCoordinator.cs`：GameFlow、背包、探索规则的连接和配置错误反馈。
- `TravelValidator.cs`：答案匹配、失败计数、提示门槛、一次性确认。
- `ExplorationEvaluator.cs`：Flag / 物品集合检查。
- `TravelValidationTypes.cs`、`TravelSystemAdapters.cs`：结果、配置与状态适配。
- `GameFlowController.cs`：阶段 / 年份 / Flag、年历和出口规则，切图失败时恢复阶段和年份。
- `SceneTransitionController.cs`：输入锁定、门动画、淡入淡出、场景加载、入口定位、相机和角色外观，入口缺失时返回源场景。
- `DoorSceneInteraction.cs`：普通房间门；普通切地图也走同一切图控制器。
- `PlayerCharacterAppearance.cs`：2014 阶段切换为父亲角色。

## 是否完备

运行时主干已有，但正式主线仍不完备：三条年历规则和四条剧情出口规则的 `requiredFlag` 都为空，因此没有硬性的主线完成门槛。探索未完成目前是可确认跳过的软提醒。自定义提示文字未录入。GameFlow 的直接 API 只检查答案与 requiredFlag，探索校验在年历 UI 的 Coordinator 路径中；其他模块直接调用时需了解这个边界。

缺少当前阶段探索/答案配置会阻止穿越，重复规则、无效信物和日期也会阻止。地图场景均已列入 Build Settings；客厅中存在两个同名 FromTimeTravel 入口，当前 FindEntry 按扫描顺序取第一个，这项应在地图组装时明确唯一入口。不能因已能切地图而认定所有剧情分支、回程门槛和入口都已完成验收。

本次没有猜测或改写正式剧情门槛、答案和地图摆放。

## 本次自动存档

- `GameRoot` 启动时自动安装 `AutoSaveController`；无需改正式 Scene 或旧存档面板。
- 通过 `SceneTransitionController` **成功完成**普通房间切换或穿越后请求存档；失败、被拒绝和恢复源地图不覆盖上一份存档。
- 请求延迟到下一帧，并等待对话、演出、背包与切图结束。不会在单个 Flag 回调中截取半段剧情。进入新房间自动触发的剧情完成后才写完整快照。
- `GameSnapshot` v2 保存 Scene、阶段、年份、玩家位置、相机位置、完整 Flag、背包 Item ID、各 puzzle 的失败计数及 BGM 播放状态。
- 现有物品显隐/拾取通过背包与 Flag 恢复，任务栏仍从阶段和 Flag 计算；不另外保存任务进度。
- 存档写入 `Application.persistentDataPath/autosave_v2.json`。临时文件写完并刷盘后原子替换，保留 `.bak`；主文件无效时尝试备份。
- `GameSaveCatalog` 通过 Resources 中的配置持有正式 GameRoot 和当前九件物品引用，让未加载物品所在场景时也能解析 ID。增加 ItemData 时需同步目录。
- 标题页检查有效快照后启用“继续游戏”，预先恢复阶段、Flag 和背包，再加载保存的 Scene、定位玩家/相机、刷新状态，最后允许自动剧情。新游戏清除本次恢复状态并使用正式客厅实例，不自动加载旧档。
- 旧 `SaveSystem` 的三个位置栏位保留默认关闭；v1 位置存档不能当成完整主线存档读取。
- 这是**切地图检查点**：在同一房间内完成剧情后若未再切图，正常续玩回到上次检查点；不承诺每个操作即时保存。新游戏在第一次成功切图前保留磁盘上的上一份检查点。

## TMP 报错

Unity Editor.log 确认反复出现 `TMP_SubMeshUI.AddSubTextObject` 中对已销毁 Material 的访问。该处正在创建额外文字子网格，常与 fallback 字体或临时材质有关；堆栈未提供具体文字对象，现有证据不能确定唯一根因。项目脚本没有直接 Destroy 字体材质；CutePixel 当前动态模式、单图集、无自定义 fallback，TMP 默认字体仍可作为缺字回退。

本次对选项销毁加了立即停用，使等待帧末 Destroy 的对象不继续参加 Canvas/TMP 重建。这是生命周期防护，不宣称已证明它就是本次根因。

`TmpMaterialDiagnostics` 在编辑器再次收到同类异常时自动记录活跃/未激活文字、完整层级、Scene、主材质、mesh 材质与 fallback 材质，区分 NULL 和 DESTROYED。报告写到仓库 `.utmp/tmp-material-diagnostics.txt`。也可手动执行 `Tools/Diagnostics/Report TMP Materials`。不修改字体资产或 PackageCache。

建议复现序列：新游戏 → 打开/关闭背包并浏览长说明 → 打开带选项的对话、确认/取消 → 切换房间 → 返回标题 → 继续游戏，重复数轮；还需比较首次 Play 与停止 Play 后再次进入的情况。发生异常后保留诊断报告，可据对象名字继续定位。

## 本次验证

测试结果待本次独立 Unity 验证完成后更新。
