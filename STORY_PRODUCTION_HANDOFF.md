# Story Production Handoff

## 当前状态

- 工作分支：`feature/story-implementation`
- 基准提交：`7db88fa`
- 工作场景：`Assets/StoryWorkspace/Scenes/WORK_StoryProduction.unity`
- 正式文字来源：`D:\桌面\Github Game Off\故事剧情文案版.docx`
- 流程参考《关卡策划(4).pdf》：未在 `D:\桌面\Github Game Off` 及其子目录找到，待补充。
- 本轮只修改 StoryWorkspace 剧情数据与独立 Editor 批量工具，不修改正式地图、共享 UI、共享 Prefab 或运行时代码。

## 已确认保留的用户录入

工作场景中已存在并保留以下对象，本轮批量工具会按对象名和 Object ID 跳过，不覆盖：

- `Story_PlayerRoom/Past_2015/INT_Desk_2015`
- `Story_PlayerRoom/Past_2015/INT_Homework_2015`
- `Story_PlayerRoom/Past_2015/INT_MotherLetter_2015`
- `Story_PlayerRoom/Past_2015/INT_WallCalendar_2015`
- `Story_PlayerRoom/Past_2015/INT_Suitcase_2015`
- `Story_PlayerRoom/Past_2015/EVT_FatherAtDoor_2015`
- `Story_PlayerRoom/Past_2015/EVT_MusicStarted_2015`
- `Story_PlayerRoom/Past_2015/EVT_ResumeHomework_2015`
- `Story_PlayerRoom/Past_2015/EVT_ReplayMusic_2015`
- `Story_PlayerRoom/Past_2015/EVT_FatherCalling_2015`
- `Story_PlayerRoom/Past_2015/INT_PackHomework_2015`
- `Story_ParentsRoom/Past_2015/INT_MotherClothes_2015`
- `Story_ParentsRoom/Past_2015/EVT_FatherClothes_01`
- `Story_ParentsRoom/Past_2015/EVT_FatherClothes_02`
- `Story_ParentsRoom/Past_2015/EVT_FatherClothes_03`
- `INT_Fridge_2015`、`INT_Medicine_2015`、`INT_DeathCertificate_2015`、`INT_Sink _2015`
- 2016 初始阶段已有书架草稿、衣柜前后状态、抽屉、钥匙、母亲照片、家庭合照和日记对象。

其中已确认：

- `INT_MotherClothes_2015` 完成 Flag：`mother_clothes_2015_inspected`
- `INT_PackHomework_2015` Required Flag：`mother_clothes_2015_inspected`
- `INT_PackHomework_2015` 完成 Flag：`homework_2015_packed`

## 本轮批量数据

### 已录入对象完整清单

