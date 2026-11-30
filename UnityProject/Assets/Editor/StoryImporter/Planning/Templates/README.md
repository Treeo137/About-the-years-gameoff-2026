# 分阶段模板使用说明

这些模板只预填当前项目已经确认存在的 Scene Asset Path，`interactions` 为空，
不会自行生成或清空任何正式剧情数据。

文件与 StoryStage 的对应关系：

- `01_initial.json`：HomePresentInitial
- `02_2015.json`：HomePast2015
- `03_first_return_present.json`：HomePresentAfter2015
- `04_dorm_2016_12_31.json`：DormFuture
- `05_second_return_present.json`：HomePresentAfterDorm
- `06_2014.json`：HomePast2014
- `07_final_stage.json`：HomePresentAfter2014 与 Ending 所涉及的 Home/Ending 场景

Story Importer JSON 没有独立的顶层 stage 字段。剧情阶段只在
StoryPickup2D 的 `visibleStages` 与 `pickupStages` 中表达；普通对话的阶段显隐
目前没有通用运行时组件。因此文件名用于策划拆分批次，不会被导入器读取。

填写时只把已确认的交互记录加入对应 Scene 的 `interactions`。不要用空字符串
猜测 Object ID；正式导入记录至少需要已经确认的 Object ID 或完整 Hierarchy
Path，并建议两者同时提供。

`old_photo_acceptance.json` 是当前唯一可直接用于小范围验收的记录。建议先选择
Dialogues + Pickups 范围运行 Preview，再在干净 Git 状态下执行一次并检查 diff。
