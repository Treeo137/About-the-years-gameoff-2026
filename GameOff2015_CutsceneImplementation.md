# 当前正式接入（2026-12-01）

最新调整（未运行测试）：第一段父亲消失后新增1秒等待，再显示“要不要关掉音乐？”；等待期间继续锁定操作。第二段演出父亲行走速度从1.5改为1.8世界单位／秒。原返回门口、消失前的等待保持原值。

两段演出已放入 `SCN_L01_PlayerRoom` 和 `SCN_L01_ParentRoom`。以下历史章节中的“正式入口未接入”已由本节取代。

- 第一段：主角站在书桌右侧，朝左（正式地图站位 -1.7,-3.05）；放歌反馈文字正常结束 → `father_visit_playerroom_2015` → 父亲门口出现、向下走、停留、返回消失 → “要不要关掉音乐？”及是/否。选“是”停止背景音乐，文字依次为“父亲离开了你的房间。”、“你呆在原地，不知道发生了什么。”、“不知道他为什么在那里叹气……”。“否”分支仍为“不知道他为什么在那里叹气……”、“你只是感到有些疑惑”。两条分支正常读完都写 `father_2015_left_room`。场景沿用目前 Prefab 的4秒停留时间。
- 第二段：原剧情“那我就扔了。”确认后隐藏文字面板 → `father_leave_clothes_2015` → 父亲向下、向左、向下离开 → 塑料袋音效（未绑定时等待1.5秒）→ 原剧情旁白“外面响起了收拾塑料袋的声音。” → 读完才写 `father_clothes_2015_completed`、报告演出成功、恢复操作。没有第二份旁白。
- `Father2015StoryBinding` 在所在地图注册/注销处理器。父母房间新增固定父亲显示对象，演出时由运动父亲接替；完成后重进房间或恢复已完成 Flag 时保持隐藏。
- `StoryEventPlaybackBridge` 已删除自动超时完成逻辑，处理器异常和显式中止走取消通知，不发送成功。动画中止恢复输入和固定父亲，不写成功 Flag。
- 第一段位于门口的旧对话/旧事件已从实际流程移除；分支文字按用户要求调整。第二段继续使用原剧情节点，只更新旁白内容。

## 快速测试

停止 Play，等待编译，然后使用菜单：

1. `GameOff → 2015演出 → 测试正式第一段（主角房间）`：从正式 GameRoot 进入2015主角房间，直接测试父亲来回以及两条选项。
2. `GameOff → 2015演出 → 测试正式第二段（父母房间）`：从正式 GameRoot 进入2015父母房间，跳到“那我就扔了。”；Enter 后离开、等待音效、显示原旁白，Enter 读完恢复操作。

测试菜单只设置本次 Play 的阶段/前置 Flag，关闭本次 Play 的自动存档，避免调试进度覆盖正式存档。停止 Play 后普通启动恢复原配置。菜单默认从正式客厅启动，切图定位/相机/角色外观都使用现有切图控制器。正常剧情仍沿用调查书桌、L放歌、后续父亲叫你到父母房间的流程。

调整正式站位请打开两张地图，选择新增演出根对象。第一段路径/书桌点、第二段三个路径点和固定父亲位置是地图实例覆盖，不修改预览场景。第二段“使用原剧情中的旁白”保持开启。两段之间仍由玩家走到另一房间。

## 验证

书桌站位、朝向和上述最新文字调整按用户要求未运行测试；以下记录是调整前的上一版验证。

Unity 2022.3.62f3c1 独立验证工程：正式流程/异常测试2项通过，快捷入口/原预览/对话回归4项通过，共6项、0失败。验证两条原分支、原旁白唯一性、61秒阅读仍保持锁定、场景重入父亲隐藏、中止恢复以及处理器异常不算成功；两个快捷入口均使用正式切图控制器，测试存档指向临时文件。结果在 `.utmp/father-production-tests-2.xml` 和 `.utmp/father-production-regression.xml`。实际键盘、画面遮挡与音频输出仍需在编辑器 Game 窗口验收。

---

# 2015 父亲演出实现与交接

