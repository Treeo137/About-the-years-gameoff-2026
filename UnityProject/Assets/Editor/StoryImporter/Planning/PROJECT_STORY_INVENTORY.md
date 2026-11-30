# 正式剧情实装项目清单

扫描基准：`f54a4c6`。本清单来自 Scene YAML、脚本、ItemData 和图片 Meta 的
只读扫描，未打开或修改 Unity 场景。

## 场景与剧情阶段

| 场景 | Asset Path | 已确认适用阶段 |
|---|---|---|
| SCN_L01_Bathroom | Assets/SCN_L01_Bathroom.unity | 所有 Home 阶段：0、1、2、4、5、7 |
| SCN_L01_Corridor | Assets/SCN_L01_Corridor.unity | 所有 Home 阶段：0、1、2、4、5、7 |
| SCN_L01_LivingRoom | Assets/SCN_L01_LivingRoom.unity | 所有 Home 阶段：0、1、2、4、5、7；GameRoot 所在场景 |
| SCN_L01_ParentRoom | Assets/SCN_L01_ParentRoom.unity | 所有 Home 阶段：0、1、2、4、5、7 |
| SCN_L01_PlayerRoom | Assets/SCN_L01_PlayerRoom.unity | 所有 Home 阶段：0、1、2、4、5、7 |
| SCN_L01_StorageRoom | Assets/SCN_L01_StorageRoom.unity | 所有 Home 阶段：0、1、2、4、5、7 |
| SCN_L01_Study | Assets/SCN_L01_Study.unity | 所有 Home 阶段：0、1、2、4、5、7 |
| SCN_L02_Dorm | Assets/SCN_L02_Dorm.unity | DormFuture（3） |
| SCN_Ending | Assets/SCN_Ending.unity | Ending（6） |
| SampleScene | Assets/Scenes/SampleScene.unity | 未接入剧情流程 |

同一 Home Scene 会被多个 StoryStage 复用；场景本身并不等价于唯一剧情阶段。

## 已有交互对象

| Scene | Active | Hierarchy Path | Object ID | 组件 | 当前配置 |
|---|---:|---|---|---|---|
| LivingRoom | 是 | Father | 空 | Interactable2D + DialogueWorldInteractable2D | 有逐句对话；无选项；完成 Flag 为空 |
| LivingRoom | 是 | INT_LivingRoom_Photo | livingroom_old_photo | Interactable2D + StoryPickup2D | 有两句调查；无选项；AfterInspectionDialogue；old_photo；完成 Flag `old_photo_collected` |
| LivingRoom | 否 | `Father `（尾随空格） | 空 | Interactable2D | 禁用的旧对象；有旧对话配置，不应作为正式导入目标 |
| LivingRoom | 否 | `OldPhoto `（尾随空格） | 空 | Interactable2D | 禁用的旧对象；有旧对话配置，不应作为正式导入目标 |

其余正式场景当前没有扫描到 Interactable2D、StoryPickup2D、
DialogueWorldInteractable2D 或 TestPickup2D。

## 物品美术对应表

每个文件当前都是单 Sprite，Sprite 名称等于文件名（不含扩展名）。

| 后缀 | 地图 Sprite | 背包 icon | 状态 |
|---|---|---|---|
| bear | Assets/Art/Items/item_bear.png (`item_bear`) | Assets/Art/Items/icon_bear.png (`icon_bear`) | 完整 |
| bookmark | Assets/Art/Items/item_bookmark.png | Assets/Art/Items/icon_bookmark.png | 完整 |
| bottle | Assets/Art/Items/item_bottle.png | 缺失 | 缺 icon |
| callendar | Assets/Art/Items/item_callendar.png | 缺失 | 缺 icon；文件名实际拼写为 `callendar` |
| comic | Assets/Art/Items/item_comic.png | Assets/Art/Items/icon_comic.png | 完整 |
| diary | Assets/Art/Items/item_diary.png | Assets/Art/Items/icon_diary.png | 完整 |
| file | Assets/Art/Items/item_file.png | Assets/Art/Items/icon_file.png | 完整 |
| key | Assets/Art/Items/item_key.png | Assets/Art/Items/icon_key.png | 完整 |
| newspaper | Assets/Art/Items/item_newspaper.png | Assets/Art/Items/icon_newspaper.png | 完整 |
| photo | Assets/Art/Items/item_photo.png | 缺失 | 缺 icon |

额外资源 `Assets/Art/Items/grass.png` 不符合 item_/icon_ 配对规则。

## 人物头像、表情与 CG

已确认头像目录：`Assets/Art/Characters/Protraits/`（目录名实际拼写）。

