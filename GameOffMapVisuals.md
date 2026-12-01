# 年份地图效果（2026-12-02更新）

本次按要求只修改，没有运行测试或启动 Unity 验证。

- 正式 GameRoot 的 Main Camera 清屏底色改为不透明黑色；旧客厅恢复场景底色同步改为黑色。
- 正式 Main Camera 新增 `MapYearVisuals`，使用 Built-in `OnRenderImage` 和 `Assets/Resources/MapYearComposite.shader`。效果作用于地图、家具和人物，Overlay 背包／对话／转场 UI 保持原色。
- 四个2016当下阶段的正式客厅，改按完整原始480×270画布的尺寸、Pivot和PPU定位效果图，不使用透明像素裁切后的渲染边界。相机统一处理 World 和 Foreground 绘制后的画面，阳台门、阳台栏杆和家具拆分图全部包含在内；不把效果插在背景和栏杆之间。
- 2016最新默认顺序：effect1线性加深 → effect2覆盖（金黄色阳光）→ effect3覆盖。用户最新提供的参考图阳光亮于底图，第二层继续用线性加深只会压暗，无法获得参考图方向，因此以2026-12-02的图片要求为准改为覆盖。`Sunlight Blend` 可切回原线性加深规则。
- 线性加深公式 `max(0, 底图 + 图层 - 1)`；覆盖按底图颜色是否低于0.5分段计算。各层使用图片原始Alpha控制强度。项目使用 Linear Color Space，混合时先转换为显示RGB，再转换回 Linear，保持常见绘图软件的混合语义。Shader明确区分相机RenderTexture UV与世界画布UV，处理平台纹理上下方向。
- 三张图片保留原文件，导入设置改为 Point、无压缩、无MipMap，维持像素边缘。
- `HomePast2015` 的全部家庭地图：移除正弦扭曲。默认2×2原始像素块（混合强度0.6）、每通道32级色阶、4.5%像素出现RGB噪点（强度0.18），轻微冷粉梦境色调0.04、泛白0.055。噪点固定在原画布像素上，不闪烁；所有坐标保持直线，没有波纹弯曲。
- `HomePast2014` 的全部家庭地图：默认暖黄0.65，通过RGB通道染色压低蓝色、略增红色；饱和度1.02、对比度1.08、单色胶片颗粒0.012、暗角0.06。移除原先混合平坦黄色的提亮方式，避免黑位发灰和对比度降低。
- 切地图或恢复存档后按当前剧情阶段自动选择效果。宿舍、标题、结局不添加过去年份滤镜。相机地图外的黑色区域和原画面纯黑位置保持黑色。

## 调整位置

打开 `Assets/_Game/Prefabs/System/PF_System_GameRoot.prefab`，选择 `Main Camera`，在 `Map Year Visuals` 组件调整：

- 2016：`Sunlight Blend` 默认覆盖，可切回线性加深。
- 2015：`Pixelation Amount` 为0关闭像素块效果；`Pixel Block Size` 为1使用原像素尺寸。`Color Levels` 越小，色阶越粗。`Color Noise Density` 控制噪点数量，`Color Noise Amount` 控制彩色噪点强度；设为0关闭噪点。`Dream Tint Amount` 和 `White Amount` 分别控制梦境色调和泛白。
- 2014：`Warm Amount` 控制黄度；`Contrast 2014` 为1使用原对比，默认1.08略提高对比。`Saturation 2014` 为1保持原饱和度；`Film Grain 2014` 和 `Vignette 2014` 为0关闭颗粒和暗角。

本轮仅修改和静态查看资源／代码，没有启动Unity、编译Shader或运行测试；没有宣称游戏画面已与参考图逐像素一致。

动画一新增“消失到对话间隔（秒）”，默认1秒，位于 `PF_2015_PlayerRoomVisit` 的中文面板。原先父亲返回门口、尚未消失前的1秒等待继续保留；新增等待发生在消失之后，等待期间仍锁定输入。

动画二 `PF_2015_ParentsRoomDeparture` 中演出父亲的行走速度由1.5改为1.8（提高20%）。正式场景没有该速度的实例覆盖，会继承新值；固定站位父亲的速度无需修改。
