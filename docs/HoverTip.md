# 通用悬停提示

SpiderCard 的描述 Tip、悬停 Tip 和悬停标题共用 [HoverTipHelper](../Assets/Scripts/Helper/HoverTipHelper.cs)。业务控件提供内容和对齐目标，由 [HoverTipPanel](../Assets/Scripts/UI/Main/HoverTipPanel.cs) 在 UI 顶层显示、排版和定位。用于操作结果或错误反馈、短暂显示后自动消失的消息走 [TipHelper](../Assets/Scripts/Helper/TipHelper.cs)。

## 选用入口

| 需求 | 接入方式 | 现有示例 |
| --- | --- | --- |
| 固定的多语言标题或正文 | 使用现有 `LocalizedHoverTip` 组件，配置 `Title Id`、`Content Id` 和首选方向 | [MainTopPanel 预制体](../Assets/Resources/Prefab/UI/Main/MainTopPanel.prefab) |
| 随当前对象、关卡或数值变化的一条提示 | 在宿主现有悬停入口调用 `HoverTipHelper.Show(owner, title, content, target, preferred, extraGap, relatedCardIds)` | [LevelBtnModule](../Assets/Scripts/UI/GamePlay/Module/LevelBtnModule.cs)、[BuffItem](../Assets/Scripts/UI/GamePlay/Item/BuffItem.cs) |
| 已使用 `IconInfoModule` 的动态信息图标 | 调用该模组的 `SetTip(title, content)`，由模组接管悬停 | [IconInfoModule](../Assets/Scripts/UI/Main/Module/IconInfoModule.cs) |
| 多条描述、标题行图标或关联纸牌预览 | 用 `HoverTipData` 组织描述列表，再调用 `HoverTipHelper.Show(owner, tips, target, preferred, extraGap, relatedCardIds)` | [CardModule](../Assets/Scripts/UI/GamePlay/Module/CardModule.cs)、[CardTipHelper](../Assets/Scripts/GamePlay/Card/Helper/CardTipHelper.cs) |

[LocalizedHoverTip](../Assets/Scripts/Language/LocalizedHoverTip.cs) 在已有 `UIFeedbackController` 时使用 `HoverChanged`，其余情况使用指针进入和离开事件。普通图片或文字通过可接收射线的控件区域触发。这个组件会收起不可交互按钮的提示。若锁定状态仍应可看详情，沿用业务模组自己的悬停入口，例如关卡按钮。

## 内容与显示位置

- **标题**传给 `title` 或 `HoverTipData.Title`，显示在通用提示框的标题行。**正文**传给 `content` 或 `HoverTipData.Content`，可用换行分隔多行。两个字段可各自留空。只需要标题时留空正文。
- `HoverTipData.Icon` 是提示标题行左侧的可选图标，`IconColor` 可覆盖其颜色，`IconScale` 可相对预制体缩放图标，保留原有布局占位。每个有效条目渲染为一个描述框，标题、正文和图标全空的条目会被跳过。
- `relatedCardIds` 接收纸牌**预设 ID**，在提示旁展示关联纸牌。它随有效提示一起展示，重复 ID 和无法解析的 ID 会被跳过。
- 关联牌通过 `CardHelper.TryGetPreview` 保留预设中的随机槽位。印刷牌面读取 `CardFace.DisplayRanks` 和 `DisplaySuits`，每个随机点数或花色按配置顺序显示问号。空列表仍显示无点数或无花色的印记，预览不会抽取实际数值。
- 提示文案通过 `LanguageHelper.Get` 读取多语言键，有数值参数时用其格式化重载。需要改文案时从 `Config/Excel/LanguageConfig.xlsx` 修改并用项目工具导出。业务配表可存放对应的多语言键。
- 纸面提示使用表里的术语金色，保持常规字重。标题沿用标题样式。与深色详情共用文案时只在深色入口提亮，示例见[多语言文案与术语](LanguageConfig.md)。

地图是一个现成示例。关卡按钮使用纯图标。普通和教学节点只显示战斗正文，内容包括列数、牌包、目标、发牌和奖励等。精英和 Boss 把 `LevelTypeConfig.Name` 对应的名称放在标题，商店、加牌和未知把名称放在正文。

## 动态接入和生命周期

把调用放在宿主已有的悬停进入逻辑中。下面以商店关为例，用按钮当前显示的图标作为对齐目标，名称传入正文。

```csharp
var target = button.image.rectTransform;
var content = LanguageHelper.Get(levelTypeConfig.Name);
HoverTipHelper.Show(this, null, content, target, E_TipDirection.Up);
```

- 同一个宿主使用同一个 `owner`，业务模组通常传 `this`。离开、禁用、回收或池化换绑时，按现有生命周期调用 `HoverTipHelper.Hide(this)`。旧宿主延迟收到离开事件时，只有当前持有者的提示能被关闭。
- `target` 传实际显示的图标、牌面或控件的 `RectTransform`。例如关卡模组的根容器尺寸为零，提示对齐到实际按钮图标。面板每帧跟随目标的缩放、滚动和位置变化。
- `preferred` 支持上、下、左、右。首选方向空间不足时，面板尝试其他方向并进行屏幕边界处理。`extraGap` 是在通用间距上追加的 Canvas 单位距离。提示框本身会让指针事件穿过。

## 业务控件和预制体的改动范围

接到新增或调整悬停描述的需求时，先找宿主已有的悬停入口，再调整传给通用 HoverTip 的参数或多语言数据。禁止为了展示悬停信息在业务预制体里自行增加常驻文字、标题节点、独立提示面板或第二套悬停逻辑。明确要求为现有控件接入固定悬停且缺少入口时，可以在目标上绑定已有的 `LocalizedHoverTip`，范围限于这次接入。

在业务预制体上绑定 `LocalizedHoverTip` 或调整共享的 [HoverTipPanel 预制体](../Assets/Resources/Prefab/UI/Main/HoverTipPanel.prefab) 时，都通过 [Unity CLI](Framework.md#使用-unity-cli-修改预制体) 保存。仅在用户明确要求改变通用提示样式或布局时修改共享预制体和相关条目。验收时检查进入和离开、只显示标题或正文、多语言、可选和锁定状态，以及列表复用或面板关闭后的收起行为。