- character_idle
- character_sad
- character_smile
- father_idle
- father_in_your_eye
- father_smile
- mother_idle

以上均为独立单 Sprite PNG。项目未发现正式 CG 图片目录或带 CG 命名的图片；
仅有 TextMesh Pro shader 的 `.cginc`，不属于剧情 CG。

角色行走/站立图位于 `Assets/Art/Characters/Father/` 与
`Assets/Art/Characters/Player/`，不应当作对话头像自动绑定。

## ItemData 清单

| Item ID | 名称 | 类型 | Asset Path | Icon | 年历信物 | 日期 |
|---|---|---|---|---|---:|---|
| flowers | 花束 | Item | Assets/Items/CFG_Item_Flowers.asset | 未配置 | 否 | 默认 2001-01-01 |
| old_photo | 旧照片 | Relic | Assets/Items/CFG_Item_OldPhoto.asset | 未配置/内建空引用 | 是 | 2001-03-05 |

未发现重复 ID、空 ID 或重复 ItemData 资产。两个 ItemData 均尚未绑定新导入的
`Assets/Art/Items/icon_*` 图标；花束也没有 `item_flowers`/`icon_flowers` 资源。

## StoryStage

| 值 | 枚举 | 规划阶段 |
|---:|---|---|
| 0 | HomePresentInitial | 初始阶段 |
| 1 | HomePast2015 | 2015 年 |
| 2 | HomePresentAfter2015 | 第一次返回当前年份 |
| 3 | DormFuture | 2016-12-31 宿舍 |
| 4 | HomePresentAfterDorm | 第二次返回当前年份 |
| 5 | HomePast2014 | 2014 年 |
| 6 | Ending | 结局场景 |
| 7 | HomePresentAfter2014 | 2014 返回后、进入结局前 |

## 当前 Flag

- `old_photo_collected`：由正式旧照片 StoryPickup2D 成功入包后设置。
- GameFlow `_initialFlags`：空。
- 三条 CalendarTravelRule `requiredFlag`：全部空。
- 四条 StoryExitRule `requiredFlag`：全部空。
- TaskManager `tasks`：空。
- TravelValidationCoordinator `stageConfigurations`：空。

当前没有其他已序列化的正式 Flag。代码动态设置的未来 Flag 无法从现状推断。

## 三条年历穿越规则

1. HomePresentInitial → 2015-09-01 → HomePast2015，目标
   SCN_L01_LivingRoom / FromTimeTravel。
2. HomePresentAfter2015 → 2016-12-31 → DormFuture，目标
   SCN_L02_Dorm / FromTimeTravel。
3. HomePresentAfterDorm → 2014-04-05 → HomePast2014，目标
   SCN_L01_LivingRoom / FromTimeTravel。

三条规则目前都引用 `CFG_Item_OldPhoto`，且 requiredFlag 为空。

## 四条离场规则

1. HomeOutside：HomePast2015 → HomePresentAfter2015，返回客厅
   FromHomeOutside。
2. DormOutside：DormFuture → HomePresentAfterDorm，返回客厅 FromDorm。
3. HomeOutside：HomePast2014 → HomePresentAfter2014，返回客厅
   FromPast2014。
4. HomeOutside：HomePresentAfter2014 → Ending，进入 SCN_Ending / Ending。

## TaskManager 支持字段

- taskId
- stage
- title
- content
- requiredFlags
- completionFlags

注意：`AllFlagsSatisfied()` 对 null 或空数组返回 false，因此任务若没有至少一个
requiredFlag，当前实现不会显示；completionFlags 为空则表示不会自动完成。

## 普通调查完成 Flag 与阶段显隐

`DialogueWorldInteractable2D` 已支持：只有正常完成整段对话才执行
`GameFlowController.SetFlag(_completedFlag, true)`；Esc 不会触发。当前 Father 的
`_completedFlag` 为空，因此不会产出 Flag。

普通非拾取调查没有通用 StoryStage/Flag 显隐组件。现有
`FatherNpcVisibility` 只在 Start 时硬编码检查 HomePast2014 并隐藏 Father，不能
供策划通过 Inspector 配置，也不会响应同场景内后续状态变化。

最小后续方案：

1. 扩展 Story Importer 数据模型，允许写入同物体
   `DialogueWorldInteractable2D._completedFlag`。
2. 如正式剧情要求普通调查按阶段/Flag 显隐，新增一个小型、Inspector 驱动并订阅
   `OnWorldContextChanged`/`OnFlagChanged` 的通用可见性组件；不要继续添加人物或
   年份硬编码。
