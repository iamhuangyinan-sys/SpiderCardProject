# UI 交互效果

项目的 UI 悬停缩放已统一迁移到这套系统，旧缩放组件及其元数据已删除。运行时脚本位于 `Assets/Scripts/UI/Common/Feedback/`。

## 创建交互控件

等待 Unity 编译完成后，在 Hierarchy 中选中 Canvas 或 UI 容器，再打开 **GameObject → UI**。

| 菜单项 | 新对象 | Inspector 配置 |
| --- | --- | --- |
| Feedback Button | `btn_Feedback` | 配置 `On Click`，可在「可选效果」里增加缩放等效果，默认挂载 `UISoundEffect` |
| Feedback DropDown | `drp_Feedback` | 在 `UIFeedbackDropDown` 中配置 `Options`、`Value` 和 `On Value Changed`。保留 `Template` 内的 `UIFeedbackDropDownOption` 以播放选项音效 |
| Feedback Toggle | `tog_Feedback` | 在 `UIFeedbackToggle` 中配置 `Is On`、`Group` 和 `On Value Changed` |

三个菜单项共用放置和撤销逻辑。选中 UI 容器时在其下创建，否则放到 Canvas 下，缺少 Canvas 时自动创建。场景缺少 EventSystem 时会一起创建，预制体编辑模式下跳过这一步。创建后会选中新控件，一次 Undo 可撤销本次创建。