2026-12-01。实现基准：main@7c5fb9c。`pr.txt` 描述的桥接接口尚未在这个工作树里出现，用户表示稍后同步队友最新代码。本文件按用户最新需求修正旧交接单中的“门口对话”。

## 已实现的流程

第一段是完整、无父亲对话的独立演出：主角定位到书桌并保持朝上待机 → 等待 → 父亲在门口出现 → 向内走 → 停留 → 返回出现点 → 消失 → 解锁。不会自动触发第二段。主角的放歌目前用剧情文字和可选音乐表示，没有新增未提供的专用放歌动作帧。

第二段由指定父亲对话正常完成后请求：最后一句“那我就扔了”关闭 → 隐藏固定 NPC，用同位置的演出父亲代替 → 沿路径离开 → 演出父亲消失 → 塑料袋音效 → 音效结束 → “外面响起了收拾塑料袋的声音”旁白 → 正常翻完旁白 → 解锁。Esc 不跳过演出旁白。

父亲移动使用已有 `AC_father` 的 MoveX / MoveY / Speed，不新增或修改已有动画。第二段结束后固定 NPC 保持隐藏；正式地图重进后的显隐需要剧情系统按完成 Flag 恢复。

## 新增文件范围

所有 Unity 修改都在 `Assets/Cutscenes2015/`：

- Runtime/FatherCutsceneActor2D.cs：沿路径移动、方向动画、脚底 Y 排序、显隐。
- Runtime/Father2015Cutscene.cs：两类独立演出、参数、正常完成与中止通知、旁白等待。
- Runtime/CutsceneInputLease.cs：当前未同步桥接版本的兼容锁，保存并恢复原启用状态，停住玩家物理。
- Runtime/Father2015CutscenePreview.cs：独立预览场景控制，1 播放第一段，2 打开测试父亲对话后接第二段。
- Editor/Father2015AssetBuilder.cs：生成缺失的两个独立 Prefab 和预览 Scene，不覆盖已有资源。
- Editor/Father2015CutsceneTests.cs：独立流程、锁定、中止与阶段保护验证。
- Editor/Father2015ChineseInspector.cs：中文参数面板，按演出类型分别显示配置；父亲运动组件也提供中文面板。
- Prefabs/PF_2015_PlayerRoomVisit.prefab、PF_2015_ParentsRoomDeparture.prefab：演出父亲、路径点、可选音源。
- Scenes/SCN_2015_CutscenePreview.unity：两段独立预览，不加入正式 Build Settings。

没有改 GameFlowController、StoryAutoDialogueTrigger、StoryRooms、正式 Scene、已有 Animator、已有 UI、正式 Flag 写入逻辑，也没有提交或推送。发生冲突的主要可能性是队友同时创建同名新目录；正式接线仍需要统一版本。

## 当前测试入口与场景配置

打开 `Assets/Cutscenes2015/Scenes/SCN_2015_CutscenePreview.unity` 并 Play。按 1 开始第一段；结束后可 WASD 走动，再按 2 开始父亲测试对话，Enter 翻完后接离开演出。第一段不会打开任何父亲对话；第二段等待音效占位后显示旁白，Enter 翻完才恢复。

独立 Prefab 的 Player / DialogueUI / Stationary Father 槽位需要正式接入时绑定。Player / DialogueUI 有运行时查找；Stationary Father 必须绑定实际可交互 NPC 的显示根对象，演出控制器不能挂在这个会被隐藏的根对象下面。

路线坐标是角色根对象的原点（当前人物图片中心），不是脚底。FootSortingPoint 仅用于排序。拖动路径点时，以角色根对象参考位置设置；两个父亲的缩放、原点和 Sorting Layer 必须一致。Prefab 内提供的是预览坐标，正式门口与书桌位置需在对应地图实例里调整。离开路线可增减点以避开家具；路线运动不依靠碰撞寻路。

按用户提供的路线图，父母房间已改成三个路径点：`路径点01_向下转弯` → `路径点02_向左转弯` → `路径点03_向下到出口消失`。父亲从衣柜旁固定站位先向下，沿床下方通道向左，最后向下到左下出口。主角房间则是门口沿同一直线向下到停留点，再向上原路返回；没有额外转弯。截图用于确定方向和相对位置，正式世界坐标在同步最新版地图后再调整。

