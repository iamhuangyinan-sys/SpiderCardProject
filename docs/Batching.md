# 渲染资源合批指南

[项目指令](../AGENTS.md)要求每次新增、替换、移动或接入资源时，先用 [render-batching](../.agents/skills/render-batching/SKILL.md) 分类。即使只改一张图、只换预制体引用，或在运行时生成图形，也要核对实际渲染路径。纯音频、存档、非显示数据等分类后即可结束。配表新增图标、牌面或特效引用仍需检查对应资源。

## 1. 改动前确定同屏对象

列出本次改动的资源和使用位置，按能同时显示的一组对象处理。沿预制体、配表、`Resources.Load`、`ResManager` 或运行时代码找到最终的 Image、RawImage、SpriteRenderer、材质和 Shader。同一张图若兼作 Sprite 和完整纹理，两条路径都要验证。

选择会显示新资源的场景，记录分辨率、平台、同屏数量、画面、Draw Calls 和 SetPass。可复用[牌桌与牌组样本](TableStudy.md#复测-drawcall)。改动涉及地图、商店等其他界面时，在对应界面取样。新功能没有旧画面时，比较显示一个和多个同类对象时增加的绘制次数。

## 2. 选择接入方式

| 资源用途 | 接入位置 | 重点检查 |
| --- | --- | --- |
| 普通 UI 图片、通用图标、同屏精灵 | [静态 Sprite Atlas V2](../Assets/ArtRes/Atlases) | 实际采样页、共享材质、九宫格、遮罩与透明顺序 |
| 商店、奖励、列表中的动态小牌 | [CardModule](../Assets/Scripts/UI/GamePlay/Module/CardModule.cs) 和 [CardPrintTile](../Assets/Scripts/UI/GamePlay/Module/CardPrintTile.cs) | 共用图集页，按格设置 `RawImage.uvRect`，回收后释放格子 |
| 场上牌、列槽、暂存槽 | [TablePresentation](../Assets/Scripts/GamePlay/Card/View/Table/TablePresentation.cs) 和 [CardSurfaceBatch](../Assets/Scripts/GamePlay/Card/View/Table/CardSurfaceBatch.cs) | 复用纹理数组和实例参数，实测遮挡次序 |
| 新技能牌心、印章、提示图、地图节点 | [牌面切片约定](TableStudy.md#按配表替换插画和印章) 和 [LevelResManager](../Assets/Scripts/GamePlay/Level/LevelResManager.cs) | 保留命名切片、格号和查表入口，避免二次打包改变采样坐标 |
| 其他重复网格、粒子、特效 | 按同屏同材质分组，复用已有绘制入口 | 区分网格、纹理、Pass、关键字和混合方式，检查动画峰值和透明排序 |
| 字体与文本 | 复用同字体资产和材质预设 | 查看 TMP 字形图集分页、回退字体、描边等材质切换，保留多语言字形 |
| 全屏背景、光照遮罩、查找表、独立采样纹理 | 根据材质采样和加载需求决定是否独立 | 记录原因，比较新增批次与纹理占用，避免小图带入大页 |

### 静态图集的收录范围

当前四张图集随包构建，均关闭旋转和紧密打包。下表路径相对项目根目录。**目录项会收录其中符合条件的新 Sprite，逐项加入的图片不会带入同目录的其他图片。**

| 图集 | 目录项 | 逐项加入 | 当前设置 |
| --- | --- | --- | --- |
| [CommonUI](../Assets/ArtRes/Atlases/CommonUI.spriteatlasv2) | `Assets/ArtRes/Common/` | `Assets/ArtRes/Icon/` 的 ArrowIcon、BuildIcon、CopyIcon、LevelIcon、SettingIcon，以及 `Assets/ArtRes/Img/Cards/` 的 cardShadow、cardGlow | 最大 1024，双线性，无 mip，间距 4 |
| [CardSymbols](../Assets/ArtRes/Atlases/CardSymbols.spriteatlasv2) | `Assets/Resources/GamePlay/Card/Rank/` 和 `Suit/` 两个同级目录 | 无 | 最大 1024，三线性，有 mip，间距 8 |
| [BuildCards](../Assets/ArtRes/Atlases/BuildCards.spriteatlasv2) | `Assets/Resources/GamePlay/CardBuild/Illustrated/` | 无 | 最大 4096，三线性，有 mip，间距 8 |
| [RelicBuff](../Assets/ArtRes/Atlases/RelicBuff.spriteatlasv2) | `Assets/Resources/GamePlay/Relic/` 和 `Assets/Resources/GamePlay/Buff/` | 遗物与 Buff 共用的数字角标 `Assets/ArtRes/Img/Buttons/BuffCount.png` | 最大 2048，三线性，有 mip，间距 8 |

1. **先检查 UV。** 标准 Image 可以使用图集子区域。[SoftButton](../Assets/ArtRes/Img/Buttons/SoftButton.shader) 依赖以 0.5 为中心的坐标和偏移采样，[StudySurface](../Assets/Resources/GamePlay/Card/Table/StudySurface.shader) 的精灵路径依赖完整 UV。保留相应按钮图、牌底和槽位的独立采样。不要把整个 `Icon/`、`Card/Bg/` 或 `Card/Table/` 直接加入图集。需要完整 UV 的新图应放在自动收录目录外，或先实现并验证局部坐标和边缘采样。
2. **选复用组。** 优先合并同屏出现、过滤方式和色彩空间相容的资源。核对 Sprite 类型、切片、边框、像素密度、透明边缘和压缩。替换时保持现有 GUID 与引用。新增 `Icon/` 下的普通控件图标，确认适用后将该图片单独加入 CommonUI。新增类别牌放进 Illustrated 后验证目录收录即可。
3. **保存和读回。** 通过 Unity 编辑器维护图集的 Objects for Packing。CLI 操作已有图集时用 `SpriteAtlasAsset.Load` 读取，增量添加后 `Save` 并重新导入，保留其他收录项和平台设置。移动图片时复查旧组和新组，避免重复绑定。若现有页不合适，根据同屏用途新建分组并更新上表。
4. **保留加载约定。** CardSymbols 的 Rank 和 Suit 有同名的 `none`、`random`，继续按完整资源路径加载。[TablePainter](../Assets/Scripts/GamePlay/Card/View/Table/TablePainter.cs) 还会读取原始 Texture2D。新增图集或扩页时记录实际尺寸、格式和页数，检查构建报告中 Resources 原图与图集并存的占用。

### 动态绘制与排序

- **本关已用的遗物**仍采样 RelicBuff 图集。顶栏由 [RelicResManager](../Assets/Scripts/GamePlay/Relic/RelicResManager.cs) 共享一份 [SpentRelic](../Assets/Resources/GamePlay/SpentRelic.shader) 灰度材质，避免另存灰色图片。彩色和灰色材质需要分开提交，复测时比较使用前、用完和过关恢复后的静止帧。详情、阴影和点击沿用原路径。

- **UI 合批**需要同页图片共用兼容的材质和裁剪状态。先检查 Canvas 边界、重叠控件、Mask、RectMask2D 和材质实例。保持点击、悬停、裁剪及显示顺序。每页可容纳 15 张小牌。主菜单交互牌需要独立光照，单牌详情需要高清纹理，两者沿用独立路径。滚动、重绑、关闭和返回时检查串图、残影和资源释放。
- **场上新牌面**尽量接入现有印刷层。位置、色调、光照等差异通过实例参数传递，保留 [CardBatch](../Assets/Resources/GamePlay/Card/Table/CardBatch.mat) 的 GPU Instancing 开关。印刷层和屏幕显示分别计数，避免为每张普通牌额外创建常驻材质或 RenderTexture。新增会与纸牌穿插的独立渲染器时，检查 `BreakAt` 分界和实际 `sortingOrder`，让上层牌继续通过 SpriteRenderer 排序。保留不支持纹理数组、复制或实例化时的回退。
- **特效与重复对象**使用相同网格、材质且顺序允许时，评估实例化。纸牌毒泡和火星沿用 `TablePainter.EdgeParticles` 的批量顶点提交，保持透明叠画顺序。新增多次绘制时说明差异来自纹理、混合、遮罩还是必须穿插的层级。制作特效、修改预制体和场景实例覆盖按 [Unity CLI 规则](../AGENTS.md) 让编辑器保存并读回。

## 3. 验证与交付

在项目根目录运行 `unity status --project-path (Get-Location).Path`。编辑器已连接且处于 Edit Mode 时，用 [CheckAtlases.cs](Batching/CheckAtlases.cs) 按当前构建平台临时打包检查。脚本不改图集配置。其他连接状态按[框架指南](Framework.md#使用-unity-cli-修改预制体)处理。

```powershell
# 查看随包构建的 V2 图集、精灵数、实际页数、尺寸和格式
unity command --project-path (Get-Location).Path --result-only script run --file docs/Batching/CheckAtlases.cs --entry CheckAtlases.Run

# 将示例中的图集名和图片路径换成本次改动的资源，每张预期图集单独运行
unity command --project-path (Get-Location).Path --result-only script run --file docs/Batching/CheckAtlases.cs --entry CheckAtlases.Run --args '["CommonUI",["Assets/ArtRes/Common/btn.png","Assets/ArtRes/Icon/SettingIcon.png"]]'

# 主菜单 AboutIcon 使用 PlaqueIcon 材质。用 - 检查它没有误入随包构建的 V2 图集
unity command --project-path (Get-Location).Path --result-only script run --file docs/Batching/CheckAtlases.cs --entry CheckAtlases.Run --args '["-",["Assets/ArtRes/Icon/AboutIcon.png"]]'
```

汇总命令只列出已有图集。**新增静态精灵时要带路径核对**，脚本会按源图检查所有切片是否只匹配指定图集。没有 Sprite、漏收、错组、重复匹配或独立精灵被误收都会报错。普通 Texture2D、动态图集和实例批次直接在使用场景验证。对于配表资源，再按原路径实际加载并检查切片名。

在实际使用场景中完成以下检查。

- 用 Game 视图确认正常态与交互态。UI 检查缩放、滚动裁剪和弹窗返回。牌桌检查翻牌、整串拖过发牌堆、落牌、回弹和属性动画。只检查本次影响的场景。
- 用 Frame Debugger 看相邻绘制的材质、纹理页和排序，或用 Profiler、UnityStats 对照同一条件下的 Draw Calls、SetPass 和实例数。静止帧与动画峰值分开记录。排查随对象数量增长的新增提交，需要保留时写明原因。涉及实例化变体或平台纹理设置时，再核对目标平台构建结果。
- 核对资源、`.meta`、图集和引用的差异。若缺少 Unity 连接或测试环境，明确列出未验证内容和原因，不将导入成功当作实测合批成功。

**交付记录示例**　牌组列表小牌走 CardPrintTile。1920 × 1080 首屏含预留行共 28 张，纹理由 28 张降为 2 张，面板新增 DrawCall 从 47 降为 34。详情保留独立高清纹理，返回列表后无串图。完整样本与复测命令见[牌桌文档](TableStudy.md#复测-drawcall)。这些读数仅用于同条件对照。
