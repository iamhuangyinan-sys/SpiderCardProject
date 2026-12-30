# SpiderCard 关卡内系统

本文用于定位一关打牌从开局到收牌的代码。牌的静态定义、整局牌组、关卡地图、商店与存档见 [关卡外系统](CardRun.md)。通用框架见 [框架指南](Framework.md)。

## 牌桌概念

- **列**是接龙区域。列末尾是可操作的一端，从翻开的牌开始可以尝试拖起一串牌。
- **牌包**是单张牌的暂存槽，和列之间的移动也走牌桌规则。
- **发牌堆**提供开局和后续发牌。**弃牌堆**接收已回收的牌，并可在发牌堆耗尽时洗回。牌堆查看与发牌操作各有入口。
- **连接、落列、完成接龙**是三种判定。连接决定一串牌能否一起拖起，落列检查目标列，完成接龙识别列末尾完整的同花 K→A。回收牌与计入接龙进度由牌局流程分别处理。
- **任意放下（−1）**让这张牌可以落到任意目标上。它作为目标时，−1 不提供接牌能力。如果同时带普通点数，仍可按那些点数接牌。
- **容器**允许任何牌落在它上面。两张牌能正常连接时照常对齐主花色和主点数。例如梅花 4 容器接一张有红心、梅花和 A、3 的牌，会显示梅花 3。不能连接时保留来牌当前的两个主值，后续牌继续逐张对齐。容器本身不放宽整串拖动条件。
- **变换点数（−3）**落到有效主点数为 2～K 的牌上时，永久变成该点数减 1。空列和没有合格点数的容器也可接收变换牌，此时保留 −3。仍为 −3 的牌被覆盖时，整串抓取需要消耗自由抓取。
- **变换花色（−3）**从列或牌包成功落到明牌上时，取目标当前显示的主花色，本关内固定。比如红心、梅花两种花色的目标当前显示梅花 6，变换花色的 5 放上去就成为梅花 5。仍需按正常点数落牌，遇到蜘蛛时按即将获得的花色判断同花。空列、无花色和还没变换花色的目标不会使来牌变色。未变换的花色不能算作同花，也不能凑成同花顺。
- 两种变换可独立生效。预设 `220086` 同时带有两种变换，放到梅花 6 上会成为梅花 5，本关再次移动时保持梅花 5。只有主动落牌的首张牌会触发，发牌、试拖和移入牌包时不触发。变化只写入场上牌，下一关按原牌组重新建牌。
- **落牌技能、翻牌技能、牌局属性与 Buff**在当前牌局中生效。牌本身携带技能和自带属性，牌局还会管理临时属性及独立的 Buff 状态。

## 代码位置

牌桌使用 [CardTableLayout](../Assets/Scripts/GamePlay/Card/View/Table/CardTableLayout.cs) 统一计算相机下的列宽、列中心、发牌堆、弃牌堆和暂存槽。场景保留 13 个列锚点，按本关实际列数显示。牌包命中使用缩放后的矩形。左键点击发牌堆右上角的眼睛查看余牌，点击其余牌背发牌。弃牌堆整叠均可点开。右键点击任一牌堆可直接查看，拖牌时禁用。

[TablePresentation](../Assets/Scripts/GamePlay/Card/View/Table/TablePresentation.cs) 负责牌面、悬停与拖动状态，持有的材质和纹理跟随牌桌销毁。[CardPrints](../Assets/Scripts/GamePlay/Card/View/Table/CardPrints.cs) 和列布局共用 `CardHeaderLayout` 的印刷尺寸。列内逐张计算点数、花色、技能书签和局内可见印章的占用高度。`CardColumnLayout` 保存各行累计偏移，摆位、露出高度和拖牌投影跨度均由这份偏移计算。翻牌或复制可能改变整列的压缩比例，从第一个位置变化的行开始更新。

悬停时，`CardColumnLayout.HoverShift` 计算每张牌为露出当前牌头需要移动的距离。列内增减牌时，`RebuildColumn` 保留仍在本列的视图，`CardView.ReflowTo` 把新旧位置差叠加到当前视觉偏移。逻辑位置和碰撞体直接归位，每帧由 `StepStack` 平滑更新 `StackShift`，印刷、命中和松手落点共用这个值。新移入的牌单独走落牌动画。对比图与参数见[牌桌美术](TableStudy.md)。