Inspector 现有中文专用面板，并按演出类型仅显示本段的配置。参数标签、分组、提示、路径节点名称及创建菜单已改为中文；C# 字段名、Event ID、Prefab文件名保持原值，避免破坏引用或接线。行走速度在展开“演出父亲”对象后调整。原 `FootSortingPoint` 对象现显示为“脚底排序参考点”。

`allowWithout2015Stage` 只在预览 Scene 的实例开启，正式 Prefab 默认关闭。正式场景只能 HomePast2015 播放。additionalBlockedInputs 可补充新版本的独立 L 键等输入脚本；不能放 DialogueUI、演出控制器或父亲运动组件。

## 时间和音频

| 参数 | 默认值 / 语义 |
| --- | --- |
| beforeAppearance | 3 秒，主角已锁定并在书桌前 |
| afterAppearance | 0 秒，出现后开始走 |
| insideHold | 2 秒，走到内部后停留 |
| beforeDisappearance | 0 秒，返回出现点后消失 |
| walkSpeed | 1.5 世界单位/秒 |
| beforeDeparture | 0 秒，父亲最后一句关闭后开始走 |
| beforeBagSound | 0 秒，消失到音效开始 |
| missingSoundDuration | 1.5 秒，只在塑料袋音效未绑定时占位 |
| beforeNarration | 0 秒，音效播完到旁白 |

Inspector 中文对应：beforeAppearance＝出现前等待；afterAppearance＝出现后等待；insideHold＝到位后停留；beforeDisappearance＝返回门口后等待；beforeDeparture＝对话关闭后等待；beforeBagSound＝消失到音效间隔；missingSoundDuration＝无音效时占位等待；beforeNarration＝音效到旁白间隔。以上时长单位均为秒。

## 同步和合并顺序

队友提交并推送完整逻辑 → 本地先保存当前演出文件及自己的其他改动（单独提交或妥善暂存）→ 拉取队友最新版 → 在最新版上核对实际桥接接口、剧情节点与地图 → 接入两段演出并调整正式位置 → 联调输入锁、Flag、旁白和音频。当前新增演出资源还未提交；工作树另有 `SCN_L01_LivingRoom.unity` 的本地修改，本轮没有改动它，拉取前需要一并保留。

所有等待、路径和速度均可 Inspector 调整，不需要现在指定最终时长。`plasticBagSound` 绑定后按专用 AudioSource 的实际播放结束等待，不按固定占位时间。两个 AudioClip 槽位当前留空，未生成假音效。

可选 listeningMusic 仅第一段使用，当前空槽不操作任何背景音乐；以后绑定到独立 musicSource 时该演出结束或中止会停止它。正式背景音乐的继续/停止/恢复策略应接队友新版 GameAudioController，不要同时由剧情侧和本组件重复开歌。

## 给剧情队友的关键约定

