# 第一批剧情资源收尾报告

日期：2026-12-01

分支：`feature/final-integration`

## 实际完成

- 读取并局部高清核对《关卡策划(6)》的一页大型思维导图。
- 对照《故事剧情文案版》与现有剧情资源，录入第三次探索中能够确认的正式文字。
- 新增 7 个第三次探索对象、2 个正式 ItemData、6 个 2014 占位对象。
- 将八个房间根对象保存并连接为独立 Prefab。
- 保留合并前全部 66 个 Object ID，以及用户新增的阳台绿植选择数据。
- Unity 批处理导入与编译成功。

## 新增第三次探索对象

| Hierarchy | Object ID | Stage | Required Flag | Completed Flag | 状态 |
| --- | --- | --- | --- | --- | --- |
| `Story_Study/Present_AfterDorm/INT_TraditionalBooks_BeforeNewspaper_AfterDorm` | `study_traditional_books_before_newspaper_after_dorm` | `HomePresentAfterDorm` | 空 | `traditional_books_before_newspaper_after_dorm_inspected` | 已录入；待补反向条件 |
| `Story_Study/Present_AfterDorm/INT_TraditionalBooks_AfterNewspaper_AfterDorm` | `study_traditional_books_after_newspaper_after_dorm` | `HomePresentAfterDorm` | `old_newspaper_collected` | `traditional_books_after_newspaper_after_dorm_inspected` | 已录入 |
| `Story_LivingRoom/Present_AfterDorm/PICKUP_Folder_AfterDorm` | `livingroom_folder_after_dorm` | `HomePresentAfterDorm` | 空 | `folder_collected` | 已录入，调查后拾取 |
| `Story_ParentsRoom/Present_AfterDorm/PICKUP_OldNewspaper_AfterDorm` | `parentsroom_old_newspaper_after_dorm` | `HomePresentAfterDorm` | 空 | `old_newspaper_collected` | 已录入，调查后拾取 |
| `Story_LivingRoom/Present_AfterDorm/INT_WorldMap_AfterDorm` | `livingroom_world_map_after_dorm` | `HomePresentAfterDorm` | 空 | `world_map_after_dorm_inspected` | 已录入 |
| `Story_PlayerRoom/Present_AfterDorm/INT_Bear_AfterDorm` | `playerroom_bear_after_dorm` | `HomePresentAfterDorm` | 空 | `bear_after_dorm_inspected` | 已录入调查；拾取关系待确认 |
| `Story_Corridor/Present_AfterDorm/EVT_Travel2014_AfterDorm` | `corridor_travel_2014_after_dorm` | `HomePresentAfterDorm` | 空 | `travel_2014_prompt_pending` | 结构占位，Collider 禁用 |

`INT_Bear_AfterDorm` 没有创建第二个小熊物品，也没有改变 `CFG_Item_PinkBear` 和未来宿舍拾取对象。策划中的“获得小熊”需先确认是同一物品的时序展示、重复取得，还是仅叙事描述。

`EVT_Travel2014_AfterDorm` 没有配置最终年历答案。策划图中存在日期和旧玩偶线索，但任务明确标记其关系尚未确认，因此只保留事件结构。

## 新增 ItemData

| 资源 | itemId | GUID | 图标 | 年历答案 |
| --- | --- | --- | --- | --- |
| `Assets/Items/CFG_Item_OldNewspaper.asset` | `old_newspaper` | `9d6819f08ec8e9946b6c8e85ba0299bf` | 空，待提供 | 未配置 |
| `Assets/Items/CFG_Item_Folder.asset` | `folder` | `23c810c53f5ed8345a95f65076df8d6a` | 空，待提供 | 未配置 |

没有修改任何已有 ItemData 或 GUID。两项世界显示 Sprite 与后续详情图也尚未提供。

## 2014 占位对象

| Hierarchy | Object ID | Completed Flag |
| --- | --- | --- |
| `Story_PlayerRoom/Past_2014/INT_StudyPlan_2014` | `playerroom_study_plan_2014` | `study_plan_2014_inspected` |
| `Story_ParentsRoom/Past_2014/INT_MotherStorageBox_2014` | `parentsroom_mother_storage_box_2014` | `mother_storage_box_2014_inspected` |
| `Story_Study/Past_2014/INT_MedicalBills_2014` | `study_medical_bills_2014` | `medical_bills_2014_inspected` |
| `Story_Study/Past_2014/INT_PrepareDocuments_2014` | `study_prepare_documents_2014` | `documents_2014_prepared` |
| `Story_LivingRoom/Past_2014/INT_Cooking_2014` | `livingroom_cooking_2014` | `cooking_2014_completed` |
| `Story_Corridor/Past_2014/EVT_LeaveForMedicine_2014` | `corridor_leave_for_medicine_2014` | `past_2014_complete` |