| Hierarchy | Object ID | Stage | Required Flag | Completed Flag |
|---|---|---|---|---|
| `Story_LivingRoom/Past_2015/INT_BlackTrashBag_2015` | `livingroom_black_trash_bag_2015` | `HomePast2015` | `homework_2015_packed` | `black_trash_bag_2015_inspected` |
| `Story_StorageRoom/Past_2015/EVT_FatherPacking_2015` | `storageroom_father_packing_2015` | `HomePast2015` | `black_trash_bag_2015_inspected` | `father_packing_2015_seen` |
| `Story_Corridor/Past_2015/EVT_LeaveHome_2015` | `corridor_leave_home_2015` | `HomePast2015` | `black_trash_bag_2015_inspected` | `past_2015_complete` |
| `Story_ParentsRoom/Present_After2015/INT_Wardrobe_After2015` | `parentsroom_wardrobe_after_2015` | `HomePresentAfter2015` | — | `wardrobe_after_2015_inspected` |
| `Story_PlayerRoom/Present_After2015/INT_Desk_After2015` | `playerroom_desk_after_2015` | `HomePresentAfter2015` | — | `desk_after_2015_inspected` |
| `Story_StorageRoom/Present_After2015/INT_StorageBooks_After2015` | `storageroom_books_after_2015` | `HomePresentAfter2015` | — | `storage_books_after_2015_inspected` |
| `Story_StorageRoom/Present_After2015/EVT_LeaveStorage_After2015` | `storageroom_leave_after_2015` | `HomePresentAfter2015` | `storage_books_after_2015_inspected` | `leave_storage_after_2015_seen` |
| `Story_Bathroom/Present_After2015/INT_Sink_After2015` | `bathroom_sink_after_2015` | `HomePresentAfter2015` | `leave_storage_after_2015_seen` | `sink_after_2015_used` |
| `Story_LivingRoom/Present_After2015/EVT_EnterBalcony_After2015` | `livingroom_enter_balcony_after_2015` | `HomePresentAfter2015` | `sink_after_2015_used` | `balcony_prompt_after_2015_seen` |
| `Story_LivingRoom/Present_After2015/INT_Plant_After2015` | `livingroom_plant_after_2015` | `HomePresentAfter2015` | `balcony_prompt_after_2015_seen` | `plant_after_2015_inspected` |
| `Story_LivingRoom/Present_After2015/INT_WorldMap_After2015` | `livingroom_world_map_after_2015` | `HomePresentAfter2015` | — | `world_map_after_2015_inspected` |
| `Story_Study/Present_After2015/INT_StudyBookshelf_After2015` | `study_bookshelf_after_2015` | `HomePresentAfter2015` | — | `study_bookshelf_after_2015_inspected` |
| `Story_Study/Present_After2015/PICKUP_MangaBook_After2015` | `study_manga_book_after_2015` | `HomePresentAfter2015` | `study_bookshelf_after_2015_inspected` | `manga_book_collected` |
| `Story_Study/Present_After2015/PICKUP_Bookmark_After2015` | `study_bookmark_after_2015` | `HomePresentAfter2015` | `manga_book_collected` | `bookmark_collected` |
| `Story_PlayerRoom/Present_After2015/INT_GiftBox_After2015` | `playerroom_gift_box_after_2015` | `HomePresentAfter2015` | `bookmark_collected` | `gift_box_after_2015_inspected` |
| `Story_Corridor/Present_After2015/EVT_TravelDorm_After2015` | `corridor_travel_dorm_after_2015` | `HomePresentAfter2015` | `gift_box_after_2015_inspected` | `dorm_travel_ready` |
| `Story_Dorm/Dorm_Future/INT_DormDesk` | `dorm_future_desk` | `DormFuture` | — | `dorm_desk_inspected` |
| `Story_Dorm/Dorm_Future/INT_DormFeltBoard` | `dorm_future_felt_board` | `DormFuture` | — | `dorm_felt_board_inspected` |
| `Story_Dorm/Dorm_Future/INT_DormCalendar` | `dorm_future_calendar` | `DormFuture` | — | `dorm_calendar_inspected` |
| `Story_Dorm/Dorm_Future/INT_DormWardrobe` | `dorm_future_wardrobe` | `DormFuture` | — | `dorm_wardrobe_inspected` |
| `Story_Dorm/Dorm_Future/PICKUP_PinkBear` | `dorm_future_pink_bear` | `DormFuture` | — | `pink_bear_collected` |
| `Story_Dorm/Dorm_Future/INT_DormBookshelf` | `dorm_future_bookshelf` | `DormFuture` | — | `dorm_bookshelf_inspected` |
| `Story_Dorm/Dorm_Future/EVT_DormPhoneCall` | `dorm_future_phone_call` | `DormFuture` | `pink_bear_collected` | `dorm_phone_call_complete` |
| `Story_Dorm/Dorm_Future/INT_DormDoorClock` | `dorm_future_door_clock` | `DormFuture` | `dorm_phone_call_complete` | `dorm_clock_inspected` |
| `Story_Dorm/Dorm_Future/EVT_ReturnPresent_Dorm` | `dorm_future_return_present` | `DormFuture` | `dorm_clock_inspected` | `dorm_future_complete` |
| `Story_LivingRoom/Past_2014/EVT_FamilyTalk_2014_Part1` | `livingroom_family_talk_2014_part1` | `HomePast2014` | — | `family_talk_2014_part1_complete` |
| `Story_LivingRoom/Past_2014/EVT_FamilyTalk_2014_Part2` | `livingroom_family_talk_2014_part2` | `HomePast2014` | `family_talk_2014_part1_complete` | `family_talk_2014_part2_complete` |
| `Story_LivingRoom/Past_2014/INT_FamilyConversation_2014` | `livingroom_family_conversation_2014` | `HomePast2014` | `family_talk_2014_part2_complete` | `family_conversation_2014_inspected` |
| `Story_LivingRoom/Past_2014/INT_KitchenMedicine_2014` | `livingroom_kitchen_medicine_2014` | `HomePast2014` | `family_conversation_2014_inspected` | `medicine_fire_2014_adjusted` |
| `Story_Study/Past_2014/INT_MedicalReport_2014` | `study_medical_report_2014` | `HomePast2014` | `medicine_fire_2014_adjusted` | `medical_report_2014_read` |
| `Story_LivingRoom/Past_2014/INT_CalendarRecord_2014` | `livingroom_calendar_record_2014` | `HomePast2014` | `medical_report_2014_read` | `calendar_2014_recorded` |
| `Story_LivingRoom/Ending/EVT_EndingNarration` | `livingroom_ending_narration` | `Ending` | — | `ending_narration_complete` |
| `Story_LivingRoom/Ending/EVT_ImportantItemsReview` | `livingroom_important_items_review` | `Ending` | `ending_narration_complete` | `important_items_review_prompted` |
| `Story_Corridor/Ending/EVT_FinalExit` | `corridor_final_exit` | `Ending` | `important_items_review_prompted` | `final_exit_ready` |