1. **第一段不再有父亲门口对话。** 原 `father_enter_2015 → EVT_FatherAtDoor_2015 → father_leave_playerroom_2015` 应改成一次完整请求 `father_visit_playerroom_2015`。只注册这一完整事件，不再用两个旧事件重复播同一段父亲。剧情系统在整段成功结束后写 `father_2015_left_room` 等约定的结果；不要在出现/到位时就视为完成。
2. 第一段开始入口仍由剧情负责：主角的放歌相关文本正常关闭、符合 2015 条件后请求，演出锁必须从书桌等待阶段就开始，不能到父亲出现才锁。是否还写 `music_2015_started`、`music_2015_intro_completed` 及写入时机，请在新版链中统一，不由演出重复写。
3. **第二段必须拆开 EVT_FatherClothes_03。** 入口文本只保留到“那我就扔了”，正常结束后请求 `father_leave_clothes_2015`。本组件目前包含离开 + 音效 + 旁白整个流程，最终 Completed 才表示可写 `father_clothes_2015_completed`。桥接现有“完成后再播放旁白”的配置应关闭，以免旁白出现两遍。若要旁白全部由剧情组件负责，可以改成“父亲离开与音效结束通知”加“剧情旁白完成回调”，但锁必须跨越整个链，不能先 ReportEventCompleted 解锁。
4. 第一段结束，玩家自己去家长房间；父亲在家长房间固定位置可交互。该地图的正常 NPC 不受第一段的演出父亲显隐影响。第二段完成后，重进房间按 `father_clothes_2015_completed` 保持父亲隐藏。存档实现仍由剧情系统统一。
5. 本组件 `TryPlay(Action onFinished = null)` 返回是否接受请求；完成回调只在旁白正常结束后触发。`Completed` / `Aborted` 都传对应 Event ID，Inspector 同样可接 onCompleted / onAborted。中止恢复玩家和 NPC，不发送成功，不写 Flag。
6. 新版桥接的 **60 秒超时需要复核**：第二段包括玩家阅读旁白，阅读时长不能硬性算作动画超时。需要暂停/延长该阶段看门狗，或在进入旁白后切换为“等对话正常结束”的状态。超时/取消必须有失败通知，不能当成功写完成 Flag。现 PR 没有公开取消接口，合入后还要审查实际实现。
7. 当前兼容锁通过停用输入组件、关玩家物理模拟避免移动、普通交互、F 背包和自动出口；Enter 由本组件专门推进演出旁白。新版桥接本身已锁输入，因此接入时需核对它的恢复策略和 additionalBlockedInputs。程序主动调用 Open / TryTransition 的统一入口保护仍由新版核心锁负责，本组件不修改这些核心公共 API。

桥接成功请求的接法（示例，必须在新版代码同步后核对并实现）：

```csharp
// RegisterHandler only; do not also subscribe OnEventRequested to play.
void HandleVisit(string id)
{
    bool accepted = visit.TryPlay(() => bridge.ReportEventCompleted(id));
    // If !accepted, report an explicit failure/cancellation through the agreed
    // bridge failure API. Never report successful completion for a rejected request.
}
bridge.RegisterHandler(Father2015Cutscene.VisitEventId, HandleVisit);
// Parents room analogous, with ClothesEventId. Unregister on scene unload;
// if the bridge times out/aborts, also call the corresponding controller.Abort().
```

不要把 RegisterHandler 和 onCompleted 都接 ReportEventCompleted，否则重复通知。所有 Flag 的最终写入仍由剧情侧负责。

## 验证记录

已使用本机 Unity 2022.3.62f3c1 在仓库 `.utmp/CutsceneValidation` 的独立工程中以 `-batchmode -nographics` 编译运行；源码来自当前工程的 Scripts 和新增 Cutscenes2015，使用现有父亲 Animator、角色图片及 TMP 资源。两个 Prefab、Scene 由 Unity API 生成，复制回本项目时映射新脚本 GUID 到本项目 .meta，保留已存在资源的 GUID。

自动流程测试 `Father2015CutsceneTests.IndependentSequences_LockUntilNarration_AndRestoreOnAbort`：**1 passed / 0 failed**，运行约 11.65 秒。验证第一段出现前等待、父亲显隐、无对话、期间锁定、成功仅通知一次、结束后可操作且不会自动启动第二段；第二段父亲对话正常关闭才启动、离开后等音效占位再打开旁白、旁白结束前不解锁；禁用控制器中止时恢复物理与输入、不发送成功、原先禁用的移动组件不会被错误启用、正式实例要求 2015 阶段。

路线和中文面板更新后，使用本项目的最新演出文件、Prefab和Scene再次编译与测试：**1 passed / 0 failed**，约 11.96 秒。新增验证了父亲实际先向下、再向左、最后向下离开，没有向上或向右走。此轮同样不代替正式地图的视觉验收。

测试过程修复了测试工具跨播放模式域重载丢失闭包的问题，并改用适合 EditMode 测试工具的逐帧等待。独立场景生成器也修复了批处理初始未命名场景无法添加场景的问题。首次失败和中间测试工具失败不作为通过记录。

此次为无图形运行，没有验证真实键盘/鼠标操作、场景视觉遮挡、实际音频硬件输出或正式故事链。正式剧情入口未接入；正式地图走位、正式塑料袋音效和 BGM 尚待新版接口与素材同步后联调。兼容输入锁与新版桥接锁的叠加行为也需在合入后验证。
