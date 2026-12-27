# 面板淡入淡出与背景

`NormalPanel` Inspector 的 **Fade Target** 指定需要淡入淡出的 CanvasGroup。留空使用根节点；已有飞入、飞出仍操作根节点。时长默认 0.2 秒。

## 主界面、菜单、设置和胜利界面

- `BeginPanel/FadeRoot`：Logo、按钮、版本号等内容。`BackgroundContent` 保留原来放在 bg 下的内容及其坐标系。
- `BeginPanel/bg`：不淡入淡出。根节点的 `PanelBackdrop` 在 Awake 将 bg 独立到面板同级，设置打开期间仍显示，切场景时自动隐藏。
- `MenuPanel/FadeRoot` 只显示菜单按钮和关闭键。菜单和展示牌列表共用 `TableOverlayPanel`，打开时将当前画面虚化。菜单和底图一起淡入淡出，进入设置或二次确认时，`PanelBackdrop` 保留底图。空白点击层随菜单隐藏，子面板自行处理输入。接入方式见[点击空白关闭](Framework.md#点击空白关闭)。
- `SettingsPanel/FadeRoot`：设置的黑底、标题、列表和关闭按钮。从开始界面进入时全组淡入淡出；从菜单进入时关闭本面板 bg，仅控件淡入淡出，使用菜单保留的黑底。
- `WinPanel/FadeRoot`：背景和内容一起淡入淡出。最终关地图退场后打开胜利页，胜利页淡出完成后切回主界面。
- 打开二次确认时，`SecondConfirmHelper` 让来源面板用 0.07 秒淡出。`SecondConfirmPanel/FadeRoot` 随后从中心下方 94 个画布单位弹起，入场时播放一次 `Open Clip`，0.18 秒后回落到中心并接受点击。关闭时原地淡出。主界面入口由 `PanelBackdrop` 单独处理遮罩，游戏菜单入口保留已有遮罩。取消后恢复来源面板，确认后执行本次操作。

主界面点击「退出游戏」直接退出。游戏菜单的「退出游戏」和「返回主界面」只在打牌关仍进行时弹确认，取消后回到游戏菜单。确定退出时立即保存整局进度并退出，确定返回时等确认面板退场再保存并切回主界面。未完成的牌桌会在续玩时从头开始。

通过 [Unity CLI](Framework.md#使用-unity-cli-修改预制体) 调整预制体中 bg 的图片、颜色和尺寸。调整 FadeRoot 下的内容时，保留 UIBinder 的组件引用和字段名。

## 生命周期

`Hide` 保留面板实例，退场完成后才停用；`Close` 退场完成后执行 OnClose 并销毁。`HideSelf(Action)` 和 `CloseSelf(Action)` 用完成回调衔接下一面板，不等待额外一帧。

过渡中再次 Show 会打断旧退场并取消旧完成回调。场景输入锁保持到交接完成。框架退出时 CloseAll 立即清理，不等待动画。

切场遮罩达到全黑后，`UIManager` 同步隐藏旧面板并完成已开始的退场。正在关闭的面板执行 `OnClose` 并移出缓存，其余面板可再次显示。独立背景通过 `OnBeforeLoad` 同步收起。

`UIManager.Show<T>(configure)` 在面板打开和动画开始前执行配置。SettingsPanel 用它按来源选择自己的黑底是否显示。

## 商店和选牌

`BeginBuildPanel` 在原桌布上淡入淡出。商店、小商店、加牌和选花色由 [CardTrayPanel](../Assets/Scripts/UI/GamePlay/CardTrayPanel.cs) 一起移动盘体、纸牌、价签和操作按钮。原场景与顶栏静止。地图正在收起时，延迟 0.23 秒再滑入。

托盘从画面下方滑入，用 0.39 秒减速，最后用 0.11 秒回落 4 个画布单位。停稳后开放点击，退出时立即关闭点击，用 0.32 秒滑出。中途重新打开会从当前位置折返。加牌购买成功后只移动牌列，换牌时禁用牌列输入。退场完成后再释放候选牌。

## 展示牌面板与单牌详情

两个面板都用 `NormalPanel + ISceneInputBlockPanel` 阻挡场景操作，内容淡入淡出 0.2 秒。`PanelBackdrop` 在运行时把 `bg` 移到面板同级，交接时可以单独保留背景。

- `ShowCardsPanel` 在首次打开的帧末采样当前游戏画面。展示内容暂时透明，GPU 将底图逐级缩小后再与列表一起淡入。滚动、排序和阅读详情共用这份临时纹理，关闭列表后释放。未绑定底图或以批处理模式运行时使用半透明遮罩。
- 列表通过 `ScrollRect` 连续滚动，排序栏和底部说明留在可视区外。右上角按钮和牌区外空白均可关闭列表。空白点击要求鼠标左键在外侧按下、原地松开，避免拖动松手时误关。
- `ShowOneCardPanel` 根据打开入口选择背景。

| 入口 | 背景 | 过渡 | 左右切换 |
|------|------|------|------|
| 展示牌面板点格子 `OpenFrom(source, index)` | 复用列表底图，关闭自身的 `bg` | 列表淡出后详情淡入，返回时保留滚动位置。如果最后查看的牌已超出可视区域，列表滚动到对应的牌 | 按列表当前的牌叠切换，标有 ×N 的一叠只停一次，首尾隐藏对应方向的箭头 |
| 场上牌右键 `ShowOne(...)` | 自己的黑底 | 整个界面（黑底 + 内容）一起淡入淡出 | 无（两个按钮都隐藏） |

`source.KeepBackground()` 必须在 `HideSelf` 前调用，防止退场时 `OnPanelClosing` 收起底图。详情面板关闭用 `CloseSelf(returnAction)`，淡出后再调用 `UIManager.Show<ShowCardsPanel>()`。列表恢复时跳过采样，`PanelBackdrop.Show` 跳过重复淡入。

### 遗物详情

`ShowOneRelicPanel` 通过 `UIBinder` 绑定图标、阴影、名称、说明、左右箭头及关闭键。它沿用 `TableOverlayPanel` 的背景虚化与输入锁。初始选牌调用 `ShowOne`，只展示当前券，关闭后保留牌组选择。遗物栏调用 `ShowOwned`，按持有顺序翻看，首尾隐藏对应方向的箭头。只有一件时两个箭头都隐藏。
