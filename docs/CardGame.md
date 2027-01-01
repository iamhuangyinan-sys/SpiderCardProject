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

## 猫眼石与窥视

持有猫眼石（遗物 `10004`）时，每关清空旧 Buff 后获得 2 层窥视（Buff `10002`）。使用 [控制台](Console.md) 在打牌中首次添加猫眼石，本关也会发放一次。持有的遗物随整局保存，窥视次数和已看的暗牌只在本关生效。

1. 点击窥视图标激活，用列内任意一张牌选择目标列。浅金眼睛标记各列下一张会翻开的暗牌。右键、Esc 或再点 Buff 均可取消。
2. 选中后消耗 1 层并退出选列。空列、全明列、已看过的目标均不扣次数。已有的自由抓取激活状态保留。不能透过已知暗牌查看下一张。
3. 首次选中时在本列浮出牌面。之后悬停牌背上的金眼睛可免费复查，点击眼睛或浮牌可打开单牌详情。次数用完后仍可复查。
4. `CardRuleManager.PeekTarget` 和 [PeekController](../Assets/Scripts/GamePlay/Card/Controller/PeekController.cs) 共用暗牌位置规则。`CardsManager.TryPeekColumn` 只标记原有 `CardData.isPeeked`。沉底插入不会转移标记，未翻开的牌无法移动或入包。实际翻开时 `FlipCardUp` 清除标记并照常触发技能。

眼睛由 `TablePainter` 印在牌背上。浮牌使用对象池中的临时牌，姿态和透明度通过牌桌实例批次传递。它不占列，不参与普通牌的拾取。

## 窄缝镜与发牌堆

持有窄缝镜（遗物 `10005`）时，左键点击发牌堆眼睛或右键点击牌堆，列表最前面 3 张按真实发牌顺序从左到右逐张显示。余牌不足 3 张时仅展示当前剩余的牌。其余牌沿用花色、点数排序，同款牌可以叠放。未持有时整堆按原规则排序。左键点击眼睛之外的牌背照常发牌。

`CardsManager.GetDrawPileCards` 直接枚举牌堆栈生成副本，只排序副本中预知范围以外的部分，并把实际预知张数交给 `ShowCardsPanel`。预知范围内的同款牌分别占位，紧接着的余牌也不会合进第三张。沉底牌占一次发牌位置。查看不会改变牌序、移除沉底标记或提前洗回弃牌。

## 开局、发牌和牌包遗物

- **启明星（10006）**。每关清空旧 Buff 后获得 1 次自由抓取。仍需主动开启，只有借助它成功移动断开的明牌串才会消耗。翻牌技能给的次数可以叠加。与猫眼石一样，打牌中首次通过控制台获得遗物时，当关立即生效。
- **缺齿梳（10007）**。手动发牌允许至多一个空列，每轮重新判断。空列也占一个发牌位置，沉底牌单独落到空列时翻开。发牌堆为空或有两个及以上空列时无法手动发牌。技能发牌沿用原流程。
- **蜡布手套（10009）**。每关可从列末将 1 张带毒的明牌放入空牌包，第三章 Boss 的毒空白牌也可以。只有存入成功才消耗，保留毒属性。试拖、取消、存入普通牌、拖向已占用的牌包和换包均不扣次数。出包落列沿用原规则，取出后不会恢复次数。
- **染线梭（10008）**。所有牌包每关共用 1 次。首次从列中成功存入单花普通牌时，原花色旁出现变换标记，立即消耗本关次数。要求恰有一个普通花色、一个 A 至 K 的点数，无落牌技能、翻牌技能和待变换标记。若借助手套存入符合条件的带毒牌，两件遗物同时消耗。毒空白只消耗手套。换包、测试面板直接加牌和不合格的牌都不触发染色。

带标记的牌作为首牌按正常点数落在异花明牌上，就获得目标当前显示的主花色。例如黑桃 7 放到红桃 8 上变成双花色 7，可接红桃 6 或黑桃 6。蜘蛛按即将染上的花色检查。空列、同花、无有效主花色、仅靠容器接住时继续保留标记。尝试落牌和取消拖动不改变牌面。

每关限用一次的遗物通过 `CardsStore.IsRelicUsed(id)` 分别查询，所有牌包共用。成功消耗后遗物栏立即灰显，仍能查看说明和详情。过关收牌结束后恢复原色，下一关可再次触发。关内次数不进整局存档。猫眼石、启明星发放的 Buff 各自显示剩余次数。

待变换标记只在本关的 `CardData` 中，魔帽只参与显示。落牌成功后才把新花色写入本关这张牌，再检查接龙。洗回保留状态，复制只带走已确定的花色。下一关重新建牌，整局牌组不受影响。

## 代码位置

牌桌使用 [CardTableLayout](../Assets/Scripts/GamePlay/Card/View/Table/CardTableLayout.cs) 统一计算相机下的列宽、列中心、发牌堆、弃牌堆和暂存槽。场景保留 13 个列锚点，按本关实际列数显示。牌包命中使用缩放后的矩形。左键点击发牌堆右上角的眼睛查看余牌，点击其余牌背发牌。弃牌堆整叠均可点开。右键点击任一牌堆可直接查看，拖牌时禁用。发牌堆和弃牌堆各自为空时隐藏眼睛并关闭查看交互，保留底槽和 0 计数，重新有牌时自动恢复。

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
