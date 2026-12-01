# UIManager 对话弹出问题修复记录

日期：2026-12-01。基准：main@7c5fb9c，包含修复前已保存的本地修改。

## 修复前备份

备份位置：`C:\My_Data\存\GameOff_unity备份\12.1\UI修复前_20261201_174234`。

已复制 UnityProject 下的 Assets、Packages、ProjectSettings、UserSettings，另保存 .git、根目录文档、Git HEAD、状态及本地变更补丁。703 个 Unity 文件经过 SHA256 对比，清单保存在备份的 SHA256_manifest.json。Library、Temp、Logs 属于可再生成数据，未复制。

备份按磁盘上已保存文件制作。所有本轮修复均在备份完成后进行。

## 确认的原因与修复

1. **交互扫描为 Nothing。** 正式 GameRoot 的 PlayerInteractor2D.interactionLayers 为 0，OverlapCircleAll 无法找到任何目标。Prefab 改为 Default 层；代码为旧版本的 Nothing 配置添加回退，只从扫描结果中选取 WorldInteractable2D，不绕过剧情条件。
2. **面板和文字来自不同对象。** DialogueUI 显示 DialoguePanel_recovery，但 SpeakerText / ContentText 仍绑定在已禁用的 DialoguePanel_origin 中。现在改为恢复面板下的同名文字，头像也绑定同一面板内的正确位置，并关闭重复的恢复头像对象。保留原字体和剧情内容。
3. **恢复面板坐标在可视范围之外。** 修正为逻辑画面底部居中，304×54、底部间隔10、缩放1。UiContentRoot 使用320×180中心锚点，FixedAspectViewport 负责按窗口大小缩放；Canvas 保持 Constant Pixel Size，避免与画面适配重复缩放。FixedAspectViewport 同时显式设置中心锚点，避免伸展锚点与 sizeDelta 叠加造成偏移。
4. **同一个 Enter 既打开又翻页。** PlayerInteractor2D 和 PlayerMovement2D 的 Update 顺序可能让新打开的一页对话立即完成。DialogueUI 记录打开帧，该帧忽略 NextLine；下一帧起正常翻页。正常关闭回调和 Esc 取消的区别保持原语义。
5. **失效或禁用的 UI 引用。** 增加 DialogueUI.ResolveActive，交互、移动和剧情调查可重新寻找可用 UI，优先选择跨场景保留的实例。缺少必要 UI 引用时输出明确配置错误，避免空引用后遗留假打开状态。

扫描目标距离改用触发碰撞体的最近点，避免家具原点远离实际交互边缘时选错附近目标。

## 文件范围

- Assets/Scripts/DialogueUI.cs：打开帧保护、可用UI解析、配置检查。
- Assets/Scripts/PlayerInteractor2D.cs：检测层回退、UI解析、目标距离。
- Assets/Scripts/PlayerMovement2D.cs：使用可用对话UI处理移动锁和翻页。
- Assets/Scripts/DialogueWorldInteractable2D.cs：UI解析，已有对话打开时避免抢占。
- Assets/Scripts/FixedAspectViewport.cs：明确逻辑画面根节点的中心锚点。
- Assets/_Game/Prefabs/System/PF_System_GameRoot.prefab：交互层、正文与头像引用、面板位置与逻辑画面尺寸。
- Assets/Tests/Editor/DialogueRuntimeRegressionTests.cs：正式Prefab、真实客厅场景的回归测试。
- Assets/Cutscenes2015/Editor/Father2015CutsceneTests.cs：测试在对话出现后的下一帧再翻页，适配打开帧保护。

SCN_L01_LivingRoom.unity 在修复前已有本地修改，本轮文件哈希与备份一致；保留了之前对NPC引用及初始剧情阶段的修改。没有修改字体资源或 PackageCache。

## 验证结果

使用本机 Unity 2022.3.62f3c1，在独立 .utmp/CutsceneValidation 工程中运行当前源码与正式资源。修复前分别复现了“扫描不到目标”和“单页对话在打开帧立即关闭”。

最终测试：**3 passed / 0 failed**，约11.84秒。

- 正式 GameRoot Prefab：旧 Nothing 配置回退、附近目标检测、正文属于可见面板、面板位于屏幕内、打开帧不翻页、多页翻页、取消不提交完成、正常结束回调、选项完成、禁用UI引用恢复。
- 当前已保存的客厅 Scene：`INT_WallPhoto / parentsroom_wallphoto_initial` 的实际调查能打开中文正文，面板和正文启用，面板边界处于屏幕内。
- 两段父亲演出：第一段无对话，第二段的最后一句正常关闭后离开，等待音效占位和旁白完成后解锁，中止恢复与阶段检查仍通过。

640×480 测试窗口下，对话面板范围为 (16,80) 到 (624,188)，位于画面内。最后一轮日志未出现 MissingReferenceException、NullReferenceException 或 C# 编译错误。

此验证为无图形批处理运行，检查了对象启用、文字、UI边界和流程；实际画面、输入与音频仍应在 Unity Play 中查看。独立演出预览场景使用默认字体时仍有中文缺字警告，这与正式 UIManager 使用的 CutePixel 字体资源分开，未据此改动正式字体。

## 本地使用与队友合并

Unity 编译完成后，退出现有 Play 模式，再从当前客厅重新 Play。靠近可调查对象按 Enter，第一下应显示第一页，下一次 Enter 再翻页，Esc 取消普通对话。

本轮修改涉及此前 PR 提到、但尚未同步的 PlayerInteractor2D 等文件。队友推送后，需要逐项合并，保留 Nothing 回退、打开帧保护、正确面板引用和逻辑画面锚点，再接她的剧情桥接与输入锁。本轮没有提交或推送。