### 第一批 2015 收尾

| Hierarchy 路径 | Object ID | Stage | Required Flag | Completed Flag |
| --- | --- | --- | --- | --- |
| `Story_LivingRoom/Past_2015/INT_BlackTrashBag_2015` | `livingroom_black_trash_bag_2015` | `HomePast2015` | `homework_2015_packed` | `black_trash_bag_2015_inspected` |
| `Story_StorageRoom/Past_2015/EVT_FatherPacking_2015` | `storageroom_father_packing_2015` | `HomePast2015` | `black_trash_bag_2015_inspected` | `father_packing_2015_seen` |
| `Story_Corridor/Past_2015/EVT_LeaveHome_2015` | `corridor_leave_home_2015` | `HomePast2015` | `black_trash_bag_2015_inspected` | `past_2015_complete` |

### 第二批 2016 第二次探索

已录入衣柜、主角书桌、杂物间书籍、离开杂物间、洗手间、阳台提示、盆栽、世界地图、书房书架、漫画书、书签、收纳箱及宿舍穿越提示。

新增物品：

- `manga_book` -> `Assets/Items/CFG_Item_MangaBook.asset`
- `bookmark` -> `Assets/Items/CFG_Item_Bookmark.asset`

漫画书和书签当前没有可绑定的正式背包图标。书签不擅自配置年历日期或 `isCalendarRelic`。

### 第三批 未来宿舍

已录入书桌、毛毡板、日历、衣柜、粉色小熊、书架、父亲电话、门口时钟及返回现在提示。

新增物品：

- `pink_bear` -> `Assets/Items/CFG_Item_PinkBear.asset`

父亲电话使用现有 `father_idle.png`。项目中没有确认可用于时年的对话头像，因此时年行保持 Portrait 为空。

### 第四批 2016 第三次探索

尚未录入。正式文档明确写明“解密设置未完成”，除父母结婚照外其他条目只有物体名称或没有正文，不擅自创作。

### 第五批 2014 父亲视角

已录入：

- 家庭对话第一段及三选项。
- 家庭对话第二段及三选项。
- 靠近母女的调查文本。
- 厨房煎药。
- 医疗报告单全文。
- 日历记录。

角色对白使用现有 `mother_idle.png` 与 `father_idle.png`。连续分支按两个独立 EVT 对象拆分，通过 `family_talk_2014_part1_complete` 串联。

### 第六批 最终探索与结局

已录入结尾旁白、重要物品回顾提示和最终出门事件。画册及文件夹只有结尾物品名称，没有完整获取正文和资源，未创建 ItemData。

## 新增和修改文件