下拉框和勾选框分别从 `Assets/ArtRes/Prefab/UI/DropDown.prefab` 和 `Assets/ArtRes/Prefab/UI/Toggle.prefab` 复制，继承模板、外观和已绑定的音频。菜单生成的是独立对象。需要保存为新预制体或修改源预制体时，通过 [Unity CLI](Framework.md#使用-unity-cli-修改预制体) 写入资产。UIBinder 按 `btn_`、`drp_` 和 `tog_` 绑定为 `Button`、`TMP_Dropdown` 和 `Toggle`。

## 快速试用按钮效果

1. 创建 Feedback Button，在 `UIFeedbackButton` 的「可选效果」里勾选所需效果。勾选后自动挂载组件，需要 Target 的效果会尝试绑定标准层级。
2. 进入 Play，测试悬停、按下和禁用状态。在根节点的 `UIFeedbackController` 上可以打开「需要提醒 / 呼吸」。退出 Play 后，可用 `Attention On Start` 设置默认提醒状态。
3. 修改各效果组件的状态参数。编辑模式下选中 Controller 可预览普通、悬停、按下、焦点和禁用的最终外观。呼吸预览显示峰值，实际动画在 Play 中查看。停止预览后再调参数。

Controller 只给属于播放场景的对象自动应用运行时状态。编辑器加载的预制体内容保留原材质，避免保存时把金币或宝石的临时材质写回资产。

也可以自行添加 `UIFeedbackButton`，它会通过 RequireComponent 自动添加 Controller。在它的 Inspector 中勾选效果即可自动添加组件。自建层级中，需要 Target 的效果应手动指定 Target，缩放与呼吸要使用不同节点。勾选框反映实际组件是否存在，手动添加的效果也会显示为已勾选。

取消勾选会移除该类型的所有效果组件（包括多个 UIColorEffect）并丢弃其参数，可通过 Undo 撤销。如果只想暂时关闭效果并保留参数，使用效果组件自己的启用开关。增删效果在编辑模式、停止预览后操作；没有选择阴影时，菜单生成的 Shadow 图片保持透明。描边首次勾选时会创建或绑定 OutlineVisual 的 Image，移除效果后保留轮廓节点。Source Image 留空时保持透明，后续自行指定轮廓 Sprite。

## 分工与挂载

所有效果和 Controller 挂在同一个根节点，视觉效果的 Target 指向内部视觉节点。Controller 只收集同节点的效果。

```text
btn_Feedback  [Image 透明点击区域、UIFeedbackButton、Controller、各效果]
└─ ScaleRoot              ← UIScaleEffect
   └─ BreatheRoot         ← UIBreathingEffect
      ├─ Shadow           ← UIShadowEffect；独立 Image
      └─ Surface          ← UIOffsetEffect
         ├─ Background    ← UIColorEffect
         ├─ OutlineVisual ← UIOutlineEffect，独立 Image
         └─ Content       [HorizontalLayoutGroup]
            └─ Label      [TextMeshProUGUI]
```

根节点不做动画，保持布局和点击区域稳定。所有装饰 Graphic 关闭 Raycast Target。图标可添加到 Content 中。

| 组件 | 参数含义 |
| --- | --- |
| UIScaleEffect | 各状态倍率相对于目标初始 localScale；不假设初始缩放一定是 1 |
| UIOffsetEffect | 各状态位移加在目标初始 anchoredPosition 上；目标不要交给 LayoutGroup 直接布局 |
| UIOutlineEffect | 指向独立轮廓 Image；各状态设置 Color、Padding（每侧外扩）和 Offset（偏移）；实际线条粗细由 Sprite 决定 |
| UIShadowEffect | 指向独立 Image；offset 是该阴影的 anchoredPosition，extraSize 加在初始 sizeDelta 上，color 是绝对颜色 |
| UIBreathingEffect | 只有 Attention 为 true 且状态为 Normal 时播放；Min / Max 是相对于初始缩放的倍率，Half Cycle 是半个周期 |
| UIColorEffect | 与 Graphic 初始颜色相乘，白色保留原色；可以挂多个组件，分别调背景、文字和图标 |
| UIRaiseEffect | 悬停/按下时把 Target 容器提到同级最后；同父节点的新项提层前会立即复位上一项；移出且无新项接替时等 Duration 后复位；父节点带 LayoutGroup 时不提层 |
| UISoundEffect | 独立设置悬停音效和按下音效，使用 `SoundManager` 的全局音效音量 |

视觉效果的 Duration / Ease 控制自身状态过渡，时间默认不受 Time.timeScale 影响。呼吸循环使用 InOutSine，周期单独设置。

示例阴影使用内置按钮 Sprite 来展示厚度，不包含模糊。需要柔和阴影时，替换 Shadow 的图片为适合的九宫格软阴影 Sprite。

## 状态与业务调用

Controller 状态优先级：**Disabled → Pressed → Hovered → Focused → Normal**。鼠标是否在按钮内和导航焦点分别记录；按住移出时撤销下压，移回恢复。不可交互包含 Button.interactable 和父 CanvasGroup 的限制。

```csharp
// 普通点击沿用 Button，禁用不再触发内置颜色过渡。
button.onClick.AddListener(OnClick);
button.interactable = canClick;

var feedback = button.GetComponent<UIFeedbackController>();
feedback.SetAttention(needsAttention); // 可点不代表必须呼吸，由业务明确指定。
feedback.HoverChanged += OnHoverChanged;
// 取消订阅要与业务生命周期配对。

// 对象池重新绑定前清除旧业务提醒、输入和视觉。
feedback.ResetFeedback();
```

隐藏对象会停止自身 Tween、还原初始属性并清空瞬时输入，保留 Attention 意图；重新显示时恢复提醒。对象池换数据时请调用 ResetFeedback，然后设置新的 Attention。

面板内容过渡由 `NormalPanel` 的 `Fade Target` 指定 CanvasGroup，不属于按钮 Feedback。需要保持显示的背景放在目标外；开始界面和菜单用 `PanelBackdrop` 独立保存背景。面板退场完成后才停用或销毁，使对象的 OnDisable 复位发生在不可见之后；设置来源的背景保留策略由面板业务处理。

不需要按钮的卡牌格可挂 Controller + 效果，由宿主调用 `SetHovered` / `SetInteractable`。希望零代码响应指针进出时挂 `UIFeedbackHoverInput`。**FeedbackButton、HoverInput、宿主手动驱动三选一**，不要重复输入。

## 交互音效

交互音效来自预制体或场景实例上绑定的 `AudioClip`，空槽静音。新建 Feedback Button 或添加 `UISoundEffect` 时，音频槽留空。通过菜单复制下拉框和 Toggle 时，音频槽沿用源预制体的配置。

| 控件 | 音频槽 | 触发时机 |
| --- | --- | --- |
| `UISoundEffect` | `Hover Clip` | 指针移入可交互控件 |
| `UISoundEffect` | `Press Clip` | 按钮按下或键盘、手柄确认 |
| `UIFeedbackDropDown` | `Soft Press Clip` / `Press Clip` | 展开菜单 / 选中选项 |
| `UIFeedbackToggle` | `Press Clip` / `Soft Press Clip` | 勾选 / 取消勾选 |
| `UIFeedbackSlider` | `Change Clip` | 点击或拖动改变数值后松开时播放一次，键盘或手柄每次调值成功时播放 |
| `CardModule` | `Click Clip` | 点击可交互牌面 |
| `LevelPanel` | `Open Clip` / `Close Clip` / `Mark Clip` | 展开纸卷、收起纸卷、确认选关并画朱圈 |
| `BeginPanel` / `BeginBuildPanel` | `New Game Clip` / `Deck Ready Clip` | 确认新游戏合幕时响起短拨弦，构筑成功后响起整牌声。续玩、取消和构筑失败均不触发对应提示 |
| `CardTrayPanel` | `Tray Enter Clip` / `Tray Exit Clip` | 托盘实际滑入和滑出。地图商店使用较重的木板声，小商店、加牌和选花色使用轻托盘声 |
| `ShopPanel` | `Delete Card Clip` | 删牌成功后随选牌界面淡出播放 |
| `AddCardPanel` | `Offer Reveal Clip` | 购买成功，旧选项退场、候选牌开始亮出时播放。读档恢复候选牌时保持安静 |
| `WinPanel` | `Victory Clip` | 最终胜利页首次淡入时播放 |
| `ShowCardsPanel` | `Open Clip` | 打开牌列表 |
| `SecondConfirmPanel` | `Open Clip` | 确认框开始弹入时播放一次 `ConfirmOpen`，与来源按钮的按下声分开 |
| `ShopCardItem` / `AddSuitPanel` | `Acquire Clip` | 获得的牌或花色开始飞向顶栏 |
| 发牌堆和弃牌堆的查看入口 | `Press Clip` | 点击查看对应牌堆，在场景组件中绑定 |

给按钮添加音效时，在 `UIFeedbackButton` 的「可选效果」中勾选「音效」，再把所需的音频资源拖到对应槽位。`Play Hover` 和 `Play Press` 可分别关闭，关闭后保留已绑定的资源。下拉框、Toggle 和专用业务事件直接在各自的组件中绑定。

音效由实际输入或业务事件驱动。非按钮控件可用 `UIFeedbackHoverInput` 接收悬停，由宿主在有效的按下事件中请求按下声。下拉选项由 `UIFeedbackDropDownOption` 转交点击和按键确认。Toggle 只在用户输入实际改变勾选状态时播放音效。

设置页的音乐和音效滑杆都使用 `ButtonPressSoft`，按当前音效音量播放。拖动期间实时调整音量，松手时用最终音量反馈。打开设置页、切换语言或代码回填数值时保持安静。

需要改预制体音效时，通过 Unity CLI 修改共享源或单个实例覆盖。可以调用 `$ui-feedback`，例如「给设置面板关闭按钮的 `Press Clip` 绑定 `ButtonPressSoft`」。编辑与引用核对规则见 [音效绑定规范](../.github/skills/ui-feedback/references/prefab-editing.md#音效绑定)。

关闭按钮的源预制体 `PanelClose` 悬停时静音，按下时播放 `ButtonPressSoft2`。通用按钮 `Button` 的音频槽默认留空，实例按需覆盖。删除旧音频后可运行 `ConfiguredArtTests.PrefabsHaveNoMissingBindings` 核对源预制体和实例覆盖。

地图按钮 `mod_Map`、地图关闭键和关卡节点关闭通用按下声，保留其它反馈。地图的三个音频槽都绑定在 `LevelPanel`。从顶栏开关、自动进入选关和选择关卡后收起都由同一组开合动画触发声音。`MapScroll` 使用两个独立的 2D 播放器。反向时按当前动画位置跳入对应录音，交叉淡化 25 毫秒。播放器和普通音效都读取 `SoundManager` 音量，面板停用时停止纸卷声。

选关通过解锁检查后播放一次 `MapCircle`，首关也会触发。朱圈随笔声画出，0.27 秒后开始进关。只读地图、取消按下、重复点击和恢复已有标记时均不重播笔声。

从地图进入商店或加牌时，托盘会等待纸卷先收起 0.23 秒，声音随滑动开始。滑入约 0.39 秒后落桌，滑出约 0.32 秒。入场等待期间取消或切场景直接隐藏时，不补播退场声。短提示和托盘声都跟随音效滑杆，背景曲独立跟随音乐滑杆。

现有通用按钮和牌组查看、切换、删牌等纸牌界面按钮使用 `UISoundEffect`。顶栏牌组入口通过实例覆盖关闭悬停音效，并在实例上配置按下声。控制台入口和面板内的其他按钮保持静音。

纸牌界面的牌面、牌组操作控件以及发牌堆、弃牌堆的查看入口关闭悬停音效。商店、小商店、加牌奖励和牌列表中的可点击牌面通过共享 `CardModule` 播放点击声。花色选择和购买加牌选项播放按下声，初始牌组的展示项保留悬停视觉反馈。场上纸牌由牌桌控制器按拿起、放下、翻牌和飞行等动作播放音效。

## 扩展与边界

- 新效果继承 `UIFeedbackEffect`，实现 Capture、ApplyState、RestoreValues、CollectBindings。仅响应一次性交互的效果可以将状态应用和属性绑定留空。
- `PlayHover` 对应指针移入，`PlayPress` 用于普通按下或点击，`PlayClick` 用于点击成功的扩展反馈。一次性反馈与业务回调各自执行。
- 一个目标属性只交给一个效果。尤其是呼吸和状态缩放必须用不同节点；Inspector 会提示同一控制器内的目标属性冲突。
- 效果不调用目标的 DOKill，只停止自己创建的 Tween，避免误杀同目标其它属性的动画。
- 编辑器预览使用 AnimationMode 快照，在切换选择、保存场景/预制体、重编译和进入 Play 时还原；其它动画工具占用 AnimationMode 时不开始预览。
- 悬停提层可在 Button 的可选效果中单独勾选，Target 默认当前节点，也可指定外层容器。

## LevelBtnModule 迁移

`LevelBtnModule.prefab` 已迁移。`btn_Level` 使用 UIFeedbackButton，保留原组件 fileID，UIBinder 和生成的 Button 字段无需更换。

```text
LevelBtnModule                 ← UIRaiseEffect 的 Target，仍是地图定位的零尺寸容器
└─ btn_Level                   [透明 Image、UIFeedbackButton、Controller、Scale/Breathing/Raise]
   └─ ScaleRoot                ← 悬停 1.078，按下 0.966，过渡 0.1 秒
      └─ BreatheRoot           ← 呼吸 0.995～1.035，半周期 1 秒
         ├─ img_Shadow         ← 沿用绑定，用墨绿手绘圈标记可选关卡
         ├─ Background         ← 关卡版画 Image，也是 Button.targetGraphic
         └─ img_Arrow          ← 带菱形标记的朱红位置圈
```

业务调用 SetAttention 决定是否呼吸，悬停、按下或禁用时停止呼吸，重新空闲后恢复。图标与标记都使用纸面墨迹材质，移除了立体投影。

关卡按钮的 UIScaleEffect 和 UIRaiseEffect 均开启 `Hover When Disabled`：未解锁、已走过和地图查看中的不可点击关卡，鼠标移入仍放大并提层，移出后恢复。它们的交互状态始终保持 Disabled，不能点击，也不呼吸，业务亮/灰颜色保持不变。其它按钮默认关闭此开关。

| 业务状态 | 外观 | 点击 | 呼吸 |
| --- | --- | --- | --- |
| 可选关卡 | 深墨版画与墨绿圈 | 可点 | 空闲时播放 |
| 已走过关卡 | Visited Color 朱墨 | 沿用地图解锁规则 | 仅真正可点时播放 |
| 未解锁关卡 | Locked Color 褐墨 | 不可点 | 停止 |
| 选关停留期间 | 位置圈先移向目标，路线变为朱红 | 不可点 | 停止 |
| 地图查看模式 | 已走过关卡为朱红，其余为褐墨 | 不可点 | 停止 |

颜色由模组的业务状态设置，Locked Color 在 LevelBtnModule 组件上调；不再借用 Button.colors.disabledColor，图标上也不叠加 UIColorEffect。提示由模组接收指针进出，保留不可点击关卡的信息提示，关闭面板时清理。提示定位使用实际图标，包含缩放后的尺寸。

## 其余控件迁移

| 预制体 | 迁移节点 | 缩放 |
| --- | --- | --- |
| BeginBuildPanel | btn_Right、btn_Left、btn_Check、btn_Continue | 1.3 |
| 菜单、设置、牌组、单牌详情和控制台 | [共用关闭键](Framework.md#右上角关闭键) 的 ScaleRoot | 1.068 |
| LevelPanel | 纸面上的 btn_Close | 1.2 |
| LittleShopPanel | btn_Skip | 1.3 |
| ShopPanel | btn_DeleteCard、btn_Continue | 1.3 |
| IconInfoModule | 图标与信息模组 | 1.2，MainTopPanel 中各实例的覆盖值保留 |
| ShopCardItem | 居中的 root，包含牌和价格 | 1.075 |
| ShowCardItem | ScaleRoot 包裹牌面与阴影 | 1.085 |

普通按钮初次迁移使用 UIFeedbackButton + Controller + Scale/Raise/Color。可见 Image 和内容移到内部视觉层，根节点使用透明点击区域；原 Button、图标、文字及 UIBinder 的组件标识保持不变。UIColorEffect 承接原有 Button Color Tint 的状态颜色；后续单独调整的按钮以实际效果组件配置为准。

BeginBuildPanel 的 btn_Left / btn_Right、ShopPanel 的 btn_Continue / btn_DeleteCard、LittleShopPanel 的 btn_Skip 已按 btn_Check 配置为 Scale/Raise/Shadow，不再额外变色。缩放过渡为 0.1 秒、OutBack，普通/按下/焦点/禁用倍率为 1，悬停为 1.3。阴影复用各按钮自身图标，配置与 btn_Check 一致；Reference Target 绑定可见 Background，删除按钮使用 DelIcon，不包含价格和次数文字，跳过按钮也只参考自身图标。新增 Shadow 在 BreatheRoot 下位于 Surface 之前，关闭 Raycast Target。

固定提示在控件节点挂 `LocalizedHoverTip`，配置 LanguageConfig 的 `Content Id`，需要标题时再填 `Title Id`。带 Controller 的控件使用 `HoverChanged`。按钮的提示对齐到实际缩放后的图标，按钮不可交互时收起。普通图片或文字通过 `Raycast Target` 接收悬停。MainTopPanel 的地图、金币、菜单、层数、牌组、花色和接龙进度都使用这个组件。

IconInfoModule 通过 `SetTip(title, content)` 接收已经本地化的动态提示。标题为空时只显示正文，两者都为空时隐藏提示。调用方在语言改变时重新设置，悬停中的提示会立即刷新。解绑时清理动态内容。MainTopPanel 的难度信息使用此接口，数字显示本局难度，正文按难度顺序用普通换行累计非空描述。难度 1 仅显示正文名称。

BeginBuildPanel 的牌组和难度箭头都在第一项隐藏左键、最后一项隐藏右键，切换到边界即停止。两组箭头使用 Scale/Raise/Shadow/Color，禁用状态的外观参数与普通状态一致。

两个卡牌格使用 Controller + Scale/Raise，由 CardModule.OnHoverChanged 驱动 SetHovered，不在外层挂 FeedbackButton 或 HoverInput。展示牌可以保持不可点击，同时仍然悬停放大、查看提示。列表激活/回收时 ResetFeedback；商店购买飞行开始时先复位并停止接收悬停变化，避免干扰飞行动画。


## 轮廓图片配置

通用 Button 的原生 Outline 已迁移为独立 OutlineVisual 子节点，Target 已绑定，Source Image 留空。请在 Image 上指定透明背景的轮廓 Sprite；需要通过状态染色时使用白色轮廓图。矩形框可使用 Sliced 与九宫格资源，不规则图案可改用 Simple。节点的 Raycast Target 关闭，排序位于背景之后、文字/箭头之前。Sprite 留空时运行与预览都不显示，Inspector 会提示待配置。原来的 Distance 已迁移为 Padding；Padding 每侧增加对应距离，不代表图中线条宽度。


### 关卡按钮不使用描边

LevelBtnModule 已移除轮廓节点、UIOutlineEffect 和对应绑定，LevelResManager 只加载 IconImage。关卡保留缩放、呼吸、提层、悬停阴影、亮灰状态和悬停提示，不读取轮廓配表或资源。通用按钮的可选描边组件仍可单独使用。

### 关卡阴影与提示间距

LevelBtnModule 的 img_Shadow 位于 BreatheRoot 下、Background 之前，图案在绑定时复用当前 Icon Sprite，无需配表或额外阴影资源。只有可选关卡悬停时显示阴影，普通、按下、焦点和禁用状态透明；不可选关卡仍可悬停缩放、提层，但不显示阴影。参数在 btn_Level 的 UIShadowEffect 中调，Hover When Disabled 保持关闭。模块上的 Tip Extra Gap 默认6，通过 HoverTipHelper 的 extraGap 增加提示框间距。

### 卡牌列表的尺寸与悬停阴影

以 1920 × 1080 为参考，牌桌最大单牌为 154 × 209。列表和商店把原始 100 × 130 槽位按 209 / 130 等比放大，纸面保持 140 ∶ 190 的宽高比。牌组、牌堆、删牌选择共用 8 列网格，每格 161 × 210。商店为 6 列，每格 161 × 282，包含独立价签。小商店和奖励选牌沿用商店格的原始尺寸，生成时不再附加缩放。单牌详情的显示高度保留 328。

ShopCardItem 和 ShowCardItem 均挂载 UIShadowEffect，使用 Assets/ArtRes/Img/Cards/cardShadow.png（Sliced）。普通状态透明，悬停时为黑色、Alpha 0.5，偏移(6,-6)，过渡0.1秒；移出或回收时隐藏。Shadow 关闭 Raycast Target，在牌面之前绘制，并跟随原有缩放。展示牌新增 ScaleRoot 包裹牌面与阴影，商店格使用原有视觉 root。无需新增业务输入；购买飞行沿用现有 ResetFeedback 清理阴影。

### 按钮的暖金柔光

[共用按钮](../Assets/ArtRes/Prefab/UI/Button.prefab) 用 `UIOutlineEffect` 驱动 `Surface/OutlineVisual` 的颜色。悬停时暖光在 0.145 秒内渐亮，停留时保持稳定。键盘焦点亮度稍低，按下时光晕减弱，松开后回到当前状态。按钮没有循环反光、跟随指针的亮斑或点击闪光。字标和宝石沿用各自的动效。

`UIScaleEffect` 控制 ScaleRoot，`UIOffsetEffect` 移动 Surface，`UIShadowEffect` 驱动同级 Shadow。鼠标悬停时按钮稍微抬起，按下时下沉，投影随之收紧。两个图层都关闭射线检测，点击区域始终由按钮根节点决定。

[SoftButton.shader](../Assets/ArtRes/Img/Buttons/SoftButton.shader) 使用共享材质，光色来自 Image 的顶点色。通过 Unity CLI 为不同外形选用 [Buttons 目录](../Assets/ArtRes/Img/Buttons) 中的材质。

- 长方形和方形按钮用成对的辉光与阴影材质。Plate 的四项依次为宽、高、单边外扩量和内缩量。共用按钮为 500 × 70，主按钮为 550 × 90，确认框为 300 × 90，左下三个图标为 90 × 90。两层每边外扩 24 个画布单位。静止时辉光层为黑色，长按钮保留静态角花，小按钮只留细边。
- 圆形按钮使用 TokenGlow 和 TokenShade。锚点各向外延伸 20%，尺寸随按钮变化。静止时辉光层透明。

### 游戏顶栏

[MainTopPanel](../Assets/Resources/Prefab/UI/Main/MainTopPanel.prefab) 的六个图标悬停时轻微上移、放大，保留原按钮的悬停提示，关闭外圈光晕。难度、层数和金币上移 4 个画布单位，放大 8%。难度和层数的偏移与缩放只绑定到 `Background`，金币由自身的 `MenuCoinEffect` 统一控制悬停和弹跳。

难度和金币分别复用 `MenuRubyEffect` 和 `MenuCoinEffect`，在顶栏实例勾选 `Icon Button`。此模式保留按钮完整的命中范围，悬停不改变亮度。点击红宝石时切面闪亮，点击金币时币面抬升 17 个画布单位、转动 15 度，投影独立变化，起跳和触桌沿用开始界面的两段音效。数字和点击区固定。开始界面的摆件保留轮廓命中和悬停反光。

### 开始界面的单牌暂存格

`CardPocket` 保留在字标上，由 `UIFeedbackHoverInput` 接收悬停。[MenuCardPocket](../Assets/Scripts/UI/Main/MenuCardPocket.cs) 用 [CardSurfaceMotion](../Assets/Scripts/GamePlay/Card/View/Table/CardSurfaceMotion.cs) 和牌桌共用纸面柔光、抬起、转动与触桌反馈。仅这张牌展开 `CardPrint` 的投影留白。印刷层接管阴影时关闭旧投影，列表里的牌保持原有裁切。

左键按下立即拾牌并记录抓点，`CardDragShield` 暂时拦截下方控件。松手后展示牌在 0.17 秒内滑回并播一次落牌音效。接触余尘独立淡出，再次拾起会中断余尘。取消、失焦或隐藏时清除拖拽状态。保留卡牌模组上的射线屏蔽，避免触发牌面提示和点击。

### 开始界面的唱片机

[MenuTurntable](../Assets/Scripts/UI/Main/MenuTurntable.cs) 将背景层的唱机和菜单层的 `TurntableHit` 对齐。命中区使用 UIFeedbackButton，随菜单内容隐藏。打开设置后唱机仍跟随音乐转动，无法隔着面板操作。

悬停时，黄铜旋钮显示下一次点击的动作。点击机身会暂停或接着播放当前菜单音乐，并通过 `Switch Clip` 播放一次开关声。暂停会抬针、熄灯，唱盘减速停下。恢复时唱针落回盘面，唱盘加速至每分钟 33⅓ 转。音乐音量调为零时唱机停转，点击不会修改音量。进入游戏后配乐由新场景接管。

### 开始界面的金币

开始界面的 `CoinLargeHit`、`CoinStackHit` 各自使用 UIFeedbackButton 和 [MenuCoinEffect](../Assets/Scripts/UI/Main/MenuCoinEffect.cs)。点击区跟随菜单内容，币面与投影保留在桌布层。圆形命中按静止位置计算，叠放区包含下层露出的部分。调整摆件位置时，同步调整命中区中心和下层偏移。

Duration 和 Ease 控制悬停与按下的过渡。Lift 为抬起的高度（画布单位），Twist 为转角（度）。点击后的抛起和落地共 0.465 秒，期间移出鼠标不打断动作，重复点击不会叠加位移。隐藏或回收时还原币面和投影，并释放独立高光材质。

两枚可点击金币的 Flick Clip 和 Felt Clip 通过 Unity CLI 分别绑定 `CoinFlick.wav` 和 `CoinFelt.wav`。成功起跳时播放金属声，动画到 0.36 秒首次触桌时播放布面声。两段均走 UISoundEffect.PlaySound，受全局音效音量控制。小幅回弹不重复触发，隐藏时取消尚未播放的落地声。

### 开始界面的红宝石

[MenuFinish.shader](../Assets/ArtRes/Img/BeginPanel/MenuFinish.shader) 每 7.85 秒让柔光沿金字扫过一次。英文小方块、中文大方块和桌面火焰依次闪光。JewelDot 使用 MenuJewelDot 的 `_Size.w = 2` 区分闪光时机，JewelPai 使用 MenuJewel 的 `_Size.w = 1`。点击时优先显示玩家触发的反光。

字标的 `JewelPai`、`JewelDot` 和桌布上的 `CutStone` 由 [MenuRubyEffect](../Assets/Scripts/UI/Main/MenuRubyEffect.cs) 控制。方块用各自的菱形区域接收输入。火焰由菜单内容层的 `CutStoneHit` 接收输入，隐藏菜单后仍可看见摆件。悬停改变反光，点击使内光增强并沿切面扫过。各宝石单独持有材质实例，复位时恢复原材质。

### 指定阴影参考对象

UIShadowEffect 新增可选的 Reference Target。指定时，在阴影父节点坐标系中计算参考对象的位置和尺寸，并叠加 Offset / Extra Size；LateUpdate 跟随布局和缩放，避免共同父节点的缩放重复计算。留空时保持旧的 anchoredPosition / 初始 sizeDelta 逻辑。ShopCardItem 已绑定内部 mod_Card 的 RectTransform，不再以包含价格的外层格子确定阴影范围。颜色仍为黑色 Alpha 0.5。复位或购买飞行时停止跟随并恢复原值。