统一状态：`HomePast2014`、Required Flag 为空、Dialogue Lines/Entries/Choices 均为 0、Dialogue UI 为 None、Npc Facing 为 None、Sprite 为空、Collider 禁用。它们是待填文案的结构占位，不代表正式剧情已经可玩。

## 房间 Prefab

| Prefab | 交互对象数 |
| --- | ---: |
| `Assets/Prefabs/StoryRooms/PF_Story_PlayerRoom.prefab` | 16 |
| `Assets/Prefabs/StoryRooms/PF_Story_ParentsRoom.prefab` | 14 |
| `Assets/Prefabs/StoryRooms/PF_Story_LivingRoom.prefab` | 19 |
| `Assets/Prefabs/StoryRooms/PF_Story_Bathroom.prefab` | 3 |
| `Assets/Prefabs/StoryRooms/PF_Story_Corridor.prefab` | 5 |
| `Assets/Prefabs/StoryRooms/PF_Story_StorageRoom.prefab` | 5 |
| `Assets/Prefabs/StoryRooms/PF_Story_Study.prefab` | 8 |
| `Assets/Prefabs/StoryRooms/PF_Story_Dorm.prefab` | 9 |

合计 79 个 Object ID，79 个均唯一。静态扫描未发现 `m_Script: {fileID: 0}`。

工作场景中的八个房间根对象现为上述 Prefab 的连接实例。后续补充 2014 文案时，推荐打开对应房间 Prefab 直接编辑；若从工作场景实例编辑，完成后必须 Apply 到 Prefab。不要同时独立修改场景实例和 Prefab 资产。

## 结尾核对

以下对象均保留：

- `EVT_EndingNarration`
- `EVT_ImportantItemsReview`
- `EVT_FinalExit`

旧“画册”引用仍存在于：

- `Assets/StoryWorkspace/Data/STORY_PRODUCTION_DIALOGUE.json` 的 `livingroom_important_items_review`。
- `Assets/Prefabs/StoryRooms/PF_Story_LivingRoom.prefab` 的 `EVT_ImportantItemsReview` 对话数据。

正式回顾清单应在后续文案确认时改为母亲照片、日记、钥匙、漫画书、书签、粉色小熊、文件夹、旧报纸。本轮没有自行改写结尾对白。

## 保留验证

- 原有 66 个 Object ID 全部保留。
- 新增 13 个 Object ID，无重复。
- 用户新增的 `INT_Plant_AfterDorm` 仍有 2 个选项及各自 Follow Up Line：浇水后的治愈反馈和水已浇多的反馈。
- 原药壶、结婚照和绿植对象均保留。
- 未修改正式地图 Scene、共享 UI Prefab、运行时代码、Build Settings、背包容量和字体备份。

## 待开发与待确认

- 传统文化书籍查阅前对象需要 Forbidden Flag 或等效反向条件。
- 选项控制拾取、选项写 Flag、自动事件串联、NPC 行为、音效和任务系统联动。
- 第三次探索的小熊与未来宿舍粉色小熊的关系。
- 2014 穿越的最终信物和日期答案。
- `EVT_Travel2014_AfterDorm` 的正式提示文字与触发条件。
- 六个 2014 占位对象的正式对白、顺序和 Required Flag。
- 结尾八件物品回顾对白及背包重复阅读接口。
- 旧报纸、文件夹的世界 Sprite、背包图标和详情图。
- 正式地图实例化房间剧情 Prefab 后的坐标、Collider 和外部引用绑定。

## 验证结果

- Unity 2022.3.62f3c1 批处理导入成功，退出码 0。
- 脚本编译成功，日志未出现 C# 编译错误。
- 工作场景与八个房间 Prefab 已保存。
- 未执行 Play Mode，因此调查、拾取、Flag 写入、背包容量和场景接入仍属于待运行验证。

## 用户接手位置

剧情文案下一步从六个 `Past_2014` 占位对象开始。正式地图组装时从 `Assets/Prefabs/StoryRooms/` 选择对应房间 Prefab，不要从工作场景复制出第二套长期维护的数据。完成正式 2014 文案后，再确认小熊关系、年历答案和结尾物品回顾。