- `Assets/Editor/StoryProduction/StoryProductionBatchImporter.cs`
- `Assets/StoryWorkspace/Data/STORY_PRODUCTION_OBJECTS.json`
- `Assets/StoryWorkspace/Data/STORY_PRODUCTION_DIALOGUE.json`
- `STORY_PRODUCTION_HANDOFF.md`
- Unity 导入后由 Unity 自动生成的对应 `.meta`
- 已更新 `Assets/StoryWorkspace/Scenes/WORK_StoryProduction.unity`
- 已新增三项 ItemData 及 Meta

## 批量工具行为

- 禁止在 Play Mode 中执行。
- 只允许当前活动场景为 `WORK_StoryProduction.unity`。
- 只实例化 `PF_Investigation`、`PF_DirectPickup`、`PF_InspectionPickup`。
- 对已有对象名或已有 Object ID 直接跳过，不覆盖用户录入。
- EVT 对象创建后禁用 BoxCollider2D，等待后续自动叙事运行逻辑。
- 先创建缺失对象，再调用现有 StoryImporter 导入正式数据。
- 使用 Undo 注册新对象，并在完成后保存工作场景和新增 ItemData。

菜单：

- `Tools/Story Production/Validate Batch`
- `Tools/Story Production/Apply Batch`

## 待开发

- 特定选项决定拾取或不拾取。
- 特定选项写入 Flag。
- Forbidden Flag 和反向条件。
- 同一家具在 Flag 前后的自动内容替换。
- 自动叙事事件触发及串联。
- 任务栏联动。
- 音乐、音效和 NPC 行为。
- 正式离场和场景切换。
- 背包重复阅读和详情图。
- 年历解锁、信物答案及日期验证。
- 2014 特殊选项选择后消失。

## 待确认

- 《关卡策划(4).pdf》的实际位置。
- 2016 第三次探索未完成的谜题正文。
- 画册、文件夹的获取剧情和 ItemData 配置。
- 漫画书、书签、粉色小熊的正式图标和详情图。
- 时年正式对话头像资源。
- 2015 返回现在、宿舍返回现在、最终出门的正式转场接入方式。
- 2014 两轮特殊选项的最终运行语义。
- 八格背包最终物品组合：旧照片、日记、钥匙、漫画书、书签、粉色小熊已占六格；画册和文件夹加入后正好八格，其他可拾取物需复核容量。

## 验证状态

### 实际导入结果

- 2026-12-01 已在 `WORK_StoryProduction.unity` 执行完整 Validate 与 Apply。
- Unity Console 最终为 35 条信息、0 警告、0 错误。
- StoryImporter 日志：`Scenes: 1, Objects: 34, Create Assets: 3, Update Assets: 0`。
- 已保存工作场景；Unity 标题栏无未保存星号。
- 已创建漫画书、书签和粉色小熊三项 ItemData 及 Meta。
- 现有 2016 初始探索与 2015 已录入对象仍存在；批量工具未更新任何已有 ItemData。

### 已完成静态检查

- 工作场景的房间和八个阶段根对象存在。
- 三个交互 Prefab 路径存在。
- 现有 StoryImporter 支持 Dialogue Entries、Follow Up Lines、ItemData 和 StoryPickup2D。
- 新增 Object ID 在本批次内唯一。
- 34 个对象计划与 34 条 StoryImporter interaction 一一对应，Hierarchy 路径完全一致。
- 三项新增 ItemData 的 `itemId` 唯一。
- 正式文案未为缺失谜题扩写内容。
- 34/34 对象名及 Object ID 已写入场景。
- 31/31 普通调查与 EVT 的 Dialogue Entries 数量、StoryStage、Required Flag、Completed Flag 与结构化数据一致。
- 3/3 拾取对象的 visibleStages、pickupStages、ItemData 引用及 Completed Flag 已写入。
- 父亲头像在新增数据中引用 9 次，母亲头像引用 5 次；时年和旁白按约定不绑定头像。
- 新增 ItemData 的 `itemId`、名称、描述、类别及 `isCalendarRelic = false` 已核对。

### 尚未验证