下表路径相对于 [`Assets/Scripts/`](../Assets/Scripts/)。

| 职责 | 入口 |
| --- | --- |
| 场景和业务生命周期 | `GamePlay/Card/CardGameEntry.cs` 管理牌桌可见性和界面切换，`GamePlay/Card/CardGameModule.cs` 统一初始化和释放业务系统，也是开局和输入门控的入口 |
| 牌桌状态 | `GamePlay/Card/Model/` 下的 `CardsStore.cs` 保存列、牌包、两种牌堆和接龙进度，`CardData.cs` 保存单张场上牌的朝向、运行时属性和牌面显示状态 |
| 发牌、移动与结算 | `GamePlay/Card/Manager/CardsManager.cs` 编排组牌、发牌、移牌、翻牌、技能生效、回收、洗回与关卡收牌 |
| 规则判定 | `GamePlay/Card/Manager/CardRuleManager.cs` 集中判断拖起、落列、牌包、手动发牌和完整接龙 |
| 场景输入 | `GamePlay/Card/Controller/` 下的 `CardController`、`DrawPileController` 与两个牌堆查看 Controller，统一受 `CardGameModule.CanCardInput` 约束 |
| 牌桌表现 | `GamePlay/Card/View/` 下的 `CardViewManager.cs` 监听事件、摆放牌桌与同步动画，`CardView.cs` 显示单张牌。`GamePlay/Card/Manager/` 下的 `CardPoolManager`、`CardResManager` 分别负责场景牌实例复用和牌面资源 |
| 开局事件 | `GamePlay/Level/LevelEventRegistry.cs` 将事件 ID 映射到发牌前的行为，事件结束后由 `CardsManager` 统一进入发牌 |
| 牌局 Buff | `GamePlay/Buff/` 下的 `BuffManager`、`BuffStore` 管理层数、激活和消耗，`UI/GamePlay/BuffPanel.cs` 展示 |
| 牌面查看 | `UI/GamePlay/` 下的 `ShowCardsPanel.cs` 和 `ShowOneCardPanel.cs` 提供牌列表与单牌详情，场上可见性由对应 Controller 决定 |

场景在 [`Assets/Scenes/CardGameScene.unity`](../Assets/Scenes/CardGameScene.unity)。场景牌预制体在 [`Assets/Resources/Prefab/GamePlay/Card/CardPrefab.prefab`](../Assets/Resources/Prefab/GamePlay/Card/CardPrefab.prefab)，牌面资源在 [`Assets/Resources/GamePlay/Card/`](../Assets/Resources/GamePlay/Card/)。

## 与关卡外交接

- **开局**由 `LevelManager.SelectLevel` 选定打牌关，经 `CardGameModule.StartNewGame` 开桌。`CardsManager` 读取关卡参数，从 `RunManager.Deck` 取得牌定义，再由 `CardFactory` 创建独立的 `CardData`。
- **操作**由 Controller 接收输入，规则判定集中在 `CardRuleManager`，牌桌变更由 `CardsManager` 执行。牌桌、顶栏和 Buff UI 通过事件同步，事件定义在 `Framework/Event/EventEnum.cs`。
- **结束**由 `CardsManager` 在接龙进度达标时交给 `LevelManager` 记录通关，并准备符合条件的通关小商店。收牌结束派发 `OnCardsCollected`，`CardGameEntry` 据此进入小商店或返回选关。

## 牌桌声音

进入牌桌时，`CardGameEntry` 按关卡类型请求普通或 Boss 入场音。判定完整接龙后，`CardsManager` 在第一张牌飞出前派发 `OnStraightRecycleStarted`，`CardViewManager` 立即播放成功音。技能回收、进度刷新和调试跳关不会触发接龙成功音。

成功音开始后 0.65 秒内，飞入弃牌堆的纸牌音量减半，多列同时完成时只响一次成功音。整组落定后再更新计数，整桌收牌结束的 `OnCardsCollected` 单独触发过关音。音频入口在 `CardSoundHelper`，资源在 `Resources/Audio/Sound/Card/`。
