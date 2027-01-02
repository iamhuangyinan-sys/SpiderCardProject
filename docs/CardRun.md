# SpiderCard 关卡外系统

本文用于定位从开新局到续玩的整局游戏流程，以及多处共用的牌定义。牌桌规则、输入和牌局状态见 [关卡内系统](CardGame.md)。通用框架见 [框架指南](Framework.md)。

## 纸牌基本数据

`Assets/Scripts/GamePlay/Card/Model/CardDef.cs` 是牌的静态定义，供初始牌组、整局牌组、商店和存档使用。打开打牌关时，`Assets/Scripts/GamePlay/Card/Factory/CardFactory.cs` 复制定义与自带属性，创建关卡内的 `CardData`。以下代码路径相对于 [`Assets/Scripts/`](../Assets/Scripts/)。

| 概念 | 数据和入口 |
| --- | --- |
| 点数 | `CardDef.ranks` 支持多个点数，也可为空。普通点数为 A 到 K（1–13），`CardRankConst` 定义 `Wild`（−1，万能放下）、`Ignore`（−2，无视点数）和 `Transform`（−3，变换）。含变换时只保留 −3。牌桌规则见 `CardRuleManager` |
| 花色 | `CardDef.suits` 支持多个花色，也可为空。`E_CardSuitEnum` 当前顺序是红心 0、方块 1、黑桃 2、梅花 3。`CardSuitConst.Transform`（−3）代表变换花色，独占花色位，不参与普通花色随机和跨关选花色 |
| 技能 | `CardDef.placeSkill` 和 `flipSkill` 分别对应落牌、翻牌。枚举在 `GamePlay/Card/CardEnum.cs`，配置分别为 `PlaceSkillConfig`、`FlipSkillConfig`，牌桌触发入口在 `CardsManager` |
| 属性 | `CardDef.attributes` 是牌自带属性，可同时有多个。枚举 `E_CardAttributeEnum` 对应 `CardAttributeConfig`。开局后 `CardData.attributes` 单独记录运行时属性，商店删牌等关卡外校验读取牌定义 |
| 牌预设 | `CardPreSetConfig` 定义可复用的组合与定价。`GamePlay/Card/Helper/CardHelper.cs` 将预设转为 `CardDef`，并解析随机点数和花色槽位 |

牌组和纸牌商品持有实际的 `CardDef`。配表 ID 用来查预设，牌组中同一份定义重复出现表示多张牌。配置源表在 [`Config/Excel/`](../Config/Excel/)，导出产物在 [`Assets/Scripts/Config/`](../Assets/Scripts/Config/) 与 [`Assets/Resources/Config/`](../Assets/Resources/Config/)。

## 整局流程和代码位置

一整局跨越三个大关，每个大关有 7 层。牌组、金币、难度贯穿三个大关，地图界面只显示当前大关。

地图商店出售纸牌与遗物，小商店只提供纸牌。未知节点抽到哪一种商店，就沿用对应规则。详见[商店商品刷新规则](ShopRefresh.md)。

| 模块 | 入口 |
| --- | --- |
| 主菜单和场景分流 | `UI/Main/BeginPanel.cs` 发出开始新局或继续的入口，`GamePlay/Card/CardGameEntry.cs` 负责进入初始牌组选择、选关、打牌关或商店 |
| 初始牌组与难度 | `UI/GamePlay/BeginBuildPanel.cs` 接收初始牌组、难度和可选[整局种子](RandomLevels.md#整局种子)，`Helper/BeginBuildHelper.cs` 按种子、组号及难度构建预览，`GamePlay/Run/RunManager.cs` 用预览牌组创建整局 |
| 整局资产 | `GamePlay/Run/` 下的 `RunStore.cs` 持有金币、牌组和难度，`RunManager.cs` 负责资产读写与变更通知 |
| 地图和选关 | `GamePlay/Level/` 下的 `LevelManager.cs`、`LevelStore.cs` 管理路线、解锁、当前关与奖励。`RunLevelData.cs` 定义节点与地图快照，`LevelGenerationHelper.cs`、`LevelGenerationSettings.cs` 管理生成和调参。界面在 `UI/GamePlay/LevelPanel.cs`，可选关或只读查看地图 |
| 地图商店 | `GamePlay/Shop/` 下的 `ShopManager.cs`、`ShopStore.cs` 管理纸牌与遗物购买、删牌和商店关完成。遗物由 `ShopRelicGenerator.cs` 备货，界面在 `UI/GamePlay/ShopPanel.cs` |
| 通关小商店 | `GamePlay/Shop/` 下的 `LittleShopManager.cs`、`LittleShopStore.cs` 管理打牌关通关后可领取或购买的牌与待处理状态，界面在 `UI/GamePlay/LittleShopPanel.cs` |
| 跨大关增加花色 | 前两个 Boss 通关后，`LevelManager.cs` 等待选花色，`RunManager.cs` 加入新花色的两套 A–K 并记录主要花色，界面在 `UI/GamePlay/AddSuitPanel.cs` |
| 存档 | `GamePlay/Run/RunSaveData.cs` 定义数据，`GamePlay/Card/CardGameModule.cs` 编排各 Manager 的导入导出，`Framework/Save/SaveRegistry.cs` 将 `RunData` 注册到 `Saves/run_data.json` |
| 顶栏和整局牌组查看 | `UI/Main/MainTopPanel.cs` 提供整局信息和入口，`UI/GamePlay/ShowCardsPanel.cs` 复用牌列表，`UI/Main/MenuPanel.cs` 提供保存和返回入口 |

## 存档与牌桌的边界

- 游戏菜单选择「放弃」并确认后，会删除本局存档并返回主界面。「继续游戏」随存档删除而隐藏。
- 主界面有存档时，选择「新游戏」并确认后会删除旧档，再进入初始牌组选择。取消确认时保留存档。
- 修改整局存档前，先删除本地 `Application.persistentDataPath/Saves/run_data.json`，再改代码。具体约定见 [框架指南的本地存档规则](Framework.md#5-本地存档frameworksave)。
- 新局在初始牌组界面预生成随机种子的三张地图，手输种子在确认时生成。确认成功后装载地图。续玩恢复三张地图的快照和当前大关。地图生成、调参与验证见 [随机关卡](RandomLevels.md)。
- 存档保存牌组、金币、难度、地图、选关轨迹、进行中的关卡、待发奖励、两类商店及加牌状态。进行中的打牌关按 `map.seed`、节点 ID 和有序牌组重建相同开局，场上的 `CardData`、牌堆和 Buff 每关重新创建。已生成的商品、报价或开包候选直接恢复。
- `RunSaveData.offeredRelics` 记录整局已上架的遗物 ID，包含未购买的遗物。由 `RunManager` 随整局资产读写，离店、跨章、续玩及调试跳关均保留，新局清空。
- `shopRelicGoods` 只保存当前地图商店的遗物、售价和售出标记。进店备货后保存，购买时连同金币及持有遗物一起保存。续玩直接恢复该批商品，离店后清空本店货位。
- 选中打牌关后，由关卡内系统将整局牌组实例化为本关牌桌。买牌或删牌写回整局牌组，后续开局从更新后的牌组组牌。