- Play Mode 行为。
- 正式地图接入。

## 用户接手点

如本轮批量 Apply 成功，下一项应从 `Story_ParentsRoom/Present_AfterDorm` 的 2016 第三次探索开始；先补充正式谜题文案，再创建对象。不要从 2015 母亲衣物或收拾作业重新开始。

## 最终整合记录（2026-12-01）

- 剧情成果恢复点：`feature/story-implementation`，提交 `8d07f2c9c9c563a3a8b9787ffe2bfb82ad99c123`。
- 最终整合分支：`feature/final-integration`。
- A 版来源：`origin/feature/title-ending-room-updates`，提交 `1e71e9ed0a9a5d2041bd8ced5b50f84e940c4b35`。
- 合并提交：`684c547`。
- 合并前重新读取已保存的 `WORK_StoryProduction.unity`：共有 66 个交互 Object ID，66 个均唯一，无重复。
- 已保留新增的 `Present_AfterDorm` 对象：`INT_MedicinePot_AfterDorm`、`INT_Plant_AfterDorm`、`INT_WeddingPhoto_AfterDorm`。
- 七项 ItemData 的 Meta GUID 合并前后保持不变；漫画书、书签、粉色小熊等剧情物品完整保留。
- 唯一 Git 冲突为 `Assets/UI/CutePixel_2.asset`。整合分支暂时保留剧情侧字体版本；A 版和剧情侧版本均备份在 `MergeBackups/20261201_final_integration/`，后续需在 Unity 内重建包含双方字形的字体资产。
- A 的标题场景、结尾 CG、正式客厅和书房地图修改均已接入；本地未跟踪的 `Assets/Art/CG/` 未被删除或覆盖。
- Unity 2022.3.62f3c1 批处理完成资源刷新和脚本编译，日志未出现 C# 编译错误，正常以返回码 0 退出。
- 初始背包旧照片、年历测试答案、空阶段配置、标题入口未接线、结尾条件及重复 CG 引用属于已知待配置项，本次合并未修改。
- 详细冲突、资源核对和后续事项见仓库根目录 `MERGE_INTEGRATION_REPORT.md`。

## 第一批剧情资源收尾（2026-12-01）

- 以《关卡策划(6)》为第三次探索文字依据，新增 7 个 `HomePresentAfterDorm` 对象；原有药壶、结婚照、阳台绿植及其两项浇水选择均完整保留。
- 新增 6 个 `HomePast2014` 占位对象，全部无对白、无头像、无 Required Flag，并禁用 Collider，不能作为正式可玩剧情使用。
- 新增 `CFG_Item_OldNewspaper` 与 `CFG_Item_Folder`；图标暂为空，未设置年历信物和日期。
- 工作场景由 66 个唯一 Object ID 增至 79 个，仍无重复。
- 八个房间根对象已分别保存并连接到 `Assets/Prefabs/StoryRooms/` 下的独立 Prefab。后续剧情数据以房间 Prefab 为主资源，在工作场景的连接实例上修改后应 Apply 回对应 Prefab，避免维护两份分叉数据。
- 第三次探索的小熊只录入调查文字，未创建第二个 ItemData，也未改变未来宿舍的粉色小熊拾取逻辑。策划中的“获得小熊”待明确两者关系后再配置。
- `EVT_Travel2014_AfterDorm` 只建立禁用 Collider 的结构占位，没有写入未确认的最终日期、信物答案或新对白。
- 传统文化书籍“查阅旧报纸前”的对象仍需要后续 Forbidden Flag/反向条件，防止获得旧报纸后与“查阅后”对象同时可用。
- 结尾回顾的旧数据仍写有“画册”，位置包括 `STORY_PRODUCTION_DIALOGUE.json` 及 `PF_Story_LivingRoom.prefab` 中的 `EVT_ImportantItemsReview`；本轮按要求只记录，未改写结尾对白。
- Unity 2022.3.62f3c1 批处理导入、Prefab 保存和脚本编译正常完成，返回码 0；未执行 Play Mode 运行验收。
- 完整对象、GUID、房间统计及待办见 `STORY_RESOURCE_FINALIZATION_REPORT.md`。
